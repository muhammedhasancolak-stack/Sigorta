using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.RateLimiting;
using Microsoft.Data.SqlClient;
using QRCoder;
using SigortaPoliceYonetimi.Mobil;

// Sigorta360 – Telefon sayfaları.
// Bilgisayarda çalışır, aynı Wi-Fi'daki telefon http://BILGISAYAR-IP:5080 adresinden açar.
//   /hasar          müşteri TC + poliçe no ile hasar bildirir, kameradan fotoğraf çeker
//   /q/{token}      masaüstündeki QR ile girişi telefondan onaylar
//   /foto/{token}   masaüstündeki QR ile mevcut hasara fotoğraf ekler

const string DenemeSiniri = "deneme";

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(builder.Configuration["Adres"] ?? "http://0.0.0.0:5080");
// Fotoğrafların toplamı + formdaki diğer alanlar için 1 MB pay
builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = Veri.EnBuyukToplam + 1024 * 1024);
builder.Services.AddSingleton<Veri>();

// Bilgi doğrulayan uçlar (TC + poliçe no, kullanıcı adı + şifre) aynı sayacı paylaşır: IP başına 10 dakikada 20 istek.
builder.Services.AddRateLimiter(o =>
{
    o.AddPolicy(DenemeSiniri, c => RateLimitPartition.GetSlidingWindowLimiter(
        c.Connection.RemoteIpAddress?.ToString() ?? "",
        _ => new SlidingWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(10), SegmentsPerWindow = 10 }));
    o.OnRejected = async (r, iptal) =>
    {
        r.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await r.HttpContext.Response.WriteAsJsonAsync(
            new { hata = "Çok fazla deneme yapıldı. Birkaç dakika sonra tekrar deneyin." }, iptal);
    };
});

var app = builder.Build();
// Boşsa masaüstüyle aynı varsayılan yer kullanılır (testler ayrı dosya verir)
if (app.Configuration["TcAnahtarYolu"] is { Length: > 0 } anahtarYolu) SigortaPoliceYonetimi.Data.TcSifreleme.AnahtarYolu = anahtarYolu;

// Güvenlik başlıkları + ortak hata yanıtı: telefon her durumda {hata: "..."} biçiminde Türkçe mesaj alır.
app.Use(async (c, sonraki) =>
{
    var b = c.Response.Headers;
    b.XContentTypeOptions = "nosniff";
    b.XFrameOptions = "DENY";
    b["Referrer-Policy"] = "no-referrer";   // QR anahtarı adreste durur, başka siteye gitmesin
    b.ContentSecurityPolicy = Csp("");
    if (!Path.HasExtension(c.Request.Path)) b.CacheControl = "no-store";

    try { await sonraki(c); }
    catch (Exception ex) when (!c.Response.HasStarted && !c.RequestAborted.IsCancellationRequested)
    {
        (int kod, string mesaj) = ex switch
        {
            KullaniciHatasi => (400, ex.Message),
            BadHttpRequestException { StatusCode: 413 } => (413, Veri.CokBuyukMesaji),
            BadHttpRequestException or InvalidDataException => (400, "Gönderilen bilgiler okunamadı. Sayfayı yenileyip tekrar deneyin."),
            SqlException s when s.Class >= 17 || s.Number is -2 or 4060 or 18456
                => (503, "Bilgisayardaki kayıtlara şu an ulaşılamıyor. Biraz sonra tekrar deneyin."),
            _ => (500, "Beklenmeyen bir sorun oluştu. Tekrar deneyin.")
        };
        if (kod >= 500) app.Logger.LogError(ex, "İstek tamamlanamadı: {Yol}", c.GetEndpoint()?.DisplayName);
        c.Response.StatusCode = kod;
        await c.Response.WriteAsJsonAsync(new { hata = mesaj });
    }
});

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRateLimiter();

var tr = CultureInfo.GetCultureInfo("tr-TR");

// Sayfalar (token'lı adresler aynı HTML'i açar, token'ı sayfa adresten okur)
app.MapGet("/hasar", (HttpContext c) => Sayfa(c, "hasar.html"));
app.MapGet("/q/{token}", (HttpContext c) => Sayfa(c, "qgiris.html"));
app.MapGet("/foto/{token}", (HttpContext c) => Sayfa(c, "foto.html"));

// Masaüstü uygulaması sunucunun açık olduğunu buradan anlar (yalnız bu bilgisayardan)
app.MapGet("/api/saglik", () => Results.Ok(new { durum = "hazir", zaman = DateTime.Now })).AddEndpointFilter(YalnizBuBilgisayar);

// Masaüstündeki QR görseli (PNG) (yalnız bu bilgisayardan)
app.MapGet("/api/qrkod", (string? metin) =>
{
    if (string.IsNullOrWhiteSpace(metin) || metin.Length > 500) return Results.BadRequest();
    byte[] png = PngByteQRCodeHelper.GetQRCode(metin, QRCodeGenerator.ECCLevel.Q, 12);
    return Results.File(png, "image/png");
}).AddEndpointFilter(YalnizBuBilgisayar);

// 1) Poliçe doğrulama: TC + poliçe no
app.MapPost("/api/hasar/dogrula", async (HttpContext c, Veri veri) =>
{
    var form = await FormOku(c);
    var p = await veri.PoliceDogrulaAsync(form["tc"].ToString(), form["policeNo"].ToString(), Ip(c));
    return Results.Ok(new
    {
        p.PoliceNo, p.Tur, p.Musteri, p.Gecerli,
        teminat = p.Teminat.ToString("N0", tr) + " TL",
        sure = p.Baslangic.ToString("dd.MM.yyyy") + " – " + p.Bitis.ToString("dd.MM.yyyy"),
        baslangic = p.Baslangic.ToString("yyyy-MM-dd"),
        bitis = p.Bitis.ToString("yyyy-MM-dd")
    });
}).RequireRateLimiting(DenemeSiniri).DisableAntiforgery();

// 2) Hasar bildirimi + fotoğraflar
app.MapPost("/api/hasar", async (HttpContext c, Veri veri) =>
{
    var form = await FormOku(c);
    if (!DateTime.TryParseExact(form["tarih"], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var tarih))
        throw new KullaniciHatasi("Hasar tarihini seçin.");
    // Sayfa tutarı her zaman "12500.5" biçiminde (nokta ondalık) gönderir.
    if (!decimal.TryParse(form["talep"].ToString(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var talep))
        throw new KullaniciHatasi("Tahmini tutarı rakamla yazın.");

    int id = await veri.HasarBildirAsync(form["tc"].ToString(), form["policeNo"].ToString(), tarih, talep,
        form["aciklama"].ToString(), form.Files.GetFiles("fotograflar"), Ip(c));
    return Results.Ok(new { hasarId = id });
}).RequireRateLimiting(DenemeSiniri).DisableAntiforgery();

// QR bilgisi (sayfa açılınca)
app.MapGet("/api/qr/{token}", async (string token, Veri veri) =>
{
    var qr = await veri.QrGetirAsync(token);
    return qr is null ? Results.NotFound(new { hata = "Geçersiz QR kodu." }) : Results.Ok(qr);
});

// QR ile giriş onayı
app.MapPost("/api/qr/{token}/onayla", async (string token, HttpContext c, Veri veri) =>
{
    var form = await FormOku(c);
    string ad = await veri.QrGirisOnaylaAsync(token, form["kullaniciAdi"].ToString(), form["sifre"].ToString());
    return Results.Ok(new { adSoyad = ad });
}).RequireRateLimiting(DenemeSiniri).DisableAntiforgery();

// QR ile mevcut hasara fotoğraf
app.MapPost("/api/qr/{token}/foto", async (string token, HttpContext c, Veri veri) =>
{
    var form = await FormOku(c);
    int adet = await veri.QrFotografEkleAsync(token, form.Files.GetFiles("fotograflar"));
    return Results.Ok(new { adet });
}).DisableAntiforgery();

app.Run();

// ---------------- Yardımcılar ----------------

static string Ip(HttpContext c) => c.Connection.RemoteIpAddress?.ToString() ?? "?";

static Task<IFormCollection> FormOku(HttpContext c) => c.Request.HasFormContentType
    ? c.Request.ReadFormAsync()
    : throw new KullaniciHatasi("Gönderilen bilgiler okunamadı. Sayfayı yenileyip tekrar deneyin.");

// Ağdaki başka bir cihazdan gelen isteği, uç hiç yokmuş gibi yanıtlar.
static async ValueTask<object?> YalnizBuBilgisayar(EndpointFilterInvocationContext c, EndpointFilterDelegate sonraki) =>
    c.HttpContext.Connection.RemoteIpAddress is { } ip && IPAddress.IsLoopback(ip) ? await sonraki(c) : Results.NotFound();

static string Csp(string betikOzetleri) =>
    "default-src 'none'; script-src 'self'" + betikOzetleri + "; style-src 'self'; img-src 'self' blob:; "
    + "connect-src 'self'; form-action 'self'; base-uri 'none'; frame-ancestors 'none'";

// Sayfayı gönderir. Tarayıcı yalnız sayfanın kendi <script> bölümlerini çalıştırsın diye özetleri başlığa yazılır
// (tarayıcı satır sonlarını \n'e çevirerek hesaplar; bu yüzden sayfa da \n ile gönderilir).
async Task Sayfa(HttpContext c, string ad)
{
    string html = (await File.ReadAllTextAsync(Path.Combine(app.Environment.WebRootPath, ad))).Replace("\r\n", "\n");
    string ozetler = string.Concat(Regex.Matches(html, "<script>(.*?)</script>", RegexOptions.Singleline).Select(m =>
        " 'sha256-" + Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(m.Groups[1].Value))) + "'"));
    c.Response.Headers.ContentSecurityPolicy = Csp(ozetler);
    c.Response.ContentType = "text/html; charset=utf-8";
    await c.Response.WriteAsync(html);
}
