using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>PrimTarifeleri ve SigortaTurleri tabloları: tarife okuma, listeleme ve güncelleme.</summary>
    public class TarifeIslemleri
    {
        private readonly VeriTabani vt = new VeriTabani();

        /// <summary>Tüm tarife değerleri ("Tür|Parametre" → değer). Tarife sınıfının yükleyicisi budur.</summary>
        public Dictionary<string, decimal> Hepsi()
        {
            DataTable t = vt.ExecuteQuery("SELECT TurKodu, Parametre, Deger FROM PrimTarifeleri");
            Dictionary<string, decimal> d = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow r in t.Rows)
                d[r["TurKodu"] + "|" + r["Parametre"]] = Convert.ToDecimal(r["Deger"]);
            return d;
        }

        /// <summary>Tarife ekranı için liste (türe göre filtrelenebilir).</summary>
        public DataTable Listele(string tur)
        {
            return vt.ExecuteQuery(@"
                SELECT TarifeId, TurKodu AS [Tür], Parametre, Deger AS [Değer], Aciklama AS [Açıklama],
                       Kaynak, GuncellemeTarihi AS [Güncelleme]
                FROM   PrimTarifeleri
                WHERE  @tur = N'' OR TurKodu = @tur
                ORDER BY TurKodu, Parametre",
                VeriTabani.Parametre("@tur", tur ?? ""));
        }

        /// <summary>
        /// Bir tarife değerini günceller, loglar ve önbelleği yeniler. Değer, parametrenin izin verilen
        /// aralığında olmalıdır (bkz. <see cref="AralikAciklamasi"/>).
        /// </summary>
        public void Guncelle(int tarifeId, decimal yeniDeger)
        {
            Oturum.YetkiIste();      // yalnız yönetici
            yeniDeger = Math.Round(yeniDeger, 6);

            vt.IslemIcinde(b =>
            {
                DataTable t = b.ExecuteQuery("SELECT TurKodu, Parametre, Deger FROM PrimTarifeleri WITH (UPDLOCK) WHERE TarifeId = @id",
                    VeriTabani.Parametre("@id", tarifeId));
                if (t.Rows.Count == 0)
                    throw new InvalidOperationException("Tarife kaydı bulunamadı. Listeyi yenileyin.");

                string tur = t.Rows[0]["TurKodu"].ToString(), parametre = t.Rows[0]["Parametre"].ToString();
                Aralik a = AralikBul(parametre);
                if (!a.Uygun(yeniDeger))
                    throw new ArgumentException(Yaz(yeniDeger) + " bu değer için uygun değil. " + AralikAciklamasi(tur, parametre),
                        nameof(yeniDeger));

                b.ExecuteNonQuery("UPDATE PrimTarifeleri SET Deger = @deger, GuncellemeTarihi = GETDATE() WHERE TarifeId = @id",
                    VeriTabani.Parametre("@deger", yeniDeger), VeriTabani.Parametre("@id", tarifeId));
                b.Logla("TarifeGuncelle", tur + " " + parametre + ": "
                    + Yaz(Convert.ToDecimal(t.Rows[0]["Deger"])) + " → " + Yaz(yeniDeger));
            });

            Tarife.Yenile();
        }

        // ---------------- Değer okuma ve aralık denetimi ----------------

        /// <summary>
        /// Elle yazılan sayıyı okur; bilgisayarın dil ayarına bağlı değildir. Kural:
        /// virgül ondalıktır (0,95); noktadan sonra tam 3 hane varsa ve sayı 0 ile başlamıyorsa nokta binliktir
        /// (20.092 → 20092), yoksa ondalıktır (0.95, 0.035); ikisi birlikteyse sondaki ondalıktır (1.200,50).
        /// Yanlış yorumlanabilecek kısa sayıyı (ör. katsayıya 1.250) aralık denetimi yakalar.
        /// </summary>
        public static bool DegerOku(string metin, out decimal deger)
        {
            deger = 0m;
            string s = Regex.Replace(metin ?? "", @"\s+", "");
            const string binlikNokta = @"^[1-9][0-9]{0,2}(\.[0-9]{3})+(,[0-9]+)?$";
            const string binlikVirgul = @"^[1-9][0-9]{0,2}(,[0-9]{3})+\.[0-9]+$|^[1-9][0-9]{0,2}(,[0-9]{3}){2,}$";

            if (Regex.IsMatch(s, binlikNokta)) s = s.Replace(".", "").Replace(',', '.');
            else if (Regex.IsMatch(s, binlikVirgul)) s = s.Replace(",", "");
            else if (Regex.IsMatch(s, @"^[0-9]*[.,]?[0-9]+$")) s = s.Replace(',', '.');
            else return false;

            return decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out deger);
        }

        /// <summary>
        /// Belirli bir parametre için yazılan değeri okur ve aralığını denetler; uygun değilse açıklamalı
        /// ArgumentException fırlatır (aşırı yüklenmiş). "1.250" gibi iki anlama gelebilen yazımda aralığa uyan
        /// anlam seçilir: katsayıda 1,25; TL tutarında 1.250.
        /// </summary>
        public static decimal DegerOku(string tur, string parametre, string metin)
        {
            decimal d;
            if (!DegerOku(metin, out d))
                throw new ArgumentException("Geçerli bir sayı yazın (ör. 0,95 veya 20.092).", nameof(metin));

            Aralik a = AralikBul(parametre);
            decimal ondalik;
            string s = (metin ?? "").Trim();
            if (!a.Uygun(d) && Regex.IsMatch(s, @"^[0-9]+\.[0-9]+$")
                && decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out ondalik) && a.Uygun(ondalik))
                d = ondalik;
            if (!a.Uygun(d))
                throw new ArgumentException(Yaz(d) + " bu değer için uygun değil. " + AralikAciklamasi(tur, parametre), nameof(metin));
            return d;
        }

        /// <summary>Parametreye yazılabilecek değerlerin kullanıcıya gösterilen açıklaması.</summary>
        public static string AralikAciklamasi(string tur, string parametre)
        {
            Aralik a = AralikBul(parametre);
            return (a.SifirHaric ? "0'dan büyük, en çok " + Yaz(a.EnCok) : Yaz(a.EnAz) + " ile " + Yaz(a.EnCok) + " arasında")
                + (a.TamSayi ? " bir tam sayı olmalıdır" : " olmalıdır") + (a.Ornek == null ? "." : " (" + a.Ornek + ").");
        }

        /// <summary>Bir tarife değerinin izin verilen sınırları.</summary>
        private class Aralik
        {
            public decimal EnAz, EnCok;
            public bool SifirHaric, TamSayi;
            public string Ornek;

            public bool Uygun(decimal d)
            {
                return d >= EnAz && d <= EnCok && !(SifirHaric && d == 0m) && !(TamSayi && d != Math.Truncate(d));
            }
        }

        private static Aralik AralikBul(string parametre)
        {
            string p = parametre ?? "";
            if (p.StartsWith("Hasarsizlik.") || p.EndsWith("Surprim"))
                return new Aralik { EnCok = 1m, Ornek = "%30 için 0,30" };
            if (p == "MuafiyetOrani")
                return new Aralik { EnCok = 0.5m, Ornek = "%2 için 0,02" };
            if (p == "TemelOran")
                return new Aralik { EnCok = 1m, SifirHaric = true, Ornek = "%3,5 için 0,035" };
            if (p.StartsWith("Il.") || p.StartsWith("Basamak."))
                return new Aralik { EnCok = 10m, SifirHaric = true, Ornek = "%5 indirim için 0,95" };
            if (p.StartsWith("Binde."))
                return new Aralik { EnCok = 100m, SifirHaric = true, Ornek = "binde 2,82 için 2,82" };
            if (p == "EskiBinaYili")
                return new Aralik { EnAz = 1900m, EnCok = DateTime.Today.Year, TamSayi = true };
            // TL tutarları. Alt sınır, "20.092" yerine yanlışlıkla 20,092 yazılmasını yakalar.
            if (p.StartsWith("Tavan.") || p.StartsWith("BirimBedel."))
                return new Aralik { EnAz = 100m, EnCok = 10000000m, Ornek = "TL tutarı, ör. 20.092" };
            if (p == "Teminat")
                return new Aralik { EnAz = 1000m, EnCok = 100000000m, Ornek = "TL tutarı, ör. 300.000" };
            if (p == "AzamiTeminat")
                return new Aralik { EnAz = 1000m, EnCok = 1000000000m, Ornek = "TL tutarı, ör. 300.000" };
            return new Aralik { EnCok = 1000000000m };     // sonradan eklenen, kuralı tanımlanmamış parametre
        }

        private static string Yaz(decimal d)
        {
            return d.ToString("#,##0.######", new CultureInfo("tr-TR"));
        }

        /// <summary>Tanımlı sigorta türleri (açılır listeler bu tablodan dolar).</summary>
        public DataTable SigortaTurleri()
        {
            return vt.ExecuteQuery(
                "SELECT TurKodu, Ad, PoliceOnEki FROM SigortaTurleri WHERE Aktif = 1 ORDER BY Sira, TurKodu");
        }
    }
}
