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

        /// <summary>
        /// Google'dan doğrulanmış e-posta ile giriş: e-posta bir kullanıcıya bağlıysa oturum açılır,
        /// bağlı değilse null döner. Aşırı yüklenmiş giriş yöntemi olarak her deneme loglanır.
        /// </summary>
        public Kullanici GoogleIleGiris(string eposta)
        {
            if (string.IsNullOrWhiteSpace(eposta))
                throw new ArgumentException("E-posta boş olamaz.", nameof(eposta));
            eposta = eposta.Trim().ToLowerInvariant();

            DataTable t = vt.ExecuteQuery(@"
                SELECT KullaniciId, KullaniciAdi, AdSoyad, Rol
                FROM   Kullanicilar
                WHERE  Eposta = @eposta AND Aktif = 1",
                VeriTabani.Parametre("@eposta", eposta));

            using (LogYazici log = new LogYazici(vt.BaglantiDizesi))
            {
                if (t.Rows.Count == 0)
                {
                    log.Yaz("GoogleGirisBasarisiz", "Bağlı olmayan Google hesabıyla giriş denemesi.");
                    return null;
                }

                DataRow r = t.Rows[0];
                Kullanici k = new Kullanici(Convert.ToInt32(r["KullaniciId"]), r["KullaniciAdi"].ToString(),
                    r["AdSoyad"].ToString(), r["Rol"].ToString());
                Oturum.Ac(k);
                log.Yaz("GirisGoogle", k + " Google hesabıyla giriş yaptı.");
                return k;
            }
        }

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

            vt.ExecuteNonQuery("UPDATE Kullanicilar SET Eposta = @eposta WHERE KullaniciId = @id",
                VeriTabani.Parametre("@eposta", eposta), VeriTabani.Parametre("@id", kullaniciId));

            using (LogYazici log = new LogYazici(vt.BaglantiDizesi))
                log.Yaz("GoogleBagla", "Kullanıcı #" + kullaniciId + " Google hesabını bağladı.");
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

            using (LogYazici log = new LogYazici(vt.BaglantiDizesi))
                log.Yaz("TelefonBagla", "Kullanıcı #" + kullaniciId + " Bluetooth telefonunu bağladı.");
        }

        /// <summary>Kullanıcının bağlı telefonunu kaldırır (QR girişinde Bluetooth kontrolü yapılmaz).</summary>
        public void TelefonKaldir(int kullaniciId)
        {
            vt.ExecuteNonQuery(
                "UPDATE Kullanicilar SET BluetoothAdres = NULL, BluetoothCihaz = NULL WHERE KullaniciId = @id",
                VeriTabani.Parametre("@id", kullaniciId));

            using (LogYazici log = new LogYazici(vt.BaglantiDizesi))
                log.Yaz("TelefonKaldir", "Kullanıcı #" + kullaniciId + " Bluetooth telefonunu kaldırdı.");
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

        /// <summary>Bluetooth yakınlık kontrolünün sonucunu loglar (QR + Bluetooth girişi).</summary>
        public void BluetoothKontrolLogla(bool yakinda)
        {
            using (LogYazici log = new LogYazici(vt.BaglantiDizesi))
                log.Yaz(yakinda ? "BluetoothOnay" : "BluetoothRed",
                    Oturum.Aktif + (yakinda ? " – kayıtlı telefon yakında, giriş onaylandı." : " – kayıtlı telefon bulunamadı, giriş reddedildi."));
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
