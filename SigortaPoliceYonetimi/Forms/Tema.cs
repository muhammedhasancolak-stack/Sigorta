using System.Drawing;
using System.Windows.Forms;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// "Ferah turkuaz" temasını (docs/DESIGN.md) formlara uygular.
    /// Renkler tek yerde durur; tema değişirse yalnızca burası değişir.
    /// </summary>
    public static class Tema
    {
        public static readonly Color KoyuAna = ColorTranslator.FromHtml("#0B6B5D");
        public static readonly Color Ana = ColorTranslator.FromHtml("#0E8A77");
        public static readonly Color AcikVurgu = ColorTranslator.FromHtml("#DDF2EC");
        public static readonly Color SatirZemini = ColorTranslator.FromHtml("#EAF4F1");
        public static readonly Color SayfaZemini = ColorTranslator.FromHtml("#F5F8F7");
        public static readonly Color Kenarlik = ColorTranslator.FromHtml("#DDE7E4");
        public static readonly Color Metin = ColorTranslator.FromHtml("#12302B");
        public static readonly Color IkincilMetin = ColorTranslator.FromHtml("#3E5A55");
        public static readonly Color Basari = ColorTranslator.FromHtml("#2E7D32");
        public static readonly Color Uyari = ColorTranslator.FromHtml("#B26A00");
        public static readonly Color Hata = ColorTranslator.FromHtml("#C62828");

        public static readonly Font Yazi = new Font("Segoe UI", 9F);
        public static readonly Font Baslik = new Font("Segoe UI Semibold", 14F);

        /// <summary>Birincil (dolu turkuaz) görünecek butonların adları.</summary>
        private static readonly string[] BirincilButonlar =
            { "btnYeni", "btnKaydet", "btnGiris", "btnBildir", "btnOnayla", "btnHesapla" };

        /// <summary>Tehlikeli işlem (kırmızı kenarlı) butonlarının adları.</summary>
        private static readonly string[] TehlikeliButonlar = { "btnSil", "btnReddet", "btnIptal" };

        /// <summary>Formu ve içindeki tüm kontrolleri temaya göre boyar.</summary>
        public static void Uygula(Form form)
        {
            form.BackColor = SayfaZemini;
            form.ForeColor = Metin;
            form.Font = Yazi;
            KontrolleriBoya(form.Controls);
        }

        private static void KontrolleriBoya(Control.ControlCollection kontroller)
        {
            foreach (Control c in kontroller)
            {
                if (c is Button) ButonBoya((Button)c);
                else if (c is DataGridView) TabloBoya((DataGridView)c);
                else if (c is MenuStrip) { c.BackColor = Color.White; c.ForeColor = Metin; }
                else if (c is StatusStrip) { c.BackColor = AcikVurgu; c.ForeColor = KoyuAna; }
                else if (c is GroupBox) c.ForeColor = KoyuAna;
                else if (c is Panel) c.BackColor = Color.White;

                if (c.HasChildren) KontrolleriBoya(c.Controls);
                if (c is GroupBox)
                    foreach (Control ic in c.Controls) ic.ForeColor = Metin;
            }
        }

        private static void ButonBoya(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;

            if (System.Array.IndexOf(BirincilButonlar, b.Name) >= 0)
            {
                b.BackColor = Ana;
                b.ForeColor = Color.White;
                b.FlatAppearance.BorderSize = 0;
                b.FlatAppearance.MouseOverBackColor = KoyuAna;
            }
            else
            {
                bool tehlikeli = System.Array.IndexOf(TehlikeliButonlar, b.Name) >= 0;
                b.BackColor = Color.White;
                b.ForeColor = tehlikeli ? Hata : Metin;
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.BorderColor = tehlikeli ? Hata : Kenarlik;
                b.FlatAppearance.MouseOverBackColor = tehlikeli ? ColorTranslator.FromHtml("#FDECEA") : AcikVurgu;
            }
        }

        /// <summary>DataGridView: turkuaz başlık, alternatif satır rengi, rahat satır yüksekliği.</summary>
        public static void TabloBoya(DataGridView g)
        {
            g.BackgroundColor = Color.White;
            g.BorderStyle = BorderStyle.None;
            g.GridColor = Kenarlik;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.ColumnHeadersDefaultCellStyle.BackColor = Ana;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Ana;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9F);
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 0, 0, 0);
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 32;
            g.DefaultCellStyle.SelectionBackColor = AcikVurgu;
            g.DefaultCellStyle.SelectionForeColor = Metin;
            g.DefaultCellStyle.ForeColor = Metin;
            g.DefaultCellStyle.Padding = new Padding(4, 0, 0, 0);
            g.AlternatingRowsDefaultCellStyle.BackColor = SatirZemini;
            g.RowTemplate.Height = 28;
            g.RowHeadersVisible = false;
        }
    }
}
