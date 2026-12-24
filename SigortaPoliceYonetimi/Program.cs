using System;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Forms;

namespace SigortaPoliceYonetimi
{
    internal static class Program
    {
        /// <summary>
        /// Uygulamanın giriş noktası: önce giriş ekranı, başarılı girişte ana pencere.
        /// "Oturumu kapat" seçilirse giriş ekranına geri dönülür. Açık/koyu tema değiştirilirse
        /// ana pencere yeni renklerle yeniden açılır (tekrar giriş istenmez).
        /// </summary>
        [STAThread]
        static void Main()
        {
            // Yakalanmamış hatalarda .NET'in teknik penceresi yerine sade Türkçe mesaj; ayrıntı hata_log.txt'ye yazılır.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => BeklenmeyenHata(e.Exception, false);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => BeklenmeyenHata(e.ExceptionObject as Exception, true);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Prim hesabı piyasa değerlerini veritabanındaki PrimTarifeleri tablosundan okur.
            Models.Tarife.Yukleyici = () => new TarifeIslemleri().Hepsi();
            Tema.Yukle();   // kullanıcının son seçtiği açık/koyu mod

            bool? guncel = VeritabaniGuncelMi();
            if (guncel == false)
            {
                Mesaj.Hata(null, "Veritabanı güncellenmeli", "Veritabanı 1.0 sürümü için güncellenmeli: Veritabani\\Guncelleme_03.sql\n\n"
                    + "Bu dosyayı SQL Server Management Studio'da açıp SigortaDB veritabanında çalıştırın, sonra uygulamayı yeniden açın. Kayıtlarınız silinmez.");
                return;
            }

            if (guncel == true && !TcHazirla()) return;

            // Süresi geçmiş poliçeler girişten önce "Süresi doldu" yapılır; veritabanı kapalıysa giriş ekranı yine açılır.
            if (guncel == true)
                try { new PoliceIslemleri().SuresiDolanlariIsle(); } catch (Exception ex) { LogYazici.HataYaz(ex); }

            try { Calistir(); }
            finally { MobilBaglanti.SunucuyuDurdur(); }   // bizim başlattığımız telefon sunucusu ağa açık kalmasın
        }

        /// <summary>
        /// Açık yazılmış TC'leri şifreler ve anahtarı denetler. Anahtar yoksa yedeğini ister; o da yoksa uygulama açılmaz
        /// (yeni anahtar üretilseydi eski TC'ler bir daha okunamazdı).
        /// </summary>
        private static bool TcHazirla()
        {
            while (true)
            {
                try
                {
                    int adet = TcIslemleri.Hazirla();
                    if (adet > 0)
                        Mesaj.Uyari(null, "TC kimlik numaraları şifrelendi", adet + " müşterinin TC kimlik numarası artık veritabanında şifreli duruyor.\n\n"
                            + "Şifreleri açan anahtar yalnız bu bilgisayarda. Yönetici hesabıyla girip Hesap ayarları sayfasından anahtarın yedeğini alın; "
                            + "bilgisayar bozulursa yedek olmadan TC'ler okunamaz.");
                    return true;
                }
                catch (TcAnahtariYokException ex)
                {
                    LogYazici.HataYaz(ex);
                    using (TcAnahtarForm f = new TcAnahtarForm(true, ex.Message))
                        if (f.ShowDialog() != DialogResult.OK) return false;
                }
                catch (Exception ex)
                {
                    LogYazici.HataYaz(ex);
                    Mesaj.Hata(null, "TC kimlik numaraları hazırlanamadı", "Uygulama güvenlik için açılmadı; kayıtlarınız değişmedi. Yeniden deneyin.\n\nAyrıntı: " + ex.Message);
                    return false;
                }
            }
        }

        /// <summary>Veritabanında 1.0 güncellemesi var mı? Veritabanına ulaşılamadıysa null.</summary>
        private static bool? VeritabaniGuncelMi()
        {
            try { return new VeriTabani().SemaGuncel(); }
            catch (Exception ex)
            {
                LogYazici.HataYaz(ex);
                return null;
            }
        }

        /// <summary>Giriş ekranı ile ana pencere arasındaki döngü; uygulama kapanınca biter.</summary>
        private static void Calistir()
        {
            while (true)
            {
                using (GirisForm giris = new GirisForm())
                {
                    if (giris.ShowDialog() != DialogResult.OK) return;
                }

                AnaForm ana;
                string sayfa = null;
                do
                {
                    ana = new AnaForm(sayfa);
                    Application.Run(ana);
                    sayfa = ana.AcikSayfa;
                } while (ana.TemaDegisti);

                new KullaniciIslemleri().CikisYap();   // çıkış logu yazılamasa da oturum kapanır

                if (!ana.OturumKapatildi) return;
            }
        }

        private static bool mesajAcik;   // çizim hatası gibi art arda gelen hatalarda pencereler üst üste açılmasın

        /// <summary>Beklenmeyen hatayı dosyaya yazar ve kullanıcıya sade bir mesaj gösterir.</summary>
        /// <param name="kapaniyor">Hata uygulamayı sonlandırıyorsa true.</param>
        private static void BeklenmeyenHata(Exception hata, bool kapaniyor)
        {
            LogYazici.HataYaz(hata);
            if (!mesajAcik)
            {
                mesajAcik = true;
                try
                {
                    // Ortak mesaj penceresi değil: hata o pencerenin kendisinden de gelmiş olabilir.
                    MessageBox.Show(kapaniyor
                            ? "Beklenmeyen bir sorun oluştu ve Sigorta360 kapanacak. Uygulamayı yeniden açabilirsiniz."
                            : "Beklenmeyen bir sorun oluştu ve son işlem tamamlanamadı.\n\nTekrar deneyin; sorun sürerse uygulamayı kapatıp yeniden açın.",
                        "Sigorta360", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally { mesajAcik = false; }
            }
            if (kapaniyor) MobilBaglanti.SunucuyuDurdur();
        }
    }
}
