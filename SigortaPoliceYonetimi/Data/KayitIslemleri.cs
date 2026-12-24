using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Text.RegularExpressions;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Kayıt bilgilerinden biri uygun değil. <see cref="Alan"/> hangi kutunun işaretleneceğini söyler.</summary>
    public class KayitHatasiException : Exception
    {
        public string Alan { get; private set; }
        public KayitHatasiException(string alan, string mesaj) : base(mesaj) { Alan = alan; }
    }

    /// <summary>Kayıt ol: müşteri hesabı açma, KVKK ve sözleşme onay kaydı.</summary>
    public class KayitIslemleri
    {
        protected readonly VeriTabani vt = new VeriTabani();

        /// <summary>Onaylanan metinlerin sürümü; metinler değişirse yükseltilir (Onaylar.MetinSurumu).</summary>
        public const string MetinSurumu = "2026-12-v1";

        public const string AlanAdSoyad = "AdSoyad", AlanEposta = "Eposta", AlanKullaniciAdi = "KullaniciAdi",
            AlanSifre = "Sifre", AlanKvkk = "Kvkk", AlanSozlesme = "Sozlesme";

        private const string EpostaDolu = "Bu e-posta ile bir hesap zaten var.", AdDolu = "Bu kullanıcı adı alınmış.";

        private static readonly Regex EpostaDeseni =
            new Regex(@"^[A-Za-z0-9._%+\-]+@[A-Za-z0-9\-]+(\.[A-Za-z0-9\-]+)*\.[A-Za-z]{2,}$", RegexOptions.CultureInvariant);
        private static readonly Regex AdDeseni = new Regex(@"^[A-Za-z0-9çğıöşüÇĞİÖŞÜ._]{3,30}$", RegexOptions.CultureInvariant);

        /// <summary>E-posta biçimi uygun mu (en çok 100 karakter)?</summary>
        public static bool EpostaUygun(string eposta)
        {
            string e = (eposta ?? "").Trim();
            return e.Length <= 100 && e.IndexOf("..", StringComparison.Ordinal) < 0 && EpostaDeseni.IsMatch(e);
        }

        /// <summary>Bütün kayıt kurallarını denetler; hatalar alan adıyla döner (boş liste: uygun). Veritabanına bakmaz.</summary>
        public static List<KayitHatasiException> Denetle(string adSoyad, string eposta, string kullaniciAdi, string sifre, bool kvkk, bool sozlesme)
        {
            List<KayitHatasiException> h = new List<KayitHatasiException>();
            string ad = (adSoyad ?? "").Trim();
            if (ad.Length < 3) h.Add(new KayitHatasiException(AlanAdSoyad, "Adınızı ve soyadınızı yazın."));
            else if (ad.Length > 80) h.Add(new KayitHatasiException(AlanAdSoyad, "Ad soyad en çok 80 karakter olabilir."));
            if (!EpostaUygun(eposta)) h.Add(new KayitHatasiException(AlanEposta, "Geçerli bir e-posta adresi yazın."));
            string kul = (kullaniciAdi ?? "").Trim();
            if (kul.Length < 3 || kul.Length > 30) h.Add(new KayitHatasiException(AlanKullaniciAdi, "3–30 karakter olmalıdır."));
            else if (!AdDeseni.IsMatch(kul)) h.Add(new KayitHatasiException(AlanKullaniciAdi, "Yalnız harf, rakam, nokta, alt çizgi."));
            string s = HesapIslemleri.SifreKurali(sifre);
            if (s != null) h.Add(new KayitHatasiException(AlanSifre, s));
            if (!kvkk) h.Add(new KayitHatasiException(AlanKvkk, "Devam etmek için KVKK Aydınlatma Metni'ni onaylamanız gerekir."));
            if (!sozlesme) h.Add(new KayitHatasiException(AlanSozlesme, "Devam etmek için sözleşmeyi ve gizlilik politikasını onaylamanız gerekir."));
            return h;
        }

        /// <summary>
        /// Yeni müşteri hesabı açar (rol Musteri, e-posta doğrulanmamış); yeni kullanıcı numarasını döndürür. Hesap, iki
        /// onay ve log tek işlemde yazılır. Uygun olmayan bilgide <see cref="KayitHatasiException"/> fırlatır.
        /// </summary>
        public int KayitOl(string adSoyad, string eposta, string kullaniciAdi, string sifre, bool kvkk, bool sozlesme)
        {
            List<KayitHatasiException> hatalar = Denetle(adSoyad, eposta, kullaniciAdi, sifre, kvkk, sozlesme);
            if (hatalar.Count > 0) throw hatalar[0];

            eposta = eposta.Trim().ToLowerInvariant();
            kullaniciAdi = kullaniciAdi.Trim();
            string ozet = KullaniciIslemleri.SifreOzeti(sifre);
            int id = 0;
            try
            {
                vt.IslemIcinde(b =>
                {
                    if (b.ExecuteScalar("SELECT 1 FROM Kullanicilar WHERE KullaniciAdi = @ad", VeriTabani.Parametre("@ad", kullaniciAdi)) != null)
                        throw new KayitHatasiException(AlanKullaniciAdi, AdDolu);
                    if (b.ExecuteScalar("SELECT 1 FROM Kullanicilar WHERE Eposta = @eposta", VeriTabani.Parametre("@eposta", eposta)) != null)
                        throw new KayitHatasiException(AlanEposta, EpostaDolu);

                    id = Convert.ToInt32(b.ExecuteScalar(@"INSERT INTO Kullanicilar (KullaniciAdi, SifreHash, AdSoyad, Rol, Eposta, EpostaDogrulandi)
                        OUTPUT inserted.KullaniciId VALUES (@ad, @ozet, @adSoyad, N'Musteri', @eposta, 0)",
                        VeriTabani.Parametre("@ad", kullaniciAdi), VeriTabani.Parametre("@ozet", ozet),
                        VeriTabani.Parametre("@adSoyad", adSoyad.Trim()), VeriTabani.Parametre("@eposta", eposta)));
                    b.ExecuteNonQuery("INSERT INTO Onaylar (KullaniciId, Tur, MetinSurumu) VALUES (@id, N'KVKK', @s), (@id, N'Sozlesme', @s)",
                        VeriTabani.Parametre("@id", id), VeriTabani.Parametre("@s", MetinSurumu));
                    DogrulamaIslemleri.LogEkle(b, id, "KayitOl", "Yeni müşteri hesabı açıldı: " + kullaniciAdi
                        + ". KVKK ve sözleşme onaylandı (" + MetinSurumu + ").");
                });
            }
            catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)   // aynı anda başka biri aynı bilgiyle kaydoldu
            {
                bool epostaMi = ex.Message.IndexOf("UX_Kullanicilar_Eposta", StringComparison.OrdinalIgnoreCase) >= 0;
                throw new KayitHatasiException(epostaMi ? AlanEposta : AlanKullaniciAdi, epostaMi ? EpostaDolu : AdDolu);
            }
            return id;
        }
    }
}
