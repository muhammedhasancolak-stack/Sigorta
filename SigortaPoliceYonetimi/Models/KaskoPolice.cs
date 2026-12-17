using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace SigortaPoliceYonetimi.Models
{
    /// <summary>
    /// Kasko poliçesi. Prim; araç değeri × piyasa oranı, hasarsızlık yılına göre indirimli.
    /// Oran ve indirimler PrimTarifeleri tablosundan okunur (Kasko | TemelOran, Hasarsizlik.N).
    /// </summary>
    public class KaskoPolice : Police
    {
        /// <summary>Tarifede indirimi tanımlı en yüksek hasarsızlık yılı (5 ve üzeri aynı indirimi alır).</summary>
        public const int EnFazlaHasarsizlikKademesi = 5;

        public string Plaka { get; private set; }
        public string MarkaModel { get; private set; }
        public int ModelYili { get; private set; }
        public decimal AracDegeri { get; private set; }
        public int HasarsizlikYili { get; private set; }

        public override string Tur
        {
            get { return "Kasko"; }
        }

        /// <summary>Kaskoya özel zorunlu alanları kontrol eden kurucu.</summary>
        public KaskoPolice(string policeNo, int musteriId, DateTime baslangic, DateTime bitis,
                           string plaka, string markaModel, int modelYili, decimal aracDegeri, int hasarsizlikYili)
            : base(policeNo, musteriId, baslangic, bitis, aracDegeri > 0 ? aracDegeri : 1)
        {
            Plaka = PlakaKontrol(plaka);

            if (string.IsNullOrWhiteSpace(markaModel))
                throw new ArgumentException("Kasko için marka/model girilmelidir.", nameof(markaModel));
            if (modelYili < 1980 || modelYili > DateTime.Today.Year + 1)
                throw new ArgumentException("Model yılı 1980 ile " + (DateTime.Today.Year + 1) + " arasında olmalıdır.", nameof(modelYili));
            if (aracDegeri <= 0)
                throw new ArgumentException("Araç değeri sıfırdan büyük olmalıdır.", nameof(aracDegeri));
            if (hasarsizlikYili < 0 || hasarsizlikYili > 30)
                throw new ArgumentException("Hasarsızlık yılı 0-30 arasında olmalıdır.", nameof(hasarsizlikYili));

            MarkaModel = markaModel.Trim();
            ModelYili = modelYili;
            AracDegeri = aracDegeri;
            HasarsizlikYili = hasarsizlikYili;
            TeminatTutari = aracDegeri;      // kaskoda teminat = araç değeri
        }

        /// <summary>Hasarsızlık indirimi (ör. 3 yıl → 0,50). 0 yıl indirimsizdir.</summary>
        public decimal HasarsizlikIndirimi
        {
            get
            {
                if (HasarsizlikYili == 0) return 0m;
                int kademe = Math.Min(HasarsizlikYili, EnFazlaHasarsizlikKademesi);
                return Tarife.Deger("Kasko", "Hasarsizlik." + kademe);
            }
        }

        /// <summary>Araç değeri × piyasa oranı × (1 − hasarsızlık indirimi).</summary>
        public override Prim PrimHesapla()
        {
            return new Prim(AracDegeri) * Tarife.Deger("Kasko", "TemelOran") * (1 - HasarsizlikIndirimi);
        }

        public override List<KeyValuePair<string, string>> TureOzelBilgiler()
        {
            List<KeyValuePair<string, string>> l = base.TureOzelBilgiler();
            l.Add(new KeyValuePair<string, string>("Plaka", Plaka));
            l.Add(new KeyValuePair<string, string>("Marka / model", MarkaModel));
            l.Add(new KeyValuePair<string, string>("Model yılı", ModelYili.ToString()));
            l.Add(new KeyValuePair<string, string>("Araç değeri", AracDegeri.ToString("N0") + " TL"));
            l.Add(new KeyValuePair<string, string>("Hasarsızlık", HasarsizlikYili + " yıl"));
            return l;
        }

        public override string BilgiYaz()
        {
            return base.BilgiYaz() + string.Format(" | {0}, {1} {2}, değer {3:N0} TL, {4} yıl hasarsız",
                Plaka, MarkaModel, ModelYili, AracDegeri, HasarsizlikYili);
        }

        /// <summary>Türk plaka biçimi: 2 rakam (il kodu) + 1-3 harf + 2-4 rakam.</summary>
        internal static string PlakaKontrol(string plaka)
        {
            string temiz = Regex.Replace((plaka ?? "").ToUpperInvariant(), @"\s+", " ").Trim();
            if (!Regex.IsMatch(temiz, @"^(0[1-9]|[1-7][0-9]|8[01]) ?[A-Z]{1,3} ?\d{2,4}$"))
                throw new ArgumentException("Geçersiz plaka. Örnek: 34 ABC 123", nameof(plaka));
            return temiz;
        }
    }
}
