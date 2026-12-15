using System;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Forms;

namespace SigortaPoliceYonetimi
{
    internal static class Program
    {
        /// <summary>
        /// Uygulamanın giriş noktası: önce giriş ekranı, başarılı girişte ana menü.
        /// "Oturumu Kapat" seçilirse giriş ekranına geri dönülür.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Prim hesabı piyasa değerlerini veritabanındaki PrimTarifeleri tablosundan okur.
            Models.Tarife.Yukleyici = () => new TarifeIslemleri().Hepsi();

            while (true)
            {
                using (GirisForm giris = new GirisForm())
                {
                    if (giris.ShowDialog() != DialogResult.OK) return;
                }

                AnaForm ana = new AnaForm();
                Application.Run(ana);

                try { new KullaniciIslemleri().CikisYap(); }
                catch (Exception) { /* çıkış logu yazılamazsa kapanış engellenmesin */ }

                if (!ana.OturumKapatildi) return;
            }
        }
    }
}
