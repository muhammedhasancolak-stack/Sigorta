using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// "Telefonumu bağla": bilgisayarla Bluetooth üzerinden eşleşmiş cihazlar listelenir, kullanıcı telefonunu seçer.
    /// QR ile girişte bu telefonun yakında olduğu kontrol edilir. (1.0'da Profil > Hesap ayarlarına taşınacak.)
    /// Kontroller kodla oluşturulur.
    /// </summary>
    public class TelefonBaglaForm : Form
    {
        private readonly KullaniciIslemleri kullanicilar = new KullaniciIslemleri();
        private readonly BluetoothYakinlik bluetooth = new BluetoothYakinlik();

        private readonly Label lblDurum = new Label();
        private readonly ListBox lstCihazlar = new ListBox();
        private readonly Button btnBagla = new Button();
        private readonly Button btnDene = new Button();
        private readonly Button btnKaldir = new Button();
        private readonly Button btnKapat = new Button();

        public TelefonBaglaForm()
        {
            Text = "Telefonumu bağla";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(520, 380);

            Label lblAciklama = new Label
            {
                Text = "QR ile giriş yaparken bilgisayar, telefonunun Bluetooth ile yakında olduğunu kontrol eder "
                     + "(telefon uzaktaysa giriş yapılamaz). Telefonun önce Windows Ayarlar > Bluetooth ve cihazlar "
                     + "bölümünden bu bilgisayarla eşleştirilmiş olmalı.",
                Location = new Point(16, 14), Size = new Size(488, 58)
            };
            lblDurum.Location = new Point(16, 78);
            lblDurum.Size = new Size(488, 22);
            lblDurum.Font = Tema.KalinYazi;

            Label lblListe = new Label { Text = "Bu bilgisayarla eşleşmiş cihazlar:", Location = new Point(16, 108), AutoSize = true };
            lstCihazlar.Location = new Point(16, 130);
            lstCihazlar.Size = new Size(488, 160);

            btnBagla.Name = "btnBagla";
            btnBagla.Text = "Seçili cihazı bağla";
            btnBagla.Location = new Point(16, 300);
            btnBagla.Size = new Size(160, 32);
            btnBagla.Click += btnBagla_Click;

            btnDene.Name = "btnDene";
            btnDene.Text = "Yakınlığı dene";
            btnDene.Location = new Point(184, 300);
            btnDene.Size = new Size(130, 32);
            btnDene.Click += btnDene_Click;

            btnKaldir.Name = "btnSil";   // tema: tehlikeli (kırmızı) buton
            btnKaldir.Text = "Bağlantıyı kaldır";
            btnKaldir.Location = new Point(322, 300);
            btnKaldir.Size = new Size(150, 32);
            btnKaldir.Click += btnKaldir_Click;

            btnKapat.Name = "btnKapat";
            btnKapat.Text = "Kapat";
            btnKapat.Location = new Point(404, 340);
            btnKapat.Size = new Size(100, 30);
            btnKapat.DialogResult = DialogResult.Cancel;
            CancelButton = btnKapat;

            Controls.AddRange(new Control[] { lblAciklama, lblDurum, lblListe, lstCihazlar, btnBagla, btnDene, btnKaldir, btnKapat });
            Tema.Uygula(this);
            Load += (s, e) => Yenile();
        }

        /// <summary>Bağlı telefonu ve eşleşmiş cihaz listesini gösterir.</summary>
        private void Yenile()
        {
            string ad;
            string adres = kullanicilar.BagliTelefon(Oturum.Aktif.KullaniciId, out ad);
            lblDurum.Text = adres == null ? "Bağlı telefon yok: QR girişinde Bluetooth kontrolü yapılmıyor."
                                          : "Bağlı telefon: " + (ad ?? adres);
            lblDurum.ForeColor = adres == null ? Tema.Uyari : Tema.Basari;
            btnKaldir.Enabled = btnDene.Enabled = adres != null;

            lstCihazlar.Items.Clear();
            if (!BluetoothYakinlik.BluetoothAcikMi())
            {
                lstCihazlar.Items.Add("(Bu bilgisayarda Bluetooth kapalı ya da yok)");
                btnBagla.Enabled = false;
                return;
            }
            try
            {
                foreach (EslesmisCihaz c in bluetooth.EslesmisCihazlar()) lstCihazlar.Items.Add(c);
                // Bağlı telefon listede varsa seçili gelsin
                EslesmisCihaz bagli = lstCihazlar.Items.OfType<EslesmisCihaz>().FirstOrDefault(c => c.Adres == adres);
                if (bagli != null) lstCihazlar.SelectedItem = bagli;
                btnBagla.Enabled = lstCihazlar.Items.Count > 0;
                if (lstCihazlar.Items.Count == 0) lstCihazlar.Items.Add("(Eşleşmiş cihaz yok – önce telefonu Windows'ta eşleştirin)");
            }
            catch (Exception ex)
            {
                lstCihazlar.Items.Add("(Bluetooth cihazları okunamadı: " + ex.Message + ")");
                btnBagla.Enabled = false;
            }
        }

        private void btnBagla_Click(object sender, EventArgs e)
        {
            EslesmisCihaz c = lstCihazlar.SelectedItem as EslesmisCihaz;
            if (c == null)
            {
                MessageBox.Show("Listeden telefonunuzu seçin.", "Telefonumu bağla", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                kullanicilar.TelefonBagla(Oturum.Aktif.KullaniciId, c.Adres, c.Ad);
                Yenile();
                MessageBox.Show(c.Ad + " bağlandı. QR ile girişte bu telefonun yakında olması gerekecek.\n\n"
                    + "\"Yakınlığı dene\" ile şimdi kontrol edebilirsiniz.", "Telefonumu bağla",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Telefon bağlanamadı:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void btnDene_Click(object sender, EventArgs e)
        {
            string ad;
            string adres = kullanicilar.BagliTelefon(Oturum.Aktif.KullaniciId, out ad);
            if (adres == null) return;

            btnDene.Enabled = false;
            lblDurum.Text = "Telefonun aranıyor… (en çok " + GirisForm.BluetoothBeklemeSaniye + " sn)";
            lblDurum.ForeColor = Tema.IkincilMetin;
            bool yakinda = await bluetooth.YakindaMiAsync(adres, TimeSpan.FromSeconds(GirisForm.BluetoothBeklemeSaniye));
            if (IsDisposed) return;   // arama sürerken pencere kapatıldı
            Yenile();
            MessageBox.Show(yakinda ? "Telefonun yakında, QR ile giriş yapılabilir."
                                    : "Telefon bulunamadı. Telefonun Bluetooth'u açık ve yakında mı?",
                "Yakınlık kontrolü", MessageBoxButtons.OK, yakinda ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private void btnKaldir_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Bağlı telefon kaldırılsın mı? QR ile girişte Bluetooth kontrolü yapılmayacak.",
                    "Bağlantıyı kaldır", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            kullanicilar.TelefonKaldir(Oturum.Aktif.KullaniciId);
            Yenile();
        }
    }
}
