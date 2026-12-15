using System;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Ana menü formu. Menüler giriş yapan kullanıcının rolüne göre açılır:
    /// Acente: müşteri, poliçe, hasar bildirimi · Hasar uzmanı: poliçe listesi, hasar kararı · Yönetici: hepsi.
    /// </summary>
    public partial class AnaForm : Form
    {
        /// <summary>Kullanıcı "Oturumu Kapat" dediyse true; Program giriş ekranına döner.</summary>
        public bool OturumKapatildi { get; private set; }

        public AnaForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            lblBaslik.ForeColor = Tema.KoyuAna;
            lblAltBaslik.ForeColor = Tema.IkincilMetin;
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

            YetkileriUygula();
            string kullanici = Oturum.Aktif == null ? "Giriş yapılmadı" : Oturum.Aktif.ToString();
            lblDurum.Text = "Kullanıcı: " + kullanici + "  |  " + baglanti + "  |  Sürüm 0.5 (Hafta 5)";
            if (Oturum.Aktif != null)
                lblAltBaslik.Text = "Hoş geldiniz, " + Oturum.Aktif.AdSoyad + " · " + Oturum.Aktif.RolAdi;
        }

        /// <summary>Rol bazlı menü: kullanıcının yetkisi olmayan menüler gizlenir.</summary>
        private void YetkileriUygula()
        {
            bool acente = Oturum.Yetkili(KullaniciRolu.Acente);
            bool yonetici = Oturum.Yetkili();   // yalnızca yönetici için true

            mnuMusteriler.Visible = acente;
            mnuYeniPolice.Visible = acente;
            mnuOdemeler.Visible = acente;
            mnuRaporlar.Visible = yonetici;
            // Poliçe listesi, prim listesi ve hasarlar tüm rollere açık (hasar uzmanı inceleme yapar).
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

        private void mnuHasarlar_Click(object sender, EventArgs e)
        {
            using (HasarListeForm frm = new HasarListeForm())
                frm.ShowDialog(this);
        }

        private void mnuRaporlar_Click(object sender, EventArgs e)
        {
            using (RaporForm frm = new RaporForm())
                frm.ShowDialog(this);
        }

        private void mnuOturumKapat_Click(object sender, EventArgs e)
        {
            OturumKapatildi = true;
            Close();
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
