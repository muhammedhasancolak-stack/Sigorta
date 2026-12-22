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
        /// <summary>Dosyalar kullanıcının kendi klasöründe durur (uygulama klasörüne yazma izni olmayabilir).</summary>
        private static readonly string Klasor = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Sigorta360");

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
            try { baglanti.Open(); }
            catch { Dispose(); throw; }   // bağlanamadıysa yıkıcıya iş kalmasın
        }

        /// <summary>Loglar tablosuna bir kayıt ekler. İşlemi yapan kullanıcı oturumdan alınır.</summary>
        public void Yaz(string islem, string aciklama)
        {
            Yaz(islem, aciklama, Oturum.KullaniciId);
        }

        /// <summary>
        /// Loglar tablosuna, kullanıcısı açıkça verilen bir kayıt ekler (aşırı yüklenmiş metot). Oturum açılmadan önceki
        /// olaylar içindir: hatalı giriş denemesi, hesap kilidi, Bluetooth kontrolü.
        /// </summary>
        public void Yaz(string islem, string aciklama, int? kullaniciId)
        {
            if (temizlendi)
                throw new ObjectDisposedException(nameof(LogYazici), "Kapatılmış log yazıcı kullanılamaz.");
            if (string.IsNullOrWhiteSpace(islem))
                throw new ArgumentException("İşlem adı boş olamaz.", nameof(islem));

            using (SqlCommand komut = new SqlCommand(
                "INSERT INTO Loglar (KullaniciId, Islem, Aciklama) VALUES (@kullanici, @islem, @aciklama)", baglanti))
            {
                komut.Parameters.Add(VeriTabani.Parametre("@kullanici", kullaniciId));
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
                DosyayaYaz("islem_log.txt", "LogYazici kapatıldı (Dispose), " + yazilanKayit + " kayıt yazıldı.");
            }
            else
            {
                DosyayaYaz("islem_log.txt", "UYARI: LogYazici Dispose edilmeden yıkıcı ile temizlendi.");
            }

            temizlendi = true;
        }

        /// <summary>Yıkıcı (finalizer): Dispose unutulursa çöp toplayıcı çağırır.</summary>
        ~LogYazici()
        {
            Dispose(false);
        }

        /// <summary>Beklenmeyen hatanın teknik ayrıntısını hata_log.txt dosyasına yazar (ekranda yalnız sade mesaj görünür).</summary>
        public static void HataYaz(Exception hata)
        {
            DosyayaYaz("hata_log.txt", hata == null ? "Bilinmeyen hata" : hata.ToString());
        }

        private static void DosyayaYaz(string dosya, string mesaj)
        {
            try
            {
                Directory.CreateDirectory(Klasor);
                File.AppendAllText(Path.Combine(Klasor, dosya),
                    DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss") + "  " + mesaj + Environment.NewLine);
            }
            catch (IOException) { /* dosyaya yazılamazsa uygulama durmasın */ }
            catch (UnauthorizedAccessException) { /* klasöre izin yoksa da durmasın */ }
        }

        private static string Kisalt(string metin, int uzunluk)
        {
            if (metin == null) return null;
            return metin.Length <= uzunluk ? metin : metin.Substring(0, uzunluk);
        }
    }
}
