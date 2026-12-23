using System.Collections.Concurrent;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;
using SigortaPoliceYonetimi.Data;

namespace SigortaPoliceYonetimi.Mobil;

/// <summary>Telefonda olduğu gibi gösterilecek hata (yanlış bilgi, süresi dolmuş kod…).</summary>
public class KullaniciHatasi(string mesaj) : Exception(mesaj);

/// <summary>
/// Telefon sayfalarının veritabanı işlemleri. Masaüstü uygulamasıyla aynı SigortaDB'yi kullanır;
/// tüm sorgular parametrelidir. İş kuralları masaüstündeki Hasar ve Police sınıflarıyla, şifre biçimi ve hesap
/// kilidi masaüstündeki KullaniciIslemleri sınıfıyla aynıdır.
/// </summary>
public class Veri(IConfiguration ayar, ILogger<Veri> gunluk)
{
    public const int EnCokFotograf = 10;
    public const long EnBuyukFotograf = 10 * 1024 * 1024;   // 10 MB
    public const long EnBuyukToplam = 30 * 1024 * 1024;     // 30 MB
    public const string CokBuyukMesaji = "Fotoğrafların toplamı en fazla 30 MB olabilir. Daha az fotoğrafla tekrar deneyin.";
    /// <summary>Talep edilebilecek en yüksek tutar (masaüstündeki Hasar.EnBuyukTalep ile aynı).</summary>
    public const decimal EnBuyukTalep = 100_000_000m;
    /// <summary>Poliçe bittikten sonra, süresi içinde olmuş hasarın bildirilebileceği gün sayısı.</summary>
    public const int BildirimSuresiGun = 10;

    private const int EnCokHataliDeneme = 5, KilitDakika = 15;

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

    /// <summary>Veritabanında TC şifreli durur; arama anahtarlı özetle yapılır. 11 rakam değilse eşleşmeyen boş özet döner.</summary>
    private byte[] TcOzeti(string tc)
    {
        tc = tc.Trim();
        if (tc.Length != 11 || !tc.All(char.IsAsciiDigit)) return [];
        try { return TcSifreleme.Ozet(tc); }
        catch (TcAnahtariYokException ex)
        {
            gunluk.LogError(ex, "TC anahtarı okunamadı");
            throw new KullaniciHatasi("Hizmet şu an kullanılamıyor. Acentenize başvurun.");
        }
    }

    /// <summary>TC ve poliçe no eşleşirse poliçenin özetini döndürür; eşleşmezse denemeyi loglar ve hata verir.</summary>
    public async Task<PoliceOzeti> PoliceDogrulaAsync(string tc, string policeNo, string ip)
    {
        await using var b = await AcAsync();
        await using (var k = Komut(b, @"
            SELECT p.PoliceId, p.PoliceNo, p.Tur, m.Ad + N' ' + m.Soyad AS Musteri, p.TeminatTutari,
                   p.BaslangicTarihi, p.BitisTarihi, p.Durum
            FROM   Policeler p JOIN Musteriler m ON m.MusteriId = p.MusteriId
            WHERE  m.TcOzet = @tc AND p.PoliceNo = @no",
            ("@tc", TcOzeti(tc)), ("@no", policeNo.Trim().ToUpperInvariant())))
        await using (var r = await k.ExecuteReaderAsync())
        {
            if (await r.ReadAsync())
            {
                var bas = r.GetDateTime(5);
                var bit = r.GetDateTime(6);
                bool gecerli = r.GetString(7) != "Iptal" && DateTime.Today >= bas && DateTime.Today <= bit.AddDays(BildirimSuresiGun);
                return new PoliceOzeti(r.GetInt32(0), r.GetString(1), r.GetString(2), MaskeliAd(r.GetString(3)),
                    r.GetDecimal(4), bas, bit, gecerli);
            }
        }

        // Girilen TC ve poliçe numarası loga yazılmaz (kişisel veri).
        await LogAsync(b, null, null, "HasarDogrulamaBasarisiz", "Telefondan eşleşmeyen TC / poliçe no denemesi (cihaz adresi: " + ip + ").");
        throw new KullaniciHatasi("TC kimlik numarası ve poliçe numarası eşleşmedi.");
    }

    /// <summary>
    /// Telefondan gelen hasar bildirimini doğrular ve kaydeder (fotoğraflarla birlikte, tek işlemde).
    /// Kurallar masaüstündeki Hasar sınıfıyla aynıdır.
    /// </summary>
    public async Task<int> HasarBildirAsync(string tc, string policeNo, DateTime hasarTarihi, decimal talep,
                                            string aciklama, IReadOnlyList<IFormFile> dosyalar, string ip)
    {
        var police = await PoliceDogrulaAsync(tc, policeNo, ip);
        if (!police.Gecerli)
            throw new KullaniciHatasi("Bu poliçeye hasar bildirilemez: poliçe iptal edilmiş, henüz başlamamış ya da biteli "
                + BildirimSuresiGun + " günden fazla olmuş.");
        if (hasarTarihi.Date > DateTime.Today)
            throw new KullaniciHatasi("Hasar tarihi bugünden ileri olamaz.");
        if (hasarTarihi.Date < police.Baslangic || hasarTarihi.Date > police.Bitis)
            throw new KullaniciHatasi("Hasar tarihi poliçe süresi içinde olmalıdır.");
        if (talep <= 0)
            throw new KullaniciHatasi("Tahmini hasar tutarı sıfırdan büyük olmalıdır.");
        if (talep > EnBuyukTalep)
            throw new KullaniciHatasi("Tahmini hasar tutarı en çok 100.000.000 TL olabilir. Rakamı kontrol edin.");
        if (string.IsNullOrWhiteSpace(aciklama) || aciklama.Trim().Length < 10)
            throw new KullaniciHatasi("Hasarı en az 10 karakterle anlatın.");
        var fotograflar = await FotograflariOkuAsync(dosyalar);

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

        await FotograflariYazAsync(b, islem, hasarId, fotograflar);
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
            SELECT q.Amac, q.Durum, CASE WHEN q.SonGecerlilik >= GETDATE() THEN 1 ELSE 0 END, q.HasarId, p.PoliceNo
            FROM   QrOturumlari q
            LEFT JOIN Hasarlar h  ON h.HasarId = q.HasarId
            LEFT JOIN Policeler p ON p.PoliceId = h.PoliceId
            WHERE  q.Token = @t", ("@t", token));
        await using var r = await k.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return null;
        return new QrBilgi(r.GetString(0), r.GetString(1), r.GetInt32(2) == 1,
            r.IsDBNull(3) ? null : r.GetInt32(3), r.IsDBNull(4) ? null : r.GetString(4),
            Environment.MachineName, EslesmeKodu(token));
    }

    /// <summary>
    /// Bilgisayarda ve telefonda aynı görünen 2 haneli eşleşme kodu (masaüstünde QrIslemleri.EslesmeKodu ile aynı hesap).
    /// </summary>
    public static string EslesmeKodu(string token)
    {
        byte[] o = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return ((o[0] * 256 + o[1]) % 100).ToString("00");
    }

    /// <summary>Telefonda girilen kullanıcı adı/şifre doğruysa masaüstündeki QR girişini onaylar.</summary>
    public async Task<string> QrGirisOnaylaAsync(string token, string kullaniciAdi, string sifre)
    {
        QrDenetle(await QrGetirAsync(token), "Giris");
        if (string.IsNullOrWhiteSpace(kullaniciAdi) || string.IsNullOrEmpty(sifre))
            throw new KullaniciHatasi("Kullanıcı adı ve şifre girilmelidir.");

        await using var b = await AcAsync();
        var (kullaniciId, adSoyad) = await KimlikDogrulaAsync(b, kullaniciAdi, sifre);

        // Süre burada yeniden denetlenir: şifre yazılırken kodun süresi dolmuş olabilir.
        await using var g = Komut(b, @"
            UPDATE QrOturumlari SET Durum = N'Onaylandi', KullaniciId = @k
            WHERE  Token = @t AND Amac = N'Giris' AND Durum = N'Bekliyor' AND SonGecerlilik >= GETDATE()",
            ("@k", kullaniciId), ("@t", token));
        if (await g.ExecuteNonQueryAsync() == 0) throw new KullaniciHatasi("Bu QR kodu zaten kullanıldı veya süresi doldu.");

        await LogAsync(b, null, kullaniciId, "QrGirisOnay", adSoyad + " telefondan masaüstü girişini onayladı.");
        return adSoyad;
    }

    /// <summary>Masaüstünde açılan "telefondan fotoğraf ekle" QR'ı ile hasara fotoğraf ekler.</summary>
    public async Task<int> QrFotografEkleAsync(string token, IReadOnlyList<IFormFile> dosyalar)
    {
        int hasarId = QrDenetle(await QrGetirAsync(token), "Fotograf").HasarId ?? throw new KullaniciHatasi("Geçersiz QR kodu.");
        var fotograflar = await FotograflariOkuAsync(dosyalar);

        await using var b = await AcAsync();
        await using var islem = (SqlTransaction)await b.BeginTransactionAsync();
        await using (var k = new SqlCommand("SELECT Durum FROM Hasarlar WHERE HasarId = @id", b, islem))
        {
            k.Parameters.AddWithValue("@id", hasarId);
            if ((await k.ExecuteScalarAsync()) as string != "Beklemede")
                throw new KullaniciHatasi("Bu hasar karara bağlanmış; fotoğraf eklenemez.");
        }
        await FotograflariYazAsync(b, islem, hasarId, fotograflar);
        await LogAsync(b, islem, null, "FotografEkleTelefon",
            "Hasar #" + hasarId + " için telefondan " + fotograflar.Count + " fotoğraf eklendi.");
        await islem.CommitAsync();
        return fotograflar.Count;
    }

    private static QrBilgi QrDenetle(QrBilgi? qr, string amac)
    {
        if (qr is null || qr.Amac != amac) throw new KullaniciHatasi("Geçersiz QR kodu.");
        if (qr.Durum != "Bekliyor") throw new KullaniciHatasi("Bu QR kodu zaten kullanıldı. Bilgisayarda yeni kod alın.");
        if (!qr.Gecerli) throw new KullaniciHatasi("QR kodunun süresi dolmuş. Bilgisayarda yeni kod alın.");
        return qr;
    }

    // ---------------- Şifre ve hesap kilidi (masaüstündeki KullaniciIslemleri ile aynı kurallar) ----------------

    private static readonly string BosOzet = SifreOzeti("-");
    /// <summary>Kayıtlı olmayan adlar da aynı sayıda denemeden sonra aynı mesajı alır (adın var olup olmadığı anlaşılmasın).</summary>
    private static readonly ConcurrentDictionary<string, (int Deneme, DateTime Bitis)> bilinmeyenler = new();

    /// <summary>Kullanıcı adı ve şifreyi denetler; hatalı denemeyi sayar, 5 hatada hesabı 15 dakika kilitler.</summary>
    private async Task<(int Id, string AdSoyad)> KimlikDogrulaAsync(SqlConnection b, string kullaniciAdi, string sifre)
    {
        // Sürüm 3 güncellemesi çalıştırılmamış veritabanında kilit sütunları yoktur; giriş kilitsiz çalışır.
        await using var s = Komut(b, "SELECT COL_LENGTH(N'dbo.Kullanicilar', N'KilitBitis')");
        bool kilitVar = await s.ExecuteScalarAsync() is not DBNull;

        int id = 0; string adSoyad = "", ozet = ""; bool aktif = false, dogrulanmadi = false; int? kilitSaniye = null;
        await using (var k = Komut(b, "SELECT KullaniciId, AdSoyad, SifreHash, Aktif, "
                         + (kilitVar ? "DATEDIFF(SECOND, GETDATE(), KilitBitis)" : "CAST(NULL AS INT)")
                         + (kilitVar ? ", CAST(CASE WHEN Rol = N'Musteri' AND EpostaDogrulandi = 0 THEN 1 ELSE 0 END AS BIT)" : ", CAST(0 AS BIT)")
                         + " FROM Kullanicilar WHERE KullaniciAdi = @ad OR (Eposta = @eposta AND @ad LIKE N'%@%')",
                         ("@ad", kullaniciAdi.Trim()), ("@eposta", kullaniciAdi.Trim().ToLowerInvariant())))   // kayıtta küçük harf; Türkçe sıralamada I ile i farklıdır
        await using (var r = await k.ExecuteReaderAsync())
            if (await r.ReadAsync())
            {
                id = r.GetInt32(0); adSoyad = r.GetString(1); ozet = r.GetString(2).Trim(); aktif = r.GetBoolean(3);
                kilitSaniye = r.IsDBNull(4) ? null : r.GetInt32(4);
                dogrulanmadi = r.GetBoolean(5);
            }

        if (id == 0)
        {
            await BilinmeyenKullaniciAsync(b, kullaniciAdi, sifre);
            throw new KullaniciHatasi("Kullanıcı adı, e-posta veya şifre hatalı.");
        }

        KilitliyseReddet(kilitSaniye);
        if (!SifreDogru(sifre, ozet))
        {
            int? kalan = kilitVar ? await HataliDenemeYazAsync(b, id) : null;
            await LogAsync(b, null, id, "QrGirisBasarisiz", "Telefondan hatalı şifreyle QR giriş denemesi.");
            if (kalan is not null)
                await LogAsync(b, null, id, "HesapKilitlendi", EnCokHataliDeneme + " hatalı deneme: hesap " + KilitDakika + " dakika kilitlendi.");
            KilitliyseReddet(kalan);
            throw new KullaniciHatasi("Kullanıcı adı, e-posta veya şifre hatalı.");
        }
        if (!aktif) throw new KullaniciHatasi("Bu hesap kullanıma kapalı. Yöneticinize başvurun.");
        if (dogrulanmadi) throw new KullaniciHatasi("E-posta adresiniz henüz doğrulanmadı. Önce bilgisayardaki uygulamada giriş yapıp kodu girin.");

        if (kilitVar)
        {
            // Aynı anda gelen başka denemeler hesabı kilitlediyse doğru şifre de kabul edilmez.
            await using var g = Komut(b, @"UPDATE Kullanicilar SET HataliGirisSayisi = 0, KilitBitis = NULL
                WHERE KullaniciId = @id AND (KilitBitis IS NULL OR KilitBitis <= GETDATE())", ("@id", id));
            if (await g.ExecuteNonQueryAsync() == 0) KilitliyseReddet(KilitDakika * 60);
        }
        await OzetiYenileAsync(b, id, sifre, ozet);
        return (id, adSoyad);
    }

    private static async Task BilinmeyenKullaniciAsync(SqlConnection b, string ad, string sifre)
    {
        string anahtar = ad.Trim().ToUpperInvariant();
        bilinmeyenler.TryGetValue(anahtar, out var d);
        KilitliyseReddet((int)Math.Ceiling((d.Bitis - DateTime.Now).TotalSeconds));

        SifreDogru(sifre, BosOzet);   // yanıt süresi de kayıtlı kullanıcıdakine benzesin
        await LogAsync(b, null, null, "QrGirisBasarisiz", "Telefondan kayıtlı olmayan bir kullanıcı adıyla QR giriş denemesi.");

        if (bilinmeyenler.Count > 1000) bilinmeyenler.Clear();
        bool kilitlendi = d.Deneme + 1 >= EnCokHataliDeneme;
        bilinmeyenler[anahtar] = kilitlendi ? (0, DateTime.Now.AddMinutes(KilitDakika)) : (d.Deneme + 1, default);
        if (kilitlendi) KilitliyseReddet(KilitDakika * 60);
    }

    /// <summary>Hatalı denemeyi sayar; sınıra ulaşılınca kilitler ve sayacı sıfırlar. Hesap kilitliyse kalan saniyeyi döndürür.</summary>
    private static async Task<int?> HataliDenemeYazAsync(SqlConnection b, int kullaniciId)
    {
        await using var k = Komut(b, @"
            UPDATE Kullanicilar SET
                KilitBitis = CASE WHEN KilitBitis > GETDATE() THEN KilitBitis
                                  WHEN HataliGirisSayisi + 1 >= @sinir THEN DATEADD(MINUTE, @dk, GETDATE()) END,
                HataliGirisSayisi = CASE WHEN KilitBitis > GETDATE() OR HataliGirisSayisi + 1 >= @sinir THEN 0
                                         ELSE HataliGirisSayisi + 1 END
            OUTPUT DATEDIFF(SECOND, GETDATE(), inserted.KilitBitis)
            WHERE KullaniciId = @id",
            ("@sinir", EnCokHataliDeneme), ("@dk", KilitDakika), ("@id", kullaniciId));
        return await k.ExecuteScalarAsync() as int?;
    }

    private static void KilitliyseReddet(int? kalanSaniye)
    {
        if (kalanSaniye > 0)
            throw new KullaniciHatasi("Çok fazla hatalı deneme. " + (int)Math.Ceiling(kalanSaniye.Value / 60.0) + " dakika sonra tekrar deneyin.");
    }

    /// <summary>Şifrenin rastgele tuzlu PBKDF2-SHA256 özeti: <c>pbkdf2$tur$tuzBase64$ozetBase64</c>.</summary>
    public static string SifreOzeti(string sifre)
    {
        const int tur = 100_000;
        byte[] tuz = RandomNumberGenerator.GetBytes(16);
        return "pbkdf2$" + tur + "$" + Convert.ToBase64String(tuz) + "$"
            + Convert.ToBase64String(Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, tur, HashAlgorithmName.SHA256, 32));
    }

    /// <summary>Şifre kayıtlı özete uyuyor mu? Eski (64 haneli SHA-256) özetler de kabul edilir.</summary>
    public static bool SifreDogru(string sifre, string kayitliOzet)
    {
        if (EskiOzetMi(kayitliOzet))
            return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Sha256(sifre)),
                Encoding.ASCII.GetBytes(kayitliOzet.ToUpperInvariant()));

        string[] p = kayitliOzet.Split('$');
        if (p.Length != 4 || p[0] != "pbkdf2" || !int.TryParse(p[1], out int tur) || tur < 1) return false;
        try
        {
            byte[] beklenen = Convert.FromBase64String(p[3]);
            return beklenen.Length > 0 && CryptographicOperations.FixedTimeEquals(
                Rfc2898DeriveBytes.Pbkdf2(sifre, Convert.FromBase64String(p[2]), tur, HashAlgorithmName.SHA256, beklenen.Length), beklenen);
        }
        catch (FormatException) { return false; }   // bozuk kayıt: giriş reddedilir
    }

    private static bool EskiOzetMi(string ozet) => ozet.Length == 64 && !ozet.Contains('$');

    /// <summary>Eski SHA-256 özetini başarılı girişte yenisine çevirir. Sütun henüz genişletilmemişse sessizce atlanır.</summary>
    private async Task OzetiYenileAsync(SqlConnection b, int kullaniciId, string sifre, string eskiOzet)
    {
        if (!EskiOzetMi(eskiOzet)) return;
        try
        {
            await using var k = Komut(b, @"UPDATE Kullanicilar SET SifreHash = @yeni
                WHERE KullaniciId = @id AND SifreHash = @eski AND COL_LENGTH(N'dbo.Kullanicilar', N'SifreHash') >= 200",
                ("@yeni", SifreOzeti(sifre)), ("@id", kullaniciId), ("@eski", eskiOzet));
            await k.ExecuteNonQueryAsync();
        }
        catch (SqlException ex) { gunluk.LogWarning(ex, "Şifre özeti yenilenemedi; sonraki girişte denenecek."); }
    }

    private static string Sha256(string metin) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(metin)));

    // ---------------- Fotoğraflar ----------------

    /// <summary>
    /// Fotoğrafları belleğe alır; adet, boyut ve tür sınırlarını denetler. Tür dosyanın ilk baytlarından anlaşılır,
    /// telefonun bildirdiği dosya adı ve tür kullanılmaz.
    /// </summary>
    private static async Task<List<(byte[] Icerik, string Uzanti)>> FotograflariOkuAsync(IReadOnlyList<IFormFile> dosyalar)
    {
        if (dosyalar.Count == 0) throw new KullaniciHatasi("En az bir fotoğraf ekleyin.");
        if (dosyalar.Count > EnCokFotograf) throw new KullaniciHatasi("Bir seferde en çok " + EnCokFotograf + " fotoğraf gönderilebilir.");
        if (dosyalar.Any(f => f.Length > EnBuyukFotograf)) throw new KullaniciHatasi("Fotoğraf en fazla 10 MB olabilir.");
        if (dosyalar.Sum(f => f.Length) > EnBuyukToplam) throw new KullaniciHatasi(CokBuyukMesaji);

        var liste = new List<(byte[], string)>();
        foreach (var f in dosyalar)
        {
            using var ms = new MemoryStream((int)f.Length);
            await f.CopyToAsync(ms);
            byte[] icerik = ms.ToArray();
            liste.Add((icerik, FotografUzantisi(icerik)
                ?? throw new KullaniciHatasi("Yalnızca fotoğraf (JPG, PNG, HEIC, WEBP) yüklenebilir.")));
        }
        return liste;
    }

    /// <summary>Dosyanın ilk baytlarına göre uzantısı; tanınan bir fotoğraf değilse null.</summary>
    public static string? FotografUzantisi(ReadOnlySpan<byte> d)
    {
        if (d.Length < 12) return null;
        if (d.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF])) return ".jpg";
        if (d.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return ".png";
        if (d.StartsWith("RIFF"u8) && d[8..12].SequenceEqual("WEBP"u8)) return ".webp";
        if (d[4..8].SequenceEqual("ftyp"u8)
            && Encoding.ASCII.GetString(d[8..12]) is "heic" or "heix" or "heim" or "heis" or "hevc" or "hevx" or "mif1" or "msf1")
            return ".heic";
        return null;
    }

    private static async Task FotograflariYazAsync(SqlConnection b, SqlTransaction islem, int hasarId, List<(byte[] Icerik, string Uzanti)> fotograflar)
    {
        string onEk = "Telefon\\hasar_" + hasarId + "_" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + "_";
        for (int i = 0; i < fotograflar.Count; i++)
        {
            await using var k = Komut(b, @"
                INSERT INTO HasarFotograflari (HasarId, DosyaYolu, Kaynak, Veri)
                VALUES (@h, @yol, N'Telefon', @veri)",
                ("@h", hasarId), ("@yol", onEk + (i + 1) + fotograflar[i].Uzanti));
            k.Parameters.Add("@veri", SqlDbType.VarBinary, -1).Value = fotograflar[i].Icerik;
            k.Transaction = islem;
            await k.ExecuteNonQueryAsync();
        }
    }

    // ---------------- Yardımcılar ----------------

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
}

public record PoliceOzeti(int PoliceId, string PoliceNo, string Tur, string Musteri, decimal Teminat,
                          DateTime Baslangic, DateTime Bitis, bool Gecerli);

/// <param name="Bilgisayar">Girişin yapılacağı bilgisayarın adı (telefondaki onay sayfasında gösterilir).</param>
/// <param name="EslesmeKodu">Bilgisayar ekranındakiyle aynı olması gereken 2 haneli kod.</param>
public record QrBilgi(string Amac, string Durum, bool Gecerli, int? HasarId, string? PoliceNo,
                      string Bilgisayar, string EslesmeKodu);
