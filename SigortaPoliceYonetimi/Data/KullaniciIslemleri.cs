using System;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Kullanıcı girişi ve şifre kontrolü.</summary>
    public class KullaniciIslemleri
    {
        private readonly VeriTabani vt = new VeriTabani();

        /// <summary>
        /// Kullanıcı adı ve şifreyi kontrol eder. Doğruysa oturumu açar ve kullanıcıyı döndürür,
        /// yanlışsa null döndürür. Her deneme loglanır.
        /// </summary>
        public Kullanici GirisYap(string kullaniciAdi, string sifre)
        {
            if (string.IsNullOrWhiteSpace(kullaniciAdi) || string.IsNullOrEmpty(sifre))
                throw new ArgumentException("Kullanıcı adı ve şifre girilmelidir.");

            DataTable t = vt.ExecuteQuery(@"
                SELECT KullaniciId, KullaniciAdi, AdSoyad, Rol, SifreHash
                FROM   Kullanicilar
                WHERE  KullaniciAdi = @ad AND Aktif = 1",
                VeriTabani.Parametre("@ad", kullaniciAdi.Trim()));

            using (LogYazici log = new LogYazici(vt.BaglantiDizesi))
            {
                if (t.Rows.Count == 0 || !string.Equals(t.Rows[0]["SifreHash"].ToString(), Sha256(sifre),
                        StringComparison.OrdinalIgnoreCase))
                {
                    log.Yaz("GirisBasarisiz", "Hatalı giriş denemesi: " + kullaniciAdi.Trim());
                    return null;
                }

                DataRow r = t.Rows[0];
                Kullanici k = new Kullanici(Convert.ToInt32(r["KullaniciId"]), r["KullaniciAdi"].ToString(),
                    r["AdSoyad"].ToString(), r["Rol"].ToString());
                Oturum.Ac(k);
                log.Yaz("Giris", k + " giriş yaptı.");
                return k;
            }
        }

        /// <summary>Oturumu kapatır ve loglar.</summary>
        public void CikisYap()
        {
            if (Oturum.Aktif == null) return;
            using (LogYazici log = new LogYazici(vt.BaglantiDizesi))
                log.Yaz("Cikis", Oturum.Aktif + " çıkış yaptı.");
            Oturum.Kapat();
        }

        /// <summary>Şifrenin SHA-256 özetini büyük harfli hex olarak döndürür (veritabanındaki biçim).</summary>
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
    }
}
