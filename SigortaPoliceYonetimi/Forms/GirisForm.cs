using System;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Kullanıcı adı ve şifre ile giriş ekranı. Başarılı girişte oturum açılır.</summary>
    public partial class GirisForm : Form
    {
        private readonly KullaniciIslemleri islemler = new KullaniciIslemleri();
        private int hataliDeneme;

        public GirisForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            pnlBaslik.BackColor = Tema.MenuZemini;
            picLogo.Image = Logo.Ciz(96);
            picLogo.BackColor = pnlBaslik.BackColor;
            lblLogo.ForeColor = Tema.MenuMetin;
            lblSlogan.ForeColor = Tema.MenuIkincilMetin;
            lblGirisBaslik.ForeColor = Tema.KoyuAna;
            lblHata.ForeColor = Tema.Hata;
            lblIpucu.ForeColor = Tema.IkincilMetin;
            lblVeya.ForeColor = Tema.IkincilMetin;
            lblVeya.Paint += VeyaCizgileri;
        }

        /// <summary>"veya" yazısının iki yanına ince ayırıcı çizgi çizer.</summary>
        private void VeyaCizgileri(object sender, System.Windows.Forms.PaintEventArgs e)
        {
            int yazi = System.Windows.Forms.TextRenderer.MeasureText("veya", lblVeya.Font).Width + 16;
            int orta = lblVeya.Height / 2, sol = (lblVeya.Width - yazi) / 2;
            using (System.Drawing.Pen p = new System.Drawing.Pen(Tema.Kenarlik))
            {
                e.Graphics.DrawLine(p, 0, orta, sol, orta);
                e.Graphics.DrawLine(p, sol + yazi, orta, lblVeya.Width, orta);
            }
        }

        private void btnGiris_Click(object sender, EventArgs e)
        {
            lblHata.Text = "";
            try
            {
                Kullanici k = islemler.GirisYap(txtKullanici.Text, txtSifre.Text);
                if (k == null)
                {
                    hataliDeneme++;
                    lblHata.Text = "Kullanıcı adı veya şifre hatalı.";
                    txtSifre.Clear();
                    txtSifre.Focus();
                    if (hataliDeneme >= 3)
                    {
                        MessageBox.Show("3 kez hatalı giriş yapıldı. Uygulama kapanacak.", "Giriş engellendi",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        DialogResult = DialogResult.Cancel;
                    }
                    return;
                }
                DialogResult = DialogResult.OK;
            }
            catch (ArgumentException ex)
            {
                lblHata.Text = ex.Message;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Veritabanına bağlanılamadı. SQL Server'ın çalıştığını ve App.config'i kontrol edin.\n\n"
                    + ex.Message, "Bağlantı hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnVazgec_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
        }

        /// <summary>QR girişinde kayıtlı telefonun Bluetooth ile aranacağı en uzun süre (saniye).</summary>
        public const int BluetoothBeklemeSaniye = 10;

        /// <summary>
        /// QR + Bluetooth ile giriş (Windows'taki telefonla giriş gibi): QR telefonla okutulup onaylanır,
        /// ardından kullanıcının kayıtlı telefonunun Bluetooth ile yakında olduğu kontrol edilir.
        /// </summary>
        private async void btnQr_Click(object sender, EventArgs e)
        {
            lblHata.Text = "";
            try
            {
                if (QrForm.GirisIcin(this) && await BluetoothOnayi()) DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                Oturum.Kapat();
                MessageBox.Show("QR ile giriş yapılamadı:\n" + ex.Message, "Telefonla giriş",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>
        /// QR onayından sonra Bluetooth yakınlık kontrolü. Hesaba bağlı telefon yoksa uyarıyla geçilir;
        /// varsa ve telefon yakında bulunamazsa açılan oturum kapatılır.
        /// </summary>
        private async System.Threading.Tasks.Task<bool> BluetoothOnayi()
        {
            string cihazAdi;
            string adres = islemler.BagliTelefon(Oturum.Aktif.KullaniciId, out cihazAdi);
            if (adres == null)
            {
                MessageBox.Show("Hesabınıza bağlı telefon olmadığı için Bluetooth kontrolü yapılmadı.\n\n"
                    + "Daha güvenli giriş için sol menüdeki \"Telefonumu bağla\" ile telefonunuzu bağlayın.",
                    "Telefonla giriş", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return true;
            }

            bool yakinda = false;
            string neden = "Telefonunuz yakında bulunamadı. Telefonun Bluetooth'u açık ve yanınızda mı?";
            if (!BluetoothYakinlik.BluetoothAcikMi())
            {
                neden = "Bu bilgisayarın Bluetooth'u kapalı. Açıp tekrar deneyin.";
            }
            else
            {
                btnQr.Enabled = btnGiris.Enabled = btnGoogle.Enabled = false;
                string eskiMetin = btnQr.Text;
                btnQr.Text = "Telefonun Bluetooth ile aranıyor…";
                UseWaitCursor = true;
                try
                {
                    yakinda = await new BluetoothYakinlik().YakindaMiAsync(adres, TimeSpan.FromSeconds(BluetoothBeklemeSaniye));
                }
                finally
                {
                    UseWaitCursor = false;
                    btnQr.Text = eskiMetin;
                    btnQr.Enabled = btnGiris.Enabled = btnGoogle.Enabled = true;
                }
            }

            islemler.BluetoothKontrolLogla(yakinda);
            if (!yakinda)
            {
                Oturum.Kapat();
                lblHata.Text = "Bluetooth doğrulaması başarısız.";
                MessageBox.Show(neden, "Bluetooth doğrulaması", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            return yakinda;
        }

        /// <summary>Tarayıcıda Google girişi açılır; dönen Gmail adresi bir kullanıcıya bağlıysa oturum açılır.</summary>
        private async void btnGoogle_Click(object sender, EventArgs e)
        {
            lblHata.Text = "";
            if (!GoogleGiris.Ayarli)
            {
                MessageBox.Show("Google ile giriş henüz ayarlanmamış.\n\nUygulama klasöründeki GoogleGiris.config dosyasına "
                    + "Google Cloud'dan alınan Client ID yazılmalıdır (docs/GOOGLE_GIRIS.md).",
                    "Google ile giriş", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            btnGoogle.Enabled = btnGiris.Enabled = false;
            btnGoogle.Text = "Tarayıcıda Google girişi bekleniyor…";
            try
            {
                string eposta = await new GoogleGiris().EpostaAlAsync(TimeSpan.FromMinutes(2));
                Activate();   // tarayıcıdan uygulamaya geri dön

                Kullanici k = islemler.GoogleIleGiris(eposta);
                if (k == null)
                {
                    lblHata.Text = "Bu Google hesabı bir kullanıcıya bağlı değil.";
                    MessageBox.Show(eposta + " hesabı henüz bir kullanıcıya bağlanmamış.\n\n"
                        + "Önce kullanıcı adı ve şifreyle giriş yapıp sol menüdeki \"Google hesabımı bağla\" öğesini kullanın.",
                        "Google ile giriş", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                DialogResult = DialogResult.OK;
            }
            catch (OperationCanceledException)
            {
                lblHata.Text = "Google girişi iptal edildi.";
            }
            catch (TimeoutException ex)
            {
                lblHata.Text = ex.Message;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Google ile giriş yapılamadı:\n" + ex.Message, "Google ile giriş",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                if (!IsDisposed && DialogResult != DialogResult.OK)
                {
                    btnGoogle.Enabled = btnGiris.Enabled = true;
                    btnGoogle.Text = "Google ile giriş yap";
                }
            }
        }
    }
}
