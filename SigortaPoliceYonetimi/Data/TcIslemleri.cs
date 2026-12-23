using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Şifreli TC sütunlarının (Musteriler.TcSifreli ve TcOzet) veritabanı işlemleri.</summary>
    public static class TcIslemleri
    {
        /// <summary>Listelerde açılamayan kayıt için gösterilen yazı.</summary>
        public const string Okunamadi = "Okunamadı";

        static TcIslemleri()
        {
            string yol = ConfigurationManager.AppSettings["TcAnahtarYolu"];   // boşsa varsayılan yer
            if (!string.IsNullOrWhiteSpace(yol)) TcSifreleme.AnahtarYolu = Environment.ExpandEnvironmentVariables(yol);
        }

        /// <summary>
        /// Uygulama açılırken bir kez çağrılır: anahtarı denetler, açık yazılmış TC'leri tek işlemde şifreler ve açık sütunu boşaltır.
        /// Şifreli kayıt varken anahtar yoksa ya da uymuyorsa TcAnahtariYokException verir, yeni anahtar üretmez.
        /// </summary>
        /// <returns>Şifrelenen kayıt sayısı (tekrar çağrılırsa 0).</returns>
        public static int Hazirla()
        {
            int adet = 0;
            new VeriTabani().IslemIcinde(b =>
            {
                // İki program aynı anda açılırsa ikincisi beklesin
                b.ExecuteNonQuery("DECLARE @r INT; EXEC @r = sp_getapplock @Resource = N'Sigorta360_TcSifreleme', @LockMode = 'Exclusive', @LockTimeout = 30000; "
                    + "IF @r < 0 THROW 50001, N'TC şifreleme kilidi alınamadı.', 1;");
                byte[] ornek = b.ExecuteScalar(OrnekSql) as byte[];
                if (ornek == null) TcSifreleme.AnahtarOlustur();
                else if (!TcSifreleme.AnahtarUyuyor(ornek))
                    throw new TcAnahtariYokException("Bu bilgisayardaki TC anahtarı bu veritabanına ait değil.");

                foreach (DataRow r in b.ExecuteQuery("SELECT MusteriId, TcKimlikNo FROM Musteriler WITH (UPDLOCK, HOLDLOCK) WHERE TcKimlikNo IS NOT NULL").Rows)
                {
                    string tc = r["TcKimlikNo"].ToString();
                    b.ExecuteNonQuery("UPDATE Musteriler SET TcSifreli = @sifreli, TcOzet = @ozet, TcKimlikNo = NULL WHERE MusteriId = @id",
                        IkiliParametre("@sifreli", TcSifreleme.Sifrele(tc)), IkiliParametre("@ozet", TcSifreleme.Ozet(tc)),
                        VeriTabani.Parametre("@id", r["MusteriId"]));
                    adet++;
                }
                if (adet > 0) b.Logla("TcSifreleme", adet + " müşterinin TC kimlik numarası şifrelendi.");
            });
            if (adet > 0) EskiSayfalariTemizle();
            return adet;
        }

        private const string OrnekSql = "SELECT TOP 1 TcSifreli FROM Musteriler WHERE TcSifreli IS NOT NULL";

        /// <summary>Şifreli bir kayıt örneği (yüklenen anahtar yedeğinin doğru olduğunu denemek için); yoksa null.</summary>
        public static byte[] Ornek() { return new VeriTabani().ExecuteScalar(OrnekSql) as byte[]; }

        /// <summary>Güncellenen satırların eski hâli veritabanı dosyasının boş yerlerinde kalmasın. Yetki yoksa atlanır.</summary>
        private static void EskiSayfalariTemizle()
        {
            try { new VeriTabani().ExecuteNonQuery("DECLARE @ad SYSNAME = DB_NAME(); CHECKPOINT; EXEC sp_clean_db_free_space @dbname = @ad;"); }
            catch (SqlException ex) { LogYazici.HataYaz(ex); }
        }

        /// <summary>Satırdaki TC'yi açar (sorguda TcSifreli sütunu olmalı).</summary>
        public static string Oku(DataRow r) { return TcSifreleme.Coz(r["TcSifreli"] as byte[]); }

        /// <summary>Listeler için maskeli TC (123******50). Tek bir bozuk kayıt listenin tamamını engellemesin diye hata fırlatmaz.</summary>
        public static string Maskeli(object sifreli)
        {
            try { return Musteri.TcMaskele(TcSifreleme.Coz(sifreli as byte[])); }
            catch (CryptographicException) { return Okunamadi; }
        }

        /// <summary>Sorgudan gelen şifreli sütunu aynı yerde, aynı adla maskeli yazıya çevirir.</summary>
        public static DataTable MaskeleSutun(DataTable t, string sutun)
        {
            DataColumn eski = t.Columns[sutun], yeni = t.Columns.Add(sutun + "_yeni", typeof(string));
            foreach (DataRow r in t.Rows) r[yeni] = Maskeli(r[eski]);
            int sira = eski.Ordinal;
            t.Columns.Remove(eski);
            yeni.ColumnName = sutun;
            yeni.SetOrdinal(sira);
            t.AcceptChanges();
            return t;
        }

        /// <summary>"m.TcOzet = @tam" koşulunun parametresi: metin 11 haneli bir TC değilse hiçbir kayıtla eşleşmez.</summary>
        public static SqlParameter OzetParametresi(string ad, string metin)
        {
            string t = (metin ?? "").Trim();
            return IkiliParametre(ad, Musteri.TcGecerliMi(t) ? TcSifreleme.Ozet(t) : null);
        }

        /// <summary>varbinary parametre; türü açık verilir çünkü boş değer yoksa yazı (nvarchar) sayılır.</summary>
        public static SqlParameter IkiliParametre(string ad, byte[] deger)
        {
            return new SqlParameter(ad, SqlDbType.VarBinary, 100) { Value = (object)deger ?? DBNull.Value };
        }
    }
}
