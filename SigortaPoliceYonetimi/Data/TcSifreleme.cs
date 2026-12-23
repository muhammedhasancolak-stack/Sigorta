#if NET
#nullable disable
#endif
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Şifreli TC'leri açacak anahtar bu bilgisayarda yok, okunamıyor ya da başka bir veritabanına ait.</summary>
    public class TcAnahtariYokException : Exception
    {
        public TcAnahtariYokException(string mesaj, Exception ic = null) : base(mesaj, ic) { }
    }

    /// <summary>
    /// TC kimlik numarasını AES-256 ile şifreler ve anahtarlı özetini (HMAC-SHA256) çıkarır. Anahtar veritabanında değil,
    /// bu bilgisayarda Windows korumasıyla (DPAPI) saklanan bir dosyadadır. Telefon sunucusu da bu dosyayı kullanır.
    /// Şifreli biçim: sürüm (1) + anahtar no (8) + başlangıç değeri (16) + şifreli metin (16) + doğrulama özeti (32).
    /// </summary>
    public static class TcSifreleme
    {
        private const byte Surum = 1;
        private const int NoBoyu = 8, IvBoyu = 16, OzetBoyu = 32, AnahtarBoyu = 32;
        private static readonly object kilit = new object();
        private static string yol = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Sigorta360", "tc.anahtar");
        private static byte[] ana;

        /// <summary>Anahtar dosyasının yeri (testler ayrı bir dosya kullanır).</summary>
        public static string AnahtarYolu
        {
            get { return yol; }
            set
            {
                if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Anahtar yolu boş olamaz.");
                lock (kilit) { yol = Path.GetFullPath(value); ana = null; }
            }
        }

        public static bool AnahtarDosyasiVar { get { return File.Exists(AnahtarYolu); } }

        // ---------------- Şifreleme ----------------

        /// <summary>TC'yi şifreler. Başlangıç değeri rastgele olduğundan aynı TC her seferinde farklı görünür.</summary>
        public static byte[] Sifrele(string tc)
        {
            byte[] sonuc = new byte[1 + NoBoyu + IvBoyu + 16 + OzetBoyu];
            byte[] iv = Rastgele(IvBoyu), sifreli = AesIle(Turet("sifre"), iv, Hazirla(tc), true);
            sonuc[0] = Surum;
            Buffer.BlockCopy(AnahtarNo(), 0, sonuc, 1, NoBoyu);
            Buffer.BlockCopy(iv, 0, sonuc, 1 + NoBoyu, IvBoyu);
            Buffer.BlockCopy(sifreli, 0, sonuc, 1 + NoBoyu + IvBoyu, sifreli.Length);
            int govde = sonuc.Length - OzetBoyu;
            Buffer.BlockCopy(Hmac(Turet("dogrula"), sonuc, govde), 0, sonuc, govde, OzetBoyu);
            return sonuc;
        }

        /// <summary>Şifreli TC'yi açar. Veri değiştirilmişse CryptographicException, anahtar farklıysa TcAnahtariYokException.</summary>
        public static string Coz(byte[] veri)
        {
            int govde = 1 + NoBoyu + IvBoyu + 16;
            if (veri == null || veri.Length != govde + OzetBoyu || veri[0] != Surum)
                throw new CryptographicException("Şifreli TC kaydı bozuk.");
            if (!AnahtarUyuyor(veri))
                throw new TcAnahtariYokException("Bu bilgisayardaki TC anahtarı bu veritabanına ait değil.");
            if (!SabitSureliEsit(Hmac(Turet("dogrula"), veri, govde), Parca(veri, govde, OzetBoyu)))
                throw new CryptographicException("Şifreli TC kaydı bozuk.");
            return Encoding.ASCII.GetString(AesIle(Turet("sifre"), Parca(veri, 1 + NoBoyu, IvBoyu), Parca(veri, 1 + NoBoyu + IvBoyu, 16), false));
        }

        /// <summary>
        /// TC'nin anahtarlı özeti: aynı TC hep aynı özeti verir, arama ve "aynı TC iki kez olmasın" kuralı bununla çalışır.
        /// Anahtarsız özet yetmezdi; bütün geçerli TC'ler denenerek geri bulunabilirdi.
        /// </summary>
        public static byte[] Ozet(string tc)
        {
            byte[] b = Hazirla(tc);
            return Hmac(Turet("ozet"), b, b.Length);
        }

        /// <summary>Şifreli kayıt bu bilgisayardaki anahtarla mı yazılmış?</summary>
        public static bool AnahtarUyuyor(byte[] veri)
        {
            return veri != null && veri.Length > 1 + NoBoyu && SabitSureliEsit(Parca(veri, 1, NoBoyu), AnahtarNo());
        }

        private static byte[] Hazirla(string tc)
        {
            string t = (tc ?? "").Trim();
            if (t.Length != 11) throw new ArgumentException("TC kimlik no 11 haneli olmalı.");
            foreach (char c in t) if (c < '0' || c > '9') throw new ArgumentException("TC kimlik no yalnızca rakamlardan oluşur.");
            return Encoding.ASCII.GetBytes(t);
        }

        // ---------------- Anahtar dosyası ----------------

        /// <summary>Anahtarı okur; dosya yoksa ya da açılamıyorsa TcAnahtariYokException (yenisi kendiliğinden üretilmez).</summary>
        private static byte[] Anahtar()
        {
            lock (kilit)
            {
                if (ana != null) return ana;
                if (!File.Exists(yol)) throw new TcAnahtariYokException("TC anahtarı bu bilgisayarda bulunamadı.");
                try
                {
                    byte[] a = ProtectedData.Unprotect(File.ReadAllBytes(yol), null, DataProtectionScope.CurrentUser);
                    if (a.Length != AnahtarBoyu) throw new CryptographicException("Boy yanlış.");
                    return ana = a;
                }
                catch (Exception ex) when (ex is CryptographicException || ex is IOException || ex is UnauthorizedAccessException)
                {
                    throw new TcAnahtariYokException("TC anahtarı okunamadı. Başka bir Windows kullanıcısına ait ya da bozulmuş olabilir.", ex);
                }
            }
        }

        /// <summary>
        /// Dosya yoksa yeni anahtar üretir. Yalnız veritabanında hiç şifreli TC yokken çağrılmalıdır
        /// (bkz. TcIslemleri.Hazirla); yoksa eski kayıtlar bir daha açılamaz.
        /// </summary>
        public static void AnahtarOlustur()
        {
            if (AnahtarDosyasiVar) return;
            try { Yaz(Rastgele(AnahtarBoyu)); }
            catch (IOException) { if (!AnahtarDosyasiVar) throw; }   // aynı anda açılan başka program yazdı: onunki okunur
        }

        /// <summary>Önce geçici dosyaya yazılır, sonra yerine taşınır: yarım kalmış anahtar dosyası oluşmaz, var olanın üstüne yazılmaz.</summary>
        private static void Yaz(byte[] anahtar)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(AnahtarYolu));
            string gecici = AnahtarYolu + "." + Guid.NewGuid().ToString("N");
            File.WriteAllBytes(gecici, ProtectedData.Protect(anahtar, null, DataProtectionScope.CurrentUser));
            try { File.Move(gecici, AnahtarYolu); }
            finally { if (File.Exists(gecici)) File.Delete(gecici); }
            lock (kilit) ana = null;
        }

        private static byte[] Turet(string amac)
        {
            byte[] b = Encoding.ASCII.GetBytes("Sigorta360-TC-" + amac);
            return Hmac(Anahtar(), b, b.Length);
        }

        private static byte[] AnahtarNo() { return Parca(Turet("no"), 0, NoBoyu); }

        // ---------------- Yardımcılar ----------------

        private static byte[] AesIle(byte[] anahtar, byte[] iv, byte[] veri, bool sifrele)
        {
            using (Aes aes = Aes.Create())   // CBC + PKCS7 varsayılandır
            {
                aes.Key = anahtar;
                aes.IV = iv;
                using (ICryptoTransform t = sifrele ? aes.CreateEncryptor() : aes.CreateDecryptor())
                    return t.TransformFinalBlock(veri, 0, veri.Length);
            }
        }

        private static byte[] Hmac(byte[] anahtar, byte[] veri, int uzunluk)
        {
            using (HMACSHA256 h = new HMACSHA256(anahtar)) return h.ComputeHash(veri, 0, uzunluk);
        }

        private static byte[] Rastgele(int boy)
        {
            byte[] b = new byte[boy];
            using (RandomNumberGenerator r = RandomNumberGenerator.Create()) r.GetBytes(b);
            return b;
        }

        private static byte[] Parca(byte[] kaynak, int bas, int boy)
        {
            byte[] p = new byte[boy];
            Buffer.BlockCopy(kaynak, bas, p, 0, boy);
            return p;
        }

        private static bool SabitSureliEsit(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            int fark = 0;
            for (int i = 0; i < a.Length; i++) fark |= a[i] ^ b[i];
            return fark == 0;
        }

#if !NET
        // ---------------- Anahtar yedeği (yalnız masaüstü) ----------------
        // Asıl dosya yalnız bu Windows kullanıcısında açılır; kopyası yedek sayılmaz. Yedek, parolayla başka bilgisayarda da açılır.

        private static readonly byte[] YedekIzi = Encoding.ASCII.GetBytes("S360TC1");
        private const int Tuz = 16, Tur = 300000;

        /// <summary>Anahtarın parolayla şifrelenmiş yedeği.</summary>
        public static byte[] YedekOlustur(string parola)
        {
            if (string.IsNullOrEmpty(parola) || parola.Length < 8) throw new ArgumentException("Parola en az 8 karakter olmalı.");
            byte[] tuz = Rastgele(Tuz), iv = Rastgele(IvBoyu), sifre, dogrula;
            YedekAnahtarlari(parola, tuz, out sifre, out dogrula);
            using (MemoryStream m = new MemoryStream())
            {
                foreach (byte[] b in new[] { YedekIzi, tuz, iv, AesIle(sifre, iv, Anahtar(), true) }) m.Write(b, 0, b.Length);
                byte[] govde = m.ToArray(), ozet = Hmac(dogrula, govde, govde.Length);
                m.Write(ozet, 0, ozet.Length);
                return m.ToArray();
            }
        }

        /// <summary>
        /// Yedekteki anahtarı bu bilgisayara kurar. <paramref name="ornek"/> verilirse yedek o şifreli kaydı açabilmelidir.
        /// Önceki dosya varsa silinmez, adının sonuna tarih eklenerek saklanır.
        /// </summary>
        public static void YedektenYukle(byte[] yedek, string parola, byte[] ornek)
        {
            int iz = YedekIzi.Length;
            if (yedek == null || yedek.Length != iz + Tuz + IvBoyu + 48 + OzetBoyu || !SabitSureliEsit(Parca(yedek, 0, iz), YedekIzi))
                throw new ArgumentException("Bu dosya bir Sigorta360 TC anahtarı yedeği değil.");
            byte[] sifre, dogrula;
            YedekAnahtarlari(parola ?? "", Parca(yedek, iz, Tuz), out sifre, out dogrula);
            int govde = yedek.Length - OzetBoyu;
            if (!SabitSureliEsit(Hmac(dogrula, yedek, govde), Parca(yedek, govde, OzetBoyu)))
                throw new ArgumentException("Parola yanlış ya da dosya bozulmuş.");
            byte[] yeni = AesIle(sifre, Parca(yedek, iz + Tuz, IvBoyu), Parca(yedek, iz + Tuz + IvBoyu, 48), false);

            lock (kilit)
            {
                byte[] eski = ana;
                try
                {
                    ana = yeni;
                    if (ornek != null && !AnahtarUyuyor(ornek)) throw new ArgumentException("Bu yedek başka bir veritabanının anahtarı.");
                }
                finally { ana = eski; }
                if (File.Exists(yol)) File.Move(yol, yol + ".eski-" + DateTime.Now.ToString("yyyyMMddHHmmssfff"));
                Yaz(yeni);
            }
        }

        private static void YedekAnahtarlari(string parola, byte[] tuz, out byte[] sifre, out byte[] dogrula)
        {
            using (Rfc2898DeriveBytes t = new Rfc2898DeriveBytes(Encoding.UTF8.GetBytes(parola), tuz, Tur, HashAlgorithmName.SHA256))
            {
                sifre = t.GetBytes(AnahtarBoyu);
                dogrula = t.GetBytes(AnahtarBoyu);
            }
        }
#endif
    }
}
