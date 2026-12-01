using System;
using System.Windows.Forms;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Ana menü formu. Hafta 1'de yalnızca iskelet olarak hazırlanmıştır;
    /// modül formları sonraki haftalarda bu menüye bağlanacaktır.
    /// </summary>
    public partial class AnaForm : Form
    {
        public AnaForm()
        {
            InitializeComponent();
        }

        private void AnaForm_Load(object sender, EventArgs e)
        {
            lblDurum.Text = "Hazır  |  Sürüm 0.1 (Hafta 1 – proje iskeleti)";
        }

        /// <summary>
        /// Henüz yazılmamış modüller için ortak bilgi mesajı.
        /// Menü öğesinin Tag özelliğinde modülün planlandığı hafta yazılıdır.
        /// </summary>
        private void HenuzHazirDegil_Click(object sender, EventArgs e)
        {
            var oge = (ToolStripMenuItem)sender;
            MessageBox.Show(
                $"\"{oge.Text}\" modülü {oge.Tag}. haftada eklenecektir.",
                "Geliştirme aşamasında",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void mnuCikis_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void mnuHakkinda_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
                "Sigorta Poliçe Yönetimi\n\n" +
                "Nesne Yönelimli Programlama Dersi Projesi\n" +
                "Muhammet Hasan Ali ÇOLAK – 363425016",
                "Hakkında",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }
}
