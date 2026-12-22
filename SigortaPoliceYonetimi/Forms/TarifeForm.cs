using System;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Prim tarifeleri (piyasa değerleri): yönetici her ay değişen tavan primleri, oranları ve
    /// birim bedelleri buradan günceller. Kod değişmeden yeni primler bu değerlerle hesaplanır.
    /// </summary>
    public partial class TarifeForm : Form
    {
        private readonly TarifeIslemleri islemler = new TarifeIslemleri();
        private bool yuklendi;
        private readonly SatirSecimi secim;
        /// <summary>Kayıt sayısı yazısının seçim öneki olmadan hâli.</summary>
        private string kayitMetni = "";

        public TarifeForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            UstCubuguDuzenle();
            secim = SatirSecimi.Ekle(dgvTarifeler);
            secim.SecimDegisti += KayitYaz;
            DisariAktarma.ButonEkle(pnlAlt, "Tarifeler", () => new[] { new AktarilacakTablo("Prim tarifeleri", dgvTarifeler) });
            lblBilgi.ForeColor = Tema.IkincilMetin;
            cmbTur.Items.Add("Tümü");
            foreach (DataRow r in islemler.SigortaTurleri().Rows)
                cmbTur.Items.Add(r["TurKodu"].ToString());
            cmbTur.SelectedIndex = 0;
        }

        /// <summary>
        /// Tür kutusunu yuvarlak çerçeveli yapar ve üst çubuğu çerçeveye göre dizer: "Tür:" etiketi, kutu ve bilgi
        /// yazısı aynı orta çizgide, aralarında 8 px boşluk; sağdaki buton da aynı çizgide. Panel üstte ve altta en az
        /// 10 px boşluk kalacak kadar yüksek tutulur. Tema.Uygula'dan sonra çağrılır.
        /// </summary>
        private void UstCubuguDuzenle()
        {
            KutuCercevesi.Yerlestir(cmbTur);
            pnlUst.Height = Math.Max(pnlUst.Height, KutuCercevesi.Yukseklik + 2 * 10);
            int orta = pnlUst.Height / 2;
            SatirDiz(lblTur.Left, orta, lblTur, cmbTur, lblBilgi);
            btnGuncelle.Top = orta - btnGuncelle.Height / 2;
        }

        /// <summary>
        /// Öğeleri soldan sağa aynı orta çizgide, aralarında 8 px boşlukla dizer. Yuvarlak çerçeveli kutularda
        /// çerçeve payı (<see cref="KutuCercevesi.PayX"/>) hesaba katılır. Son öğenin (çerçevesinin) sağ kenarını döndürür.
        /// </summary>
        private static int SatirDiz(int x, int orta, params Control[] ogeler)
        {
            foreach (Control c in ogeler)
            {
                if (c.AutoSize && (c is Label || c is CheckBox)) c.Size = c.PreferredSize;
                int pay = KutuCercevesi.Kayitli(c) ? KutuCercevesi.PayX : 0;
                c.Location = new System.Drawing.Point(x + pay, orta - c.Height / 2);
                x = c.Right + pay + 8;
            }
            return x - 8;
        }

        private void TarifeForm_Load(object sender, EventArgs e)
        {
            yuklendi = true;
            Listele();
        }

        private void Listele()
        {
            try
            {
                string tur = cmbTur.SelectedIndex <= 0 ? "" : cmbTur.SelectedItem.ToString();
                dgvTarifeler.DataSource = islemler.Listele(tur);
                dgvTarifeler.Columns["TarifeId"].Visible = false;
                dgvTarifeler.Columns["Değer"].DefaultCellStyle.Format = "#,##0.######";
                dgvTarifeler.Columns["Değer"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                dgvTarifeler.Columns["Açıklama"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                kayitMetni = dgvTarifeler.Rows.Count + " değer";
                KayitYaz();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Tarifeler yüklenemedi:\n" + ex.Message, "Veritabanı hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>Kayıt sayısını yazar; işaretli satır varsa başına "n seçili  ·  " eklenir.</summary>
        private void KayitYaz()
        {
            int n = secim.SeciliSayisi;
            lblKayit.Text = (n > 0 ? n + " seçili  ·  " : "") + kayitMetni;
        }

        private void cmbTur_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (yuklendi) Listele();
        }

        private void btnGuncelle_Click(object sender, EventArgs e)
        {
            if (dgvTarifeler.CurrentRow == null)
            {
                MessageBox.Show("Lütfen bir tarife satırı seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataGridViewRow satir = dgvTarifeler.CurrentRow;
            int id = Convert.ToInt32(satir.Cells["TarifeId"].Value);
            decimal eski = Convert.ToDecimal(satir.Cells["Değer"].Value);
            string ad = satir.Cells["Tür"].Value + " · " + satir.Cells["Parametre"].Value;

            string girdi = Microsoft.VisualBasic.Interaction.InputBox(
                ad + "\n" + satir.Cells["Açıklama"].Value + "\n\nYeni değer:", "Tarife güncelle",
                eski.ToString("0.######", CultureInfo.CurrentCulture));
            if (string.IsNullOrWhiteSpace(girdi)) return;   // vazgeçildi

            decimal yeni;
            if (!decimal.TryParse(girdi.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out yeni))
            {
                MessageBox.Show("Geçerli bir sayı girin (ör. 20092 veya 0,95).", "Hatalı değer",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                islemler.Guncelle(id, yeni);
                Listele();
                MessageBox.Show(ad + " güncellendi. Yeni poliçeler bu değerle hesaplanır;\n"
                    + "kayıtlı poliçelerin primi değişmez.", "Tarife güncellendi",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message.Split('\r', '\n')[0], "Hatalı değer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Güncelleme sırasında hata:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void dgvTarifeler_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            // Onay kutusuna hızlı iki tıklama güncelleme penceresini açmasın.
            if (e.RowIndex >= 0 && !secim.SecimSutunu(e.ColumnIndex)) btnGuncelle_Click(sender, e);
        }

        private void btnKapat_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
