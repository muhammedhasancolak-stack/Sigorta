using System;
using System.Data;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Poliçe oluşturma / düzenleme formu.
    /// Seçilen türe göre KaskoPolice, TrafikPolice veya KonutPolice nesnesi üretilir;
    /// prim, nesnenin gerçek türüne göre çok şekilli PrimHesapla() ile hesaplanır.
    /// </summary>
    public partial class PoliceDetayForm : Form
    {
        private readonly PoliceIslemleri policeIslemleri = new PoliceIslemleri();
        private readonly MusteriIslemleri musteriIslemleri = new MusteriIslemleri();
        private readonly int policeId;   // 0 ise yeni poliçe

        public PoliceDetayForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            // Türler SigortaTurleri tablosundan, seçenekler PrimTarifeleri'nden gelir (kodda sabit liste yok).
            foreach (DataRow r in new TarifeIslemleri().SigortaTurleri().Rows)
                cmbTur.Items.Add(r["TurKodu"].ToString());
            cmbAracTuru.Items.AddRange(Tarife.Secenekler("Trafik", "Tavan.").ToArray());
            cmbIl.Items.AddRange(Tarife.Secenekler("Trafik", "Il.").ToArray());
            cmbYapiTarzi.Items.AddRange(Tarife.Secenekler("Konut", "BirimBedel.").ToArray());
            cmbDurum.Items.AddRange(new object[] { "Aktif", "Iptal", "SuresiDoldu" });
            nudModelYili.Maximum = DateTime.Today.Year + 1;
            Text = "Yeni Poliçe";
        }

        public PoliceDetayForm(int policeId) : this()
        {
            this.policeId = policeId;
            Text = "Poliçe Düzenle";
            // Kayıtlı poliçenin belgesi; veritabanındaki son kayıtlı hâli kullanılır (kaydedilmemiş değişiklikler değil).
            BelgePdf.ButonEkle(btnKaydet, () => DisariAktarma.DosyaKaydet("PDF dosyası (*.pdf)|*.pdf",
                "Police_" + txtPoliceNo.Text, yol =>
                {
                    Police p = policeIslemleri.Getir(policeId);
                    BelgePdf.PoliceBelgesi(yol, p, p == null ? null : musteriIslemleri.Getir(p.MusteriId));
                }));
        }

        private void PoliceDetayForm_Load(object sender, EventArgs e)
        {
            try
            {
                cmbMusteri.DisplayMember = "Gosterim";
                cmbMusteri.ValueMember = "MusteriId";
                cmbMusteri.DataSource = musteriIslemleri.SecimListesi();

                if (policeId == 0)
                {
                    dtpBaslangic.Value = DateTime.Today;
                    dtpBitis.Value = DateTime.Today.AddYears(1);
                    cmbDurum.SelectedItem = "Aktif";
                    cmbAracTuru.SelectedIndex = 0;
                    cmbIl.SelectedItem = TrafikPolice.VarsayilanIl;
                    cmbYapiTarzi.SelectedItem = KonutPolice.VarsayilanYapiTarzi;
                    cmbTur.SelectedIndex = 0;      // TurDegisti olayı poliçe numarasını üretir
                }
                else
                {
                    Doldur(policeIslemleri.Getir(policeId));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Form yüklenemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
            }
        }

        /// <summary>Düzenlenecek poliçenin bilgilerini, gerçek türüne göre ekrana yazar.</summary>
        private void Doldur(Police p)
        {
            if (p == null) throw new InvalidOperationException("Poliçe bulunamadı.");

            cmbTur.SelectedItem = p.Tur;
            cmbTur.Enabled = false;                // kayıtlı poliçenin türü değiştirilemez
            txtPoliceNo.Text = p.PoliceNo;
            cmbMusteri.SelectedValue = p.MusteriId;
            dtpBaslangic.Value = p.BaslangicTarihi;
            dtpBitis.Value = p.BitisTarihi;
            nudTeminat.Value = p.TeminatTutari;
            cmbDurum.SelectedItem = p.Durum;

            KaskoPolice kasko = p as KaskoPolice;
            TrafikPolice trafik = p as TrafikPolice;
            KonutPolice konut = p as KonutPolice;

            if (kasko != null)
            {
                txtKaskoPlaka.Text = kasko.Plaka;
                txtMarkaModel.Text = kasko.MarkaModel;
                nudModelYili.Value = kasko.ModelYili;
                nudAracDegeri.Value = kasko.AracDegeri;
                nudHasarsizlik.Value = kasko.HasarsizlikYili;
            }
            else if (trafik != null)
            {
                txtTrafikPlaka.Text = trafik.Plaka;
                cmbAracTuru.SelectedItem = trafik.AracTuru;
                cmbIl.SelectedItem = trafik.Il;
                nudBasamak.Value = trafik.Basamak;
            }
            else if (konut != null)
            {
                txtKonutAdres.Text = konut.KonutAdresi;
                nudMetrekare.Value = konut.Metrekare;
                nudDeprem.Value = konut.DepremBolgesi;
                nudBinaYasi.Value = konut.BinaYasi;
                cmbYapiTarzi.SelectedItem = konut.YapiTarzi;
            }

            PrimiGoster(p);
        }

        private void cmbTur_SelectedIndexChanged(object sender, EventArgs e)
        {
            string tur = cmbTur.SelectedItem as string;
            grpKasko.Visible = tur == "Kasko";
            grpTrafik.Visible = tur == "Trafik";
            grpKonut.Visible = tur == "Konut";

            // Kaskoda teminat araç değeri, konutta DASK sigorta bedelidir; yalnızca trafikte girilir.
            nudTeminat.Enabled = tur == "Trafik";
            if (tur == "Trafik" && policeId == 0) nudTeminat.Value = TrafikPolice.VarsayilanTeminat;

            lblPrim.Text = "-";
            txtBilgi.Clear();

            if (policeId == 0 && tur != null)
            {
                try { txtPoliceNo.Text = policeIslemleri.YeniPoliceNo(tur); }
                catch (Exception ex) { txtPoliceNo.Text = ""; txtBilgi.Text = "Poliçe no alınamadı: " + ex.Message; }
            }
        }

        /// <summary>
        /// Formdaki bilgilerden seçilen türde poliçe nesnesi üretir.
        /// Değişkenin tipi taban sınıf (Police), nesnenin kendisi alt sınıftır.
        /// Geçersiz veri, ilgili sınıfın kurucusunda ArgumentException fırlatır.
        /// </summary>
        private Police NesneOlustur()
        {
            if (cmbMusteri.SelectedValue == null)
                throw new ArgumentException("Lütfen bir müşteri seçin.");

            string no = txtPoliceNo.Text;
            int musteriId = Convert.ToInt32(cmbMusteri.SelectedValue);
            DateTime bas = dtpBaslangic.Value.Date;
            DateTime bit = dtpBitis.Value.Date;

            Police p;
            switch (cmbTur.SelectedItem as string)
            {
                case "Kasko":
                    p = new KaskoPolice(no, musteriId, bas, bit, txtKaskoPlaka.Text, txtMarkaModel.Text,
                        (int)nudModelYili.Value, nudAracDegeri.Value, (int)nudHasarsizlik.Value);
                    break;
                case "Trafik":
                    p = new TrafikPolice(no, musteriId, bas, bit, txtTrafikPlaka.Text,
                        cmbAracTuru.SelectedItem as string, nudTeminat.Value,
                        cmbIl.SelectedItem as string, (int)nudBasamak.Value);
                    break;
                case "Konut":
                    p = new KonutPolice(no, musteriId, bas, bit, txtKonutAdres.Text,
                        (int)nudMetrekare.Value, (int)nudDeprem.Value, (int)nudBinaYasi.Value,
                        cmbYapiTarzi.SelectedItem as string);
                    break;
                case null:
                    throw new ArgumentException("Lütfen poliçe türünü seçin.");
                default:
                    throw new ArgumentException(cmbTur.SelectedItem + " türü tanımlı ancak poliçe sınıfı henüz yazılmadı.");
            }

            p.PoliceId = policeId;
            p.Durum = cmbDurum.SelectedItem as string ?? "Aktif";
            return p;
        }

        /// <summary>Çok şekillilik: hangi alt sınıf olursa olsun aynı çağrı, farklı hesap.</summary>
        private void PrimiGoster(Police p)
        {
            lblPrim.Text = p.PrimHesapla().ToString();
            txtBilgi.Text = p.BilgiYaz();
            if (!(p is TrafikPolice)) nudTeminat.Value = p.TeminatTutari;   // hesaplanan teminatı göster
        }

        private void btnHesapla_Click(object sender, EventArgs e)
        {
            try
            {
                PrimiGoster(NesneOlustur());
            }
            catch (ArgumentException ex)
            {
                lblPrim.Text = "-";
                MessageBox.Show(ex.Message.Split('\r', '\n')[0], "Eksik / hatalı bilgi",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnKaydet_Click(object sender, EventArgs e)
        {
            try
            {
                Police p = NesneOlustur();

                if (policeId == 0) policeIslemleri.Ekle(p);
                else policeIslemleri.Guncelle(p);

                MessageBox.Show(p.PoliceNo + " kaydedildi.\nPrim: " + p.PrimHesapla(),
                    "Kaydedildi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message.Split('\r', '\n')[0], "Eksik / hatalı bilgi",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kayıt sırasında hata:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnVazgec_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
