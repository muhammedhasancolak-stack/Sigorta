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

        /// <summary>Bir fotoğrafın en büyük boyutu (telefon tarafındaki sınırla aynı).</summary>
        public const int EnBuyukFotograf = 10 * 1024 * 1024;

        /// <summary>Eski sürümde masaüstünden eklenen fotoğrafların klasörü (yenileri veritabanında saklanır).</summary>
        public static string FotografKlasoru
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Fotograflar"); }
        }

        /// <summary>Duruma ve arama metnine (poliçe no, müşteri, açıklama) göre hasar listesi.</summary>
        public DataTable Listele(string durum, string arama)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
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
                VeriTabani.Parametre("@arama", VeriTabani.LikeKacis(arama)));
        }

        /// <summary>
        /// Hasar bildirilebilecek poliçeler: iptal edilmemiş, başlamış ve süresi devam eden ya da
        /// en çok <see cref="Hasar.BildirimSuresiGun"/> gün önce bitmiş olanlar.
        /// </summary>
        public DataTable AktifPoliceler()
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            return vt.ExecuteQuery(@"
                SELECT p.PoliceId,
                       p.PoliceNo + N' - ' + m.Ad + N' ' + m.Soyad + N' (' + p.Tur + N')' AS Gosterim
                FROM   Policeler p
                JOIN   Musteriler m ON m.MusteriId = p.MusteriId
                WHERE  p.Durum <> N'Iptal'
                  AND  CAST(GETDATE() AS DATE) BETWEEN p.BaslangicTarihi AND DATEADD(DAY, @gun, p.BitisTarihi)
                ORDER BY p.PoliceNo",
                VeriTabani.Parametre("@gun", Hasar.BildirimSuresiGun));
        }

        /// <summary>Hasarı poliçesiyle birlikte nesne olarak getirir.</summary>
        public Hasar Getir(int hasarId)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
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
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            DataTable t = vt.ExecuteQuery(
                "SELECT YzHasarTuru, YzSiddet, YzTahminiTutar FROM Hasarlar WHERE HasarId = @id",
                VeriTabani.Parametre("@id", hasarId));
            return t.Rows.Count == 0 ? null : t.Rows[0];
        }

        /// <summary>Hasar bildirimini kaydeder ve loglar (tek işlemde). Poliçenin son hâli yeniden denetlenir.</summary>
        public int Ekle(Hasar h)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente);

            int yeniId = 0;
            vt.IslemIcinde(b =>
            {
                // Form açıkken poliçe iptal edilmiş ya da tarihleri değişmiş olabilir
                Police guncel = PoliceyiKilitle(b, h.Police.PoliceId);
                new Hasar(guncel, h.HasarTarihi, h.TalepTutari, h.Aciklama);

                yeniId = Convert.ToInt32(b.ExecuteScalar(@"
                    INSERT INTO Hasarlar (PoliceId, HasarTarihi, Aciklama, TalepTutari, Durum)
                    VALUES (@police, @tarih, @aciklama, @talep, @durum);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);",
                    VeriTabani.Parametre("@police", h.Police.PoliceId),
                    VeriTabani.Parametre("@tarih", h.HasarTarihi),
                    VeriTabani.Parametre("@aciklama", h.Aciklama),
                    VeriTabani.Parametre("@talep", h.TalepTutari.Tutar),
                    VeriTabani.Parametre("@durum", h.Durum)));
                b.Logla("HasarBildirim", h.Police.PoliceNo + " için hasar #" + yeniId + " bildirildi, talep " + h.TalepTutari);
            });

            h.HasarId = yeniId;
            return yeniId;
        }

        /// <summary>Poliçeyi işlem bitene kadar kilitleyip son hâliyle okur (aynı poliçedeki kararlar sıraya girer).</summary>
        private static Police PoliceyiKilitle(IslemBaglami b, int policeId)
        {
            DataTable t = b.ExecuteQuery("SELECT * FROM Policeler WITH (UPDLOCK) WHERE PoliceId = @id",
                VeriTabani.Parametre("@id", policeId));
            if (t.Rows.Count == 0)
                throw new InvalidOperationException("Hasarın poliçesi bulunamadı; başka bir kullanıcı silmiş olabilir.");
            return PoliceFabrikasi.Olustur(t.Rows[0]);
        }

        private const string OnaylananToplamSql = @"
                SELECT ISNULL(SUM(OnaylananTutar), 0) FROM Hasarlar
                WHERE  PoliceId = @police AND HasarId <> @haric AND Durum = N'Onaylandi'";

        /// <summary>Poliçenin teminatından, daha önce onaylanan hasarlar düşülünce kalan tutar (verilen hasar hariç).</summary>
        public decimal KalanTeminat(int policeId, int haricHasarId)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            object teminat = vt.ExecuteScalar("SELECT TeminatTutari FROM Policeler WHERE PoliceId = @police",
                VeriTabani.Parametre("@police", policeId));
            if (teminat == null)
                throw new InvalidOperationException("Poliçe bulunamadı; başka bir kullanıcı silmiş olabilir.");

            object onaylanan = vt.ExecuteScalar(OnaylananToplamSql,
                VeriTabani.Parametre("@police", policeId), VeriTabani.Parametre("@haric", haricHasarId));
            return Math.Max(0m, Convert.ToDecimal(teminat) - Convert.ToDecimal(onaylanan));
        }

        /// <summary>
        /// Hasar uzmanının onay/red kararını kaydeder ve loglar (tek işlemde). Onayda poliçenin son hâline bakılır:
        /// tutar kalan teminatı aşamaz, kapsam dışı hasarda karar notu zorunludur.
        /// </summary>
        public void KararKaydet(Hasar h)
        {
            Oturum.YetkiIste(KullaniciRolu.HasarUzmani);
            if (h.Durum == Hasar.Beklemede)
                throw new InvalidOperationException("Önce onay ya da ret kararı verin.");

            vt.IslemIcinde(b =>
            {
                Police guncel = PoliceyiKilitle(b, h.Police.PoliceId);
                if (h.Durum == Hasar.Onaylandi)
                {
                    string kapsamDisi = guncel.KapsamDisiNedeni(h.TalepTutari, h.HasarTarihi);
                    if (kapsamDisi != null && string.IsNullOrWhiteSpace(h.KararNotu))
                        throw new InvalidOperationException("Bu hasar kapsam dışı görünüyor: " + kapsamDisi
                            + ". Yine de onaylamak için karar notu yazın.");

                    decimal onaylanan = Convert.ToDecimal(b.ExecuteScalar(OnaylananToplamSql,
                        VeriTabani.Parametre("@police", guncel.PoliceId), VeriTabani.Parametre("@haric", h.HasarId)));
                    decimal kalan = Math.Max(0m, guncel.TeminatTutari - onaylanan);
                    if (h.OnaylananTutar.Tutar > kalan)
                        throw new InvalidOperationException("Onaylanan tutar poliçede kalan teminatı (" + new Prim(kalan)
                            + ") aşamaz. Bu poliçede daha önce " + new Prim(onaylanan) + " onaylandı.");
                }

                int etkilenen = b.ExecuteNonQuery(@"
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

                b.Logla("HasarKarar", "Hasar #" + h.HasarId + " " + Hasar.DurumAdi(h.Durum)
                    + (h.Durum == Hasar.Onaylandi ? ", tutar " + h.OnaylananTutar : ""));
            });
        }

        /// <summary>Hasara ait fotoğraflar.</summary>
        public DataTable Fotograflar(int hasarId)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            return vt.ExecuteQuery(@"
                SELECT FotografId, DosyaYolu, Kaynak, YuklemeTarihi,
                       CAST(CASE WHEN Veri IS NULL THEN 0 ELSE 1 END AS BIT) AS VeriVar
                FROM   HasarFotograflari WHERE HasarId = @id ORDER BY YuklemeTarihi",
                VeriTabani.Parametre("@id", hasarId));
        }

        /// <summary>Hasar dosyası belgesi için ek bilgiler: karar veren uzmanın adı ve bildirim kaynağı.</summary>
        public DataRow BelgeBilgisi(int hasarId)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            DataTable t = vt.ExecuteQuery(@"
                SELECT u.AdSoyad AS Uzman, h.BildirimTarihi,
                       CASE h.BildirimKaynagi WHEN N'Telefon' THEN N'Telefon' ELSE N'Masaüstü' END AS Kaynak
                FROM   Hasarlar h LEFT JOIN Kullanicilar u ON u.KullaniciId = h.UzmanId
                WHERE  h.HasarId = @id",
                VeriTabani.Parametre("@id", hasarId));
            return t.Rows.Count == 0 ? null : t.Rows[0];
        }

        /// <summary>
        /// Hasarın tüm fotoğraflarının baytları (veritabanından; eski sürümde eklenenler Fotograflar
        /// klasöründen). Dosyası silinmiş fotoğraflar atlanır.
        /// </summary>
        public List<byte[]> FotografBaytlari(int hasarId)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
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

        /// <summary>Fotoğrafın veritabanındaki içeriği; yalnız klasörde duran eski kayıtta null.</summary>
        public byte[] FotografVerisi(int fotografId)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            object v = vt.ExecuteScalar("SELECT Veri FROM HasarFotograflari WHERE FotografId = @id",
                VeriTabani.Parametre("@id", fotografId));
            return v == null || v == DBNull.Value ? null : (byte[])v;
        }

        /// <summary>
        /// Bilgisayardaki bir fotoğrafı veritabanına yazar ve hasara bağlar; böylece her bilgisayarda görünür.
        /// En çok 10 MB; türü dosya adından değil içeriğinden anlaşılır (JPG, PNG, WEBP).
        /// </summary>
        public void FotografEkle(int hasarId, string kaynakDosya, string kaynak)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            if (!File.Exists(kaynakDosya))
                throw new ArgumentException("Fotoğraf dosyası bulunamadı.", nameof(kaynakDosya));
            if (new FileInfo(kaynakDosya).Length > EnBuyukFotograf)
                throw new ArgumentException("Fotoğraf en fazla 10 MB olabilir.", nameof(kaynakDosya));

            byte[] veri = File.ReadAllBytes(kaynakDosya);
            string uzanti = FotografUzantisi(veri);
            if (uzanti == null)
                throw new ArgumentException("Yalnızca JPG, PNG veya WEBP fotoğraf eklenebilir.", nameof(kaynakDosya));

            vt.IslemIcinde(b =>
            {
                object durum = b.ExecuteScalar("SELECT Durum FROM Hasarlar WHERE HasarId = @id", VeriTabani.Parametre("@id", hasarId));
                if (durum == null)
                    throw new InvalidOperationException("Hasar kaydı bulunamadı. Listeyi yenileyin.");
                if (durum.ToString() != Hasar.Beklemede)
                    throw new InvalidOperationException("Karara bağlanmış hasara fotoğraf eklenemez.");

                // DosyaYolu yalnız addır; içerik Veri sütunundadır (telefondan gelenlerle aynı düzen)
                b.ExecuteNonQuery(@"
                    INSERT INTO HasarFotograflari (HasarId, DosyaYolu, Kaynak, Veri) VALUES (@id, @yol, @kaynak, @veri)",
                    VeriTabani.Parametre("@id", hasarId),
                    VeriTabani.Parametre("@yol", kaynak + "\\hasar_" + hasarId + "_" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + uzanti),
                    VeriTabani.Parametre("@kaynak", kaynak),
                    VeriTabani.Parametre("@veri", veri));
                b.Logla("FotografEkle", "Hasar #" + hasarId + " için fotoğraf eklendi (" + kaynak + ").");
            });
        }

        /// <summary>İlk baytlara göre fotoğraf uzantısı (.jpg, .png, .webp); tanınmayan içerikte null.</summary>
        private static string FotografUzantisi(byte[] veri)
        {
            if (Basliyor(veri, 0, 0xFF, 0xD8, 0xFF)) return ".jpg";
            if (Basliyor(veri, 0, 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A)) return ".png";
            if (Basliyor(veri, 0, 0x52, 0x49, 0x46, 0x46) && Basliyor(veri, 8, 0x57, 0x45, 0x42, 0x50)) return ".webp";
            return null;
        }

        private static bool Basliyor(byte[] veri, int konum, params byte[] imza)
        {
            if (veri.Length < konum + imza.Length) return false;
            for (int i = 0; i < imza.Length; i++)
                if (veri[konum + i] != imza[i]) return false;
            return true;
        }
    }
}
