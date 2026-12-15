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
}
