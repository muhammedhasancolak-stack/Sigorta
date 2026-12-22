using System;
using System.Collections.Generic;

namespace SigortaPoliceYonetimi.Models
{
    /// <summary>
    /// Bir poliçe taksiti: planlanan tutar ve vade ile (alındıysa) ödemesi. Taksite bağlanmamış kalan borç da
    /// taksit numarası 0 olan "Plansız" bir satır olarak bu sınıfla gösterilir.
    /// </summary>
    public class Odeme
    {
        public const int EnCokTaksit = 12;
        public const string Odendi = "Ödendi", Gecikmis = "Gecikmiş", Bekliyor = "Bekliyor";

        /// <summary>Veritabanındaki ödeme türü kodları.</summary>
        public static readonly string[] Turler = { "Nakit", "KrediKarti", "Havale" };

        /// <summary>1–12; plansız borçta 0.</summary>
        public int TaksitNo { get; private set; }
        /// <summary>Planı olmayan ödemelerde ve plansız borçta boştur.</summary>
        public DateTime? VadeTarihi { get; private set; }
        public Prim Tutar { get; private set; }
        /// <summary>Alınan para; ödenmemiş taksitte sıfır.</summary>
        public Prim Odenen { get; private set; }
        public DateTime? OdemeTarihi { get; private set; }
        public string OdemeTuru { get; private set; }

        public bool Plansiz { get { return TaksitNo == 0; } }
        public bool OdendiMi { get { return OdemeTarihi.HasValue; } }

        /// <summary>Taksite bağlanmamış kalan borç.</summary>
        public Odeme(Prim kalanBorc)
        {
            Tutar = TutarKontrol(kalanBorc);
            Odenen = Prim.Sifir;
        }

        /// <summary>Ödenmemiş, vadesi belli taksit.</summary>
        public Odeme(int taksitNo, DateTime vade, Prim tutar) : this(tutar)
        {
            TaksitNo = NoKontrol(taksitNo);
            VadeTarihi = vade.Date;
        }

        /// <summary>Ödenmiş taksit; planı yoksa vade boş verilir.</summary>
        public Odeme(int taksitNo, DateTime? vade, Prim odenen, DateTime odemeTarihi, string tur) : this(odenen)
        {
            TaksitNo = NoKontrol(taksitNo);
            if (odemeTarihi.Date > DateTime.Today)
                throw new ArgumentException("Ödeme tarihi bugünden sonra olamaz.", "tarih");
            if (Array.IndexOf(Turler, tur) < 0)
                throw new ArgumentException("Ödeme türünü seçin.", "tur");
            VadeTarihi = vade.HasValue ? vade.Value.Date : (DateTime?)null;
            Odenen = odenen;
            OdemeTarihi = odemeTarihi.Date;
            OdemeTuru = tur;
        }

        private static Prim TutarKontrol(Prim tutar)
        {
            if (tutar == null || tutar <= Prim.Sifir)
                throw new ArgumentException("Tutar sıfırdan büyük olmalıdır.", "tutar");
            return tutar;
        }

        private static int NoKontrol(int no)
        {
            if (no < 1 || no > EnCokTaksit)
                throw new ArgumentException("Taksit numarası 1 ile " + EnCokTaksit + " arasında olmalıdır.", "taksitNo");
            return no;
        }

        /// <summary>Vadesi bugünden önce olup ödenmemiş taksit gecikmiştir; vade günü henüz gecikme sayılmaz.</summary>
        public string Durum
        {
            get { return OdendiMi ? Odendi : GecikmeGunu > 0 ? Gecikmis : Bekliyor; }
        }

        /// <summary>Ödenmemiş taksitte vadeden bu yana geçen gün; gecikme yoksa 0.</summary>
        public int GecikmeGunu
        {
            get { return OdendiMi || !VadeTarihi.HasValue ? 0 : Math.Max(0, (DateTime.Today - VadeTarihi.Value).Days); }
        }

        /// <summary>Ödeme türü kodunun ekranda görünen adı ("KrediKarti" → "Kredi kartı").</summary>
        public static string TurAdi(string kod)
        {
            return kod == "KrediKarti" ? "Kredi kartı" : kod == "Havale" ? "Havale / EFT" : kod ?? "";
        }
    }

    /// <summary>Bir poliçenin primi, ödenenleri ve taksitleri. Kalan borç her zaman prim eksi alınan ödemelerdir.</summary>
    public class PoliceOdemeleri
    {
        private readonly List<Odeme> taksitler = new List<Odeme>();

        public int PoliceId { get; private set; }
        public string PoliceNo { get; private set; }
        public string Musteri { get; private set; }
        public DateTime Baslangic { get; private set; }
        public bool Iptal { get; private set; }
        public Prim PrimTutari { get; private set; }

        /// <summary>Taksit numarası sırasıyla; plansız borç sondadır.</summary>
        public IList<Odeme> Taksitler { get { return taksitler.AsReadOnly(); } }

        /// <param name="odenmisler">Alınan ödemeler.</param>
        /// <param name="planlananlar">Ödenmemiş plan taksitleri.</param>
        public PoliceOdemeleri(int policeId, string policeNo, string musteri, DateTime baslangic, bool iptal, Prim prim,
            IEnumerable<Odeme> odenmisler, IEnumerable<Odeme> planlananlar)
        {
            if (string.IsNullOrWhiteSpace(policeNo)) throw new ArgumentException("Poliçe numarası boş olamaz.", nameof(policeNo));
            if (prim == null) throw new ArgumentException("Prim boş olamaz.", nameof(prim));
            PoliceId = policeId;
            PoliceNo = policeNo;
            Musteri = musteri;
            Baslangic = baslangic.Date;
            Iptal = iptal;
            PrimTutari = prim;
            taksitler.AddRange(odenmisler);

            // Plan yapıldıktan sonra prim değişmiş olabilir: fazlalık son taksitlerden düşülür, eksik kalan plansız borç olur
            Prim kalan = Kalan;
            List<Odeme> sirali = new List<Odeme>(planlananlar);
            sirali.Sort((a, b) => a.TaksitNo.CompareTo(b.TaksitNo));
            foreach (Odeme o in sirali)
            {
                if (kalan == Prim.Sifir) break;
                Prim tutar = o.Tutar > kalan ? kalan : o.Tutar;
                taksitler.Add(new Odeme(o.TaksitNo, o.VadeTarihi.Value, tutar));
                kalan = kalan - tutar;
            }
            taksitler.Sort((a, b) => a.TaksitNo.CompareTo(b.TaksitNo));
            if (kalan > Prim.Sifir) taksitler.Add(new Odeme(kalan));
        }

        public Prim Odenen
        {
            get
            {
                Prim toplam = Prim.Sifir;
                foreach (Odeme o in taksitler) toplam = toplam + o.Odenen;
                return toplam;
            }
        }

        /// <summary>Kalan borç; iptal edilmiş poliçede sıfırdır.</summary>
        public Prim Kalan
        {
            get { return Iptal || Odenen >= PrimTutari ? Prim.Sifir : PrimTutari - Odenen; }
        }

        public int OdenmisSayisi { get { return taksitler.FindAll(o => o.OdendiMi).Count; } }

        /// <summary>Ödenmemiş plan taksiti sayısı (plansız borç hariç).</summary>
        public int BekleyenPlanSayisi { get { return taksitler.FindAll(o => !o.OdendiMi && !o.Plansiz).Count; } }

        /// <summary>Kalan borç en çok kaç taksite bölünebilir.</summary>
        public int EnCokYeniTaksit { get { return Odeme.EnCokTaksit - OdenmisSayisi; } }

        /// <summary>Kullanılmayan en küçük taksit numarası; 12 numara da doluysa 0.</summary>
        public int BosTaksitNo
        {
            get
            {
                for (int no = 1; no <= Odeme.EnCokTaksit; no++)
                    if (!taksitler.Exists(o => o.TaksitNo == no)) return no;
                return 0;
            }
        }

        /// <summary>"2/6"; poliçede plansız borç varken toplam belli olmadığı için yalnız "2", plansız satırda "Plansız".</summary>
        public string TaksitYazisi(Odeme o)
        {
            if (o.Plansiz) return "Plansız";
            Odeme son = taksitler[taksitler.Count - 1];
            return son.Plansiz ? o.TaksitNo.ToString() : o.TaksitNo + "/" + son.TaksitNo;
        }

        /// <summary>
        /// Kalan borcu aylık eşit taksitlere böler; kuruş farkı son taksittedir. Ödenmiş taksitlerin numaraları korunur.
        /// Yalnız hesaplar, kaydetmez (pencere ön izlemesi ve kayıt aynı hesabı kullanır).
        /// </summary>
        public List<Odeme> PlanHesapla(int taksitSayisi, DateTime ilkVade)
        {
            if (Iptal) throw new InvalidOperationException("İptal edilmiş poliçe için taksit planı yapılamaz.");
            if (Kalan == Prim.Sifir) throw new InvalidOperationException("Bu poliçenin kalan borcu yok; taksit planı gerekmez.");
            if (EnCokYeniTaksit < 1)
                throw new InvalidOperationException("Bu poliçede " + Odeme.EnCokTaksit + " ödeme kayıtlı; yeni taksit eklenemez.");
            if (taksitSayisi < 1 || taksitSayisi > EnCokYeniTaksit)
                throw new ArgumentException("Taksit sayısı 1 ile " + EnCokYeniTaksit + " arasında olmalıdır.", nameof(taksitSayisi));
            if (ilkVade.Date < Baslangic)
                throw new ArgumentException("İlk vade poliçe başlangıcından önce olamaz.", nameof(ilkVade));
            DateTime enGec = (Baslangic > DateTime.Today ? Baslangic : DateTime.Today).AddYears(1);
            if (ilkVade.Date > enGec)
                throw new ArgumentException("İlk vade en geç " + enGec.ToString("dd.MM.yyyy") + " olabilir.", nameof(ilkVade));

            decimal pay = Math.Floor(Kalan.Tutar * 100m / taksitSayisi) / 100m;
            if (pay <= 0m) throw new ArgumentException("Kalan borç bu kadar taksite bölünemez.", nameof(taksitSayisi));

            List<Odeme> plan = new List<Odeme>();
            for (int no = 1; plan.Count < taksitSayisi; no++)
            {
                if (taksitler.Exists(o => o.OdendiMi && o.TaksitNo == no)) continue;
                int sira = plan.Count;
                decimal tutar = sira == taksitSayisi - 1 ? Kalan.Tutar - pay * sira : pay;
                plan.Add(new Odeme(no, ilkVade.Date.AddMonths(sira), new Prim(tutar)));
            }
            return plan;
        }
    }

    /// <summary>Ödemeler sayfasının üstündeki sayılar.</summary>
    public class OdemeOzeti
    {
        public Prim BuAyTahsilEdilen { get; internal set; } = Prim.Sifir;
        public Prim Bekleyen { get; internal set; } = Prim.Sifir;
        public Prim Geciken { get; internal set; } = Prim.Sifir;
        public int BuAyAdet { get; internal set; }
        public int BekleyenAdet { get; internal set; }
        public int GecikenAdet { get; internal set; }
    }
}
