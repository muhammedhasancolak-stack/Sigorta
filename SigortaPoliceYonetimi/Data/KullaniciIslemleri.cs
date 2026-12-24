using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Girişin kullanıcıya gösterilecek bir nedenle reddedilmesi (hesap kilitli, hesap kapalı).</summary>
    public class GirisReddedildiException : Exception
    {
        public GirisReddedildiException(string mesaj) : base(mesaj) { }
    }

    /// <summary>Şifre doğru ama müşteri hesabının e-postası henüz doğrulanmamış; önce kod penceresi açılmalıdır.</summary>
    public class EpostaDogrulanmadiException : GirisReddedildiException
    {
        public int KullaniciId { get; private set; }
        public string Eposta { get; private set; }

        public EpostaDogrulanmadiException(int kullaniciId, string eposta)
            : base("Giriş için önce e-posta adresinizi doğrulayın.")
        {
            KullaniciId = kullaniciId;
            Eposta = eposta;
        }
    }

    /// <summary>
    /// Kullanıcı girişi, şifre kontrolü ve hesap kilidi. Bütün giriş yolları (şifre, Google, QR) oturumu
    /// <see cref="OturumuBaslat"/> ile açar. Şifre biçimi ve kilit kuralı telefon sunucusundakiyle (Mobil/Veri.cs) aynıdır.
    /// </summary>
    public class KullaniciIslemleri
    {
        public const int EnCokHataliDeneme = 5;
        public const int KilitDakika = 15;

        private const string OzetOnEki = "pbkdf2";
        private const int OzetTuru = 100000, TuzBoyu = 16, OzetBoyu = 32;

        private readonly VeriTabani vt = new VeriTabani();

        // ---------------- Giriş ----------------

        /// <summary>
        /// Kullanıcı adını (veya e-postayı) ve şifreyi kontrol eder. Doğruysa oturumu açar ve kullanıcıyı döndürür, yanlışsa null döndürür.
        /// 5 hatalı denemede hesap 15 dakika kilitlenir ve <see cref="GirisReddedildiException"/> fırlatılır.
        /// E-postası doğrulanmamış müşteride <see cref="EpostaDogrulanmadiException"/> fırlatılır.
        /// </summary>
        public Kullanici GirisYap(string kullaniciAdi, string sifre)
        {
            if (string.IsNullOrWhiteSpace(kullaniciAdi) || string.IsNullOrEmpty(sifre))
                throw new ArgumentException("Kullanıcı adınızı (veya e-postanızı) ve şifrenizi yazın.");

            bool kilitVar = YeniSutunlarVar();
            DataTable t = vt.ExecuteQuery("SELECT TOP 1 KullaniciId, SifreHash, "
                + (kilitVar ? "DATEDIFF(SECOND, GETDATE(), KilitBitis)" : "NULL") + " AS KilitSaniye "
                + "FROM Kullanicilar WHERE KullaniciAdi = @ad OR Eposta = @eposta "
                + "ORDER BY CASE WHEN KullaniciAdi = @ad THEN 0 ELSE 1 END",
                VeriTabani.Parametre("@ad", kullaniciAdi.Trim()),
                VeriTabani.Parametre("@eposta", kullaniciAdi.Trim().ToLowerInvariant()));

            if (t.Rows.Count == 0)
            {
                BilinmeyenKullanici(kullaniciAdi, sifre);
                return null;
            }

            int id = Convert.ToInt32(t.Rows[0]["KullaniciId"]);
            string ozet = t.Rows[0]["SifreHash"].ToString().Trim();
            KilitliyseReddet(t.Rows[0]["KilitSaniye"]);

            if (!SifreDogru(sifre, ozet))
            {
                object kalan = kilitVar ? HataliDenemeYaz(id) : null;
                Logla("GirisBasarisiz", "Hatalı şifreyle giriş denemesi.", id);
                if (kalan != null && kalan != DBNull.Value)
                {
                    Logla("HesapKilitlendi", EnCokHataliDeneme + " hatalı deneme: hesap " + KilitDakika + " dakika kilitlendi.", id);
                    KilitliyseReddet(kalan);
                }
                return null;
            }

            // Aynı anda telefondan gelen denemeler hesabı kilitlemiş olabilir: kilit son kez denetlenir.
            if (kilitVar)
                KilitliyseReddet(vt.ExecuteScalar("SELECT DATEDIFF(SECOND, GETDATE(), KilitBitis) FROM Kullanicilar WHERE KullaniciId = @id",
                    VeriTabani.Parametre("@id", id)));
            Kullanici k = OturumuBaslat(id, "Giris");
            OzetiYenile(id, sifre, ozet);
            return k;
        }

        /// <summary>
        /// Google'dan doğrulanmış e-posta ile giriş: e-posta bir kullanıcıya bağlı ve doğrulanmışsa oturum açılır,
        /// değilse null döner.
        /// </summary>
        public Kullanici GoogleIleGiris(string eposta)
        {
            if (string.IsNullOrWhiteSpace(eposta))
                throw new ArgumentException("E-posta boş olamaz.", nameof(eposta));

            object id = vt.ExecuteScalar("SELECT KullaniciId FROM Kullanicilar WHERE Eposta = @eposta"
                + (YeniSutunlarVar() ? " AND EpostaDogrulandi = 1" : ""),
                VeriTabani.Parametre("@eposta", eposta.Trim().ToLowerInvariant()));
            if (id == null)
            {
                Logla("GoogleGirisBasarisiz", "Bağlı olmayan Google hesabıyla giriş denemesi.", null);
                return null;
            }
            return OturumuBaslat(Convert.ToInt32(id), "GirisGoogle");
        }

        /// <summary>
        /// Kimliği doğrulanmış kullanıcının oturumunu açar (bütün giriş yollarının ortak son adımı): kapalı hesabı
        /// ve e-postası doğrulanmamış müşteriyi reddeder, hatalı deneme sayacını sıfırlar, bekleyen hesap silme isteğini iptal eder ve girişi loglar.
        /// </summary>
        /// <param name="logIslem">Log adı: "Giris", "GirisGoogle" veya "GirisQr".</param>
        public Kullanici OturumuBaslat(int kullaniciId, string logIslem)
        {
            bool yeniSema = YeniSutunlarVar();
            DataTable t = vt.ExecuteQuery("SELECT KullaniciAdi, AdSoyad, Rol, Aktif, "
                + (yeniSema ? "MusteriId, SilmeIstegiTarihi, Eposta, EpostaDogrulandi"
                    : "NULL AS MusteriId, NULL AS SilmeIstegiTarihi, Eposta, CAST(1 AS BIT) AS EpostaDogrulandi")
                + " FROM Kullanicilar WHERE KullaniciId = @id",
                VeriTabani.Parametre("@id", kullaniciId));
            if (t.Rows.Count == 0 || !Convert.ToBoolean(t.Rows[0]["Aktif"]))
            {
                Logla("GirisReddedildi", "Kapalı hesapla giriş denemesi.", t.Rows.Count == 0 ? (int?)null : kullaniciId);
                throw new GirisReddedildiException("Bu hesap kullanıma kapalı. Yöneticinize başvurun.");
            }

            DataRow r = t.Rows[0];
            Kullanici k = new Kullanici(kullaniciId, r["KullaniciAdi"].ToString(), r["AdSoyad"].ToString(), r["Rol"].ToString(),
                r["MusteriId"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["MusteriId"]));

            if (k.Rol == KullaniciRolu.Musteri && !Convert.ToBoolean(r["EpostaDogrulandi"]))
                throw new EpostaDogrulanmadiException(kullaniciId, r["Eposta"] as string);

            if (yeniSema)
                vt.ExecuteNonQuery(@"UPDATE Kullanicilar SET HataliGirisSayisi = 0, KilitBitis = NULL, SilmeIstegiTarihi = NULL
                                     WHERE KullaniciId = @id", VeriTabani.Parametre("@id", kullaniciId));

            Oturum.Ac(k);
            Logla(logIslem, k + (logIslem == "GirisGoogle" ? " Google hesabıyla giriş yaptı."
                : logIslem == "GirisQr" ? " telefonla QR okutarak giriş yaptı." : " giriş yaptı."), kullaniciId);
            if (r["SilmeIstegiTarihi"] != DBNull.Value)
                Logla("HesapSilmeIptal", k + " giriş yaptığı için hesap silme isteği iptal edildi.", kullaniciId);
            return k;
        }

        /// <summary>Oturumu kapatır ve loglar. Log yazılamasa da oturum kapanır.</summary>
        public void CikisYap()
        {
            if (Oturum.Aktif == null) return;
            try { Logla("Cikis", Oturum.Aktif + " çıkış yaptı.", Oturum.KullaniciId); }
            finally { Oturum.Kapat(); }
        }

        // ---------------- Hesap kilidi ----------------

        /// <summary>Kayıtlı olmayan kullanıcı adları da aynı sayıda denemeden sonra aynı mesajı alır (adın var olup olmadığı anlaşılmasın).</summary>
        private static readonly Dictionary<string, KeyValuePair<int, DateTime>> bilinmeyenler =
            new Dictionary<string, KeyValuePair<int, DateTime>>();
        private static readonly string BosOzet = SifreOzeti("-");

        private void BilinmeyenKullanici(string ad, string sifre)
        {
            string anahtar = ad.Trim().ToUpperInvariant();
            KeyValuePair<int, DateTime> d;
            if (!bilinmeyenler.TryGetValue(anahtar, out d)) d = new KeyValuePair<int, DateTime>(0, DateTime.MinValue);
            if (d.Value > DateTime.Now) KilitliyseReddet((d.Value - DateTime.Now).TotalSeconds);

            SifreDogru(sifre, BosOzet);   // yanıt süresi de kayıtlı kullanıcıdakine benzesin
            Logla("GirisBasarisiz", "Kayıtlı olmayan bir kullanıcı adıyla giriş denemesi.", null);

            bool kilitlendi = d.Key + 1 >= EnCokHataliDeneme;
            if (bilinmeyenler.Count > 1000) bilinmeyenler.Clear();
            bilinmeyenler[anahtar] = kilitlendi
                ? new KeyValuePair<int, DateTime>(0, DateTime.Now.AddMinutes(KilitDakika))
                : new KeyValuePair<int, DateTime>(d.Key + 1, DateTime.MinValue);
            if (kilitlendi) KilitliyseReddet(KilitDakika * 60);
        }

        /// <summary>
        /// Hatalı denemeyi sayar; sınıra ulaşılınca hesabı kilitler ve sayacı sıfırlar (kilit bitince 5 yeni hak olsun).
        /// Hesap kilitliyse kalan saniyeyi, değilse DBNull döndürür. Saat her zaman veritabanınındır (telefonla ortak).
        /// </summary>
        private object HataliDenemeYaz(int kullaniciId)
        {
            return vt.ExecuteScalar(@"
                UPDATE Kullanicilar SET
                    KilitBitis = CASE WHEN KilitBitis > GETDATE() THEN KilitBitis
                                      WHEN HataliGirisSayisi + 1 >= @sinir THEN DATEADD(MINUTE, @dk, GETDATE()) END,
                    HataliGirisSayisi = CASE WHEN KilitBitis > GETDATE() OR HataliGirisSayisi + 1 >= @sinir THEN 0
                                             ELSE HataliGirisSayisi + 1 END
                OUTPUT DATEDIFF(SECOND, GETDATE(), inserted.KilitBitis)
                WHERE KullaniciId = @id",
                VeriTabani.Parametre("@sinir", EnCokHataliDeneme), VeriTabani.Parametre("@dk", KilitDakika),
                VeriTabani.Parametre("@id", kullaniciId));
        }

        private static void KilitliyseReddet(object kalanSaniye)
        {
            if (kalanSaniye == null || kalanSaniye == DBNull.Value) return;
            double sn = Convert.ToDouble(kalanSaniye);
            if (sn > 0)
                throw new GirisReddedildiException("Çok fazla hatalı deneme. " + (int)Math.Ceiling(sn / 60) + " dakika sonra tekrar deneyin.");
        }

        /// <summary>Sürüm 3 sütunları eklenmiş mi? Güncelleme çalıştırılmamış veritabanında giriş kilitsiz de olsa çalışır.</summary>
        private bool YeniSutunlarVar()
        {
            return vt.ExecuteScalar("SELECT COL_LENGTH(N'dbo.Kullanicilar', N'KilitBitis')") != DBNull.Value;
        }

        // ---------------- Şifre özeti ----------------

        /// <summary>Şifrenin rastgele tuzlu PBKDF2-SHA256 özeti: <c>pbkdf2$tur$tuzBase64$ozetBase64</c>. Kullanicilar.SifreHash'e yazılır.</summary>
        public static string SifreOzeti(string sifre)
        {
            if (string.IsNullOrEmpty(sifre)) throw new ArgumentException("Şifre boş olamaz.", nameof(sifre));
            byte[] tuz = new byte[TuzBoyu];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(tuz);
            return OzetOnEki + "$" + OzetTuru + "$" + Convert.ToBase64String(tuz) + "$"
                + Convert.ToBase64String(Pbkdf2(sifre, tuz, OzetTuru, OzetBoyu));
        }

        /// <summary>Şifre kayıtlı özete uyuyor mu? Eski (64 haneli SHA-256) özetler de kabul edilir.</summary>
        public static bool SifreDogru(string sifre, string kayitliOzet)
        {
            if (string.IsNullOrEmpty(sifre) || string.IsNullOrWhiteSpace(kayitliOzet)) return false;
            kayitliOzet = kayitliOzet.Trim();
            if (EskiOzetMi(kayitliOzet))
                return SabitSureliEsit(Encoding.ASCII.GetBytes(Sha256(sifre)), Encoding.ASCII.GetBytes(kayitliOzet.ToUpperInvariant()));

            string[] p = kayitliOzet.Split('$');
            int tur;
            if (p.Length != 4 || p[0] != OzetOnEki || !int.TryParse(p[1], out tur) || tur < 1) return false;
            try
            {
                byte[] beklenen = Convert.FromBase64String(p[3]);
                return beklenen.Length > 0 && SabitSureliEsit(Pbkdf2(sifre, Convert.FromBase64String(p[2]), tur, beklenen.Length), beklenen);
            }
            catch (FormatException) { return false; }     // bozuk kayıt: giriş reddedilir
            catch (ArgumentException) { return false; }   // tuz 8 bayttan kısa
        }

        private static bool EskiOzetMi(string ozet)
        {
            return ozet.Length == 64 && ozet.IndexOf('$') < 0;
        }

        private static byte[] Pbkdf2(string sifre, byte[] tuz, int tur, int boy)
        {
            using (Rfc2898DeriveBytes t = new Rfc2898DeriveBytes(Encoding.UTF8.GetBytes(sifre), tuz, tur, HashAlgorithmName.SHA256))
                return t.GetBytes(boy);
        }

        /// <summary>Karşılaştırma süresi, ilk farkın yerine göre değişmez.</summary>
        private static bool SabitSureliEsit(byte[] a, byte[] b)
        {
            int fark = a.Length ^ b.Length;
            for (int i = 0; i < a.Length && i < b.Length; i++) fark |= a[i] ^ b[i];
            return fark == 0;
        }

        /// <summary>Eski SHA-256 özetini başarılı girişte yenisine çevirir. Sütun henüz genişletilmemişse sessizce atlanır.</summary>
        private void OzetiYenile(int kullaniciId, string sifre, string eskiOzet)
        {
            if (!EskiOzetMi(eskiOzet)) return;
            try
            {
                vt.ExecuteNonQuery(@"UPDATE Kullanicilar SET SifreHash = @yeni
                    WHERE KullaniciId = @id AND SifreHash = @eski AND COL_LENGTH(N'dbo.Kullanicilar', N'SifreHash') >= 200",
                    VeriTabani.Parametre("@yeni", SifreOzeti(sifre)), VeriTabani.Parametre("@id", kullaniciId),
                    VeriTabani.Parametre("@eski", eskiOzet));
            }
            catch (SqlException ex) { LogYazici.HataYaz(ex); }   // giriş yapıldı; dönüşüm bir sonraki girişte denenir
        }

        /// <summary>Metnin SHA-256 özeti (büyük harfli hex). Yalnız eski şifre kayıtlarını doğrulamak için.</summary>
        public static string Sha256(string metin)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] ozet = sha.ComputeHash(Encoding.UTF8.GetBytes(metin));
                StringBuilder sb = new StringBuilder(64);
                foreach (byte b in ozet) sb.Append(b.ToString("X2"));
                return sb.ToString();
            }
        }

        // ---------------- Şifremi unuttum ----------------

        /// <summary>
        /// Şifre sıfırlama kodu ister. E-posta ayarlıysa kod arka planda gönderilir ve null döner; test modunda müşteri
        /// hesabının kodu döner. Adres kayıtlı değilse, hesap kapalıysa, az önce kod istendiyse ya da (test modunda) hesap
        /// personelinse de null döner: çağıran hesabın var olup olmadığını öğrenemez.
        /// </summary>
        public string SifirlamaKoduIste(string eposta)
        {
            if (!KayitIslemleri.EpostaUygun(eposta)) throw new ArgumentException("Geçerli bir e-posta adresi yazın.");
            eposta = eposta.Trim().ToLowerInvariant();
            int? id = SifirlanabilirHesap(eposta);
            if (id == null)
            {
                SifreOzeti("-");   // yanıt süresi kayıtlı hesaptakine benzesin
                return null;
            }

            string kod;
            try { kod = new DogrulamaIslemleri().KodUret(id.Value, DogrulamaIslemleri.SifreSifirla); }
            catch (KodBeklemeException) { return null; }
            Logla("SifreSifirlamaIstegi", "Şifre sıfırlama kodu istendi.", id);
            if (!EpostaGonderici.Ayarli) return kod;

            // Beklenmez: gönderim süresi ya da hatası hesabın var olduğunu ele verirdi. Hata dosyaya yazılır.
            EpostaGonderici.KodGonderAsync(eposta, kod, DogrulamaIslemleri.SifreSifirla)
                .ContinueWith(t => LogYazici.HataYaz(t.Exception.GetBaseException()), System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);
            return null;
        }

        /// <summary>Sıfırlama kodu doğru mu? Kod kullanılmış sayılmaz; hatalı deneme sayılır. Bilinmeyen adres hatalı kod gibidir.</summary>
        public bool SifirlamaKoduDogru(string eposta, string kod)
        {
            int? id = SifirlanabilirHesap(eposta);
            if (id == null)
            {
                SifreDogru("-", BosOzet);
                return false;
            }
            bool tamam = false;
            vt.IslemIcinde(b => tamam = DogrulamaIslemleri.KodDenetle(b, id.Value, DogrulamaIslemleri.SifreSifirla, kod, false));
            return tamam;
        }

        /// <summary>
        /// Kod doğruysa yeni şifreyi yazar, hesap kilidini ve hatalı deneme sayacını sıfırlar. Kod ile şifre aynı işlemde
        /// işlenir; kod geçersizse false döner.
        /// </summary>
        public bool SifreSifirla(string eposta, string kod, string yeniSifre)
        {
            string kural = HesapIslemleri.SifreKurali(yeniSifre);
            if (kural != null) throw new ArgumentException(kural);
            int? id = SifirlanabilirHesap(eposta);
            if (id == null) return false;

            string ozet = SifreOzeti(yeniSifre);
            bool tamam = false;
            vt.IslemIcinde(b =>
            {
                tamam = DogrulamaIslemleri.KodDenetle(b, id.Value, DogrulamaIslemleri.SifreSifirla, kod, true);
                if (!tamam) return;
                b.ExecuteNonQuery("UPDATE Kullanicilar SET SifreHash = @ozet, HataliGirisSayisi = 0, KilitBitis = NULL WHERE KullaniciId = @id",
                    VeriTabani.Parametre("@ozet", ozet), VeriTabani.Parametre("@id", id.Value));
                DogrulamaIslemleri.LogEkle(b, id.Value, "SifreSifirlandi", "Şifre, doğrulama koduyla sıfırlandı.");
            });
            if (!tamam) return false;

            try
            {
                new BildirimIslemleri().Ekle(id.Value, "Hesap", "Şifreniz değişti",
                    "Şifreniz \"Şifremi unuttum\" ile yenilendi. Bu işlemi siz yapmadıysanız hemen yöneticinize başvurun.",
                    "Hesap ayarları", "SifreDegisti:" + DateTime.Now.ToString("yyyyMMddHHmmss"));
            }
            catch (SqlException ex) { LogYazici.HataYaz(ex); }   // şifre değişti; bildirim yazılamasa da iş tamamdır
            return true;
        }

        /// <summary>Şifresi sıfırlanabilecek açık hesap. Test modunda yalnız müşteri hesapları (personel şifresini yönetici sıfırlar).</summary>
        private int? SifirlanabilirHesap(string eposta)
        {
            if (string.IsNullOrWhiteSpace(eposta)) return null;
            object id = vt.ExecuteScalar("SELECT KullaniciId FROM Kullanicilar WHERE Eposta = @eposta AND Aktif = 1"
                + (EpostaGonderici.Ayarli ? "" : " AND Rol = N'Musteri'"),
                VeriTabani.Parametre("@eposta", eposta.Trim().ToLowerInvariant()));
            return id == null ? (int?)null : Convert.ToInt32(id);
        }

        // ---------------- Google ve telefon bağlantısı ----------------

        /// <summary>Oturumdaki kullanıcıya Google hesabını bağlar. Aynı hesap başka kullanıcıya bağlıysa reddedilir.</summary>
        public void GoogleHesabiBagla(int kullaniciId, string eposta)
        {
            if (string.IsNullOrWhiteSpace(eposta) || !eposta.Contains("@"))
                throw new ArgumentException("Geçerli bir e-posta adresi gelmedi.", nameof(eposta));
            eposta = eposta.Trim().ToLowerInvariant();

            object baskasi = vt.ExecuteScalar(
                "SELECT COUNT(*) FROM Kullanicilar WHERE Eposta = @eposta AND KullaniciId <> @id",
                VeriTabani.Parametre("@eposta", eposta), VeriTabani.Parametre("@id", kullaniciId));
            if (Convert.ToInt32(baskasi) > 0)
                throw new InvalidOperationException("Bu Google hesabı başka bir kullanıcıya bağlı.");

            // Adresi Google doğruladığı için e-posta doğrulanmış sayılır.
            vt.ExecuteNonQuery("UPDATE Kullanicilar SET Eposta = @eposta" + (YeniSutunlarVar() ? ", EpostaDogrulandi = 1" : "")
                + " WHERE KullaniciId = @id",
                VeriTabani.Parametre("@eposta", eposta), VeriTabani.Parametre("@id", kullaniciId));
            Logla("GoogleBagla", "Kullanıcı #" + kullaniciId + " Google hesabını bağladı.", kullaniciId);
        }

        /// <summary>Kullanıcıya bağlı Google hesabı (yoksa null).</summary>
        public string BagliGoogleHesabi(int kullaniciId)
        {
            object e = vt.ExecuteScalar("SELECT Eposta FROM Kullanicilar WHERE KullaniciId = @id",
                VeriTabani.Parametre("@id", kullaniciId));
            return e == null || e == DBNull.Value ? null : e.ToString();
        }

        /// <summary>Kullanıcıya Bluetooth ile eşleşmiş telefonunu bağlar (QR girişinde yakınlık kontrolü için).</summary>
        public void TelefonBagla(int kullaniciId, string bluetoothAdres, string cihazAdi)
        {
            if (string.IsNullOrWhiteSpace(bluetoothAdres))
                throw new ArgumentException("Telefonun Bluetooth adresi boş olamaz.", nameof(bluetoothAdres));

            vt.ExecuteNonQuery(
                "UPDATE Kullanicilar SET BluetoothAdres = @adres, BluetoothCihaz = @ad WHERE KullaniciId = @id",
                VeriTabani.Parametre("@adres", bluetoothAdres.Trim().ToUpperInvariant()),
                VeriTabani.Parametre("@ad", cihazAdi),
                VeriTabani.Parametre("@id", kullaniciId));
            Logla("TelefonBagla", "Kullanıcı #" + kullaniciId + " Bluetooth telefonunu bağladı.", kullaniciId);
        }

        /// <summary>Kullanıcının bağlı telefonunu kaldırır (QR girişinde Bluetooth kontrolü yapılmaz).</summary>
        public void TelefonKaldir(int kullaniciId)
        {
            vt.ExecuteNonQuery(
                "UPDATE Kullanicilar SET BluetoothAdres = NULL, BluetoothCihaz = NULL WHERE KullaniciId = @id",
                VeriTabani.Parametre("@id", kullaniciId));
            Logla("TelefonKaldir", "Kullanıcı #" + kullaniciId + " Bluetooth telefonunu kaldırdı.", kullaniciId);
        }

        /// <summary>Kullanıcıya bağlı telefonun Bluetooth adresi; yoksa null. Cihaz adı <paramref name="cihazAdi"/> ile döner.</summary>
        public string BagliTelefon(int kullaniciId, out string cihazAdi)
        {
            DataTable t = vt.ExecuteQuery(
                "SELECT BluetoothAdres, BluetoothCihaz FROM Kullanicilar WHERE KullaniciId = @id",
                VeriTabani.Parametre("@id", kullaniciId));
            cihazAdi = null;
            if (t.Rows.Count == 0 || t.Rows[0]["BluetoothAdres"] == DBNull.Value) return null;
            cihazAdi = t.Rows[0]["BluetoothCihaz"] as string;
            return t.Rows[0]["BluetoothAdres"].ToString();
        }

        /// <summary>Bluetooth yakınlık kontrolünün sonucunu loglar (QR + Bluetooth girişi; oturum henüz açılmamıştır).</summary>
        public void BluetoothKontrolLogla(int kullaniciId, bool yakinda)
        {
            Logla(yakinda ? "BluetoothOnay" : "BluetoothRed", yakinda ? "Kayıtlı telefon yakında, giriş onaylandı."
                : "Kayıtlı telefon bulunamadı, giriş reddedildi.", kullaniciId);
        }

        /// <summary>Log yazar; yazılamazsa asıl işi bozmaz, hatayı dosyaya not eder.</summary>
        private void Logla(string islem, string aciklama, int? kullaniciId)
        {
            try
            {
                using (LogYazici log = new LogYazici(vt.BaglantiDizesi))
                    log.Yaz(islem, aciklama, kullaniciId);
            }
            catch (SqlException ex) { LogYazici.HataYaz(ex); }
            catch (InvalidOperationException ex) { LogYazici.HataYaz(ex); }   // bağlantı havuzu dolu / bağlantı koptu
        }
    }
}
