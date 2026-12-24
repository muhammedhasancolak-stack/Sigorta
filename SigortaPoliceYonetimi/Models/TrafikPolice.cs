using System;
using System.Collections.Generic;

namespace SigortaPoliceYonetimi.Models
{
    /// <summary>
    /// Zorunlu trafik sigortası. Prim, SEDDK azami prim tarifesine göre hesaplanır:
    /// araç türünün 4. basamak tavan primi × il katsayısı × hasarsızlık basamağı katsayısı.
    /// Tüm değerler PrimTarifeleri tablosundadır (Trafik | Tavan.*, Il.*, Basamak.*).
    /// </summary>
    public class TrafikPolice : Police
    {
        /// <summary>Teminat girilmezse kullanılan tutar (tarife: Trafik | Teminat).</summary>
        public static decimal VarsayilanTeminat
        {
            get { return Tarife.Deger("Trafik", "Teminat"); }
        }

        public const string VarsayilanIl = "Diğer";
        public const int BaslangicBasamagi = 4;   // ilk kez sigorta yaptıran araç 4. basamaktan başlar

        public string Plaka { get; private set; }
        public string AracTuru { get; private set; }
        public string Il { get; private set; }
        public int Basamak { get; private set; }

        public override string Tur
        {
            get { return "Trafik"; }
        }

        /// <summary>Tüm bilgilerle trafik poliçesi. Araç türü ve il tarifede tanımlı olmalı, basamak 0-8.</summary>
        public TrafikPolice(string policeNo, int musteriId, DateTime baslangic, DateTime bitis,
                            string plaka, string aracTuru, decimal teminatTutari, string il, int basamak)
            : base(policeNo, musteriId, baslangic, bitis, teminatTutari)
        {
            Plaka = KaskoPolice.PlakaKontrol(plaka);

            if (string.IsNullOrWhiteSpace(aracTuru) || !Tarife.Var("Trafik", "Tavan." + aracTuru))
                throw new ArgumentException("Geçersiz araç türü. (" + string.Join(", ", Tarife.Secenekler("Trafik", "Tavan.")) + ")",
                    nameof(aracTuru));
            if (string.IsNullOrWhiteSpace(il) || !Tarife.Var("Trafik", "Il." + il))
                throw new ArgumentException("Geçersiz il. (" + string.Join(", ", Tarife.Secenekler("Trafik", "Il.")) + ")", nameof(il));
            if (basamak < 0 || basamak > 8)
                throw new ArgumentException("Hasarsızlık basamağı 0 ile 8 arasında olmalıdır.", nameof(basamak));

            AracTuru = aracTuru;
            Il = il;
            Basamak = basamak;
        }

        /// <summary>İl ve basamak verilmezse "Diğer" il ve 4. (başlangıç) basamak kullanılır (aşırı yüklenmiş).</summary>
        public TrafikPolice(string policeNo, int musteriId, DateTime baslangic, DateTime bitis,
                            string plaka, string aracTuru, decimal teminatTutari)
            : this(policeNo, musteriId, baslangic, bitis, plaka, aracTuru, teminatTutari, VarsayilanIl, BaslangicBasamagi)
        {
        }

        /// <summary>Teminat da verilmezse yasal varsayılan teminat kullanılır (aşırı yüklenmiş).</summary>
        public TrafikPolice(string policeNo, int musteriId, DateTime baslangic, DateTime bitis,
                            string plaka, string aracTuru)
            : this(policeNo, musteriId, baslangic, bitis, plaka, aracTuru, VarsayilanTeminat)
        {
        }

        /// <summary>Tavan prim × il katsayısı × basamak katsayısı (0. basamak ×3, 8. basamak ×0,5).</summary>
        public override Prim PrimHesapla()
        {
            return new Prim(Tarife.Deger("Trafik", "Tavan." + AracTuru))
                   * Tarife.Deger("Trafik", "Il." + Il)
                   * Tarife.Deger("Trafik", "Basamak." + Basamak);
        }

        /// <summary>Trafik primini araç türü, il ve basamak belirler; teminat primi etkilemez.</summary>
        public override bool PrimBilgisiAyniMi(Police diger)
        {
            TrafikPolice t = diger as TrafikPolice;
            return t != null && t.AracTuru == AracTuru && t.Il == Il && t.Basamak == Basamak;
        }

        public override List<KeyValuePair<string, string>> TureOzelBilgiler()
        {
            List<KeyValuePair<string, string>> l = base.TureOzelBilgiler();
            l.Add(new KeyValuePair<string, string>("Plaka", Plaka));
            l.Add(new KeyValuePair<string, string>("Araç türü", AracTuru));
            l.Add(new KeyValuePair<string, string>("İl", Il));
            l.Add(new KeyValuePair<string, string>("Basamak", Basamak + ". basamak"));
            return l;
        }

        public override string BilgiYaz()
        {
            return base.BilgiYaz() + string.Format(" | {0}, {1}, {2}, {3}. basamak", Plaka, AracTuru, Il, Basamak);
        }
    }
}
