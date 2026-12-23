using System;
using System.Windows.Forms;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Müşteri paneli ana sayfası.</summary>
    public class MusteriOzetPaneli : UserControl
    {
        /// <summary>Menü sayfası açma isteği (sayfa anahtarı).</summary>
        public event Action<string> SayfaIstendi;

        public MusteriOzetPaneli() { Text = "Ana sayfa"; }
    }
}
