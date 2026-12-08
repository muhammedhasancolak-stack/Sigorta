using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Çok şekillilik gösterimi: tüm poliçeler tek bir List&lt;Police&gt; içinde tutulur,
    /// döngüde aynı metotlar çağrılır; her nesne kendi türünün kuralıyla cevap verir.
    /// </summary>
    public partial class PrimListesiForm : Form
    {
        private readonly PoliceIslemleri islemler = new PoliceIslemleri();
        private List<Police> policeler = new List<Police>();

        public PrimListesiForm()
        {
            InitializeComponent();
        }

        private void PrimListesiForm_Load(object sender, EventArgs e)
        {
            try
            {
                policeler = islemler.TumunuGetir();
                Goster();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Poliçeler yüklenemedi:\n" + ex.Message, "Veritabanı hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Goster()
        {
            decimal hasarTutari = nudHasarTutari.Value;

            DataTable tablo = new DataTable();
            tablo.Columns.Add("Poliçe No");
            tablo.Columns.Add("Tür (nesne sınıfı)");
            tablo.Columns.Add("Müşteri");
            tablo.Columns.Add("Hesaplanan Prim", typeof(decimal));
            tablo.Columns.Add("Kayıtlı Prim", typeof(decimal));
            tablo.Columns.Add("Hasar Karşılanır mı?");
            tablo.Columns.Add("Bilgi");

            Dictionary<string, decimal> turToplamlari = new Dictionary<string, decimal>();
            decimal genelToplam = 0;

            foreach (Police p in policeler)
            {
                // Aynı satırlar her nesne için çalışır; hangi PrimHesapla / HasarKarsilanirMi / BilgiYaz
                // metodunun çalışacağına nesnenin gerçek türü karar verir (override).
                decimal prim = p.PrimHesapla();
                bool karsilanir = p.HasarKarsilanirMi(hasarTutari);

                tablo.Rows.Add(p.PoliceNo, p.Tur + " (" + p.GetType().Name + ")", p.MusteriAdi,
                    prim, p.KayitliPrim, karsilanir ? "Evet" : "Hayır", p.BilgiYaz());

                decimal eski;
                turToplamlari.TryGetValue(p.Tur, out eski);
                turToplamlari[p.Tur] = eski + prim;
                genelToplam += prim;
            }

            dgvPrimler.DataSource = tablo;
            dgvPrimler.Columns["Hesaplanan Prim"].DefaultCellStyle.Format = "N2";
            dgvPrimler.Columns["Kayıtlı Prim"].DefaultCellStyle.Format = "N2";

            List<string> parcalar = new List<string>();
            foreach (KeyValuePair<string, decimal> t in turToplamlari)
                parcalar.Add(t.Key + ": " + t.Value.ToString("N2") + " TL");
            lblOzet.Text = policeler.Count + " poliçe  |  " + string.Join("  |  ", parcalar)
                         + "  |  Toplam: " + genelToplam.ToString("N2") + " TL";
        }

        private void nudHasarTutari_ValueChanged(object sender, EventArgs e)
        {
            if (policeler.Count > 0) Goster();
        }

        private void dgvPrimler_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dgvPrimler.Columns[e.ColumnIndex].Name != "Hasar Karşılanır mı?" || e.Value == null) return;
            e.CellStyle.ForeColor = e.Value.ToString() == "Evet" ? System.Drawing.Color.DarkGreen : System.Drawing.Color.Firebrick;
        }

        private void btnKapat_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
