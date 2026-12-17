using System;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Müşterileri DataGridView'de listeler; arama, ekleme, düzenleme ve silme.</summary>
    public partial class MusteriListeForm : Form
    {
        private readonly MusteriIslemleri islemler = new MusteriIslemleri();

        public MusteriListeForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            DisariAktarma.ButonEkle(pnlAlt, "Musteriler", () => new[] { new AktarilacakTablo("Müşteriler", dgvMusteriler) });
        }

        private void MusteriListeForm_Load(object sender, EventArgs e)
        {
            Listele();
        }

        private void Listele()
        {
            try
            {
                dgvMusteriler.DataSource = islemler.Listele(txtAra.Text);
                dgvMusteriler.Columns["MusteriId"].Visible = false;
                lblKayitSayisi.Text = dgvMusteriler.Rows.Count + " müşteri";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Müşteriler yüklenemedi:\n" + ex.Message, "Veritabanı hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private int? SeciliMusteriId()
        {
            if (dgvMusteriler.CurrentRow == null) return null;
            return Convert.ToInt32(dgvMusteriler.CurrentRow.Cells["MusteriId"].Value);
        }

        private void txtAra_TextChanged(object sender, EventArgs e)
        {
            Listele();
        }

        private void btnYeni_Click(object sender, EventArgs e)
        {
            using (MusteriDetayForm frm = new MusteriDetayForm())
            {
                if (frm.ShowDialog(this) == DialogResult.OK) Listele();
            }
        }

        private void btnDuzenle_Click(object sender, EventArgs e)
        {
            int? id = SeciliMusteriId();
            if (id == null)
            {
                MessageBox.Show("Lütfen bir müşteri seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (MusteriDetayForm frm = new MusteriDetayForm(id.Value))
            {
                if (frm.ShowDialog(this) == DialogResult.OK) Listele();
            }
        }

        private void dgvMusteriler_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) btnDuzenle_Click(sender, e);
        }

        private void btnSil_Click(object sender, EventArgs e)
        {
            int? id = SeciliMusteriId();
            if (id == null) return;

            string adSoyad = dgvMusteriler.CurrentRow.Cells["Ad"].Value + " " + dgvMusteriler.CurrentRow.Cells["Soyad"].Value;
            if (MessageBox.Show(adSoyad + " silinsin mi?", "Silme onayı",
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

        private void btnKapat_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
