using System;
using System.Drawing;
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

        // Kart düzeni (onaylı maket): üst başlık, kaydırılabilir kart alanı, alt buton çubuğu
        private PencereBasligi baslik;
        private Panel icerik;

        /// <summary>Yeni müşteri eklemek için.</summary>
        public MusteriDetayForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            Text = "Yeni Müşteri";
            KartDuzeni();
        }

        /// <summary>Var olan müşteriyi düzenlemek için.</summary>
        public MusteriDetayForm(int musteriId) : this()
        {
            this.musteriId = musteriId;
            Text = "Müşteri Düzenle";
        }

        /// <summary>
        /// Kart düzeni: "Kişisel bilgiler" ve "İletişim bilgileri" kartları alt alta; altta İptal + Kaydet.
        /// Kontroller (adları, olayları) tasarımcıdakilerle aynıdır; yalnızca yerleri değişir.
        /// </summary>
        private void KartDuzeni()
        {
            SuspendLayout();
            baslik = new PencereBasligi();
            AltCubuk alt = new AltCubuk();
            icerik = PencereDuzeni.IcerikAlani();

            const int pencereGenisligi = 560;
            int genislik = pencereGenisligi - 2 * PencereDuzeni.Kenar;

            // Kartlar tema boyamasından sonra oluşturulur; içine taşınan kutular zaten boyanmıştır.
            KartPanel kartKisisel = new KartPanel { Font = Tema.Yazi, Text = "Kişisel bilgiler", TabIndex = 0 };
            KartPanel kartIletisim = new KartPanel { Font = Tema.Yazi, Text = "İletişim bilgileri", TabIndex = 1 };
            PencereDuzeni.KartDoldur(kartKisisel, genislik, lblAd, txtAd, lblSoyad, txtSoyad, lblTc, txtTc, lblDogum, dtpDogum);
            PencereDuzeni.KartDoldur(kartIletisim, genislik, lblTelefon, txtTelefon, lblEposta, txtEposta, lblAdres, txtAdres);

            int x = PencereDuzeni.Kenar, y = PencereDuzeni.UstBosluk;
            kartKisisel.Location = new Point(x, y);
            kartIletisim.Location = new Point(x, kartKisisel.Bottom + PencereDuzeni.KartAraligi);
            icerik.Controls.Add(kartKisisel);
            icerik.Controls.Add(kartIletisim);

            // Makette İptal ikincil (beyaz) buton; tema "btnIptal" adını kırmızı çizdiği için ad değişir.
            PencereDuzeni.IkincilYap(btnIptal, "btnVazgec", Tema.Ikon.Vazgec);
            alt.SagaEkle(btnKaydet, btnIptal);   // Kaydet en sağda

            PencereDuzeni.Kur(this, pencereGenisligi, kartIletisim.Bottom, baslik, icerik, alt);
            BasligiGuncelle(null);
            ResumeLayout(true);
        }

        /// <summary>Üst başlık: yeni kayıtta "Yeni müşteri", düzenlemede ad soyad · TC (müşterinin durumu yok, rozet gösterilmez).</summary>
        private void BasligiGuncelle(Musteri m)
        {
            if (m == null)
                baslik.Ayarla("Yeni müşteri", "Yıldızlı (*) alanlar zorunludur.", null);
            else
                baslik.Ayarla("Müşteri düzenle", PoliceDetayForm.AltBaslikYazisi(m.AdSoyad, "TC " + m.TcKimlikNo, m.Telefon), null);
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
                BasligiGuncelle(m);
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
