using System;
using System.Collections.Generic;
using System.Globalization;

namespace SigortaPoliceYonetimi.Models
{
    /// <summary>
    /// Para tutarını (TL) temsil eden DEĞER SINIFI.
    /// Prim, teminat ve hasar tutarları bu sınıfla tutulur; böylece tutarlar
    /// normal sayılar gibi +, -, *, karşılaştırma operatörleriyle kullanılabilir.
    /// Nesne değişmezdir (immutable): her işlem yeni bir Prim döndürür.
    /// </summary>
    public sealed class Prim : IComparable<Prim>, IEquatable<Prim>
    {
        /// <summary>Sıfır TL. Toplama işlemlerinde başlangıç değeri olarak kullanılır.</summary>
        public static readonly Prim Sifir = new Prim(0m);

        private static readonly CultureInfo Turkce = new CultureInfo("tr-TR");

        /// <summary>Tutar (TL, kuruş hassasiyetinde).</summary>
        public decimal Tutar { get; }

        /// <summary>Tutar ile prim oluşturur. Negatif tutar kabul edilmez.</summary>
        public Prim(decimal tutar)
        {
            if (tutar < 0)
                throw new ArgumentException("Tutar negatif olamaz: " + tutar.ToString("N2", Turkce) + " TL", nameof(tutar));
            Tutar = Math.Round(tutar, 2);
        }

        /// <summary>Lira ve kuruş ayrı verilerek prim oluşturur (aşırı yüklenmiş kurucu).</summary>
        public Prim(int lira, int kurus)
            : this(LiraKurusKontrol(lira, kurus))
        {
        }

        private static decimal LiraKurusKontrol(int lira, int kurus)
        {
            if (kurus < 0 || kurus > 99)
                throw new ArgumentException("Kuruş 0-99 arasında olmalıdır.", nameof(kurus));
            return lira + kurus / 100m;
        }

        // ---------------- Aritmetik operatörler ----------------

        /// <summary>İki tutarı toplar. Ör: müşterinin tüm poliçe primleri.</summary>
        public static Prim operator +(Prim a, Prim b)
        {
            BosKontrol(a, b);
            return new Prim(a.Tutar + b.Tutar);
        }

        /// <summary>Büyük tutardan küçüğü çıkarır. Sonuç negatif olacaksa hata verir.</summary>
        public static Prim operator -(Prim a, Prim b)
        {
            BosKontrol(a, b);
            if (a.Tutar < b.Tutar)
                throw new InvalidOperationException(
                    "Çıkarma sonucu negatif olamaz (" + a + " - " + b + ").");
            return new Prim(a.Tutar - b.Tutar);
        }

        /// <summary>Tutarı bir oranla çarpar. Ör: %10 indirim için prim * 0.90m.</summary>
        public static Prim operator *(Prim a, decimal oran)
        {
            BosKontrol(a, a);
            if (oran < 0)
                throw new ArgumentException("Çarpma oranı negatif olamaz.", nameof(oran));
            return new Prim(a.Tutar * oran);
        }

        /// <summary>Oran soldayken de çarpma yapılabilsin: 0.90m * prim.</summary>
        public static Prim operator *(decimal oran, Prim a)
        {
            return a * oran;
        }

        // ---------------- Karşılaştırma operatörleri ----------------

        public static bool operator <(Prim a, Prim b)
        {
            BosKontrol(a, b);
            return a.Tutar < b.Tutar;
        }

        public static bool operator >(Prim a, Prim b)
        {
            BosKontrol(a, b);
            return a.Tutar > b.Tutar;
        }

        public static bool operator <=(Prim a, Prim b)
        {
            return !(a > b);
        }

        public static bool operator >=(Prim a, Prim b)
        {
            return !(a < b);
        }

        /// <summary>Tutarları eşit olan iki Prim eşittir (aynı nesne olmaları gerekmez).</summary>
        public static bool operator ==(Prim a, Prim b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (a is null || b is null) return false;
            return a.Tutar == b.Tutar;
        }

        public static bool operator !=(Prim a, Prim b)
        {
            return !(a == b);
        }

        // == yeniden tanımlanınca Equals ve GetHashCode da aynı kurala uymalıdır.
        public bool Equals(Prim diger)
        {
            return this == diger;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as Prim);
        }

        public override int GetHashCode()
        {
            return Tutar.GetHashCode();
        }

        /// <summary>Sıralama için (List.Sort, OrderBy).</summary>
        public int CompareTo(Prim diger)
        {
            if (diger is null) return 1;
            return Tutar.CompareTo(diger.Tutar);
        }

        // ---------------- Yardımcılar ----------------

        /// <summary>Bir prim listesini + operatörüyle toplar.</summary>
        public static Prim Topla(IEnumerable<Prim> primler)
        {
            Prim toplam = Sifir;
            foreach (Prim p in primler)
                toplam = toplam + p;
            return toplam;
        }

        /// <summary>"21.000,00 TL" biçiminde gösterir.</summary>
        public override string ToString()
        {
            return Tutar.ToString("N2", Turkce) + " TL";
        }

        private static void BosKontrol(Prim a, Prim b)
        {
            if (a is null || b is null)
                throw new ArgumentNullException(a is null ? nameof(a) : nameof(b), "Prim değeri boş olamaz.");
        }
    }
}
