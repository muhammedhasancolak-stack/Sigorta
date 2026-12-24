using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Bir kullanıcıya gösterilen tek bildirim.</summary>
    public class Bildirim
    {
        private static readonly CultureInfo Turkce = new CultureInfo("tr-TR");

        public int BildirimId { get; internal set; }
        /// <summary>YeniHasar / HasarKarar / PoliceBitis / Odeme / Hesap</summary>
        public string Tur { get; internal set; }
        public string Baslik { get; internal set; }
        public string Metin { get; internal set; }
        /// <summary>Tıklanınca açılacak menü sayfası; yoksa null.</summary>
        public string HedefSayfa { get; internal set; }
        public bool Okundu { get; internal set; }
        public DateTime Tarih { get; internal set; }

        /// <summary>"5 dk önce", "Bugün 09:00", "Dün 18:20", "10 Aralık", geçen yıllarda "10 Aralık 2025".</summary>
        public static string GoreliZaman(DateTime tarih, DateTime simdi)
        {
            TimeSpan gecen = simdi - tarih;
            if (gecen.TotalMinutes < 1) return "Az önce";
            if (gecen.TotalMinutes < 60) return (int)gecen.TotalMinutes + " dk önce";
            if (tarih.Date == simdi.Date) return "Bugün " + tarih.ToString("HH:mm", Turkce);
            if (tarih.Date == simdi.Date.AddDays(-1)) return "Dün " + tarih.ToString("HH:mm", Turkce);
            return tarih.ToString(tarih.Year == simdi.Year ? "d MMMM" : "d MMMM yyyy", Turkce);
        }

        /// <summary>Ekran okuyucu bu metni okur.</summary>
        public override string ToString()
        {
            return (Okundu ? "" : "Okunmamış: ") + Baslik + ", " + Metin + ", " + GoreliZaman(Tarih, DateTime.Now);
        }
    }

    /// <summary>
    /// Uygulama içi bildirimler. Okuma ve işaretleme yalnız oturumdaki kullanıcının kendi bildirimlerinde yapılabilir.
    /// </summary>
    public class BildirimIslemleri
    {
        /// <summary>Tüm bildirimler penceresinin sekmeleri.</summary>
        public const string SekmeTumu = "Tümü", SekmeOkunmamis = "Okunmamış", SekmeHasarlar = "Hasarlar",
                            SekmePoliceler = "Poliçeler", SekmeOdemeler = "Ödemeler";

        /// <summary>Bundan eski olaylar için bildirim yazılmaz.</summary>
        public const int GunSiniri = 30;

        private const string OkuSql = "BildirimId, Tur, Baslik, Metin, HedefSayfa, Okundu, Tarih FROM Bildirimler WHERE KullaniciId = @k";
        private const string SiraSql = " ORDER BY Tarih DESC, BildirimId DESC";

        protected readonly VeriTabani vt = new VeriTabani();

        // ---------------- Yazma ----------------

        /// <summary>Kullanıcıya bildirim ekler; aynı anahtar ikinci kez yazılmaz.</summary>
        public void Ekle(int kullaniciId, string tur, string baslik, string metin, string hedefSayfa, string anahtar)
        {
            Yaz(kullaniciId, tur, baslik, metin, hedefSayfa, anahtar, null);
        }

        /// <param name="tarih">Olayın zamanı; null ise şimdi.</param>
        private void Yaz(int kullaniciId, string tur, string baslik, string metin, string hedefSayfa, string anahtar, DateTime? tarih)
        {
            if (string.IsNullOrWhiteSpace(anahtar)) throw new ArgumentException("Bildirim anahtarı boş olamaz.", nameof(anahtar));
            try
            {
                vt.ExecuteNonQuery(@"
                    INSERT INTO Bildirimler (KullaniciId, Tur, Baslik, Metin, HedefSayfa, Anahtar, Tarih)
                    SELECT @k, @tur, LEFT(@baslik, 100), LEFT(@metin, 300), @hedef, @anahtar, ISNULL(@tarih, GETDATE())
                    WHERE  NOT EXISTS (SELECT 1 FROM Bildirimler WHERE KullaniciId = @k AND Anahtar = @anahtar)",
                    VeriTabani.Parametre("@k", kullaniciId),
                    VeriTabani.Parametre("@tur", tur),
                    VeriTabani.Parametre("@baslik", baslik ?? ""),
                    VeriTabani.Parametre("@metin", metin ?? ""),
                    VeriTabani.Parametre("@hedef", hedefSayfa),
                    VeriTabani.Parametre("@anahtar", anahtar),
                    new SqlParameter("@tarih", SqlDbType.DateTime) { Value = (object)tarih ?? DBNull.Value });
            }
            catch (SqlException ex)
            {
                // Aynı anda başka bir pencere yazdı: bildirim zaten var
                if (ex.Number != 2627 && ex.Number != 2601) throw;
            }
        }

        /// <summary>Bildirimi okundu yapar; başkasının bildirimine dokunmaz.</summary>
        public void OkunduYap(int kullaniciId, int bildirimId)
        {
            KendisiMi(kullaniciId);
            vt.ExecuteNonQuery("UPDATE Bildirimler SET Okundu = 1 WHERE BildirimId = @id AND KullaniciId = @k AND Okundu = 0",
                VeriTabani.Parametre("@id", bildirimId), VeriTabani.Parametre("@k", kullaniciId));
        }

        /// <summary>Kullanıcının bütün bildirimlerini okundu yapar.</summary>
        public void TumunuOkunduYap(int kullaniciId)
        {
            KendisiMi(kullaniciId);
            vt.ExecuteNonQuery("UPDATE Bildirimler SET Okundu = 1 WHERE KullaniciId = @k AND Okundu = 0",
                VeriTabani.Parametre("@k", kullaniciId));
        }

        // ---------------- Okuma ----------------

        public int OkunmamisSayisi(int kullaniciId)
        {
            KendisiMi(kullaniciId);
            return Convert.ToInt32(vt.ExecuteScalar("SELECT COUNT(*) FROM Bildirimler WHERE KullaniciId = @k AND Okundu = 0",
                VeriTabani.Parametre("@k", kullaniciId)));
        }

        /// <summary>En yeni bildirimler (zil paneli).</summary>
        public List<Bildirim> SonBildirimler(int kullaniciId, int adet)
        {
            KendisiMi(kullaniciId);
            return Cevir(vt.ExecuteQuery("SELECT TOP (@adet) " + OkuSql + SiraSql,
                VeriTabani.Parametre("@adet", Math.Max(0, adet)), VeriTabani.Parametre("@k", kullaniciId)));
        }

        /// <summary>Seçilen sekmedeki bildirimler, yeniden eskiye.</summary>
        public List<Bildirim> Tumu(int kullaniciId, string sekme)
        {
            KendisiMi(kullaniciId);
            string kosul;
            switch (sekme)
            {
                case SekmeTumu: kosul = ""; break;
                case SekmeOkunmamis: kosul = " AND Okundu = 0"; break;
                case SekmeHasarlar: kosul = " AND Tur IN (N'YeniHasar', N'HasarKarar')"; break;
                case SekmePoliceler: kosul = " AND Tur = N'PoliceBitis'"; break;
                case SekmeOdemeler: kosul = " AND Tur = N'Odeme'"; break;
                default: throw new ArgumentException("Bilinmeyen sekme: " + sekme, nameof(sekme));
            }
            return Cevir(vt.ExecuteQuery("SELECT " + OkuSql + kosul + SiraSql, VeriTabani.Parametre("@k", kullaniciId)));
        }

        private static List<Bildirim> Cevir(DataTable t)
        {
            return t.Rows.Cast<DataRow>().Select(r => new Bildirim
            {
                BildirimId = (int)r["BildirimId"],
                Tur = (string)r["Tur"],
                Baslik = (string)r["Baslik"],
                Metin = (string)r["Metin"],
                HedefSayfa = r["HedefSayfa"] as string,
                Okundu = (bool)r["Okundu"],
                Tarih = (DateTime)r["Tarih"]
            }).ToList();
        }

        /// <summary>Bildirimler kişiye özeldir: yönetici dahil kimse başkasınınkini okuyamaz, işaretleyemez.</summary>
        private static void KendisiMi(int kullaniciId)
        {
            if (Oturum.KullaniciId != kullaniciId)
                throw new UnauthorizedAccessException("Yalnız kendi bildirimlerinizi görebilirsiniz.");
        }

        // ---------------- Üretme ----------------

        // Bildirimin sahibi (k): rol ve müşteri bağı veritabanındaki son hâlinden okunur.
        // Poliçe acenteye düzenlediği için, müşteriye kendi kaydına ait olduğu için bildirilir.
        private const string IlgiliSql = @"
            JOIN   Musteriler m ON m.MusteriId = p.MusteriId
            JOIN   Kullanicilar k ON k.KullaniciId = @k AND k.Aktif = 1
                   AND ((k.Rol = N'Musteri' AND k.MusteriId = p.MusteriId)
                     OR (k.Rol IN (N'Acente', N'Yonetici') AND k.KullaniciId = p.KullaniciId)) ";

        private const string YazilmamisSql = " NOT EXISTS (SELECT 1 FROM Bildirimler b WHERE b.KullaniciId = @k AND b.Anahtar = x.Anahtar) ";

        private const string YeniHasarSql = @"
            SELECT * FROM (
                SELECT N'YeniHasar:' + CAST(h.HasarId AS NVARCHAR(12)) AS Anahtar, h.BildirimTarihi AS Tarih,
                       p.PoliceNo, m.Ad + N' ' + m.Soyad AS Musteri, h.BildirimKaynagi, h.TalepTutari
                FROM   Hasarlar h
                JOIN   Policeler p ON p.PoliceId = h.PoliceId
                JOIN   Musteriler m ON m.MusteriId = p.MusteriId
                JOIN   Kullanicilar k ON k.KullaniciId = @k AND k.Aktif = 1 AND k.Rol IN (N'HasarUzmani', N'Yonetici')
                WHERE  h.Durum = N'Beklemede' AND h.BildirimTarihi >= @sinir) x
            WHERE " + YazilmamisSql;

        // Hasarlar'da karar tarihi tutulmuyor: karar log kaydından, log yoksa bildirim tarihinden bulunur.
        private const string HasarKararSql = @"
            SELECT * FROM (
                SELECT N'HasarKarar:' + CAST(h.HasarId AS NVARCHAR(12)) AS Anahtar, ISNULL(karar.Tarih, h.BildirimTarihi) AS Tarih,
                       p.PoliceNo, m.Ad + N' ' + m.Soyad AS Musteri, h.Durum, h.TalepTutari, h.OnaylananTutar
                FROM   Hasarlar h
                JOIN   Policeler p ON p.PoliceId = h.PoliceId " + IlgiliSql + @"
                OUTER APPLY (SELECT MAX(l.Tarih) AS Tarih FROM Loglar l
                             WHERE  l.Tarih >= @sinir AND l.Islem = N'HasarKarar'
                               AND  l.Aciklama LIKE N'Hasar #' + CAST(h.HasarId AS NVARCHAR(12)) + N' %') karar
                WHERE  h.Durum IN (N'Onaylandi', N'Reddedildi')) x
            WHERE  x.Tarih >= @sinir AND " + YazilmamisSql;

        // Uygulama eşik günü kapalıysa bile bildirim kaçmaz: 25 gün kalmışsa 30 günlük eşik, 5 gün kalmışsa 7 günlük eşik yazılır.
        private const string PoliceBitisSql = @"
            SELECT * FROM (
                SELECT N'PoliceBitis:' + CAST(p.PoliceId AS NVARCHAR(12)) + N':' + CONVERT(NVARCHAR(8), p.BitisTarihi, 112) + N':'
                       + CASE WHEN g.Kalan <= 1 THEN N'1' WHEN g.Kalan <= 7 THEN N'7' ELSE N'30' END AS Anahtar,
                       p.PoliceNo, m.Ad + N' ' + m.Soyad AS Musteri, p.BitisTarihi, g.Kalan
                FROM   Policeler p " + IlgiliSql + @"
                CROSS APPLY (SELECT DATEDIFF(DAY, @bugun, p.BitisTarihi) AS Kalan) g
                WHERE  p.Durum = N'Aktif' AND g.Kalan BETWEEN 0 AND 30) x
            WHERE " + YazilmamisSql;

        /// <summary>
        /// Veritabanına bakıp kullanıcının eksik bildirimlerini yazar (son 30 gün): yeni hasar, hasar kararı,
        /// yaklaşan poliçe bitişi (30/7/1 gün) ve geciken taksit. Tekrar çağrılınca aynı bildirim yeniden yazılmaz.
        /// </summary>
        public void Uret(Kullanici k)
        {
            if (k == null) throw new ArgumentNullException(nameof(k));
            KendisiMi(k.KullaniciId);
            bool musteri = k.Rol == KullaniciRolu.Musteri;
            string hasarlar = musteri ? "Hasarlarım" : "Hasarlar";

            foreach (DataRow r in Bul(YeniHasarSql, k))
                Yaz(k.KullaniciId, "YeniHasar", "Yeni hasar bildirimi",
                    Kimlik(r, musteri) + " · " + ((string)r["BildirimKaynagi"] == "Telefon" ? "telefondan" : "masaüstünden")
                    + ", talep " + Tutar(r["TalepTutari"]),
                    hasarlar, (string)r["Anahtar"], (DateTime)r["Tarih"]);

            foreach (DataRow r in Bul(HasarKararSql, k))
            {
                bool onay = (string)r["Durum"] == Hasar.Onaylandi;
                Yaz(k.KullaniciId, "HasarKarar", onay ? "Hasar onaylandı" : "Hasar reddedildi",
                    Kimlik(r, musteri) + " · " + (onay && r["OnaylananTutar"] != DBNull.Value
                        ? Tutar(r["OnaylananTutar"]) : "talep " + Tutar(r["TalepTutari"])),
                    hasarlar, (string)r["Anahtar"], (DateTime)r["Tarih"]);
            }

            foreach (DataRow r in Bul(PoliceBitisSql, k))
            {
                int kalan = (int)r["Kalan"];
                Yaz(k.KullaniciId, "PoliceBitis", kalan == 0 ? "Poliçe bugün bitiyor" : "Poliçe bitişine " + kalan + " gün kaldı",
                    Kimlik(r, musteri) + " · " + ((DateTime)r["BitisTarihi"]).ToString("dd'.'MM'.'yyyy"),
                    musteri ? "Poliçelerim" : "Poliçeler", (string)r["Anahtar"], null);
            }

            GecikenTaksitler(k, musteri);
        }

        /// <summary>
        /// Geciken taksitler Ödemeler sayfasıyla aynı hesaptan gelir (prim düşünce fazla taksitler sayılmaz). Okunmamış eski
        /// bildirimin tutarı değiştiyse düzeltilir; taksit ödendiyse ya da artık yoksa bildirim silinir. Okunmuşlara dokunulmaz.
        /// </summary>
        private void GecikenTaksitler(Kullanici k, bool musteri)
        {
            Dictionary<string, string> yazili = vt.ExecuteQuery(
                "SELECT Anahtar, CASE WHEN Okundu = 1 THEN NULL ELSE Metin END AS Metin FROM Bildirimler WHERE KullaniciId = @k AND Tur = N'Odeme'",
                VeriTabani.Parametre("@k", k.KullaniciId)).Rows.Cast<DataRow>()
                .ToDictionary(r => (string)r["Anahtar"], r => r["Metin"] as string);   // okunmuşta null
            HashSet<string> geciken = new HashSet<string>();

            foreach (PoliceOdemeleri p in new OdemeIslemleri().IlgiliPoliceler(k.KullaniciId))
                foreach (Odeme o in p.Taksitler.Where(t => t.Durum == Odeme.Gecikmis))
                {
                    DateTime vade = o.VadeTarihi.Value;
                    string anahtar = "Odeme:" + p.PoliceId + ":" + o.TaksitNo + ":" + vade.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
                    string metin = (musteri ? p.PoliceNo : p.PoliceNo + " · " + p.Musteri) + " · " + o.Tutar + ", " + o.TaksitNo
                        + ". taksit, vade " + vade.ToString("dd'.'MM'.'yyyy");
                    geciken.Add(anahtar);

                    string eski;
                    if (!yazili.TryGetValue(anahtar, out eski))
                    {
                        if (vade >= DateTime.Today.AddDays(-GunSiniri))
                            Yaz(k.KullaniciId, "Odeme", "Taksit ödemesi gecikti", metin, musteri ? "Ödemelerim" : "Ödemeler", anahtar, null);
                    }
                    else if (eski != null && eski != metin)
                        vt.ExecuteNonQuery("UPDATE Bildirimler SET Metin = LEFT(@metin, 300) WHERE KullaniciId = @k AND Anahtar = @a AND Okundu = 0",
                            VeriTabani.Parametre("@metin", metin), VeriTabani.Parametre("@k", k.KullaniciId), VeriTabani.Parametre("@a", anahtar));
                }

            foreach (string anahtar in yazili.Where(y => y.Value != null && !geciken.Contains(y.Key)).Select(y => y.Key))
                vt.ExecuteNonQuery("DELETE FROM Bildirimler WHERE KullaniciId = @k AND Anahtar = @a AND Okundu = 0",
                    VeriTabani.Parametre("@k", k.KullaniciId), VeriTabani.Parametre("@a", anahtar));
        }

        private IEnumerable<DataRow> Bul(string sql, Kullanici k)
        {
            return vt.ExecuteQuery(sql,
                VeriTabani.Parametre("@k", k.KullaniciId),
                VeriTabani.Parametre("@bugun", DateTime.Today),
                VeriTabani.Parametre("@sinir", DateTime.Today.AddDays(-GunSiniri))).Rows.Cast<DataRow>();
        }

        /// <summary>"KSK-2026-0001 · Ahmet Yılmaz"; müşterinin kendisine adı yazılmaz.</summary>
        private static string Kimlik(DataRow r, bool musteri)
        {
            return musteri ? (string)r["PoliceNo"] : r["PoliceNo"] + " · " + r["Musteri"];
        }

        private static string Tutar(object deger) { return new Prim(Convert.ToDecimal(deger)).ToString(); }
    }
}
