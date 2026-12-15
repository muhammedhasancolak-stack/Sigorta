using System.Globalization;
using QRCoder;
using SigortaPoliceYonetimi.Mobil;

// Sigorta360 – Telefon sayfaları.
// Bilgisayarda çalışır, aynı Wi-Fi'daki telefon http://BILGISAYAR-IP:5080 adresinden açar.
//   /hasar          müşteri TC + poliçe no ile hasar bildirir, kameradan fotoğraf çeker
//   /q/{token}      masaüstündeki QR ile girişi telefondan onaylar
//   /foto/{token}   masaüstündeki QR ile mevcut hasara fotoğraf ekler

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(builder.Configuration["Adres"] ?? "http://0.0.0.0:5080");
builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 60 * 1024 * 1024);
builder.Services.AddSingleton<Veri>();

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

var tr = CultureInfo.GetCultureInfo("tr-TR");

// Sayfalar (token'lı adresler aynı HTML'i açar, token'ı sayfa adresten okur)
app.MapGet("/hasar", () => Results.File(Sayfa("hasar.html"), "text/html; charset=utf-8"));
app.MapGet("/q/{token}", (string token) => Results.File(Sayfa("qgiris.html"), "text/html; charset=utf-8"));
app.MapGet("/foto/{token}", (string token) => Results.File(Sayfa("foto.html"), "text/html; charset=utf-8"));

// Masaüstü uygulaması sunucunun açık olduğunu buradan anlar
app.MapGet("/api/saglik", () => Results.Ok(new { durum = "hazir", zaman = DateTime.Now }));

// Masaüstündeki QR görseli (PNG)
app.MapGet("/api/qrkod", (string metin) =>
{
    if (string.IsNullOrWhiteSpace(metin) || metin.Length > 500) return Results.BadRequest();
    byte[] png = PngByteQRCodeHelper.GetQRCode(metin, QRCodeGenerator.ECCLevel.Q, 12);
    return Results.File(png, "image/png");
});

// 1) Poliçe doğrulama: TC + poliçe no
app.MapPost("/api/hasar/dogrula", async (HttpRequest istek, Veri veri) =>
{
    var form = await istek.ReadFormAsync();
    var p = await veri.PoliceDogrulaAsync(form["tc"].ToString(), form["policeNo"].ToString());
    if (p is null) return Results.BadRequest(new { hata = "TC kimlik numarası ve poliçe numarası eşleşmedi." });
    return Results.Ok(new
    {
        p.PoliceNo, p.Tur, p.Musteri, p.Gecerli,
        teminat = p.Teminat.ToString("N0", tr) + " TL",
        sure = p.Baslangic.ToString("dd.MM.yyyy") + " – " + p.Bitis.ToString("dd.MM.yyyy"),
        baslangic = p.Baslangic.ToString("yyyy-MM-dd"),
        bitis = p.Bitis.ToString("yyyy-MM-dd")
    });
}).DisableAntiforgery();

// 2) Hasar bildirimi + fotoğraflar
app.MapPost("/api/hasar", async (HttpRequest istek, Veri veri) =>
{
    try
    {
        var form = await istek.ReadFormAsync();
        if (!DateTime.TryParse(form["tarih"], CultureInfo.InvariantCulture, out var tarih))
            return Results.BadRequest(new { hata = "Hasar tarihini seçin." });
        // Sayfa tutarı her zaman "12500.5" biçiminde (nokta ondalık) gönderir.
        if (!decimal.TryParse(form["talep"].ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var talep))
            return Results.BadRequest(new { hata = "Tahmini tutarı rakamla yazın." });

        int id = await veri.HasarBildirAsync(form["tc"].ToString(), form["policeNo"].ToString(), tarih, talep,
            form["aciklama"].ToString(), form.Files.GetFiles("fotograflar"));
        return Results.Ok(new { hasarId = id });
    }
    catch (ArgumentException ex) { return Results.BadRequest(new { hata = ex.Message }); }
}).DisableAntiforgery();

// QR bilgisi (sayfa açılınca)
app.MapGet("/api/qr/{token}", async (string token, Veri veri) =>
{
    var qr = await veri.QrGetirAsync(token);
    return qr is null ? Results.NotFound(new { hata = "Geçersiz QR kodu." }) : Results.Ok(qr);
});

// QR ile giriş onayı
app.MapPost("/api/qr/{token}/onayla", async (string token, HttpRequest istek, Veri veri) =>
{
    try
    {
        var form = await istek.ReadFormAsync();
        string ad = await veri.QrGirisOnaylaAsync(token, form["kullaniciAdi"].ToString(), form["sifre"].ToString());
        return Results.Ok(new { adSoyad = ad });
    }
    catch (ArgumentException ex) { return Results.BadRequest(new { hata = ex.Message }); }
}).DisableAntiforgery();

// QR ile mevcut hasara fotoğraf
app.MapPost("/api/qr/{token}/foto", async (string token, HttpRequest istek, Veri veri) =>
{
    try
    {
        var form = await istek.ReadFormAsync();
        int adet = await veri.QrFotografEkleAsync(token, form.Files.GetFiles("fotograflar"));
        return Results.Ok(new { adet });
    }
    catch (ArgumentException ex) { return Results.BadRequest(new { hata = ex.Message }); }
}).DisableAntiforgery();

app.Run();

string Sayfa(string ad) => Path.Combine(app.Environment.WebRootPath, ad);
