using System;
using System.Data.SqlClient;
using System.IO;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>
    /// İşlem kayıtlarını (log) Loglar tablosuna yazan sınıf.
    /// Veritabanı bağlantısını nesne yaşadığı sürece AÇIK tutar; bu yüzden IDisposable'dır.
    ///   using (LogYazici log = new LogYazici()) { log.Yaz(...); }   → blok bitince Dispose() bağlantıyı kapatır.
    /// Dispose çağrılmayı unutulursa YIKICI (~LogYazici) devreye girer ve durumu dosyaya not eder.
    /// </summary>
    public class LogYazici : IDisposable
    {
        private static readonly string DosyaYolu =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "islem_log.txt");

        private SqlConnection baglanti;
        private bool temizlendi;
        private int yazilanKayit;

        /// <summary>App.config'teki bağlantıyla log yazıcı oluşturur.</summary>
        public LogYazici()
            : this(new VeriTabani().BaglantiDizesi)
        {
        }

        /// <summary>Bağlantı dizesi verilerek log yazıcı oluşturur (aşırı yüklenmiş kurucu).</summary>
        public LogYazici(string baglantiDizesi)
        {
            if (string.IsNullOrWhiteSpace(baglantiDizesi))
                throw new ArgumentException("Bağlantı dizesi boş olamaz.", nameof(baglantiDizesi));

            baglanti = new SqlConnection(baglantiDizesi);
            baglanti.Open();
        }

        /// <summary>Loglar tablosuna bir kayıt ekler. İşlemi yapan kullanıcı oturumdan alınır.</summary>
        public void Yaz(string islem, string aciklama)
        {
            if (temizlendi)
                throw new ObjectDisposedException(nameof(LogYazici), "Kapatılmış log yazıcı kullanılamaz.");
            if (string.IsNullOrWhiteSpace(islem))
                throw new ArgumentException("İşlem adı boş olamaz.", nameof(islem));

            using (SqlCommand komut = new SqlCommand(
                "INSERT INTO Loglar (KullaniciId, Islem, Aciklama) VALUES (@kullanici, @islem, @aciklama)", baglanti))
            {
                komut.Parameters.Add(VeriTabani.Parametre("@kullanici", Oturum.KullaniciId));
                komut.Parameters.Add(VeriTabani.Parametre("@islem", Kisalt(islem, 50)));
                komut.Parameters.Add(VeriTabani.Parametre("@aciklama", Kisalt(aciklama, 500)));
                komut.ExecuteNonQuery();
            }
            yazilanKayit++;
        }

        /// <summary>Kaynakları temizler: bağlantıyı kapatır ve özet satırını dosyaya yazar.</summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);   // temizlik yapıldı, yıkıcının çalışmasına gerek yok
        }

        protected virtual void Dispose(bool disposing)
        {
            if (temizlendi) return;

            if (disposing)
            {
                // Yönetilen kaynak: SqlConnection. Yalnızca Dispose() ile çağrıldığında dokunulur.
                if (baglanti != null)
                {
                    baglanti.Dispose();
                    baglanti = null;
                }
                DosyayaYaz("LogYazici kapatıldı (Dispose), " + yazilanKayit + " kayıt yazıldı.");
            }
            else
            {
                DosyayaYaz("UYARI: LogYazici Dispose edilmeden yıkıcı ile temizlendi.");
            }

            temizlendi = true;
        }

        /// <summary>Yıkıcı (finalizer): Dispose unutulursa çöp toplayıcı çağırır.</summary>
        ~LogYazici()
        {
            Dispose(false);
        }

        private static void DosyayaYaz(string mesaj)
        {
            try
            {
                File.AppendAllText(DosyaYolu, DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss") + "  " + mesaj + Environment.NewLine);
            }
            catch (IOException)
            {
                // Dosyaya yazılamazsa uygulama durmasın.
            }
        }

        private static string Kisalt(string metin, int uzunluk)
        {
            if (metin == null) return null;
            return metin.Length <= uzunluk ? metin : metin.Substring(0, uzunluk);
        }
    }
}
