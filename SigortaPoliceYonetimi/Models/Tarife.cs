using System;
using System.Collections.Generic;
using System.Linq;

namespace SigortaPoliceYonetimi.Models
{
    /// <summary>
    /// Prim hesabında kullanılan piyasa değerleri (tavan primler, oranlar, katsayılar).
    /// Değerler kodda değil, veritabanındaki PrimTarifeleri tablosunda durur; her ay değiştiğinde
    /// yalnızca tablo güncellenir. Anahtar biçimi: Tür + Parametre, ör. ("Trafik", "Basamak.4").
    /// </summary>
    public static class Tarife
    {
        private static Dictionary<string, decimal> degerler;

        /// <summary>Değerleri yükleyen fonksiyon (uygulama açılırken veritabanı okuyucusu atanır).</summary>
        public static Func<Dictionary<string, decimal>> Yukleyici { get; set; }

        /// <summary>Tarifeyi (yeniden) yükler. Tarife ekranında değer değişince çağrılır.</summary>
        public static void Yenile()
        {
            degerler = null;
        }

        /// <summary>Test veya veritabanı olmadan çalışmak için değerleri doğrudan verir.</summary>
        public static void Ayarla(Dictionary<string, decimal> yeniDegerler)
        {
            degerler = new Dictionary<string, decimal>(yeniDegerler, StringComparer.OrdinalIgnoreCase);
        }

        private static Dictionary<string, decimal> Degerler
        {
            get
            {
                if (degerler == null)
                {
                    if (Yukleyici == null)
                        throw new InvalidOperationException("Prim tarifesi yüklenmemiş.");
                    Ayarla(Yukleyici());
                }
                return degerler;
            }
        }

        private static string Anahtar(string tur, string parametre)
        {
            return tur + "|" + parametre;
        }

        /// <summary>Tarife değeri. Tanımlı değilse açıklayıcı ArgumentException fırlatır.</summary>
        public static decimal Deger(string tur, string parametre)
        {
            decimal d;
            if (!Degerler.TryGetValue(Anahtar(tur, parametre), out d))
                throw new ArgumentException(tur + " tarifesinde '" + parametre + "' değeri tanımlı değil.");
            return d;
        }

        public static bool Var(string tur, string parametre)
        {
            return Degerler.ContainsKey(Anahtar(tur, parametre));
        }

        /// <summary>
        /// Bir önekle başlayan parametrelerin son kısmı. Ör. Secenekler("Trafik", "Tavan.")
        /// → Otomobil, Kamyonet, ... (ekranlardaki açılır listeler buradan dolar).
        /// </summary>
        public static List<string> Secenekler(string tur, string onEk)
        {
            string bas = Anahtar(tur, onEk);
            return Degerler.Keys
                .Where(k => k.StartsWith(bas, StringComparison.OrdinalIgnoreCase))
                .Select(k => k.Substring(bas.Length))
                .ToList();
        }
    }
}
