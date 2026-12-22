using System;
using System.Data;
using System.Security.Cryptography;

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
        /// Telefondan onaylanan girişi tamamlar: QR'ı "Kullanildi" yapar (tek kullanımlık) ve onaylayan kullanıcının
        /// numarasını döndürür. Oturumu Bluetooth kontrolünden sonra <see cref="KullaniciIslemleri.OturumuBaslat"/> açar.
        /// </summary>
        public int GirisiTamamla(string token)
        {
            // Onay son saniyede gelmiş olabilir: durum iki saniyede bir sorulduğu için 15 sn pay bırakılır.
            object id = vt.ExecuteScalar(@"
                UPDATE QrOturumlari SET Durum = N'Kullanildi'
                OUTPUT inserted.KullaniciId
                WHERE  Token = @t AND Amac = N'Giris' AND Durum = N'Onaylandi' AND KullaniciId IS NOT NULL
                       AND SonGecerlilik >= DATEADD(SECOND, -15, GETDATE())",
                VeriTabani.Parametre("@t", token));
            if (id == null)
                throw new GirisReddedildiException("Bu kodun süresi doldu ya da kod daha önce kullanıldı. Yeni kod alın.");
            return Convert.ToInt32(id);
        }

        /// <summary>
        /// Bilgisayarda ve telefonda aynı görünen 2 haneli eşleşme kodu; anahtarın SHA-256 özetinden türetilir
        /// (Mobil/Veri.cs ile aynı hesap). Kodlar farklıysa telefon başka bir bilgisayarın girişini onaylıyordur.
        /// </summary>
        public static string EslesmeKodu(string token)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] o = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(token));
                return ((o[0] * 256 + o[1]) % 100).ToString("00");
            }
        }

        /// <summary>Pencere kapanınca bekleyen ya da onaylanıp kullanılmamış QR'ı geçersiz kılar (kullanılmamış kod açıkta kalmasın).</summary>
        public void Iptal(string token)
        {
            vt.ExecuteNonQuery("UPDATE QrOturumlari SET Durum = N'Iptal' WHERE Token = @t AND Durum IN (N'Bekliyor', N'Onaylandi')",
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
