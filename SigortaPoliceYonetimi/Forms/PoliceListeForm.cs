using System;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Poliçeleri DataGridView'de listeler; türe göre filtre ve arama.</summary>
    public partial class PoliceListeForm : Form
    {
        private readonly PoliceIslemleri islemler = new PoliceIslemleri();
        private readonly SatirSecimi secim;
        private string kayitYazisi = "";   // "11 poliçe" ya da hata mesajı; seçim sayısı başına eklenir

        public PoliceListeForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            foreach (Control kutu in new Control[] { cmbTur, txtAra, dtpBas, dtpSon })
                KutuCercevesi.Yerlestir(kutu);
            FiltreleriDiz();
            DisariAktarma.ButonEkle(pnlAlt, "Policeler", () => new[] { new AktarilacakTablo("Poliçeler", dgvPoliceler) });
            secim = SatirSecimi.Ekle(dgvPoliceler);
            // Tablo AllCells ile boyutlandığı için seçim sütunu sabit 42 px kalsın.
            dgvPoliceler.Columns[SatirSecimi.SutunAdi].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            dgvPoliceler.Columns[SatirSecimi.SutunAdi].Width = 42;
            secim.SecimDegisti += KayitSayisiniGoster;
            cmbTur.Items.Add("Tümü");
            foreach (System.Data.DataRow r in new TarifeIslemleri().SigortaTurleri().Rows)
                cmbTur.Items.Add(r["TurKodu"].ToString());   // türler tablodan gelir
            cmbTur.SelectedIndex = 0;

            // Hasar uzmanı poliçeleri yalnızca görüntüler.
            bool acente = Oturum.Aktif == null || Oturum.Yetkili(KullaniciRolu.Acente);
            btnYeni.Visible = btnDuzenle.Visible = btnSil.Visible = btnIptal.Visible = acente;

            // Tarih filtresi varsayılan olarak bu yıl; kutu işaretlenince uygulanır.
            dtpBas.Value = new DateTime(DateTime.Today.Year, 1, 1);
            dtpSon.Value = new DateTime(DateTime.Today.Year, 12, 31);
            dtpBas.Enabled = dtpSon.Enabled = false;
        }

        /// <summary>
        /// Filtre çubuğunu yuvarlak çerçevelere göre dizer: etiket ile kutusu arasında 8 px, çerçeve ile sonraki öğe
        /// arasında 16 px boşluk. 1. satır sağdaki butonlarla aynı orta çizgide, 2. satır (tarih aralığı) onun altında;
        /// etiketler çerçevenin dikey ortasına hizalanır, panel çerçeveler kırpılmayacak kadar uzatılır.
        /// Ölçüler tema yazı tipi uygulandıktan sonraki gerçek boyutlardan hesaplanır.
        /// </summary>
        private void FiltreleriDiz()
        {
            const int bosluk = 8, grupBoslugu = 16, satirBoslugu = 10, kenar = 10;
            int yarim = KutuCercevesi.Yukseklik / 2;
            int orta1 = Math.Max(btnYeni.Top + btnYeni.Height / 2, kenar + yarim);
            int x = Yerles(lblTur, 12, orta1, false) + bosluk;
            x = Yerles(cmbTur, x, orta1, true) + grupBoslugu;
            x = Yerles(lblAra, x, orta1, false) + bosluk;
            Yerles(txtAra, x, orta1, true);

            int orta2 = orta1 + 2 * yarim + satirBoslugu;
            x = Yerles(chkTarih, 12, orta2, false) + bosluk;
            x = Yerles(dtpBas, x, orta2, true) + bosluk;
            x = Yerles(lblTire, x, orta2, false) + bosluk;
            Yerles(dtpSon, x, orta2, true);
            pnlUst.Height = orta2 + yarim + kenar;
        }

        /// <summary>
        /// Öğeyi verilen sol kenardan başlatıp dikey ortaya koyar; çerçeveli kutuda sol kenar çerçevenin kenarıdır
        /// (kutu <see cref="KutuCercevesi.PayX"/> içeride). Öğenin (ya da çerçevesinin) sağ kenarını döndürür.
        /// </summary>
        private static int Yerles(Control c, int sol, int orta, bool cerceveli)
        {
            if (c.AutoSize && (c is Label || c is CheckBox)) c.Size = c.PreferredSize;   // yazı kutusunun AutoSize'ı yalnız boyunu ayarlar; genişliği korunmalı
            int pay = cerceveli ? KutuCercevesi.PayX : 0;
            c.Location = new System.Drawing.Point(sol + pay, orta - c.Height / 2);
            return c.Right + pay;
        }

        /// <summary>Seçili poliçeyi kapatır (iptal). İşlem IDisposable LogYazici ile loglanır.</summary>
        private void btnIptal_Click(object sender, EventArgs e)
        {
            int? id = SeciliPoliceId();
            if (id == null)
            {
                MessageBox.Show("Lütfen bir poliçe seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string policeNo = dgvPoliceler.CurrentRow.Cells["Poliçe No"].Value.ToString();
            string neden = Microsoft.VisualBasic.Interaction.InputBox(
                policeNo + " numaralı poliçenin iptal nedenini yazın:", "Poliçe iptali", "Müşteri talebi");
            if (string.IsNullOrWhiteSpace(neden)) return;   // vazgeçildi

            try
            {
                islemler.IptalEt(id.Value, neden);
                MessageBox.Show(policeNo + " iptal edildi ve işlem loglandı.", "İptal edildi",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                Listele();
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message, "İptal edilemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("İptal sırasında hata:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool yuklendi;   // form açılmadan filtre olayları sorgu çalıştırmasın

        private void PoliceListeForm_Load(object sender, EventArgs e)
        {
            yuklendi = true;
            Listele();
        }

        private void Listele()
        {
            try
            {
                string tur = cmbTur.SelectedIndex <= 0 ? "" : cmbTur.SelectedItem.ToString();
                dtpBas.Enabled = dtpSon.Enabled = chkTarih.Checked;
                if (chkTarih.Checked)
                    dgvPoliceler.DataSource = islemler.Listele(tur, txtAra.Text, dtpBas.Value, dtpSon.Value);
                else
                    dgvPoliceler.DataSource = islemler.Listele(tur, txtAra.Text);
                dgvPoliceler.Columns["PoliceId"].Visible = false;
                dgvPoliceler.Columns["Prim"].DefaultCellStyle.Format = "N2";
                dgvPoliceler.Columns["Teminat"].DefaultCellStyle.Format = "N0";
                kayitYazisi = dgvPoliceler.Rows.Count + " poliçe";
                KayitSayisiniGoster();
            }
            catch (ArgumentException ex)
            {
                kayitYazisi = ex.Message;   // ör. ters tarih aralığı: listeyi bozmadan uyar
                KayitSayisiniGoster();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Poliçeler yüklenemedi:\n" + ex.Message, "Veritabanı hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>Alt çubuktaki sayı: işaretli satır varsa başına "n seçili  ·  " eklenir.</summary>
        private void KayitSayisiniGoster()
        {
            int n = secim.SeciliSayisi;
            lblKayitSayisi.Text = (n > 0 ? n + " seçili  ·  " : "") + kayitYazisi;
        }

        private int? SeciliPoliceId()
        {
            if (dgvPoliceler.CurrentRow == null) return null;
            return Convert.ToInt32(dgvPoliceler.CurrentRow.Cells["PoliceId"].Value);
        }

        private void Filtre_Changed(object sender, EventArgs e)
        {
            if (yuklendi) Listele();
        }

        private void btnYeni_Click(object sender, EventArgs e)
        {
            using (PoliceDetayForm frm = new PoliceDetayForm())
            {
                if (frm.ShowDialog(this) == DialogResult.OK) Listele();
            }
        }

        private void btnDuzenle_Click(object sender, EventArgs e)
        {
            int? id = SeciliPoliceId();
            if (id == null)
            {
                MessageBox.Show("Lütfen bir poliçe seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (PoliceDetayForm frm = new PoliceDetayForm(id.Value))
            {
                if (frm.ShowDialog(this) == DialogResult.OK) Listele();
            }
        }

        private void btnSil_Click(object sender, EventArgs e)
        {
            int? id = SeciliPoliceId();
            if (id == null) return;

            string policeNo = dgvPoliceler.CurrentRow.Cells["Poliçe No"].Value.ToString();
            if (MessageBox.Show(policeNo + " numaralı poliçe silinsin mi?", "Silme onayı",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                islemler.Sil(id.Value);
                Listele();
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message, "Silinemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Silme sırasında hata:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void dgvPoliceler_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (secim.SecimSutunu(e.ColumnIndex)) return;   // onay kutusu sütunu düzenleme açmaz
            if (e.RowIndex >= 0) btnDuzenle_Click(sender, e);
        }

        private void btnKapat_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
