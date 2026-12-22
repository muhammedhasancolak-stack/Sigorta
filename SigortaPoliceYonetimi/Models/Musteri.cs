using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace SigortaPoliceYonetimi.Models
{
    /// <summary>
    /// Sigortalı müşteri. Geçersiz veri kurucuda / property'lerde ArgumentException ile reddedilir.
    /// </summary>
    public class Musteri
    {
        /// <summary>TC kimlik no ekranda ve çıktıda maskeli: ilk 3 ve son 2 hane görünür (123******50).</summary>
        public static string TcMaskele(string tc)
        {
            if (string.IsNullOrEmpty(tc) || tc.Length < 6) return tc;
            return tc.Substring(0, 3) + new string('*', tc.Length - 5) + tc.Substring(tc.Length - 2);
        }

        private string ad;
        private string soyad;
        private string tcKimlikNo;
        private string telefon;
        private string eposta;

        public int MusteriId { get; set; }

        public string Ad
        {
            get { return ad; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Ad boş olamaz.", nameof(Ad));
                ad = value.Trim();
            }
        }

        public string Soyad
        {
            get { return soyad; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Soyad boş olamaz.", nameof(Soyad));
                soyad = value.Trim();
            }
        }

        public string TcKimlikNo
        {
            get { return tcKimlikNo; }
            set
            {
                if (!TcGecerliMi(value))
                    throw new ArgumentException("Geçersiz TC kimlik numarası.", nameof(TcKimlikNo));
                tcKimlikNo = value.Trim();
            }
        }

        /// <summary>İsteğe bağlı. Girilirse 05XXXXXXXXX biçiminde olmalı.</summary>
        public string Telefon
        {
            get { return telefon; }
            set
            {
                if (string.IsNullOrWhiteSpace(value)) { telefon = null; return; }
                string temiz = value.Replace(" ", "").Replace("-", "");
                if (!Regex.IsMatch(temiz, @"^05\d{9}$"))
                    throw new ArgumentException("Telefon 05XXXXXXXXX biçiminde olmalı.", nameof(Telefon));
                telefon = temiz;
            }
        }

        /// <summary>İsteğe bağlı. Girilirse geçerli e-posta biçiminde olmalı.</summary>
        public string Eposta
        {
            get { return eposta; }
            set
            {
                if (string.IsNullOrWhiteSpace(value)) { eposta = null; return; }
                if (!Regex.IsMatch(value.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                    throw new ArgumentException("Geçersiz e-posta adresi.", nameof(Eposta));
                eposta = value.Trim();
            }
        }

        public string Adres { get; set; }
        public DateTime? DogumTarihi { get; set; }

        public string AdSoyad
        {
            get { return Ad + " " + Soyad; }
        }

        /// <summary>Zorunlu bilgilerle müşteri oluşturur.</summary>
        public Musteri(string ad, string soyad, string tcKimlikNo)
        {
            Ad = ad;
            Soyad = soyad;
            TcKimlikNo = tcKimlikNo;
        }

        /// <summary>İletişim bilgileriyle birlikte müşteri oluşturur (aşırı yüklenmiş kurucu).</summary>
        public Musteri(string ad, string soyad, string tcKimlikNo, string telefon, string adres)
            : this(ad, soyad, tcKimlikNo)
        {
            Telefon = telefon;
            Adres = string.IsNullOrWhiteSpace(adres) ? null : adres.Trim();
        }

        /// <summary>
        /// TC kimlik numarası algoritma kontrolü:
        /// 11 hane, ilk hane 0 değil, 10. ve 11. haneler kontrol hanesi.
        /// </summary>
        public static bool TcGecerliMi(string tc)
        {
            if (string.IsNullOrWhiteSpace(tc)) return false;
            tc = tc.Trim();
            if (tc.Length != 11 || !tc.All(char.IsDigit) || tc[0] == '0') return false;

            int[] d = tc.Select(c => c - '0').ToArray();
            int tekler = d[0] + d[2] + d[4] + d[6] + d[8];
            int ciftler = d[1] + d[3] + d[5] + d[7];
            int hane10 = ((tekler * 7 - ciftler) % 10 + 10) % 10;
            int hane11 = (d.Take(10).Sum()) % 10;

            return d[9] == hane10 && d[10] == hane11;
        }

        public override string ToString()
        {
            return AdSoyad + " (" + TcMaskele(TcKimlikNo) + ")";
        }
    }
}
