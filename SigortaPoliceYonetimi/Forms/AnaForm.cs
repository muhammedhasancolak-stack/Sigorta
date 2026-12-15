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
            lblDurum.Text = "Kullanıcı: " + kullanici + "  |  " + baglanti + "  |  Sürüm 0.6";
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
            mnuTarifeler.Visible = yonetici;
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

        private void mnuTarifeler_Click(object sender, EventArgs e)
        {
            using (TarifeForm frm = new TarifeForm())
                frm.ShowDialog(this);
        }

        private void mnuOturumKapat_Click(object sender, EventArgs e)
        {
            OturumKapatildi = true;
            Close();
        }

        /// <summary>Oturumdaki kullanıcıya Gmail hesabını bağlar; sonraki girişlerde "Google ile giriş" kullanılabilir.</summary>
        private async void mnuGoogleBagla_Click(object sender, EventArgs e)
        {
            if (Oturum.Aktif == null) return;
            if (!GoogleGiris.Ayarli)
            {
                MessageBox.Show("Google ile giriş henüz ayarlanmamış (GoogleGiris.config, bkz. docs/GOOGLE_GIRIS.md).",
                    "Google hesabı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            KullaniciIslemleri islemler = new KullaniciIslemleri();
            string mevcut = islemler.BagliGoogleHesabi(Oturum.Aktif.KullaniciId);
            if (mevcut != null && MessageBox.Show("Bu kullanıcıya bağlı Google hesabı: " + mevcut
                    + "\n\nBaşka bir hesapla değiştirmek ister misiniz?", "Google hesabı",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            mnuGoogleBagla.Enabled = false;
            lblDurum.Text = "Tarayıcıda Google girişi bekleniyor…";
            try
            {
                string eposta = await new GoogleGiris().EpostaAlAsync(TimeSpan.FromMinutes(2));
                Activate();
                islemler.GoogleHesabiBagla(Oturum.Aktif.KullaniciId, eposta);
                MessageBox.Show(eposta + " hesabı " + Oturum.Aktif.AdSoyad + " kullanıcısına bağlandı.\n"
                    + "Artık giriş ekranında \"Google ile giriş yap\" düğmesini kullanabilirsiniz.",
                    "Google hesabı bağlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (OperationCanceledException)
            {
                MessageBox.Show("Google girişi iptal edildi.", "Google hesabı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Google hesabı bağlanamadı:\n" + ex.Message, "Google hesabı",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                mnuGoogleBagla.Enabled = true;
                AnaForm_Load(this, EventArgs.Empty);   // durum çubuğunu yenile
            }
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
