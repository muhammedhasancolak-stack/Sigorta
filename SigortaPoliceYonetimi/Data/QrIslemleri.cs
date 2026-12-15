using System;
using System.Data;
using System.Security.Cryptography;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>
    /// QrOturumlari tablosu: masaüstünde gösterilen QR kodların tek kullanımlık anahtarları (token).
    /// Giris: telefon onaylayınca masaüstü oturumu açılır. Fotograf: telefon hasara fotoğraf ekler.
    /// </summary>
    public class QrIslemleri
    {
        public const string Giris = "Giris";
        public const string Fotograf = "Fotograf";

        private readonly VeriTabani vt = new VeriTabani();

        /// <summary>Yeni QR anahtarı üretir ve kaydeder. Fotoğraf için hasar numarası zorunludur.</summary>
        public string Olustur(string amac, int? hasarId, TimeSpan gecerlilik)
        {
            if (amac != Giris && amac != Fotograf)
                throw new ArgumentException("Bilinmeyen QR amacı: " + amac, nameof(amac));
            if (amac == Fotograf && hasarId == null)
                throw new ArgumentException("Fotoğraf QR'ı için hasar seçilmelidir.", nameof(hasarId));

            string token = RastgeleToken();
            vt.ExecuteNonQuery(@"
                INSERT INTO QrOturumlari (Token, Amac, HasarId, SonGecerlilik)
                VALUES (@t, @amac, @hasar, DATEADD(SECOND, @sn, GETDATE()))",
                VeriTabani.Parametre("@t", token), VeriTabani.Parametre("@amac", amac),
                VeriTabani.Parametre("@hasar", hasarId), VeriTabani.Parametre("@sn", (int)gecerlilik.TotalSeconds));
            return token;
        }

        /// <summary>QR'ın güncel durumu: Bekliyor / Onaylandi / Kullanildi / Iptal / SuresiDoldu.</summary>
        public string Durum(string token)
        {
            DataTable t = vt.ExecuteQuery(
                "SELECT Durum, CASE WHEN SonGecerlilik < GETDATE() THEN 1 ELSE 0 END AS Doldu FROM QrOturumlari WHERE Token = @t",
                VeriTabani.Parametre("@t", token));
            if (t.Rows.Count == 0) return "Iptal";
            string durum = t.Rows[0]["Durum"].ToString();
            return durum == "Bekliyor" && Convert.ToInt32(t.Rows[0]["Doldu"]) == 1 ? "SuresiDoldu" : durum;
        }

        /// <summary>
        /// Telefondan onaylanan girişi tamamlar: QR'ı "Kullanildi" yapar (tek kullanımlık) ve oturumu açar.
        /// </summary>
        public Kullanici GirisiTamamla(string token)
        {
            DataTable t = vt.ExecuteQuery(@"
                SELECT u.KullaniciId, u.KullaniciAdi, u.AdSoyad, u.Rol
                FROM   QrOturumlari q JOIN Kullanicilar u ON u.KullaniciId = q.KullaniciId
                WHERE  q.Token = @t AND q.Amac = N'Giris' AND q.Durum = N'Onaylandi' AND u.Aktif = 1",
                VeriTabani.Parametre("@t", token));
            if (t.Rows.Count == 0)
                throw new InvalidOperationException("QR girişi onaylanmamış.");

            int etkilenen = vt.ExecuteNonQuery(
                "UPDATE QrOturumlari SET Durum = N'Kullanildi' WHERE Token = @t AND Durum = N'Onaylandi'",
                VeriTabani.Parametre("@t", token));
            if (etkilenen == 0)
                throw new InvalidOperationException("Bu QR kodu zaten kullanıldı.");

            DataRow r = t.Rows[0];
            Kullanici k = new Kullanici(Convert.ToInt32(r["KullaniciId"]), r["KullaniciAdi"].ToString(),
                r["AdSoyad"].ToString(), r["Rol"].ToString());
            Oturum.Ac(k);
            using (LogYazici log = new LogYazici(vt.BaglantiDizesi))
                log.Yaz("GirisQr", k + " telefonla QR okutarak giriş yaptı.");
            return k;
        }

        /// <summary>Pencere kapanınca bekleyen QR'ı geçersiz kılar (kullanılmamış kod açıkta kalmasın).</summary>
        public void Iptal(string token)
        {
            vt.ExecuteNonQuery("UPDATE QrOturumlari SET Durum = N'Iptal' WHERE Token = @t AND Durum = N'Bekliyor'",
                VeriTabani.Parametre("@t", token));
        }

        /// <summary>Hasarın fotoğraf sayısı (telefondan yeni fotoğraf geldi mi anlamak için).</summary>
        public int FotografSayisi(int hasarId)
        {
            return Convert.ToInt32(vt.ExecuteScalar("SELECT COUNT(*) FROM HasarFotograflari WHERE HasarId = @h",
                VeriTabani.Parametre("@h", hasarId)));
        }

        private static string RastgeleToken()
        {
            byte[] b = new byte[16];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(b);
            return BitConverter.ToString(b).Replace("-", "").ToLowerInvariant();   // 32 karakter
        }
    }
}
