using System;
using System.Collections.Generic;

namespace SigortaPoliceYonetimi.Models
{
    /// <summary>
    /// Zorunlu trafik sigortası. Prim araç türüne göre belirlenen taban primdir.
    /// </summary>
    public class TrafikPolice : Police
    {
        /// <summary>Araç türüne göre taban prim tablosu.</summary>
        public static readonly IReadOnlyDictionary<string, decimal> TabanPrimler = new Dictionary<string, decimal>
        {
            { "Otomobil",   4500m },
            { "Kamyonet",   6000m },
            { "Motosiklet", 2500m },
            { "Kamyon",     9000m }
        };

        public const decimal VarsayilanTeminat = 300000m;

        public string Plaka { get; private set; }
        public string AracTuru { get; private set; }

        public override string Tur
        {
            get { return "Trafik"; }
        }

        public TrafikPolice(string policeNo, int musteriId, DateTime baslangic, DateTime bitis,
                            string plaka, string aracTuru, decimal teminatTutari)
            : base(policeNo, musteriId, baslangic, bitis, teminatTutari)
        {
            Plaka = KaskoPolice.PlakaKontrol(plaka);

            if (string.IsNullOrWhiteSpace(aracTuru) || !TabanPrimler.ContainsKey(aracTuru))
                throw new ArgumentException("Geçersiz araç türü. (Otomobil, Kamyonet, Motosiklet, Kamyon)", nameof(aracTuru));

            AracTuru = aracTuru;
        }

        /// <summary>Teminat belirtilmezse yasal varsayılan teminat kullanılır (aşırı yüklenmiş kurucu).</summary>
        public TrafikPolice(string policeNo, int musteriId, DateTime baslangic, DateTime bitis,
                            string plaka, string aracTuru)
            : this(policeNo, musteriId, baslangic, bitis, plaka, aracTuru, VarsayilanTeminat)
        {
        }

        /// <summary>Araç türünün taban primi.</summary>
        public override Prim PrimHesapla()
        {
            return new Prim(TabanPrimler[AracTuru]);
        }

        public override string BilgiYaz()
        {
            return base.BilgiYaz() + string.Format(" | {0}, {1}", Plaka, AracTuru);
        }
    }
}
