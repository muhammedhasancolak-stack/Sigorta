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
            Tema.Uygula(this);
            UstCubuguDuzenle();
            DisariAktarma.ButonEkle(pnlAlt, "Prim_Listesi", () => new[] { new AktarilacakTablo("Prim listesi", dgvPrimler) });
        }

        /// <summary>
        /// Hasar tutarı kutusunu yuvarlak çerçeveli yapar ve satırı çerçeveye göre dizer: çerçeve açıklama yazısının
        /// 8 px altından başlar, etiket çerçevenin dikey ortasında durur, panel çerçeveyi kırpmayacak kadar uzar.
        /// Tema.Uygula'dan sonra çağrılır (yazı tipi değişince ölçüler büyür; yerleşim gerçek ölçülerle yapılır).
        /// </summary>
        private void UstCubuguDuzenle()
        {
            KutuCercevesi.Yerlestir(nudHasarTutari);
            int yarim = KutuCercevesi.Yukseklik / 2;
            lblAciklama.Size = lblAciklama.PreferredSize;   // AutoSize; yeni yazı tipindeki gerçek boy
            int orta = lblAciklama.Bottom + 8 + yarim;
            SatirDiz(lblAciklama.Left, orta, lblHasarTutari, nudHasarTutari);
            pnlUst.Height = Math.Max(pnlUst.Height, orta + yarim + 8);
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

            Dictionary<string, Prim> turToplamlari = new Dictionary<string, Prim>();
            Prim genelToplam = Prim.Sifir;
            Prim hasar = new Prim(hasarTutari);

            foreach (Police p in policeler)
            {
                // Aynı satırlar her nesne için çalışır; hangi PrimHesapla / HasarKarsilanirMi / BilgiYaz
                // metodunun çalışacağına nesnenin gerçek türü karar verir (override).
                Prim prim = p.PrimHesapla();
                bool karsilanir = p.HasarKarsilanirMi(hasar);

                tablo.Rows.Add(p.PoliceNo, p.Tur + " (" + p.GetType().Name + ")", p.MusteriAdi,
                    prim.Tutar, p.KayitliPrim, karsilanir ? "Evet" : "Hayır", p.BilgiYaz());

                Prim eski;
                if (!turToplamlari.TryGetValue(p.Tur, out eski))
                    eski = Prim.Sifir;
                turToplamlari[p.Tur] = eski + prim;      // Prim + operatörü
                genelToplam = genelToplam + prim;
            }

            dgvPrimler.DataSource = tablo;
            dgvPrimler.Columns["Hesaplanan Prim"].DefaultCellStyle.Format = "N2";
            dgvPrimler.Columns["Kayıtlı Prim"].DefaultCellStyle.Format = "N2";

            List<string> parcalar = new List<string>();
            foreach (KeyValuePair<string, Prim> t in turToplamlari)
                parcalar.Add(t.Key + ": " + t.Value);
            lblOzet.Text = policeler.Count + " poliçe  |  " + string.Join("  |  ", parcalar)
                         + "  |  Toplam: " + genelToplam;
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
