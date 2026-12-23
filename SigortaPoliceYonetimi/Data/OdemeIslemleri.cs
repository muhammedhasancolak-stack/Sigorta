using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>
    /// Taksit planı (TaksitPlani) ve alınan ödemeler (Odemeler). Bütün listeler ve sayılar aynı sorgudan gelir;
    /// durum ve kalan borç kuralları <see cref="Odeme"/> ve <see cref="PoliceOdemeleri"/> sınıflarındadır.
    /// </summary>
    public class OdemeIslemleri
    {
        /// <summary>Listede "Durum" dışında seçilebilen süzgeç: taksite bağlanmamış borçlar.</summary>
        public const string Plansiz = "Plansız";

        private const string PoliceYok = "Poliçe bulunamadı; başka bir kullanıcı silmiş olabilir. Listeyi yenileyin.";

        private const string OkuSql = @"
            SELECT p.PoliceId, p.PoliceNo, p.PrimTutari, p.BaslangicTarihi, p.Durum, m.Ad + N' ' + m.Soyad AS Musteri,
                   t.TaksitNo, t.VadeTarihi, t.PlanTutari, t.Odenen, t.OdemeTarihi, t.OdemeTuru
            FROM   Policeler p
            JOIN   Musteriler m ON m.MusteriId = p.MusteriId
            LEFT JOIN (SELECT ISNULL(o.PoliceId, tp.PoliceId) AS PoliceId, ISNULL(o.TaksitNo, tp.TaksitNo) AS TaksitNo,
                              tp.VadeTarihi, tp.Tutar AS PlanTutari, o.Tutar AS Odenen, o.OdemeTarihi, o.OdemeTuru
                       FROM   TaksitPlani tp
                       FULL JOIN Odemeler o ON o.PoliceId = tp.PoliceId AND o.TaksitNo = tp.TaksitNo) t ON t.PoliceId = p.PoliceId ";

        protected readonly VeriTabani vt = new VeriTabani();

        private static List<PoliceOdemeleri> Cevir(DataTable t)
        {
            List<PoliceOdemeleri> liste = new List<PoliceOdemeleri>();
            foreach (IGrouping<int, DataRow> g in t.Rows.Cast<DataRow>().GroupBy(r => (int)r["PoliceId"]))
            {
                DataRow p = g.First();
                List<Odeme> odenmis = new List<Odeme>(), planli = new List<Odeme>();
                foreach (DataRow r in g)
                {
                    if (r["TaksitNo"] == DBNull.Value) continue;   // ne planı ne ödemesi var
                    int no = (int)r["TaksitNo"];
                    DateTime? vade = r["VadeTarihi"] == DBNull.Value ? (DateTime?)null : (DateTime)r["VadeTarihi"];
                    if (r["Odenen"] != DBNull.Value)
                        odenmis.Add(new Odeme(no, vade, new Prim((decimal)r["Odenen"]), (DateTime)r["OdemeTarihi"], (string)r["OdemeTuru"]));
                    else
                        planli.Add(new Odeme(no, vade.Value, new Prim((decimal)r["PlanTutari"])));
                }
                liste.Add(new PoliceOdemeleri(g.Key, (string)p["PoliceNo"], (string)p["Musteri"], (DateTime)p["BaslangicTarihi"],
                    (string)p["Durum"] == "Iptal", new Prim((decimal)p["PrimTutari"]), odenmis, planli));
            }
            return liste;
        }

        // ---------------- Okuma ----------------

        /// <summary>
        /// Taksitler ve plansız borçlar: önce gecikenler, sonra bekleyenler (vadeye göre), sonda ödenenler (yeniden eskiye).
        /// Gizli sütunlar: TaksitId (satırın benzersiz kimliği), PoliceKimlik, TaksitNo (plansızda 0), Kalan (poliçenin borcu),
        /// Ödeme Tarihi, Ödeme Türü.
        /// </summary>
        /// <param name="durum">Ödendi, Gecikmiş, Bekliyor ya da Plansız; boşsa hepsi.</param>
        /// <param name="arama">Poliçe no, müşteri, plaka ya da TC'nin 11 hanesi.</param>
        public DataTable Listele(string durum, string arama)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            List<PoliceOdemeleri> policeler = Cevir(vt.ExecuteQuery(OkuSql + @"
                WHERE  @arama = N''
                   OR  p.PoliceNo LIKE N'%' + @arama + N'%'
                   OR  m.Ad + N' ' + m.Soyad LIKE N'%' + @arama + N'%'
                   OR  m.TcKimlikNo = @tam
                   OR  REPLACE(p.Plaka, N' ', N'') LIKE N'%' + @plaka + N'%'",
                VeriTabani.Parametre("@arama", VeriTabani.LikeKacis(arama)),
                VeriTabani.Parametre("@tam", (arama ?? "").Trim()),
                VeriTabani.Parametre("@plaka", VeriTabani.LikeKacis(KaskoPolice.PlakaSade(arama)))));

            DataTable t = new DataTable();
            t.Columns.Add("TaksitId", typeof(int));
            t.Columns.Add("PoliceKimlik", typeof(int));
            t.Columns.Add("TaksitNo", typeof(int));
            t.Columns.Add("Kalan", typeof(decimal));
            t.Columns.Add("Poliçe No");
            t.Columns.Add("Müşteri");
            OrtakSutunlar(t);

            foreach (Satir s in Sirala(policeler))
            {
                Odeme o = s.Taksit;
                if (!string.IsNullOrEmpty(durum) && (durum == Plansiz ? !o.Plansiz : o.Durum != durum)) continue;
                DataRow r = t.NewRow();
                r["TaksitId"] = s.Police.PoliceId * 100 + o.TaksitNo;
                r["PoliceKimlik"] = s.Police.PoliceId;
                r["TaksitNo"] = o.TaksitNo;
                r["Kalan"] = s.Police.Kalan.Tutar;
                r["Poliçe No"] = s.Police.PoliceNo;
                r["Müşteri"] = s.Police.Musteri;
                OrtakDoldur(r, s);
                t.Rows.Add(r);
            }
            return t;
        }

        /// <summary>
        /// Müşterinin kendi taksitleri (müşteri paneli). Müşteri oturumunda yalnız kendi kayıtları istenebilir.
        /// Sütunlar: Poliçe No, Taksit, Vade, Tutar, Ödenen, Durum, Gecikme (gün), Ödeme Tarihi, Ödeme Türü.
        /// </summary>
        public DataTable MusteriOdemeleri(int musteriId)
        {
            if (Oturum.MusteriMi && Oturum.Aktif.MusteriId != musteriId)
                throw new UnauthorizedAccessException("Yalnızca kendi ödemelerinizi görebilirsiniz.");

            DataTable t = new DataTable();
            t.Columns.Add("Poliçe No");
            OrtakSutunlar(t);
            foreach (Satir s in Sirala(Cevir(vt.ExecuteQuery(OkuSql + "WHERE p.MusteriId = @id", VeriTabani.Parametre("@id", musteriId)))))
            {
                DataRow r = t.NewRow();
                r["Poliçe No"] = s.Police.PoliceNo;
                OrtakDoldur(r, s);
                t.Rows.Add(r);
            }
            return t;
        }

        /// <summary>
        /// Kullanıcının bildirim alacağı poliçeler: acente ve yöneticide kendi düzenledikleri, müşteride kendi poliçeleri.
        /// Rol ve müşteri bağı veritabanındaki son hâlinden okunur. Yalnız bildirim üretimi kullanır.
        /// </summary>
        internal List<PoliceOdemeleri> IlgiliPoliceler(int kullaniciId)
        {
            return Cevir(vt.ExecuteQuery(OkuSql + @"
                JOIN   Kullanicilar k ON k.KullaniciId = @k AND k.Aktif = 1
                       AND ((k.Rol = N'Musteri' AND k.MusteriId = p.MusteriId)
                         OR (k.Rol IN (N'Acente', N'Yonetici') AND k.KullaniciId = p.KullaniciId))",
                VeriTabani.Parametre("@k", kullaniciId)));
        }

        /// <summary>Poliçenin prim, kalan borç ve taksit bilgileri.</summary>
        public PoliceOdemeleri PoliceDurumu(int policeId)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            return Tek(vt.ExecuteQuery(OkuSql + "WHERE p.PoliceId = @id", VeriTabani.Parametre("@id", policeId)));
        }

        /// <summary>Poliçenin taksitleri (numara sırasıyla; plansız borç sonda).</summary>
        public List<Odeme> Taksitler(int policeId)
        {
            return new List<Odeme>(PoliceDurumu(policeId).Taksitler);
        }

        /// <summary>Bu ay alınan ödemeler, vadesi gelmemiş (plansız dahil) ve gecikmiş borçlar.</summary>
        public OdemeOzeti Ozet()
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            OdemeOzeti ozet = new OdemeOzeti();
            DateTime bugun = DateTime.Today;
            foreach (Odeme o in Cevir(vt.ExecuteQuery(OkuSql)).SelectMany(p => p.Taksitler))
            {
                if (o.Durum == Odeme.Gecikmis) { ozet.Geciken += o.Tutar; ozet.GecikenAdet++; }
                else if (o.Durum == Odeme.Bekliyor) { ozet.Bekleyen += o.Tutar; ozet.BekleyenAdet++; }
                else if (o.OdemeTarihi.Value.Year == bugun.Year && o.OdemeTarihi.Value.Month == bugun.Month)
                {
                    ozet.BuAyTahsilEdilen += o.Odenen;
                    ozet.BuAyAdet++;
                }
            }
            return ozet;
        }

        private sealed class Satir { public PoliceOdemeleri Police; public Odeme Taksit; }

        private static IEnumerable<Satir> Sirala(IEnumerable<PoliceOdemeleri> policeler)
        {
            return policeler.SelectMany(p => p.Taksitler, (p, o) => new Satir { Police = p, Taksit = o })
                .OrderBy(s => s.Taksit.Durum == Odeme.Gecikmis ? 0 : s.Taksit.Durum == Odeme.Bekliyor ? 1 : 2)
                .ThenBy(s => s.Taksit.OdendiMi ? DateTime.MaxValue - s.Taksit.OdemeTarihi.Value
                                               : (s.Taksit.VadeTarihi ?? DateTime.MinValue) - DateTime.MinValue)
                .ThenBy(s => s.Police.PoliceNo).ThenBy(s => s.Taksit.TaksitNo);
        }

        private static void OrtakSutunlar(DataTable t)
        {
            t.Columns.Add("Taksit");
            t.Columns.Add("Vade", typeof(DateTime));
            t.Columns.Add("Tutar", typeof(decimal));
            t.Columns.Add("Ödenen", typeof(decimal));
            t.Columns.Add("Durum");
            t.Columns.Add("Gecikme", typeof(int));
            t.Columns.Add("Ödeme Tarihi", typeof(DateTime));
            t.Columns.Add("Ödeme Türü");
        }

        private static void OrtakDoldur(DataRow r, Satir s)
        {
            Odeme o = s.Taksit;
            r["Taksit"] = s.Police.TaksitYazisi(o);
            r["Vade"] = (object)o.VadeTarihi ?? DBNull.Value;
            r["Tutar"] = o.Tutar.Tutar;
            r["Ödenen"] = o.Odenen.Tutar;
            r["Durum"] = o.Durum;
            r["Gecikme"] = o.GecikmeGunu > 0 ? (object)o.GecikmeGunu : DBNull.Value;
            r["Ödeme Tarihi"] = (object)o.OdemeTarihi ?? DBNull.Value;
            r["Ödeme Türü"] = o.OdendiMi ? (object)Odeme.TurAdi(o.OdemeTuru) : DBNull.Value;
        }

        private static PoliceOdemeleri Tek(DataTable t)
        {
            List<PoliceOdemeleri> liste = Cevir(t);
            if (liste.Count == 0) throw new InvalidOperationException(PoliceYok);
            return liste[0];
        }

        /// <summary>Poliçeyi işlem boyunca kilitleyip okur; aynı poliçeye aynı anda iki ödeme ya da plan yazılamaz.</summary>
        private static PoliceOdemeleri KilitleyipOku(IslemBaglami b, int policeId)
        {
            b.ExecuteScalar("SELECT PoliceId FROM Policeler WITH (UPDLOCK, HOLDLOCK) WHERE PoliceId = @id", VeriTabani.Parametre("@id", policeId));
            return Tek(b.ExecuteQuery(OkuSql + "WHERE p.PoliceId = @id", VeriTabani.Parametre("@id", policeId)));
        }

        // ---------------- Yazma ----------------

        /// <summary>
        /// Kalan borcu aylık taksitlere böler. Ödenmiş taksitler olduğu gibi kalır; ödenmemiş eski taksitlerin yerini yeni plan alır.
        /// </summary>
        public void PlanOlustur(int policeId, int taksitSayisi, DateTime ilkVade)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente);

            vt.IslemIcinde(b =>
            {
                PoliceOdemeleri p = KilitleyipOku(b, policeId);
                List<Odeme> plan = p.PlanHesapla(taksitSayisi, ilkVade);

                b.ExecuteNonQuery(@"DELETE t FROM TaksitPlani t WHERE t.PoliceId = @id
                    AND NOT EXISTS (SELECT 1 FROM Odemeler o WHERE o.PoliceId = t.PoliceId AND o.TaksitNo = t.TaksitNo)",
                    VeriTabani.Parametre("@id", policeId));
                foreach (Odeme o in plan)
                    b.ExecuteNonQuery("INSERT INTO TaksitPlani (PoliceId, TaksitNo, VadeTarihi, Tutar) VALUES (@id, @no, @vade, @tutar)",
                        VeriTabani.Parametre("@id", policeId), VeriTabani.Parametre("@no", o.TaksitNo),
                        VeriTabani.Parametre("@vade", o.VadeTarihi.Value), VeriTabani.Parametre("@tutar", o.Tutar.Tutar));

                b.Logla("TaksitPlani", p.PoliceNo + ": kalan " + p.Kalan + " için " + plan.Count + " taksitlik plan yapıldı, ilk vade "
                    + ilkVade.ToString("dd.MM.yyyy") + ".");
            });
        }

        /// <summary>
        /// Taksitin ödemesini kaydeder. Taksit tam ödenir; plansız borçta <paramref name="taksitNo"/> 0'dır ve borcun tamamı ödenir.
        /// Toplam ödeme primi aşamaz, ödeme tarihi ileri olamaz.
        /// </summary>
        public void OdemeAl(int policeId, int taksitNo, decimal tutar, DateTime tarih, string tur)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente);
            Prim alinan = new Prim(tutar);

            vt.IslemIcinde(b =>
            {
                PoliceOdemeleri p = KilitleyipOku(b, policeId);
                if (p.Iptal) throw new InvalidOperationException("İptal edilmiş poliçe için ödeme alınamaz.");
                if (p.Taksitler.Any(o => o.OdendiMi && o.TaksitNo == taksitNo))
                    throw new InvalidOperationException("Bu taksit daha önce ödenmiş. Listeyi yenileyin.");
                if (p.Kalan == Prim.Sifir) throw new InvalidOperationException("Bu poliçenin kalan borcu yok.");
                if (alinan > p.Kalan)
                    throw new ArgumentException("Ödeme, poliçenin kalan borcunu (" + p.Kalan + ") aşamaz.", nameof(tutar));

                int bosNo = p.BosTaksitNo;
                Odeme taksit = p.Taksitler.FirstOrDefault(o => !o.OdendiMi && (o.TaksitNo == taksitNo || (o.Plansiz && taksitNo == bosNo)));
                if (taksit == null)
                    throw new InvalidOperationException("Taksit bulunamadı; plan değişmiş olabilir. Listeyi yenileyin.");
                if (alinan != taksit.Tutar)
                    throw new ArgumentException("Taksit tam ödenmelidir: " + taksit.Tutar + ".", nameof(tutar));
                if (taksit.Plansiz && bosNo == 0)
                    throw new InvalidOperationException("Bu poliçedeki " + Odeme.EnCokTaksit + " taksit numarası dolu. Önce taksit planını yenileyin.");

                if (tarih.Date > DateTime.Today)
                    throw new ArgumentException("Ödeme tarihi bugünden sonra olamaz.", nameof(tarih));
                // Ödeme türünü kurucu denetler
                Odeme odeme = new Odeme(taksit.Plansiz ? bosNo : taksit.TaksitNo, taksit.VadeTarihi, alinan, tarih, tur);
                b.ExecuteNonQuery("INSERT INTO Odemeler (PoliceId, Tutar, OdemeTarihi, TaksitNo, OdemeTuru) VALUES (@id, @tutar, @tarih, @no, @tur)",
                    VeriTabani.Parametre("@id", policeId), VeriTabani.Parametre("@tutar", odeme.Odenen.Tutar),
                    VeriTabani.Parametre("@tarih", odeme.OdemeTarihi.Value), VeriTabani.Parametre("@no", odeme.TaksitNo),
                    VeriTabani.Parametre("@tur", odeme.OdemeTuru));
                b.Logla("OdemeAl", p.PoliceNo + ", " + (taksit.Plansiz ? "plansız borç" : p.TaksitYazisi(taksit) + " taksit") + ": "
                    + odeme.Odenen + " alındı (" + Odeme.TurAdi(tur) + ", " + tarih.ToString("dd.MM.yyyy") + ").");
            });
        }
    }
}
