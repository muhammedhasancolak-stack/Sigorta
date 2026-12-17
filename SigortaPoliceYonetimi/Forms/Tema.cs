using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// "Zümrüt" temasını (docs/DESIGN.md) formlara uygular. Şimdilik yalnız açık tema vardır; koyu mod kodu
    /// duruyor ama kapalı (sonra eklenip ona göre düzenlenecek). Renkler tek yerde durur, tema değişirse yalnızca burası değişir.
    /// </summary>
    public static class Tema
    {
        // ---------------- Mod ----------------

        /// <summary>Koyu mod açık mı? <see cref="KoyuModAyarla"/> ile değiştirilir.</summary>
        public static bool Koyu { get; private set; }

        private static string AyarDosyasi
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                    "Sigorta360", "tema.txt");
            }
        }

        /// <summary>Kayıtlı modu okur (uygulama açılırken bir kez çağrılır).</summary>
        public static void Yukle()
        {
            // 0.9: koyu mod bu sürümde kapalı; kayıtlı "koyu" tercihi yok sayılır (görünümü bozuyordu).
            Koyu = false;
        }

        /// <summary>Modu değiştirir ve bir sonraki açılış için saklar.</summary>
        public static void KoyuModAyarla(bool koyu)
        {
            Koyu = koyu;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(AyarDosyasi));
                File.WriteAllText(AyarDosyasi, koyu ? "koyu" : "acik");
            }
            catch (Exception) { /* ayar yazılamazsa mod yalnızca bu oturumda geçerli olur */ }
        }

        // ---------------- Renkler (açık / koyu) ----------------

        private static Color H(string hex) { return ColorTranslator.FromHtml(hex); }
        private static Color Sec(string acik, string koyu) { return H(Koyu ? koyu : acik); }

        /// <summary>Başlıklar, logo yazısı, vurgulu metin.</summary>
        public static Color KoyuAna { get { return Sec("#0B4F3C", "#8AB4F0"); } }
        /// <summary>Birincil buton, tablo başlığı.</summary>
        public static Color Ana { get { return Sec("#0E7C5A", "#3B7DD8"); } }
        /// <summary>Birincil butonun üzerine gelince.</summary>
        public static Color AnaUzerinde { get { return Sec("#0B5D46", "#5591E3"); } }
        /// <summary>Seçili satır, seçili öğe zemini.</summary>
        public static Color AcikVurgu { get { return Sec("#E8F5EF", "#22385C"); } }
        /// <summary>Tablolarda alternatif satır.</summary>
        public static Color SatirZemini { get { return Sec("#F3F6F5", "#1A2436"); } }
        /// <summary>Form arka planı.</summary>
        public static Color SayfaZemini { get { return Sec("#F6F8F7", "#0F1623"); } }
        /// <summary>Kartlar, giriş kutuları, tablolar.</summary>
        public static Color Yuzey { get { return Sec("#FFFFFF", "#172033"); } }
        public static Color Kenarlik { get { return Sec("#E3E8E6", "#2B3850"); } }
        public static Color Metin { get { return Sec("#14231D", "#E6ECF5"); } }
        public static Color IkincilMetin { get { return Sec("#4B5B55", "#9AA8BF"); } }

        /// <summary>Sol menü ve giriş ekranının marka alanı (iki modda da koyu lacivert).</summary>
        public static Color MenuZemini { get { return Sec("#0B4F3C", "#0B1220"); } }
        public static Color MenuSecili { get { return Sec("#17664F", "#1B2A45"); } }
        public static Color MenuUzerinde { get { return Sec("#125A45", "#151F33"); } }
        public static Color MenuMetin { get { return H("#FFFFFF"); } }
        public static Color MenuIkincilMetin { get { return Sec("#CFE5DC", "#8796B0"); } }
        public static Color MenuCizgi { get { return H("#1FA37A"); } }

        /// <summary>Tehlikeli butonlar (Sil, Reddet, İptal): dolu kırmızı zemin.</summary>
        public static Color Tehlike { get { return H("#C4321F"); } }
        public static Color TehlikeUzerinde { get { return H("#A82A1A"); } }
        /// <summary>Giriş kutuları ve ikincil butonların çerçevesi.</summary>
        public static Color KutuKenari { get { return H("#CBD5D1"); } }
        /// <summary>Zil, "Hasar bildir" uyarı ikonu gibi dikkat çeken sarı.</summary>
        public static Color Sari { get { return H("#C98A00"); } }

        public static Color Basari { get { return Sec("#0D6B3F", "#5CC27A"); } }
        public static Color Uyari { get { return Sec("#8F5200", "#E7A940"); } }
        public static Color Hata { get { return Sec("#B42318", "#F07070"); } }
        public static Color BasariZemini { get { return Sec("#E2F4EA", "#16301F"); } }
        public static Color UyariZemini { get { return Sec("#FDF0D9", "#3A2C12"); } }
        public static Color HataZemini { get { return Sec("#FDE7E5", "#3D1C1F"); } }

        public static readonly Font Yazi = new Font("Segoe UI", 9F);
        public static readonly Font Baslik = new Font("Segoe UI Semibold", 14F);
        public static readonly Font KalinYazi = new Font("Segoe UI Semibold", 9F);

        // ---------------- İkonlar ----------------

        /// <summary>Windows 11'in ikon fontu; yoksa Windows 10'daki eşi kullanılır.</summary>
        private static readonly string IkonFontu = FontVarMi("Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";

        private static bool FontVarMi(string ad)
        {
            using (Font f = new Font(ad, 10F)) return f.Name == ad;
        }

        /// <summary>Sık kullanılan ikonların font kodları.</summary>
        public static class Ikon
        {
            public const char Ekle = '', Sil = '', Kaydet = '', Duzenle = '', Ara = '',
                Yenile = '', Vazgec = '', Onayla = '', Hesap = '', Kamera = '',
                Telefon = '', Uyari = '', Engel = '', Kapat = '', GirisKapisi = '',
                Eposta = '', Ev = '', Kisiler = '', Belge = '', Liste = '',
                Araba = '', Kart = '', Rapor = '', Etiket = '', Gunes = '',
                Ay = '', Bilgi = '', Takvim = '', DisariAktar = '\uE896';
        }

        /// <summary>Bir ikonu verilen renkte ve boyutta resme çevirir (butonlara ve menüye koymak için).</summary>
        public static Bitmap IkonResmi(char ikon, Color renk, int boyut)
        {
            Bitmap bmp = new Bitmap(boyut, boyut);
            using (Graphics g = Graphics.FromImage(bmp))
            using (Font f = new Font(IkonFontu, boyut * 0.72f, GraphicsUnit.Pixel))
            using (SolidBrush b = new SolidBrush(renk))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.DrawString(ikon.ToString(), f, b, new RectangleF(0, 0, boyut, boyut), sf);
            }
            return bmp;
        }

        /// <summary>Buton adı → ikon. Adı listede olmayan butonlar ikonsuz kalır.</summary>
        private static readonly Dictionary<string, char> ButonIkonlari = new Dictionary<string, char>
        {
            { "btnYeni", Ikon.Ekle }, { "btnKaydet", Ikon.Kaydet }, { "btnSil", Ikon.Sil },
            { "btnDuzenle", Ikon.Duzenle }, { "btnGuncelle", Ikon.Duzenle }, { "btnYenile", Ikon.Yenile },
            { "btnVazgec", Ikon.Vazgec }, { "btnReddet", Ikon.Vazgec }, { "btnOnayla", Ikon.Onayla },
            { "btnHesapla", Ikon.Hesap }, { "btnFotoEkle", Ikon.Kamera }, { "btnTelefon", Ikon.Telefon },
            { "btnTelefonFoto", Ikon.Telefon }, { "btnQr", Ikon.Telefon }, { "btnBildir", Ikon.Uyari },
            { "btnIncele", Ikon.Ara }, { "btnIptal", Ikon.Engel }, { "btnKapat", Ikon.Kapat },
            { "btnGiris", Ikon.GirisKapisi }, { "btnGoogle", Ikon.Eposta }, { "btnMusteri", Ikon.Kisiler },
            { "btnHasarBildir", Ikon.Uyari }, { "btnDisariAktar", Ikon.DisariAktar }, { "btnPdf", Ikon.Belge }
        };

        /// <summary>Birincil (dolu lacivert) görünecek butonların adları.</summary>
        private static readonly string[] BirincilButonlar =
            { "btnYeni", "btnKaydet", "btnGiris", "btnBildir", "btnOnayla", "btnHesapla" };

        /// <summary>Tehlikeli işlem (kırmızı kenarlı) butonlarının adları.</summary>
        private static readonly string[] TehlikeliButonlar = { "btnSil", "btnReddet", "btnIptal" };

        /// <summary>Tag'i bu değer olan kontroller (ve içindekiler) boyanmaz; kendi renklerini kendileri verir.</summary>
        public const string TemaDisi = "TemaDisi";

        // ---------------- Uygulama ----------------

        private static Icon uygulamaIkonu;

        /// <summary>Exe'ye gömülü uygulama ikonu (kalkan + 360). Pencerelerin sol üst köşesinde görünür.</summary>
        public static Icon UygulamaIkonu
        {
            get
            {
                if (uygulamaIkonu == null)
                {
                    using (Stream s = typeof(Tema).Assembly.GetManifestResourceStream("SigortaPoliceYonetimi.Sigorta360.ico"))
                        if (s != null) uygulamaIkonu = new Icon(s);
                }
                return uygulamaIkonu;
            }
        }

        /// <summary>Formu ve içindeki tüm kontrolleri temaya göre boyar.</summary>
        public static void Uygula(Form form)
        {
            form.BackColor = SayfaZemini;
            form.ForeColor = Metin;
            form.Font = Yazi;
            if (UygulamaIkonu != null) form.Icon = UygulamaIkonu;
            KontrolleriBoya(form.Controls);
        }

        private static void KontrolleriBoya(Control.ControlCollection kontroller)
        {
            foreach (Control c in kontroller)
            {
                if (TemaDisi.Equals(c.Tag)) continue;

                if (c is Button) ButonBoya((Button)c);
                else if (c is DataGridView) TabloBoya((DataGridView)c);
                else if (c is TextBoxBase) KutuBoya(c, ((TextBoxBase)c).ReadOnly);
                else if (c is ComboBox) AcilirListeBoya((ComboBox)c);
                else if (c is NumericUpDown) { ((NumericUpDown)c).BorderStyle = BorderStyle.FixedSingle; KutuBoya(c, ((NumericUpDown)c).ReadOnly); }
                else if (c is ListBox) KutuBoya(c, false);
                else if (c is Label) c.ForeColor = MetinRengi(c.ForeColor);
                else if (c is CheckBox || c is RadioButton) c.ForeColor = MetinRengi(c.ForeColor);
                else if (c is MenuStrip) { c.BackColor = Yuzey; c.ForeColor = Metin; }
                else if (c is StatusStrip) { c.BackColor = Koyu ? Yuzey : AcikVurgu; c.ForeColor = Koyu ? IkincilMetin : KoyuAna; }
                else if (c is TabControl) SekmeBoya((TabControl)c);
                else if (c is TabPage) { c.BackColor = SayfaZemini; c.ForeColor = Metin; ((TabPage)c).UseVisualStyleBackColor = false; }
                else if (c is PictureBox) { if (Koyu && c.BackColor.ToArgb() == Color.White.ToArgb()) c.BackColor = SatirZemini; }
                else if (c is GroupBox) c.ForeColor = KoyuAna;
                else if (c is Panel) c.BackColor = Yuzey;

                if (c.HasChildren) KontrolleriBoya(c.Controls);
                if (c is GroupBox)
                    foreach (Control ic in c.Controls)
                        if (!(ic is Button)) ic.ForeColor = Metin;   // başlık lacivert, içindeki yazılar normal renkte
            }
        }

        /// <summary>
        /// Tasarımcıda açık mod için seçilmiş yazı rengini koyu moda uyarlar: koyu griler okunur açık renge,
        /// lacivert/renkli yazılar vurgu rengine döner. Açık modda renge dokunulmaz.
        /// </summary>
        private static Color MetinRengi(Color c)
        {
            if (!Koyu || c.GetBrightness() > 0.6f) return c;
            if (c.GetSaturation() < 0.2f) return c.GetBrightness() < 0.3f ? Metin : IkincilMetin;
            float ton = c.GetHue();
            return ton < 20 || ton > 340 ? Hata : KoyuAna;
        }

        /// <summary>Açılır liste. Koyu modda Windows listeyi beyaz çizdiği için öğeler elle çizilir.</summary>
        private static void AcilirListeBoya(ComboBox cb)
        {
            cb.FlatStyle = FlatStyle.Flat;
            KutuBoya(cb, false);
            if (!Koyu) return;
            cb.DrawMode = DrawMode.OwnerDrawFixed;
            cb.DrawItem -= AcilirListeCiz;
            cb.DrawItem += AcilirListeCiz;
        }

        private static void AcilirListeCiz(object sender, DrawItemEventArgs e)
        {
            ComboBox cb = (ComboBox)sender;
            bool secili = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
            using (SolidBrush b = new SolidBrush(secili ? AcikVurgu : cb.Enabled ? Yuzey : SatirZemini))
                e.Graphics.FillRectangle(b, e.Bounds);
            if (e.Index >= 0)
                TextRenderer.DrawText(e.Graphics, cb.GetItemText(cb.Items[e.Index]), cb.Font, e.Bounds,
                    cb.Enabled ? Metin : IkincilMetin, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }

        private static void KutuBoya(Control c, bool saltOkunur)
        {
            c.BackColor = saltOkunur ? SatirZemini : Yuzey;
            c.ForeColor = Metin;
            if (c is TextBox) ((TextBox)c).BorderStyle = BorderStyle.FixedSingle;
        }

        /// <summary>Butonu adına göre birincil, ikincil veya tehlikeli görünümde boyar ve ikonunu koyar.</summary>
        public static void ButonBoya(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;

            bool birincil = Array.IndexOf(BirincilButonlar, b.Name) >= 0;
            bool tehlikeli = Array.IndexOf(TehlikeliButonlar, b.Name) >= 0;
            if (birincil)
            {
                b.BackColor = Ana;
                b.ForeColor = Color.White;
                b.FlatAppearance.BorderSize = 0;
                b.FlatAppearance.MouseOverBackColor = AnaUzerinde;
                b.FlatAppearance.MouseDownBackColor = KoyuAna;
            }
            else
            {
                b.BackColor = Yuzey;
                b.ForeColor = tehlikeli ? Hata : Metin;
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.BorderColor = tehlikeli ? Hata : Kenarlik;
                b.FlatAppearance.MouseOverBackColor = tehlikeli ? HataZemini : AcikVurgu;
                b.FlatAppearance.MouseDownBackColor = tehlikeli ? HataZemini : AcikVurgu;
            }

            char ikon;
            if (ButonIkonlari.TryGetValue(b.Name, out ikon)) ButonaIkonKoy(b, ikon);
        }

        /// <summary>Butona yazının soluna ikon koyar; buton dar kalırsa ikon eklenmez, yazı kesilmesin.</summary>
        public static void ButonaIkonKoy(Button b, char ikon)
        {
            int yaziGenisligi = TextRenderer.MeasureText(b.Text, b.Font).Width;
            if (yaziGenisligi + 16 + 6 + 12 > b.Width) return;

            if (b.Image != null) b.Image.Dispose();
            b.Image = IkonResmi(ikon, b.ForeColor, 16);
            b.ImageAlign = ContentAlignment.MiddleCenter;
            b.TextAlign = ContentAlignment.MiddleCenter;
            b.TextImageRelation = TextImageRelation.ImageBeforeText;
        }

        /// <summary>DataGridView: lacivert başlık, alternatif satır rengi, rahat satır yüksekliği, renkli "Durum" sütunu.</summary>
        public static void TabloBoya(DataGridView g)
        {
            g.BackgroundColor = Yuzey;
            g.BorderStyle = BorderStyle.None;
            g.GridColor = Kenarlik;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.ColumnHeadersDefaultCellStyle.BackColor = Koyu ? H("#1E2D47") : Ana;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Koyu ? Metin : Color.White;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = g.ColumnHeadersDefaultCellStyle.BackColor;
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = g.ColumnHeadersDefaultCellStyle.ForeColor;
            g.ColumnHeadersDefaultCellStyle.Font = KalinYazi;
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 0, 0, 0);
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 34;
            g.DefaultCellStyle.BackColor = Yuzey;
            g.DefaultCellStyle.ForeColor = Metin;
            g.DefaultCellStyle.SelectionBackColor = AcikVurgu;
            g.DefaultCellStyle.SelectionForeColor = Metin;
            g.DefaultCellStyle.Padding = new Padding(4, 0, 0, 0);
            g.AlternatingRowsDefaultCellStyle.BackColor = SatirZemini;
            g.AlternatingRowsDefaultCellStyle.ForeColor = Metin;
            g.RowTemplate.Height = 30;
            g.RowHeadersVisible = false;

            g.CellFormatting -= DurumHucresi;
            g.CellFormatting += DurumHucresi;
        }

        /// <summary>
        /// "Durum" sütunundaki değerleri renkli etiket gibi gösterir:
        /// Aktif / Onaylandı yeşil, Beklemede turuncu, İptal / Reddedildi / Süresi doldu kırmızı.
        /// </summary>
        private static void DurumHucresi(object sender, DataGridViewCellFormattingEventArgs e)
        {
            DataGridView g = (DataGridView)sender;
            if (e.ColumnIndex < 0 || e.RowIndex < 0 || e.Value == null) return;
            if (g.Columns[e.ColumnIndex].HeaderText != "Durum") return;

            string d = e.Value.ToString();
            Color yazi, zemin;
            switch (d)
            {
                case "Aktif": case "Onaylandi": case "Onaylandı":
                    yazi = Basari; zemin = BasariZemini; break;
                case "Beklemede":
                    yazi = Uyari; zemin = UyariZemini; break;
                case "Iptal": case "İptal": case "Reddedildi": case "SuresiDoldu":
                    yazi = Hata; zemin = HataZemini; break;
                default:
                    return;
            }

            // Veritabanındaki kod değerleri ekranda düzgün Türkçe görünsün (hücrenin asıl değeri değişmez).
            if (d == "Iptal") { e.Value = "İptal"; e.FormattingApplied = true; }
            else if (d == "SuresiDoldu") { e.Value = "Süresi doldu"; e.FormattingApplied = true; }
            else if (d == "Onaylandi") { e.Value = "Onaylandı"; e.FormattingApplied = true; }

            e.CellStyle.ForeColor = yazi;
            e.CellStyle.BackColor = zemin;
            e.CellStyle.SelectionForeColor = yazi;
            e.CellStyle.SelectionBackColor = zemin;
            e.CellStyle.Font = KalinYazi;
            e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        }

        /// <summary>Sekmeleri tema renkleriyle çizer (standart sekmeler koyu modda beyaz kalıyordu).</summary>
        private static void SekmeBoya(TabControl t)
        {
            t.DrawMode = TabDrawMode.OwnerDrawFixed;
            t.SizeMode = TabSizeMode.Fixed;
            t.ItemSize = new Size(170, 32);
            t.DrawItem -= SekmeCiz;
            t.DrawItem += SekmeCiz;
            t.Resize -= SekmeKirp;
            t.Resize += SekmeKirp;
            t.HandleCreated -= SekmeKirp;
            t.HandleCreated += SekmeKirp;
        }

        /// <summary>Sekme kontrolünün Windows'un çizdiği açık renkli dış çerçevesini görünmez yapar (yalnızca sekmeler ve sayfa kalır).</summary>
        private static void SekmeKirp(object sender, EventArgs e)
        {
            TabControl t = (TabControl)sender;
            if (!t.IsHandleCreated || t.TabCount == 0) return;
            Rectangle sayfa = t.DisplayRectangle;
            Region bolge = new Region(sayfa);
            for (int i = 0; i < t.TabCount; i++)
            {
                Rectangle r = t.GetTabRect(i);
                bolge.Union(new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4));   // sekmenin içi, kenar çizgisi hariç
            }
            Region eski = t.Region;
            t.Region = bolge;
            if (eski != null) eski.Dispose();
        }

        private static void SekmeCiz(object sender, DrawItemEventArgs e)
        {
            TabControl t = (TabControl)sender;
            bool secili = e.Index == t.SelectedIndex;
            Rectangle r = e.Bounds;

            // Son sekmenin sağında kalan boş şeridi de sayfa rengine boya
            if (e.Index == t.TabCount - 1)
            {
                Rectangle son = t.GetTabRect(t.TabCount - 1);
                using (SolidBrush bos = new SolidBrush(t.Parent != null ? t.Parent.BackColor : SayfaZemini))
                    e.Graphics.FillRectangle(bos, son.Right + 2, 0, t.Width - son.Right, son.Bottom + 2);
            }

            using (SolidBrush zemin = new SolidBrush(secili ? Yuzey : SayfaZemini))
                e.Graphics.FillRectangle(zemin, r);
            if (secili)
                using (SolidBrush cizgi = new SolidBrush(Ana))
                    e.Graphics.FillRectangle(cizgi, r.X + 2, r.Bottom - 5, r.Width - 4, 3);

            TextRenderer.DrawText(e.Graphics, t.TabPages[e.Index].Text, secili ? KalinYazi : Yazi, r,
                secili ? KoyuAna : IkincilMetin, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        /// <summary>Köşeleri yuvarlatılmış dikdörtgen yolu (kartlar ve logo için).</summary>
        public static GraphicsPath YuvarlakDikdortgen(Rectangle r, int yaricap)
        {
            int d = yaricap * 2;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }
}
