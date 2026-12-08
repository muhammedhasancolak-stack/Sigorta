using System;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;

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
            string baglanti;
            try
            {
                baglanti = new VeriTabani().BaglantiyiTest() ? "Veritabanı bağlı" : "Veritabanına bağlanılamadı (App.config'i kontrol edin)";
            }
            catch (Exception ex)
            {
                baglanti = ex.Message;
            }
            lblDurum.Text = baglanti + "  |  Sürüm 0.3 (Hafta 3)";
        }

        private void mnuMusteriler_Click(object sender, EventArgs e)
        {
            using (MusteriListeForm frm = new MusteriListeForm())
                frm.ShowDialog(this);
        }

        private void mnuPoliceListesi_Click(object sender, EventArgs e)
        {
            using (PoliceListeForm frm = new PoliceListeForm())
                frm.ShowDialog(this);
        }

        private void mnuYeniPolice_Click(object sender, EventArgs e)
        {
            using (PoliceDetayForm frm = new PoliceDetayForm())
                frm.ShowDialog(this);
        }

        private void mnuPrimListesi_Click(object sender, EventArgs e)
        {
            using (PrimListesiForm frm = new PrimListesiForm())
                frm.ShowDialog(this);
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
