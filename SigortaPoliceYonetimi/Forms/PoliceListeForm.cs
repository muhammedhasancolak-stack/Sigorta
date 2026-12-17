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

        public PoliceListeForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            DisariAktarma.ButonEkle(pnlAlt, "Policeler", () => new[] { new AktarilacakTablo("Poliçeler", dgvPoliceler) });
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
                lblKayitSayisi.Text = dgvPoliceler.Rows.Count + " poliçe";
            }
            catch (ArgumentException ex)
            {
                lblKayitSayisi.Text = ex.Message;   // ör. ters tarih aralığı: listeyi bozmadan uyar
            }
            catch (Exception ex)
            {
                MessageBox.Show("Poliçeler yüklenemedi:\n" + ex.Message, "Veritabanı hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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
            if (e.RowIndex >= 0) btnDuzenle_Click(sender, e);
        }

        private void btnKapat_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
