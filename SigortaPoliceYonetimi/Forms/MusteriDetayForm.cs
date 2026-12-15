using System;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Müşteri ekleme ve güncelleme formu.</summary>
    public partial class MusteriDetayForm : Form
    {
        private readonly MusteriIslemleri islemler = new MusteriIslemleri();
        private readonly int musteriId;   // 0 ise yeni kayıt

        /// <summary>Yeni müşteri eklemek için.</summary>
        public MusteriDetayForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            Text = "Yeni Müşteri";
        }

        /// <summary>Var olan müşteriyi düzenlemek için.</summary>
        public MusteriDetayForm(int musteriId) : this()
        {
            this.musteriId = musteriId;
            Text = "Müşteri Düzenle";
        }

        private void MusteriDetayForm_Load(object sender, EventArgs e)
        {
            if (musteriId == 0) return;

            try
            {
                Musteri m = islemler.Getir(musteriId);
                if (m == null)
                {
                    MessageBox.Show("Müşteri bulunamadı.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    Close();
                    return;
                }

                txtAd.Text = m.Ad;
                txtSoyad.Text = m.Soyad;
                txtTc.Text = m.TcKimlikNo;
                txtTelefon.Text = m.Telefon;
                txtEposta.Text = m.Eposta;
                txtAdres.Text = m.Adres;
                if (m.DogumTarihi.HasValue)
                {
                    dtpDogum.Checked = true;
                    dtpDogum.Value = m.DogumTarihi.Value;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Müşteri yüklenemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
            }
        }

        private void btnKaydet_Click(object sender, EventArgs e)
        {
            try
            {
                // Doğrulama Musteri sınıfının kurucusunda ve property'lerinde yapılır.
                Musteri m = new Musteri(txtAd.Text, txtSoyad.Text, txtTc.Text, txtTelefon.Text, txtAdres.Text);
                m.Eposta = txtEposta.Text;
                m.DogumTarihi = dtpDogum.Checked ? dtpDogum.Value.Date : (DateTime?)null;

                if (musteriId == 0)
                {
                    islemler.Ekle(m);
                }
                else
                {
                    m.MusteriId = musteriId;
                    islemler.Guncelle(m);
                }

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message.Split('\r', '\n')[0], "Geçersiz bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message, "Kaydedilemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kayıt sırasında hata:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnIptal_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
