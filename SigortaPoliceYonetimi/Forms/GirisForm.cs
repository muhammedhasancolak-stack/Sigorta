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
            pnlBaslik.BackColor = Tema.KoyuAna;
            lblLogo.ForeColor = System.Drawing.Color.White;
            lblSlogan.ForeColor = Tema.AcikVurgu;
            lblHata.ForeColor = Tema.Hata;
            lblIpucu.ForeColor = Tema.IkincilMetin;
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

        /// <summary>QR kod gösterilir; telefondan onaylanınca oturum açılır (WhatsApp Web gibi).</summary>
        private void btnQr_Click(object sender, EventArgs e)
        {
            lblHata.Text = "";
            try
            {
                if (QrForm.GirisIcin(this)) DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                MessageBox.Show("QR ile giriş yapılamadı:\n" + ex.Message, "Telefonla giriş",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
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
                        + "Önce kullanıcı adı ve şifreyle giriş yapıp Dosya → \"Google Hesabımı Bağla\" menüsünü kullanın.",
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
