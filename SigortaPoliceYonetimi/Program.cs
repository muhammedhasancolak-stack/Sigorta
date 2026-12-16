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
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Prim hesabı piyasa değerlerini veritabanındaki PrimTarifeleri tablosundan okur.
            Models.Tarife.Yukleyici = () => new TarifeIslemleri().Hepsi();
            Tema.Yukle();   // kullanıcının son seçtiği açık/koyu mod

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

                try { new KullaniciIslemleri().CikisYap(); }
                catch (Exception) { /* çıkış logu yazılamazsa kapanış engellenmesin */ }

                if (!ana.OturumKapatildi) return;
            }
        }
    }
}
