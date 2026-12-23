using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>
    /// SQL Server ile tüm iletişimi yöneten veri erişim sınıfı.
    /// Bütün sorgular parametreli çalışır (SQL Injection'a karşı).
    /// </summary>
    public class VeriTabani
    {
        private readonly string baglantiDizesi;

        /// <summary>Bağlantı dizesi (kendi bağlantısını açık tutan LogYazici gibi sınıflar için).</summary>
        public string BaglantiDizesi
        {
            get { return baglantiDizesi; }
        }

        /// <summary>Bağlantı dizesini App.config içindeki "SigortaDB" kaydından okur.</summary>
        public VeriTabani()
        {
            ConnectionStringSettings ayar = ConfigurationManager.ConnectionStrings["SigortaDB"];
            if (ayar == null || string.IsNullOrWhiteSpace(ayar.ConnectionString))
                throw new InvalidOperationException("App.config içinde 'SigortaDB' bağlantı dizesi bulunamadı.");

            baglantiDizesi = ayar.ConnectionString;
        }

        /// <summary>Bağlantı dizesini dışarıdan alan aşırı yüklenmiş kurucu.</summary>
        public VeriTabani(string baglantiDizesi)
        {
            if (string.IsNullOrWhiteSpace(baglantiDizesi))
                throw new ArgumentException("Bağlantı dizesi boş olamaz.", nameof(baglantiDizesi));

            this.baglantiDizesi = baglantiDizesi;
        }

        /// <summary>SELECT sorgusu çalıştırır, sonucu DataTable olarak döndürür.</summary>
        public DataTable ExecuteQuery(string sql, params SqlParameter[] parametreler)
        {
            using (SqlConnection baglanti = new SqlConnection(baglantiDizesi))
            using (SqlCommand komut = KomutOlustur(baglanti, sql, parametreler))
            using (SqlDataAdapter adaptor = new SqlDataAdapter(komut))
            {
                DataTable tablo = new DataTable();
                adaptor.Fill(tablo);
                return tablo;
            }
        }

        /// <summary>INSERT / UPDATE / DELETE çalıştırır, etkilenen satır sayısını döndürür.</summary>
        public int ExecuteNonQuery(string sql, params SqlParameter[] parametreler)
        {
            using (SqlConnection baglanti = new SqlConnection(baglantiDizesi))
            using (SqlCommand komut = KomutOlustur(baglanti, sql, parametreler))
            {
                baglanti.Open();
                return komut.ExecuteNonQuery();
            }
        }

        /// <summary>Tek bir değer döndüren sorgular için (COUNT, SCOPE_IDENTITY vb.).</summary>
        public object ExecuteScalar(string sql, params SqlParameter[] parametreler)
        {
            using (SqlConnection baglanti = new SqlConnection(baglantiDizesi))
            using (SqlCommand komut = KomutOlustur(baglanti, sql, parametreler))
            {
                baglanti.Open();
                return komut.ExecuteScalar();
            }
        }

        /// <summary>
        /// Verilen işi tek veritabanı işleminde (transaction) çalıştırır: hepsi yazılır ya da hata olursa hiçbiri yazılmaz.
        /// İçeride yalnız verilen bağlam kullanılmalıdır; ayrı bağlantı açmak kendi kilidimizi beklemeye yol açar.
        /// </summary>
        public void IslemIcinde(Action<IslemBaglami> yapilacak)
        {
            if (yapilacak == null) throw new ArgumentNullException(nameof(yapilacak));

            using (SqlConnection baglanti = new SqlConnection(baglantiDizesi))
            {
                baglanti.Open();
                using (SqlTransaction islem = baglanti.BeginTransaction())   // Commit edilmezse Dispose geri alır
                {
                    yapilacak(new IslemBaglami(baglanti, islem));
                    islem.Commit();
                }
            }
        }

        /// <summary>Aranan metindeki %, _ ve [ işaretlerini LIKE içinde düz karakter yapar.</summary>
        public static string LikeKacis(string metin)
        {
            return (metin ?? "").Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
        }

        /// <summary>
        /// Guncelleme_03_V3.sql bu veritabanında çalıştırılmış mı? Eksik sütun, tablo ya da tarife değeri varsa false.
        /// </summary>
        public bool V3Guncel()
        {
            object sema = ExecuteScalar(@"
                SELECT CASE WHEN COL_LENGTH(N'dbo.Kullanicilar', N'SifreHash') >= 200
                     AND COL_LENGTH(N'dbo.Kullanicilar', N'MusteriId') IS NOT NULL
                     AND COL_LENGTH(N'dbo.Kullanicilar', N'EpostaDogrulandi') IS NOT NULL
                     AND COL_LENGTH(N'dbo.Kullanicilar', N'HataliGirisSayisi') IS NOT NULL
                     AND COL_LENGTH(N'dbo.Kullanicilar', N'KilitBitis') IS NOT NULL
                     AND COL_LENGTH(N'dbo.Kullanicilar', N'SilmeIstegiTarihi') IS NOT NULL
                     AND COL_LENGTH(N'dbo.Kullanicilar', N'KayitTarihi') IS NOT NULL
                     AND COL_LENGTH(N'dbo.Policeler', N'YapimYili') IS NOT NULL
                     AND COL_LENGTH(N'dbo.Musteriler', N'TcSifreli') IS NOT NULL
                     AND COL_LENGTH(N'dbo.Musteriler', N'TcOzet') IS NOT NULL
                     AND OBJECT_ID(N'dbo.Onaylar', N'U') IS NOT NULL
                     AND OBJECT_ID(N'dbo.DogrulamaKodlari', N'U') IS NOT NULL
                     AND OBJECT_ID(N'dbo.TaksitPlani', N'U') IS NOT NULL
                     AND OBJECT_ID(N'dbo.Bildirimler', N'U') IS NOT NULL
                     AND OBJECT_ID(N'dbo.PrimTarifeleri', N'U') IS NOT NULL THEN 1 ELSE 0 END");
            if (Convert.ToInt32(sema) == 0) return false;
            return Convert.ToInt32(ExecuteScalar(@"
                SELECT COUNT(*) FROM PrimTarifeleri
                WHERE (TurKodu = N'Trafik' AND Parametre = N'Teminat') OR (TurKodu = N'Konut' AND Parametre = N'MuafiyetOrani')")) == 2;
        }

        /// <summary>Veritabanına bağlanılabiliyor mu? (Ana formdaki durum çubuğu için)</summary>
        public bool BaglantiyiTest()
        {
            try
            {
                using (SqlConnection baglanti = new SqlConnection(baglantiDizesi))
                {
                    baglanti.Open();
                    return true;
                }
            }
            catch (SqlException)
            {
                return false;
            }
        }

        /// <summary>null değerleri DBNull'a çeviren yardımcı parametre oluşturucu.</summary>
        public static SqlParameter Parametre(string ad, object deger)
        {
            return new SqlParameter(ad, deger ?? DBNull.Value);
        }

        private static SqlCommand KomutOlustur(SqlConnection baglanti, string sql, SqlParameter[] parametreler)
        {
            SqlCommand komut = new SqlCommand(sql, baglanti);
            if (parametreler != null && parametreler.Length > 0)
                komut.Parameters.AddRange(parametreler);
            return komut;
        }
    }

    /// <summary>Açık bir işlemin bağlantısı. <see cref="VeriTabani.IslemIcinde"/> içindeki tüm sorgular bununla çalışır.</summary>
    public class IslemBaglami
    {
        private readonly SqlConnection baglanti;
        private readonly SqlTransaction islem;

        internal IslemBaglami(SqlConnection baglanti, SqlTransaction islem)
        {
            this.baglanti = baglanti;
            this.islem = islem;
        }

        /// <summary>SELECT sorgusu çalıştırır, sonucu DataTable olarak döndürür.</summary>
        public DataTable ExecuteQuery(string sql, params SqlParameter[] parametreler)
        {
            using (SqlCommand komut = Komut(sql, parametreler))
            using (SqlDataAdapter adaptor = new SqlDataAdapter(komut))
            {
                DataTable tablo = new DataTable();
                adaptor.Fill(tablo);
                return tablo;
            }
        }

        /// <summary>INSERT / UPDATE / DELETE çalıştırır, etkilenen satır sayısını döndürür.</summary>
        public int ExecuteNonQuery(string sql, params SqlParameter[] parametreler)
        {
            using (SqlCommand komut = Komut(sql, parametreler))
                return komut.ExecuteNonQuery();
        }

        /// <summary>Tek bir değer döndüren sorgular için.</summary>
        public object ExecuteScalar(string sql, params SqlParameter[] parametreler)
        {
            using (SqlCommand komut = Komut(sql, parametreler))
                return komut.ExecuteScalar();
        }

        /// <summary>
        /// Log kaydını ana kayıtla aynı işlemde yazar; ana kayıt geri alınırsa log da geri alınır.
        /// Yalnız log satırı yazılamazsa ana kayıt sürer (bağlantı koptuysa Commit zaten hata verir).
        /// </summary>
        public void Logla(string islemAdi, string aciklama)
        {
            try
            {
                ExecuteNonQuery("INSERT INTO Loglar (KullaniciId, Islem, Aciklama) VALUES (@kullanici, LEFT(@islem, 50), LEFT(@aciklama, 500))",
                    VeriTabani.Parametre("@kullanici", Models.Oturum.KullaniciId),
                    VeriTabani.Parametre("@islem", islemAdi),
                    VeriTabani.Parametre("@aciklama", aciklama));
            }
            catch (SqlException ex)
            {
                LogYazici.HataYaz(ex);
            }
        }

        private SqlCommand Komut(string sql, SqlParameter[] parametreler)
        {
            SqlCommand komut = new SqlCommand(sql, baglanti, islem);
            if (parametreler != null && parametreler.Length > 0)
                komut.Parameters.AddRange(parametreler);
            return komut;
        }
    }

}
