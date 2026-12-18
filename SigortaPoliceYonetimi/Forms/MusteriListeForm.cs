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
            KutuCercevesi.Yerlestir(txtAra);
            FiltreleriDiz();
            DisariAktarma.ButonEkle(pnlAlt, "Musteriler", () => new[] { new AktarilacakTablo("Müşteriler", dgvMusteriler) });
        }

        /// <summary>
        /// Arama çubuğunu yuvarlak çerçeveye göre dizer: etiket ile kutu arasında 8 px; ikisi sağdaki butonlarla aynı
        /// orta çizgide. Panel çerçeve kırpılmayacak kadar uzatılır. Ölçüler tema yazı tipinden sonraki gerçek boyutlardır.
        /// </summary>
        private void FiltreleriDiz()
        {
            const int bosluk = 8, kenar = 10;
            int yarim = KutuCercevesi.Yukseklik / 2;
            int orta = Math.Max(btnYeni.Top + btnYeni.Height / 2, kenar + yarim);
            if (lblAra.AutoSize) lblAra.Size = lblAra.PreferredSize;
            lblAra.Location = new System.Drawing.Point(12, orta - lblAra.Height / 2);
            txtAra.Location = new System.Drawing.Point(lblAra.Right + bosluk + KutuCercevesi.PayX, orta - txtAra.Height / 2);
            pnlUst.Height = orta + yarim + kenar;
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
