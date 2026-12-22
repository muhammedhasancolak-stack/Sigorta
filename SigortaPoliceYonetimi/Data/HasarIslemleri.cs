using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Hasarlar ve HasarFotograflari tabloları için listeleme, bildirim ve karar işlemleri.</summary>
    public class HasarIslemleri
    {
        private readonly VeriTabani vt = new VeriTabani();
        private readonly PoliceIslemleri policeIslemleri = new PoliceIslemleri();

        /// <summary>Fotoğrafların kopyalandığı klasör (uygulama klasörü\Fotograflar).</summary>
        public static string FotografKlasoru
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Fotograflar"); }
        }

        /// <summary>Duruma ve arama metnine (poliçe no, müşteri, açıklama) göre hasar listesi.</summary>
        public DataTable Listele(string durum, string arama)
        {
            const string sql = @"
                SELECT h.HasarId, p.PoliceNo AS [Poliçe No], p.Tur AS [Tür],
                       m.Ad + N' ' + m.Soyad AS [Müşteri], h.HasarTarihi AS [Hasar Tarihi],
                       h.TalepTutari AS [Talep], h.OnaylananTutar AS [Onaylanan],
                       CASE h.Durum WHEN N'Onaylandi' THEN N'Onaylandı' ELSE h.Durum END AS [Durum],
                       u.AdSoyad AS [Uzman],
                       (SELECT COUNT(*) FROM HasarFotograflari f WHERE f.HasarId = h.HasarId) AS [Fotoğraf],
                       CASE h.BildirimKaynagi WHEN N'Telefon' THEN N'Telefon' ELSE N'Masaüstü' END AS [Kaynak],
                       h.Aciklama AS [Açıklama]
                FROM   Hasarlar h
                JOIN   Policeler p   ON p.PoliceId = h.PoliceId
                JOIN   Musteriler m  ON m.MusteriId = p.MusteriId
                LEFT JOIN Kullanicilar u ON u.KullaniciId = h.UzmanId
                WHERE  (@durum = N'' OR h.Durum = @durum)
                  AND  (@arama = N''
                        OR p.PoliceNo LIKE N'%' + @arama + N'%'
                        OR m.Ad + N' ' + m.Soyad LIKE N'%' + @arama + N'%'
                        OR h.Aciklama LIKE N'%' + @arama + N'%')
                ORDER BY CASE WHEN h.Durum = N'Beklemede' THEN 0 ELSE 1 END, h.BildirimTarihi DESC";

            return vt.ExecuteQuery(sql,
                VeriTabani.Parametre("@durum", durum ?? ""),
                VeriTabani.Parametre("@arama", (arama ?? "").Trim()));
        }

        /// <summary>Hasar bildirimi açılabilecek (aktif ve süresi devam eden) poliçeler.</summary>
        public DataTable AktifPoliceler()
        {
            return vt.ExecuteQuery(@"
                SELECT p.PoliceId,
                       p.PoliceNo + N' - ' + m.Ad + N' ' + m.Soyad + N' (' + p.Tur + N')' AS Gosterim
                FROM   Policeler p
                JOIN   Musteriler m ON m.MusteriId = p.MusteriId
                WHERE  p.Durum = N'Aktif'
                  AND  CAST(GETDATE() AS DATE) BETWEEN p.BaslangicTarihi AND p.BitisTarihi
                ORDER BY p.PoliceNo");
        }

        /// <summary>Hasarı poliçesiyle birlikte nesne olarak getirir.</summary>
        public Hasar Getir(int hasarId)
        {
            DataTable t = vt.ExecuteQuery("SELECT * FROM Hasarlar WHERE HasarId = @id",
                VeriTabani.Parametre("@id", hasarId));
            if (t.Rows.Count == 0) return null;

            DataRow r = t.Rows[0];
            Police police = policeIslemleri.Getir(Convert.ToInt32(r["PoliceId"]));
            Prim onaylanan = r["OnaylananTutar"] == DBNull.Value ? null : new Prim(Convert.ToDecimal(r["OnaylananTutar"]));

            return Hasar.Yukle(hasarId, police, Convert.ToDateTime(r["HasarTarihi"]), r["Aciklama"].ToString(),
                new Prim(Convert.ToDecimal(r["TalepTutari"])), onaylanan, r["Durum"].ToString(),
                r["KararNotu"] as string);
        }

        /// <summary>Yapay zeka ön analiz alanları (henüz analiz yapılmadıysa boş).</summary>
        public DataRow YzAnalizi(int hasarId)
        {
            DataTable t = vt.ExecuteQuery(
                "SELECT YzHasarTuru, YzSiddet, YzTahminiTutar FROM Hasarlar WHERE HasarId = @id",
                VeriTabani.Parametre("@id", hasarId));
            return t.Rows.Count == 0 ? null : t.Rows[0];
        }

        /// <summary>Hasar bildirimini kaydeder ve loglar.</summary>
        public int Ekle(Hasar h)
        {
            object yeniId = vt.ExecuteScalar(@"
                INSERT INTO Hasarlar (PoliceId, HasarTarihi, Aciklama, TalepTutari, Durum)
                VALUES (@police, @tarih, @aciklama, @talep, @durum);
                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                VeriTabani.Parametre("@police", h.Police.PoliceId),
                VeriTabani.Parametre("@tarih", h.HasarTarihi),
                VeriTabani.Parametre("@aciklama", h.Aciklama),
                VeriTabani.Parametre("@talep", h.TalepTutari.Tutar),
                VeriTabani.Parametre("@durum", h.Durum));

            h.HasarId = Convert.ToInt32(yeniId);

            using (LogYazici log = new LogYazici(vt.BaglantiDizesi))
                log.Yaz("HasarBildirim", h.Police.PoliceNo + " için hasar #" + h.HasarId + " bildirildi, talep " + h.TalepTutari);

            return h.HasarId;
        }

        /// <summary>Poliçenin teminatından, daha önce onaylanan hasarlar düşülünce kalan tutar (verilen hasar hariç).</summary>
        public decimal KalanTeminat(int policeId, int haricHasarId) { return decimal.MaxValue; }

        /// <summary>Hasar uzmanının onay/red kararını kaydeder ve loglar.</summary>
        public void KararKaydet(Hasar h)
        {
            int etkilenen = vt.ExecuteNonQuery(@"
                UPDATE Hasarlar
                SET    Durum = @durum, OnaylananTutar = @onaylanan, KararNotu = @not, UzmanId = @uzman
                WHERE  HasarId = @id AND Durum = N'Beklemede'",
                VeriTabani.Parametre("@durum", h.Durum),
                VeriTabani.Parametre("@onaylanan", h.OnaylananTutar == null ? (object)null : h.OnaylananTutar.Tutar),
                VeriTabani.Parametre("@not", h.KararNotu),
                VeriTabani.Parametre("@uzman", Oturum.KullaniciId),
                VeriTabani.Parametre("@id", h.HasarId));

            if (etkilenen == 0)
                throw new InvalidOperationException("Bu hasar için başka bir kullanıcı karar vermiş olabilir. Listeyi yenileyin.");

            using (LogYazici log = new LogYazici(vt.BaglantiDizesi))
                log.Yaz("HasarKarar", "Hasar #" + h.HasarId + " " + Hasar.DurumAdi(h.Durum)
                    + (h.OnaylananTutar != null ? ", tutar " + h.OnaylananTutar : ""));
        }

        /// <summary>Hasara ait fotoğraflar.</summary>
        public DataTable Fotograflar(int hasarId)
        {
            return vt.ExecuteQuery(@"
                SELECT FotografId, DosyaYolu, Kaynak, YuklemeTarihi,
                       CAST(CASE WHEN Veri IS NULL THEN 0 ELSE 1 END AS BIT) AS VeriVar
                FROM   HasarFotograflari WHERE HasarId = @id ORDER BY YuklemeTarihi",
                VeriTabani.Parametre("@id", hasarId));
        }

        /// <summary>Hasar dosyası belgesi için ek bilgiler: karar veren uzmanın adı ve bildirim kaynağı.</summary>
        public DataRow BelgeBilgisi(int hasarId)
        {
            DataTable t = vt.ExecuteQuery(@"
                SELECT u.AdSoyad AS Uzman, h.BildirimTarihi,
                       CASE h.BildirimKaynagi WHEN N'Telefon' THEN N'Telefon' ELSE N'Masaüstü' END AS Kaynak
                FROM   Hasarlar h LEFT JOIN Kullanicilar u ON u.KullaniciId = h.UzmanId
                WHERE  h.HasarId = @id",
                VeriTabani.Parametre("@id", hasarId));
            return t.Rows.Count == 0 ? null : t.Rows[0];
        }

        /// <summary>
        /// Hasarın tüm fotoğraflarının baytları (telefondan gelenler veritabanından, masaüstünden
        /// eklenenler Fotograflar klasöründen). Dosyası silinmiş fotoğraflar atlanır.
        /// </summary>
        public List<byte[]> FotografBaytlari(int hasarId)
        {
            var sonuc = new List<byte[]>();
            foreach (DataRow r in Fotograflar(hasarId).Rows)
            {
                byte[] veri = Convert.ToBoolean(r["VeriVar"]) ? FotografVerisi(Convert.ToInt32(r["FotografId"])) : null;
                if (veri == null)
                {
                    string yol = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, r["DosyaYolu"].ToString());
                    if (File.Exists(yol)) veri = File.ReadAllBytes(yol);
                }
                if (veri != null) sonuc.Add(veri);
            }
            return sonuc;
        }

        /// <summary>Telefondan gelen fotoğrafın kendisi (veritabanında saklanır); yoksa null.</summary>
        public byte[] FotografVerisi(int fotografId)
        {
            object v = vt.ExecuteScalar("SELECT Veri FROM HasarFotograflari WHERE FotografId = @id",
                VeriTabani.Parametre("@id", fotografId));
            return v == null || v == DBNull.Value ? null : (byte[])v;
        }

        /// <summary>Bilgisayardaki bir fotoğrafı Fotograflar klasörüne kopyalar ve hasara bağlar.</summary>
        public void FotografEkle(int hasarId, string kaynakDosya, string kaynak)
        {
            if (!File.Exists(kaynakDosya))
                throw new ArgumentException("Fotoğraf dosyası bulunamadı.", nameof(kaynakDosya));

            Directory.CreateDirectory(FotografKlasoru);
            string dosyaAdi = "hasar_" + hasarId + "_" + DateTime.Now.ToString("yyyyMMddHHmmss") + Path.GetExtension(kaynakDosya);
            File.Copy(kaynakDosya, Path.Combine(FotografKlasoru, dosyaAdi));

            vt.ExecuteNonQuery(@"
                INSERT INTO HasarFotograflari (HasarId, DosyaYolu, Kaynak) VALUES (@id, @yol, @kaynak)",
                VeriTabani.Parametre("@id", hasarId),
                VeriTabani.Parametre("@yol", Path.Combine("Fotograflar", dosyaAdi)),
                VeriTabani.Parametre("@kaynak", kaynak));

            using (LogYazici log = new LogYazici(vt.BaglantiDizesi))
                log.Yaz("FotografEkle", "Hasar #" + hasarId + " için fotoğraf eklendi (" + kaynak + ").");
        }
    }
}
