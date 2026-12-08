using System;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Poliçeleri DataGridView'de listeler; türe göre filtre ve arama.</summary>
    public partial class PoliceListeForm : Form
    {
        private readonly PoliceIslemleri islemler = new PoliceIslemleri();

        public PoliceListeForm()
        {
            InitializeComponent();
            cmbTur.Items.AddRange(new object[] { "Tümü", "Kasko", "Trafik", "Konut" });
            cmbTur.SelectedIndex = 0;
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
                dgvPoliceler.DataSource = islemler.Listele(tur, txtAra.Text);
                dgvPoliceler.Columns["PoliceId"].Visible = false;
                dgvPoliceler.Columns["Prim"].DefaultCellStyle.Format = "N2";
                dgvPoliceler.Columns["Teminat"].DefaultCellStyle.Format = "N0";
                lblKayitSayisi.Text = dgvPoliceler.Rows.Count + " poliçe";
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
