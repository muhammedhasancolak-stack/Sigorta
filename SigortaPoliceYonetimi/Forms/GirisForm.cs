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
    }
}
