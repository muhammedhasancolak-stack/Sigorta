using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

namespace SigortaPoliceYonetimi.Mobil;

/// <summary>
/// Telefon sayfalarının veritabanı işlemleri. Masaüstü uygulamasıyla aynı SigortaDB'yi kullanır;
/// tüm sorgular parametrelidir. İş kuralları masaüstündeki Hasar ve Police sınıflarıyla aynıdır.
/// </summary>
public class Veri(IConfiguration ayar)
{
    public const long EnBuyukFotograf = 10 * 1024 * 1024;   // 10 MB
    private static readonly string[] IzinliTurler = ["image/jpeg", "image/png", "image/heic", "image/heif", "image/webp"];

    private readonly string baglanti = ayar.GetConnectionString("SigortaDB")
        ?? throw new InvalidOperationException("appsettings.json içinde SigortaDB bağlantı dizesi yok.");

    private async Task<SqlConnection> AcAsync()
    {
        var b = new SqlConnection(baglanti);
        await b.OpenAsync();
        return b;
    }

    private static SqlCommand Komut(SqlConnection b, string sql, params (string ad, object? deger)[] p)
    {
        var k = new SqlCommand(sql, b);
        foreach (var (ad, deger) in p) k.Parameters.AddWithValue(ad, deger ?? DBNull.Value);
        return k;
    }

    // ---------------- Müşterinin hasar bildirimi ----------------

    /// <summary>TC ve poliçe no eşleşirse poliçenin özetini döndürür; eşleşmezse null.</summary>
    public async Task<PoliceOzeti?> PoliceDogrulaAsync(string tc, string policeNo)
    {
        await using var b = await AcAsync();
        await using var k = Komut(b, @"
            SELECT p.PoliceId, p.PoliceNo, p.Tur, m.Ad + N' ' + m.Soyad AS Musteri, p.TeminatTutari,
                   p.BaslangicTarihi, p.BitisTarihi, p.Durum
            FROM   Policeler p JOIN Musteriler m ON m.MusteriId = p.MusteriId
            WHERE  m.TcKimlikNo = @tc AND p.PoliceNo = @no",
            ("@tc", tc.Trim()), ("@no", policeNo.Trim().ToUpperInvariant()));
        await using var r = await k.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return null;

        var bas = r.GetDateTime(5);
        var bit = r.GetDateTime(6);
        bool gecerli = r.GetString(7) == "Aktif" && DateTime.Today >= bas && DateTime.Today <= bit;
        return new PoliceOzeti(r.GetInt32(0), r.GetString(1), r.GetString(2), MaskeliAd(r.GetString(3)),
            r.GetDecimal(4), bas, bit, gecerli);
    }

    /// <summary>
    /// Telefondan gelen hasar bildirimini doğrular ve kaydeder (fotoğraflarla birlikte, tek işlemde).
    /// Kurallar masaüstündeki Hasar sınıfıyla aynıdır.
    /// </summary>
    public async Task<int> HasarBildirAsync(string tc, string policeNo, DateTime hasarTarihi, decimal talep,
                                            string aciklama, IReadOnlyList<IFormFile> fotograflar)
    {
        var police = await PoliceDogrulaAsync(tc, policeNo)
            ?? throw new ArgumentException("TC kimlik numarası ve poliçe numarası eşleşmedi.");
        if (!police.Gecerli)
            throw new ArgumentException("Süresi dolmuş veya iptal edilmiş poliçeye hasar bildirilemez.");
        if (hasarTarihi.Date > DateTime.Today)
            throw new ArgumentException("Hasar tarihi bugünden ileri olamaz.");
        if (hasarTarihi.Date < police.Baslangic || hasarTarihi.Date > police.Bitis)
            throw new ArgumentException("Hasar tarihi poliçe süresi içinde olmalıdır.");
        if (talep <= 0)
            throw new ArgumentException("Tahmini hasar tutarı sıfırdan büyük olmalıdır.");
        if (string.IsNullOrWhiteSpace(aciklama) || aciklama.Trim().Length < 10)
            throw new ArgumentException("Hasarı en az 10 karakterle anlatın.");
        if (fotograflar.Count == 0)
            throw new ArgumentException("En az bir fotoğraf ekleyin.");
        foreach (var f in fotograflar) FotografKontrol(f);

        await using var b = await AcAsync();
        await using var islem = (SqlTransaction)await b.BeginTransactionAsync();

        await using var k = Komut(b, @"
            INSERT INTO Hasarlar (PoliceId, HasarTarihi, Aciklama, TalepTutari, Durum, BildirimKaynagi)
            VALUES (@police, @tarih, @aciklama, @talep, N'Beklemede', N'Telefon');
            SELECT CAST(SCOPE_IDENTITY() AS INT);",
            ("@police", police.PoliceId), ("@tarih", hasarTarihi.Date),
            ("@aciklama", Kisalt(aciklama.Trim(), 500)), ("@talep", talep));
        k.Transaction = islem;
        int hasarId = (int)(await k.ExecuteScalarAsync())!;

        foreach (var f in fotograflar)
            await FotografYazAsync(b, islem, hasarId, f);

        await LogAsync(b, islem, null, "HasarBildirimTelefon",
            police.PoliceNo + " için telefondan hasar #" + hasarId + " bildirildi (" + fotograflar.Count + " fotoğraf).");
        await islem.CommitAsync();
        return hasarId;
    }

    // ---------------- QR oturumları ----------------

    public async Task<QrBilgi?> QrGetirAsync(string token)
    {
        await using var b = await AcAsync();
        await using var k = Komut(b, @"
            SELECT q.Amac, q.Durum, q.SonGecerlilik, q.HasarId, p.PoliceNo
            FROM   QrOturumlari q
            LEFT JOIN Hasarlar h  ON h.HasarId = q.HasarId
            LEFT JOIN Policeler p ON p.PoliceId = h.PoliceId
            WHERE  q.Token = @t", ("@t", token));
        await using var r = await k.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return null;
        return new QrBilgi(r.GetString(0), r.GetString(1), r.GetDateTime(2) >= DateTime.Now,
            r.IsDBNull(3) ? null : r.GetInt32(3), r.IsDBNull(4) ? null : r.GetString(4));
    }

    /// <summary>Telefonda girilen kullanıcı adı/şifre doğruysa masaüstündeki QR girişini onaylar.</summary>
    public async Task<string> QrGirisOnaylaAsync(string token, string kullaniciAdi, string sifre)
    {
        var qr = await QrGetirAsync(token);
        if (qr is null || qr.Amac != "Giris") throw new ArgumentException("Geçersiz QR kodu.");
        if (qr.Durum != "Bekliyor") throw new ArgumentException("Bu QR kodu zaten kullanıldı. Bilgisayarda yeni kod alın.");
        if (!qr.Gecerli) throw new ArgumentException("QR kodunun süresi dolmuş. Bilgisayarda yeni kod alın.");

        await using var b = await AcAsync();
        int kullaniciId; string adSoyad;
        await using (var k = Komut(b, "SELECT KullaniciId, AdSoyad, SifreHash FROM Kullanicilar WHERE KullaniciAdi = @ad AND Aktif = 1",
                         ("@ad", kullaniciAdi.Trim())))
        await using (var r = await k.ExecuteReaderAsync())
        {
            if (!await r.ReadAsync() || !string.Equals(r.GetString(2).Trim(), Sha256(sifre), StringComparison.OrdinalIgnoreCase))
            {
                await r.CloseAsync();
                await LogAsync(b, null, null, "QrGirisBasarisiz", "Telefondan hatalı QR giriş denemesi: " + kullaniciAdi.Trim());
                throw new ArgumentException("Kullanıcı adı veya şifre hatalı.");
            }
            kullaniciId = r.GetInt32(0);
            adSoyad = r.GetString(1);
        }

        await using var g = Komut(b, @"
            UPDATE QrOturumlari SET Durum = N'Onaylandi', KullaniciId = @k
            WHERE  Token = @t AND Amac = N'Giris' AND Durum = N'Bekliyor' AND SonGecerlilik >= GETDATE()",
            ("@k", kullaniciId), ("@t", token));
        if (await g.ExecuteNonQueryAsync() == 0) throw new ArgumentException("Bu QR kodu zaten kullanıldı veya süresi doldu.");

        await LogAsync(b, null, kullaniciId, "QrGirisOnay", adSoyad + " telefondan masaüstü girişini onayladı.");
        return adSoyad;
    }

    /// <summary>Masaüstünde açılan "telefondan fotoğraf ekle" QR'ı ile hasara fotoğraf ekler.</summary>
    public async Task<int> QrFotografEkleAsync(string token, IReadOnlyList<IFormFile> fotograflar)
    {
        var qr = await QrGetirAsync(token);
        if (qr is null || qr.Amac != "Fotograf" || qr.HasarId is null) throw new ArgumentException("Geçersiz QR kodu.");
        if (qr.Durum != "Bekliyor") throw new ArgumentException("Bu QR kodu zaten kullanıldı. Bilgisayarda yeni kod alın.");
        if (!qr.Gecerli) throw new ArgumentException("QR kodunun süresi dolmuş. Bilgisayarda yeni kod alın.");
        if (fotograflar.Count == 0) throw new ArgumentException("En az bir fotoğraf seçin.");
        foreach (var f in fotograflar) FotografKontrol(f);

        await using var b = await AcAsync();
        await using var islem = (SqlTransaction)await b.BeginTransactionAsync();
        foreach (var f in fotograflar)
            await FotografYazAsync(b, islem, qr.HasarId.Value, f);
        await LogAsync(b, islem, null, "FotografEkleTelefon",
            "Hasar #" + qr.HasarId + " için telefondan " + fotograflar.Count + " fotoğraf eklendi.");
        await islem.CommitAsync();
        return fotograflar.Count;
    }

    // ---------------- Yardımcılar ----------------

    private static void FotografKontrol(IFormFile f)
    {
        if (f.Length == 0) throw new ArgumentException("Boş fotoğraf gönderildi.");
        if (f.Length > EnBuyukFotograf) throw new ArgumentException("Fotoğraf en fazla 10 MB olabilir.");
        if (!IzinliTurler.Contains(f.ContentType.ToLowerInvariant()))
            throw new ArgumentException("Yalnızca fotoğraf (JPG, PNG, HEIC, WEBP) yüklenebilir.");
    }

    private static async Task FotografYazAsync(SqlConnection b, SqlTransaction islem, int hasarId, IFormFile f)
    {
        using var ms = new MemoryStream();
        await f.CopyToAsync(ms);
        string uzanti = Path.GetExtension(f.FileName);
        if (string.IsNullOrEmpty(uzanti)) uzanti = f.ContentType.EndsWith("png") ? ".png" : ".jpg";

        await using var k = Komut(b, @"
            INSERT INTO HasarFotograflari (HasarId, DosyaYolu, Kaynak, Veri)
            VALUES (@h, @yol, N'Telefon', @veri)",
            ("@h", hasarId), ("@yol", "Telefon\\hasar_" + hasarId + "_" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + uzanti));
        k.Parameters.Add("@veri", SqlDbType.VarBinary, -1).Value = ms.ToArray();
        k.Transaction = islem;
        await k.ExecuteNonQueryAsync();
    }

    private static async Task LogAsync(SqlConnection b, SqlTransaction? islem, int? kullaniciId, string islemAdi, string aciklama)
    {
        await using var k = Komut(b, "INSERT INTO Loglar (KullaniciId, Islem, Aciklama) VALUES (@k, @i, @a)",
            ("@k", kullaniciId), ("@i", islemAdi), ("@a", Kisalt(aciklama, 500)));
        k.Transaction = islem;
        await k.ExecuteNonQueryAsync();
    }

    /// <summary>Kişisel veriyi telefonda tam göstermemek için: "Ahmet Yılmaz" → "Ahmet Y***".</summary>
    private static string MaskeliAd(string adSoyad)
    {
        var p = adSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return p.Length < 2 ? adSoyad : string.Join(' ', p[..^1]) + " " + p[^1][0] + "***";
    }

    private static string Kisalt(string s, int n) => s.Length <= n ? s : s[..n];

    public static string Sha256(string metin) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(metin)));
}

public record PoliceOzeti(int PoliceId, string PoliceNo, string Tur, string Musteri, decimal Teminat,
                          DateTime Baslangic, DateTime Bitis, bool Gecerli);

public record QrBilgi(string Amac, string Durum, bool Gecerli, int? HasarId, string? PoliceNo);
