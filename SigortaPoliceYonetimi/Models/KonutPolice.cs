using System;
using System.Collections.Generic;

namespace SigortaPoliceYonetimi.Models
{
    /// <summary>
    /// Konut (deprem) poliçesi. Hesap DASK tarifesine göre yapılır:
    ///   sigorta bedeli = m² × yapı tarzının birim bedeli (azami teminatı aşamaz) → poliçenin teminatı
    ///   prim = sigorta bedeli × risk grubu ve yapı tarzına göre binde oran; 2000 öncesi binaya sürprim.
    /// Değerler PrimTarifeleri tablosundadır (Konut | BirimBedel.*, AzamiTeminat, Binde.*.N, EskiBina*).
    /// </summary>
    public class KonutPolice : Police
    {
        public const decimal MuafiyetOrani = 0.02m;       // teminatın %2'si altındaki hasarlar karşılanmaz (DASK muafiyeti)
        public const string VarsayilanYapiTarzi = "Betonarme";

        public string KonutAdresi { get; private set; }
        public int Metrekare { get; private set; }
        /// <summary>DASK risk grubu: 1 en riskli, 7 en az riskli.</summary>
        public int DepremBolgesi { get; private set; }
        public int BinaYasi { get; private set; }
        /// <summary>Betonarme veya Diger (yığma vb.).</summary>
        public string YapiTarzi { get; private set; }

        public override string Tur
        {
            get { return "Konut"; }
        }

        /// <summary>Tüm bilgilerle konut poliçesi. Teminat (sigorta bedeli) DASK birim bedelinden hesaplanır.</summary>
        public KonutPolice(string policeNo, int musteriId, DateTime baslangic, DateTime bitis,
                           string konutAdresi, int metrekare, int depremBolgesi, int binaYasi, string yapiTarzi)
            : base(policeNo, musteriId, baslangic, bitis, SigortaBedeliHesapla(metrekare, yapiTarzi))
        {
            if (string.IsNullOrWhiteSpace(konutAdresi))
                throw new ArgumentException("Konut adresi girilmelidir.", nameof(konutAdresi));
            if (depremBolgesi < 1 || depremBolgesi > 7)
                throw new ArgumentException("Deprem risk grubu 1-7 arasında olmalıdır (1 en riskli).", nameof(depremBolgesi));
            if (binaYasi < 0 || binaYasi > 200)
                throw new ArgumentException("Bina yaşı 0-200 arasında olmalıdır.", nameof(binaYasi));

            KonutAdresi = konutAdresi.Trim();
            Metrekare = metrekare;
            DepremBolgesi = depremBolgesi;
            BinaYasi = binaYasi;
            YapiTarzi = yapiTarzi;
        }

        /// <summary>Yapı tarzı verilmezse betonarme kabul edilir (aşırı yüklenmiş kurucu).</summary>
        public KonutPolice(string policeNo, int musteriId, DateTime baslangic, DateTime bitis,
                           string konutAdresi, int metrekare, int depremBolgesi, int binaYasi)
            : this(policeNo, musteriId, baslangic, bitis, konutAdresi, metrekare, depremBolgesi, binaYasi, VarsayilanYapiTarzi)
        {
        }

        /// <summary>m² × birim bedel; DASK azami teminatını aşamaz. Kurucudan önce çalışır, girdileri doğrular.</summary>
        public static decimal SigortaBedeliHesapla(int metrekare, string yapiTarzi)
        {
            if (metrekare < 10 || metrekare > 10000)
                throw new ArgumentException("Metrekare 10 ile 10.000 arasında olmalıdır.", nameof(metrekare));
            if (string.IsNullOrWhiteSpace(yapiTarzi) || !Tarife.Var("Konut", "BirimBedel." + yapiTarzi))
                throw new ArgumentException("Geçersiz yapı tarzı. (" + string.Join(", ", Tarife.Secenekler("Konut", "BirimBedel.")) + ")",
                    nameof(yapiTarzi));

            Prim bedel = new Prim(metrekare * Tarife.Deger("Konut", "BirimBedel." + yapiTarzi));
            Prim azami = new Prim(Tarife.Deger("Konut", "AzamiTeminat"));
            return (bedel > azami ? azami : bedel).Tutar;        // Prim karşılaştırma operatörü
        }

        /// <summary>Binanın yapım yılı (bugünkü yıl − bina yaşı).</summary>
        public int YapimYili
        {
            get { return DateTime.Today.Year - BinaYasi; }
        }

        /// <summary>Sigorta bedeli × binde oran; eski yönetmelik dönemi binalarına sürprim.</summary>
        public override Prim PrimHesapla()
        {
            decimal binde = Tarife.Deger("Konut", "Binde." + YapiTarzi + "." + DepremBolgesi);
            Prim prim = Teminat * (binde / 1000m);
            if (YapimYili < Tarife.Deger("Konut", "EskiBinaYili"))
                prim = prim * (1 + Tarife.Deger("Konut", "EskiBinaSurprim"));
            return prim;
        }

        /// <summary>Konutta muafiyet vardır: teminatın %2'sinin altındaki küçük hasarlar karşılanmaz.</summary>
        public override bool HasarKarsilanirMi(Prim hasarTutari)
        {
            return base.HasarKarsilanirMi(hasarTutari) && hasarTutari >= Teminat * MuafiyetOrani;
        }

        public override List<KeyValuePair<string, string>> TureOzelBilgiler()
        {
            List<KeyValuePair<string, string>> l = base.TureOzelBilgiler();
            l.Add(new KeyValuePair<string, string>("Konut adresi", KonutAdresi));
            l.Add(new KeyValuePair<string, string>("Alan", Metrekare + " m²"));
            l.Add(new KeyValuePair<string, string>("Yapı tarzı", YapiTarzi == "Diger" ? "Diğer yapı" : YapiTarzi));
            l.Add(new KeyValuePair<string, string>("Deprem risk grubu", DepremBolgesi + ". grup"));
            l.Add(new KeyValuePair<string, string>("Bina yaşı", BinaYasi + " yıl"));
            return l;
        }

        public override string BilgiYaz()
        {
            return base.BilgiYaz() + string.Format(" | {0} m², {1}, {2}. risk grubu, bina {3} yaşında",
                Metrekare, YapiTarzi == "Diger" ? "Diğer yapı" : YapiTarzi, DepremBolgesi, BinaYasi);
        }
    }
}
