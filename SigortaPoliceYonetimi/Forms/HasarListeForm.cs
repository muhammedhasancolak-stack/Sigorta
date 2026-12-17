using System;
using System.Data;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Hasar kayıtlarını listeler; duruma göre filtre, arama, yeni bildirim ve inceleme/karar.</summary>
    public partial class HasarListeForm : Form
    {
        private readonly HasarIslemleri islemler = new HasarIslemleri();
        private bool yuklendi;

        public HasarListeForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            DisariAktarma.ButonEkle(pnlAlt, "Hasarlar", () => new[] { new AktarilacakTablo("Hasarlar", dgvHasarlar) });
            cmbDurum.Items.AddRange(new object[] { "Tümü", "Beklemede", "Onaylandı", "Reddedildi" });
            cmbDurum.SelectedIndex = 0;

            // Hasar bildirimini acente (ve yönetici) açar; hasar uzmanı yalnızca inceler.
            btnYeni.Visible = Oturum.Aktif == null || Oturum.Yetkili(KullaniciRolu.Acente);
        }

        private void HasarListeForm_Load(object sender, EventArgs e)
        {
            yuklendi = true;
            Listele();
        }

        private static readonly string[] DurumDegerleri = { "", Hasar.Beklemede, Hasar.Onaylandi, Hasar.Reddedildi };

        private void Listele()
        {
            try
            {
                string durum = DurumDegerleri[Math.Max(0, cmbDurum.SelectedIndex)];
                DataTable t = islemler.Listele(durum, txtAra.Text);
                dgvHasarlar.DataSource = t;
                dgvHasarlar.Columns["HasarId"].Visible = false;
                dgvHasarlar.Columns["Talep"].DefaultCellStyle.Format = "N2";
                dgvHasarlar.Columns["Onaylanan"].DefaultCellStyle.Format = "N2";
                dgvHasarlar.Columns["Talep"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                dgvHasarlar.Columns["Onaylanan"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                dgvHasarlar.Columns["Açıklama"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

                // Toplamlar Prim değer sınıfının + operatörüyle hesaplanır.
                Prim talepToplam = Prim.Sifir, onayToplam = Prim.Sifir;
                int bekleyen = 0;
                foreach (DataRow r in t.Rows)
                {
                    talepToplam = talepToplam + new Prim(Convert.ToDecimal(r["Talep"]));
                    if (r["Onaylanan"] != DBNull.Value)
                        onayToplam = onayToplam + new Prim(Convert.ToDecimal(r["Onaylanan"]));
                    if (r["Durum"].ToString() == "Beklemede") bekleyen++;
                }
                lblOzet.Text = t.Rows.Count + " hasar  |  " + bekleyen + " beklemede  |  Talep: " + talepToplam
                             + "  |  Onaylanan: " + onayToplam;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hasarlar yüklenemedi:\n" + ex.Message, "Veritabanı hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Filtre_Changed(object sender, EventArgs e)
        {
            if (yuklendi) Listele();
        }

        private void btnYeni_Click(object sender, EventArgs e)
        {
            using (HasarDetayForm frm = new HasarDetayForm())
            {
                frm.ShowDialog(this);
                Listele();
            }
        }

        /// <summary>Müşterinin telefondan hasar bildireceği sayfanın QR kodu; kapanınca liste yenilenir.</summary>
        private void btnTelefon_Click(object sender, EventArgs e)
        {
            QrForm.HasarBildirimIcin(this);
            Listele();
        }

        private void btnIncele_Click(object sender, EventArgs e)
        {
            if (dgvHasarlar.CurrentRow == null)
            {
                MessageBox.Show("Lütfen bir hasar kaydı seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int id = Convert.ToInt32(dgvHasarlar.CurrentRow.Cells["HasarId"].Value);
            using (HasarDetayForm frm = new HasarDetayForm(id))
            {
                frm.ShowDialog(this);
                Listele();
            }
        }

        private void dgvHasarlar_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) btnIncele_Click(sender, e);
        }

        /// <summary>Durum sütununu renklendirir: onay yeşil, red kırmızı, bekleyen turuncu.</summary>
        private void dgvHasarlar_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dgvHasarlar.Columns[e.ColumnIndex].Name != "Durum" || e.Value == null) return;
            string d = e.Value.ToString();
            e.CellStyle.ForeColor = d == "Onaylandı" ? Tema.Basari : d == "Reddedildi" ? Tema.Hata : Tema.Uyari;
            e.CellStyle.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
        }

        private void btnKapat_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
