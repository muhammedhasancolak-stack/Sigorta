using System;

namespace SigortaPoliceYonetimi.Models
{
    /// <summary>
    /// Konut poliçesi. Prim; metrekare, deprem bölgesi ve bina yaşına göre hesaplanır.
    /// </summary>
    public class KonutPolice : Police
    {
        public const decimal MetrekareBirimFiyat = 12m;
        public const decimal EskiBinaEkOrani = 0.15m;     // 20 yaş ve üzeri bina
        public const int EskiBinaYasi = 20;
        public const decimal MuafiyetOrani = 0.02m;       // teminatın %2'si altındaki hasarlar karşılanmaz

        /// <summary>Deprem bölgesi katsayıları (1. bölge en riskli).</summary>
        private static readonly decimal[] DepremKatsayilari = { 0m, 1.50m, 1.35m, 1.20m, 1.10m, 1.00m };

        public string KonutAdresi { get; private set; }
        public int Metrekare { get; private set; }
        public int DepremBolgesi { get; private set; }
        public int BinaYasi { get; private set; }

        public override string Tur
        {
            get { return "Konut"; }
        }

        public KonutPolice(string policeNo, int musteriId, DateTime baslangic, DateTime bitis, decimal teminatTutari,
                           string konutAdresi, int metrekare, int depremBolgesi, int binaYasi)
            : base(policeNo, musteriId, baslangic, bitis, teminatTutari)
        {
            if (string.IsNullOrWhiteSpace(konutAdresi))
                throw new ArgumentException("Konut adresi girilmelidir.", nameof(konutAdresi));
            if (metrekare < 10 || metrekare > 10000)
                throw new ArgumentException("Metrekare 10 ile 10.000 arasında olmalıdır.", nameof(metrekare));
            if (depremBolgesi < 1 || depremBolgesi > 5)
                throw new ArgumentException("Deprem bölgesi 1-5 arasında olmalıdır.", nameof(depremBolgesi));
            if (binaYasi < 0 || binaYasi > 200)
                throw new ArgumentException("Bina yaşı 0-200 arasında olmalıdır.", nameof(binaYasi));

            KonutAdresi = konutAdresi.Trim();
            Metrekare = metrekare;
            DepremBolgesi = depremBolgesi;
            BinaYasi = binaYasi;
        }

        public decimal DepremKatsayisi
        {
            get { return DepremKatsayilari[DepremBolgesi]; }
        }

        /// <summary>m² × 12 TL × deprem katsayısı; bina 20 yaş ve üzeriyse %15 ek.</summary>
        public override decimal PrimHesapla()
        {
            decimal prim = Metrekare * MetrekareBirimFiyat * DepremKatsayisi;
            if (BinaYasi >= EskiBinaYasi)
                prim *= 1 + EskiBinaEkOrani;
            return Math.Round(prim, 2);
        }

        /// <summary>Konutta muafiyet vardır: teminatın %2'sinin altındaki küçük hasarlar karşılanmaz.</summary>
        public override bool HasarKarsilanirMi(decimal hasarTutari)
        {
            return base.HasarKarsilanirMi(hasarTutari) && hasarTutari >= TeminatTutari * MuafiyetOrani;
        }

        public override string BilgiYaz()
        {
            return base.BilgiYaz() + string.Format(" | {0} m², {1}. deprem bölgesi, bina {2} yaşında",
                Metrekare, DepremBolgesi, BinaYasi);
        }
    }
}
