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

        // Sol alttaki hesap kartı ve üstünde açılan hesap menüsü (Öneri A)
        /// <summary>Hesap kartının zemini (menü kapalıyken).</summary>
        public static Color HesapKartZemini { get { return Sec("#0B4F3C", "#111A2B"); } }
        /// <summary>Hesap kartının zemini: fare üzerindeyken ya da menü açıkken.</summary>
        public static Color HesapKartAcik { get { return Sec("#125A45", "#1B2A45"); } }
        public static Color HesapKartCerceve { get { return Sec("#1D6852", "#22314D"); } }
        /// <summary>Menü açıkken kartın çerçevesi (canlı yeşil / mavi).</summary>
        public static Color HesapKartAcikCerceve { get { return Sec("#1FA37A", "#3B7DD8"); } }
        /// <summary>Kartta rol yazısı ("Yönetici").</summary>
        public static Color HesapRolMetin { get { return Sec("#9FCBB9", "#8796B0"); } }
        public static Color HesapRolMetinAcik { get { return Sec("#BFE0D2", "#A9B6CC"); } }
        public static Color HesapAvatarZemini { get { return Sec("#DDF0E8", "#22385C"); } }
        public static Color HesapAvatarMetin { get { return Sec("#0B5D46", "#E6ECF5"); } }
        /// <summary>Hesap menüsü paneli: beyaz zemin, ince yeşilimsi çerçeve.</summary>
        public static Color HesapMenuZemini { get { return Sec("#FFFFFF", "#172033"); } }
        public static Color HesapMenuKenar { get { return Sec("#CFE5DC", "#2B3850"); } }
        public static Color HesapMenuAyirici { get { return Sec("#E3E8E6", "#2B3850"); } }
        /// <summary>Menü satırının üzerine gelince (belirgin olsun diye satır zemininden bir ton koyu).</summary>
        public static Color HesapMenuUzerinde { get { return Sec("#EAF1EE", "#22385C"); } }
        /// <summary>"Oturumu kapat" satırının üzerine gelince.</summary>
        public static Color HesapMenuTehlikeUzerinde { get { return Sec("#FCEEEC", "#3D1C1F"); } }
        /// <summary>"Hesap ayarları" ikon kutusu ve ikonu.</summary>
        public static Color HesapMenuIkonZemini { get { return Sec("#E8F5EF", "#22385C"); } }
        public static Color HesapMenuIkon { get { return Sec("#0E7C5A", "#8AB4F0"); } }

        /// <summary>Tehlikeli butonlar (Sil, Reddet, İptal): dolu kırmızı zemin.</summary>
        public static Color Tehlike { get { return H("#C4321F"); } }
        public static Color TehlikeUzerinde { get { return H("#A82A1A"); } }
        /// <summary>İkincil butonların, kilitli kutuların ve bildirimlerin açık gri çerçevesi.</summary>
        public static Color KutuKenari { get { return H("#CBD5D1"); } }
        /// <summary>Giriş kutusu ve onay kutusunun kenarı; beyaz üzerinde rahat seçilir (kontrast 3,5:1).</summary>
        public static Color GirisKenari { get { return H("#7F918A"); } }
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
                Ay = '', Ayar = '\uE713', Zil = '\uEA8F', Kilit = '\uE72E', Yukari = '\uE70E', Asagi = '\uE70D', Bilgi = '', Takvim = '', DisariAktar = '\uE896';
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

        /// <summary>Giriş ve kayıt ekranındaki koyu yeşil alanın köşelerine soluk halkalar çizer.</summary>
        public static void MarkaSusle(Panel p)
        {
            p.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                foreach (int r in new[] { 130, 95, 60 })
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(9, 255, 255, 255)))
                    {
                        e.Graphics.FillEllipse(b, p.Width + 20 - r, -20 - r, 2 * r, 2 * r);
                        e.Graphics.FillEllipse(b, p.Width + 40 - r, p.Height + 60 - r, 2 * r, 2 * r);
                    }
            };
        }

        /// <summary>"Google ile giriş" düğmesi için dört renkli G harfi (kendi çizimimiz).</summary>
        public static Bitmap GoogleIkonu(int boy)
        {
            Bitmap bmp = new Bitmap(boy, boy);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float k = boy * 0.19f;
                RectangleF r = new RectangleF(k / 2 + 0.5f, k / 2 + 0.5f, boy - k - 1, boy - k - 1);
                Action<string, float, float> yay = (renk, bas, aci) => { using (Pen p = new Pen(H(renk), k)) g.DrawArc(p, r, bas, aci); };
                yay("#EA4335", 190, 125);
                yay("#FBBC05", 150, 42);
                yay("#34A853", 45, 107);
                yay("#4285F4", 0, 47);
                using (Pen p = new Pen(H("#4285F4"), k)) g.DrawLine(p, boy / 2f, boy / 2f + k / 2 - 0.5f, r.Right + k / 2, boy / 2f + k / 2 - 0.5f);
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

        /// <summary>Birincil (dolu yeşil) görünecek butonların adları; "Onayla" da dolu yeşildir.</summary>
        private static readonly string[] BirincilButonlar =
            { "btnYeni", "btnKaydet", "btnGiris", "btnBildir", "btnOnayla", "btnHesapla" };

        /// <summary>Tehlikeli işlem (dolu kırmızı) butonlarının adları.</summary>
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
                else if (c is NumericUpDown) { if (!KutuCercevesi.Kayitli(c)) ((NumericUpDown)c).BorderStyle = BorderStyle.FixedSingle; KutuBoya(c, ((NumericUpDown)c).ReadOnly); }
                else if (c is ListBox) ListeKutusuBoya((ListBox)c);
                else if (c is Label) c.ForeColor = MetinRengi(c.ForeColor);
                else if (c is CheckBox) { c.ForeColor = MetinRengi(c.ForeColor); OnayKutusuBoya((CheckBox)c); }
                else if (c is RadioButton) c.ForeColor = MetinRengi(c.ForeColor);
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

        /// <summary>Açılır listelerde ve liste kutularında bir satırın yüksekliği.</summary>
        private const int ListeSatiri = 28;

        /// <summary>
        /// Açılır liste: Windows'un mavi seçimi yerine kendi çizimimiz. Satır boyu değişken (Variable) verilir;
        /// sabit (Fixed) olsaydı 28 px kapalı kutunun boyunu da büyütürdü.
        /// </summary>
        internal static void AcilirListeBoya(ComboBox cb)
        {
            cb.FlatStyle = FlatStyle.Flat;
            KutuBoya(cb, false);
            if (cb.DrawMode != DrawMode.OwnerDrawVariable) cb.DrawMode = DrawMode.OwnerDrawVariable;
            cb.MeasureItem -= AcilirListeOlc;
            cb.MeasureItem += AcilirListeOlc;
            cb.ItemHeight = cb.Font.Height + 1;   // kapalı kutunun boyu: çerçevesi diğer kutularla aynı (34 px) olur
            cb.DrawItem -= AcilirListeCiz;
            cb.DrawItem += AcilirListeCiz;
            cb.DropDown -= AcilirListeAciliyor;
            cb.DropDown += AcilirListeAciliyor;
        }

        /// <summary>Açılan listenin boyu 28 px satırlara göre verilir; yoksa kapalı kutunun satır boyuyla hesaplanıp kısa kalabilir.</summary>
        private static void AcilirListeAciliyor(object sender, EventArgs e)
        {
            ComboBox cb = (ComboBox)sender;
            cb.DropDownHeight = Math.Min(Math.Max(cb.Items.Count, 1), cb.MaxDropDownItems) * ListeSatiri + 2;
        }

        private static void AcilirListeOlc(object sender, MeasureItemEventArgs e) { e.ItemHeight = ListeSatiri; }

        private static void AcilirListeCiz(object sender, DrawItemEventArgs e)
        {
            ComboBox cb = (ComboBox)sender;
            bool kapaliKutu = (e.State & DrawItemState.ComboBoxEdit) != 0;
            bool secili = !kapaliKutu && (e.State & DrawItemState.Selected) != 0;
            string yazi = e.Index >= 0 && e.Index < cb.Items.Count ? cb.GetItemText(cb.Items[e.Index]) : "";
            ListeSatiriCiz(e.Graphics, e.Bounds, yazi, cb.Font, secili ? AcikVurgu : cb.BackColor,
                cb.Enabled ? cb.ForeColor : IkincilMetin, kapaliKutu ? 0 : 8);
        }

        /// <summary>Liste kutusu (ör. fotoğraf listesi): 28 px satır, seçili satır açık yeşil.</summary>
        internal static void ListeKutusuBoya(ListBox lb)
        {
            KutuBoya(lb, false);
            if (lb is CheckedListBox) return;   // kendi kutucuklarını çizer
            lb.IntegralHeight = false;          // satır boyu değişince kutunun boyu değişmesin
            lb.DrawMode = DrawMode.OwnerDrawFixed;
            lb.ItemHeight = ListeSatiri;
            lb.DrawItem -= ListeKutusuCiz;
            lb.DrawItem += ListeKutusuCiz;
        }

        private static void ListeKutusuCiz(object sender, DrawItemEventArgs e)
        {
            ListBox lb = (ListBox)sender;
            if (e.Index < 0 || e.Index >= lb.Items.Count) return;
            bool secili = (e.State & DrawItemState.Selected) != 0;
            ListeSatiriCiz(e.Graphics, e.Bounds, lb.GetItemText(lb.Items[e.Index]), lb.Font, secili ? AcikVurgu : lb.BackColor,
                lb.Enabled ? lb.ForeColor : IkincilMetin, 6);
        }

        private static void ListeSatiriCiz(Graphics g, Rectangle r, string yazi, Font font, Color zemin, Color renk, int solBosluk)
        {
            using (SolidBrush b = new SolidBrush(zemin)) g.FillRectangle(b, r);
            TextRenderer.DrawText(g, yazi, font, new Rectangle(r.X + solBosluk, r.Y, r.Width - solBosluk, r.Height), renk,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        // ---------------- Onay kutusu ----------------

        /// <summary>Onay kutusunun kenar uzunluğu.</summary>
        internal const int OnayBoyu = 18;

        /// <summary>
        /// Onay kutusunu çizer (<see cref="CheckBox"/> ve tablolardaki seçim sütunu ortak kullanır).
        /// <paramref name="durum"/>: 0 boş, 1 yarım, 2 işaretli. Çizim ayarları geri alınır.
        /// </summary>
        internal static void OnayKutusuCiz(Graphics g, Point konum, int durum, bool etkin)
        {
            GraphicsState onceki = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float x = konum.X, y = konum.Y;
                using (GraphicsPath yol = YuvarlakYol(new RectangleF(x + 0.75f, y + 0.75f, OnayBoyu - 1.5f, OnayBoyu - 1.5f), 4.5f))
                {
                    Color dolgu = durum == 0 ? Yuzey : Ana, kenar = durum == 0 ? GirisKenari : Ana;
                    if (!etkin) { dolgu = durum == 0 ? SatirZemini : Karistir(dolgu, Yuzey, 0.5f); kenar = Karistir(kenar, Yuzey, 0.5f); }
                    using (SolidBrush b = new SolidBrush(dolgu)) g.FillPath(b, yol);
                    using (Pen p = new Pen(kenar, 1.5f)) g.DrawPath(p, yol);
                }
                if (durum == 0) return;
                using (Pen p = new Pen(Color.White, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    if (durum == 2)
                        g.DrawLines(p, new[] { new PointF(x + 4.5f, y + 9.5f), new PointF(x + 7.8f, y + 12.8f), new PointF(x + 13.5f, y + 5.5f) });
                    else
                        g.DrawLine(p, x + 5, y + OnayBoyu / 2f, x + OnayBoyu - 5, y + OnayBoyu / 2f);
                }
            }
            finally { g.Restore(onceki); }
        }

        /// <summary>Onay kutusunu 18 px yeşil çizimle gösterir; dolgu, büyüyen kutu için yazıya yer bırakır.</summary>
        private static void OnayKutusuBoya(CheckBox c)
        {
            if (c.Appearance == Appearance.Button) return;
            c.Cursor = Cursors.Hand;
            c.Padding = new Padding(10, 2, 2, 2);
            c.Paint -= OnayKutusuPaint;
            c.Paint += OnayKutusuPaint;
        }

        private static void OnayKutusuPaint(object sender, PaintEventArgs e)
        {
            CheckBox c = (CheckBox)sender;
            using (SolidBrush b = new SolidBrush(c.BackColor.A == 255 ? c.BackColor : c.Parent != null ? c.Parent.BackColor : Yuzey))
                e.Graphics.FillRectangle(b, c.ClientRectangle);
            int durum = c.CheckState == CheckState.Checked ? 2 : c.CheckState == CheckState.Indeterminate ? 1 : 0;
            OnayKutusuCiz(e.Graphics, new Point(1, (c.Height - OnayBoyu) / 2), durum, c.Enabled || KutuCercevesi.KilitliMi(c));
            Rectangle yazi = new Rectangle(OnayBoyu + 6, 0, c.Width - OnayBoyu - 6, c.Height);
            TextRenderer.DrawText(e.Graphics, c.Text, c.Font, yazi, c.Enabled || KutuCercevesi.KilitliMi(c) ? c.ForeColor : IkincilMetin,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.WordBreak);
            if (c.Focused && (bool)OdakIpucu.GetValue(c, null))
                using (Pen p = new Pen(Ana, 2f)) e.Graphics.DrawRectangle(p, 1, 1, c.Width - 2, c.Height - 2);
        }

        private static void KutuBoya(Control c, bool saltOkunur)
        {
            c.BackColor = saltOkunur ? SatirZemini : Yuzey;
            c.ForeColor = Metin;
            if (c is TextBox && !KutuCercevesi.Kayitli(c)) ((TextBox)c).BorderStyle = BorderStyle.FixedSingle;   // yuvarlak çerçeveli kutuya dokunma
        }

        /// <summary>Butonun görünüm türü: elle verilmediyse adına göre belirlenir.</summary>
        public enum ButonTuru { Ikincil, Birincil, Tehlike }

        /// <summary>Türü adından değil elle verilen butonlar (ör. onay pencerelerinin düğmeleri).</summary>
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Button, object> elleTur =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Button, object>();

        /// <summary>Butonu adına bakmadan verilen türde boyar; ikon koymaz.</summary>
        public static void ButonBoya(Button b, ButonTuru tur)
        {
            elleTur.Remove(b);
            elleTur.Add(b, tur);
            ButonBoya(b);
        }

        private static ButonTuru TurBul(Button b)
        {
            object elle;
            if (elleTur.TryGetValue(b, out elle)) return (ButonTuru)elle;
            if (Array.IndexOf(BirincilButonlar, b.Name) >= 0) return ButonTuru.Birincil;
            if (Array.IndexOf(TehlikeliButonlar, b.Name) >= 0) return ButonTuru.Tehlike;
            return ButonTuru.Ikincil;
        }

        /// <summary>
        /// Butonu adına göre birincil (dolu yeşil), tehlikeli (dolu kırmızı) veya ikincil (beyaz, gri çerçeve)
        /// görünümde boyar ve ikonunu koyar. Köşeler yuvarlak, yazı ve ikon ortalı çizilir (<see cref="ButonCiz"/>).
        /// </summary>
        public static void ButonBoya(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;
            b.FlatAppearance.BorderSize = 0;

            ButonTuru tur = TurBul(b);
            b.BackColor = tur == ButonTuru.Birincil ? Ana : tur == ButonTuru.Tehlike ? Tehlike : Yuzey;
            b.ForeColor = tur == ButonTuru.Ikincil ? Metin : Color.White;
            b.FlatAppearance.MouseOverBackColor = b.BackColor;   // üzerine gelme rengini ButonCiz verir
            b.FlatAppearance.MouseDownBackColor = b.BackColor;

            // Titreme olmasın diye çift tamponlama (korumalı özellik olduğu için yansıma ile açılır)
            typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(b, true, null);

            b.Paint -= ButonCiz;
            b.Paint += ButonCiz;
            b.MouseEnter -= ButonYenile; b.MouseEnter += ButonYenile;
            b.MouseLeave -= ButonYenile; b.MouseLeave += ButonYenile;
            b.MouseDown -= ButonYenileFare; b.MouseDown += ButonYenileFare;
            b.MouseUp -= ButonYenileFare; b.MouseUp += ButonYenileFare;
            b.EnabledChanged -= ButonYenile; b.EnabledChanged += ButonYenile;

            char ikon;
            object elle;
            if (!elleTur.TryGetValue(b, out elle) && ButonIkonlari.TryGetValue(b.Name, out ikon)) ButonaIkonKoy(b, ikon);
        }

        private static void ButonYenile(object sender, EventArgs e) { ((Control)sender).Invalidate(); }
        private static void ButonYenileFare(object sender, MouseEventArgs e) { ((Control)sender).Invalidate(); }

        /// <summary>Uyarı ikonu sarı çizilecek butonlar (ör. "Hasar bildir").</summary>
        private static readonly string[] SariIkonluButonlar = { "btnHasarBildir" };

        /// <summary>Butona yazının soluna ikon koyar; buton dar kalırsa ikon eklenmez, yazı kesilmesin.</summary>
        public static void ButonaIkonKoy(Button b, char ikon)
        {
            int yaziGenisligi = TextRenderer.MeasureText(b.Text, b.Font).Width;
            if (yaziGenisligi + 16 + 6 + 12 > b.Width) return;

            if (b.Image != null) b.Image.Dispose();
            Color renk = Array.IndexOf(SariIkonluButonlar, b.Name) >= 0 ? Sari : b.ForeColor;
            b.Image = IkonResmi(ikon, renk, 16);
            b.ImageAlign = ContentAlignment.MiddleCenter;
            b.TextAlign = ContentAlignment.MiddleCenter;
            b.TextImageRelation = TextImageRelation.ImageBeforeText;
            b.Disposed -= ButonResminiKapat;
            b.Disposed += ButonResminiKapat;
        }

        /// <summary>Buton kapanınca ikon resmini de kapatır (WinForms, butonun Image nesnesini kendisi kapatmaz).</summary>
        private static void ButonResminiKapat(object sender, EventArgs e)
        {
            Image resim = ((Button)sender).Image;
            if (resim != null) resim.Dispose();
        }

        /// <summary>Control.ShowFocusCues korumalı olduğu için yansıma ile okunur.</summary>
        private static readonly System.Reflection.PropertyInfo OdakIpucu = typeof(Control).GetProperty("ShowFocusCues",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        /// <summary>Devre dışı butonun ikonu yarı saydam çizilir.</summary>
        private static readonly System.Drawing.Imaging.ImageAttributes YariSaydam = YariSaydamOlustur();

        private static System.Drawing.Imaging.ImageAttributes YariSaydamOlustur()
        {
            var m = new System.Drawing.Imaging.ColorMatrix { Matrix33 = 0.45f };
            var a = new System.Drawing.Imaging.ImageAttributes();
            a.SetColorMatrix(m);
            return a;
        }

        /// <summary>
        /// Yuvarlak köşeli buton çizimi: köşe 8 px (ekran ölçeğine göre büyür), yumuşatılmış kenar,
        /// ikon + yazı birlikte ortalanır. Üzerine gelince ve basılınca ton koyulaşır, klavye odağında
        /// yeşil halka, devre dışıyken soluk görünür.
        /// </summary>
        private static void ButonCiz(object sender, PaintEventArgs e)
        {
            Button b = (Button)sender;
            Graphics g = e.Graphics;
            ButonTuru tur = TurBul(b);

            bool uzerinde = b.Enabled && b.ClientRectangle.Contains(b.PointToClient(Cursor.Position));
            bool basili = uzerinde && (Control.MouseButtons & MouseButtons.Left) != 0;

            Color dolgu, kenar, yazi;
            if (tur == ButonTuru.Birincil) { dolgu = basili ? KoyuAna : uzerinde ? AnaUzerinde : Ana; kenar = dolgu; yazi = Color.White; }
            else if (tur == ButonTuru.Tehlike) { dolgu = basili || uzerinde ? TehlikeUzerinde : Tehlike; kenar = dolgu; yazi = Color.White; }
            else { dolgu = basili ? AcikVurgu : uzerinde ? SatirZemini : Yuzey; kenar = uzerinde ? Ana : KutuKenari; yazi = Metin; }
            if (!b.Enabled)
            {
                dolgu = Karistir(dolgu, Yuzey, 0.5f);
                kenar = Karistir(kenar, Yuzey, 0.5f);
                yazi = Karistir(yazi, Yuzey, 0.55f);
            }

            g.Clear(b.Parent != null ? b.Parent.BackColor : SayfaZemini);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float olcek = b.DeviceDpi / 96f;
            RectangleF r = new RectangleF(0.5f, 0.5f, b.Width - 1.5f, b.Height - 1.5f);
            using (GraphicsPath yol = YuvarlakYol(r, 8f * olcek))
            {
                using (SolidBrush f = new SolidBrush(dolgu)) g.FillPath(f, yol);
                using (Pen p = new Pen(kenar, 1f)) g.DrawPath(p, yol);
            }
            if (b.Focused && (bool)OdakIpucu.GetValue(b, null))   // yalnız klavyeyle gezinirken
            {
                RectangleF ic = RectangleF.Inflate(r, tur == ButonTuru.Ikincil ? -0.5f : -2f, tur == ButonTuru.Ikincil ? -0.5f : -2f);
                using (GraphicsPath yol = YuvarlakYol(ic, (tur == ButonTuru.Ikincil ? 7.5f : 6.5f) * olcek))
                using (Pen p = new Pen(tur == ButonTuru.Ikincil ? Ana : Color.White, 2f))
                    g.DrawPath(p, yol);
            }

            // İkon + yazı ortalı
            const TextFormatFlags bicim = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            Size yaziBoyu = TextRenderer.MeasureText(g, b.Text, b.Font, Size.Empty, bicim);
            int bosluk = b.Image != null ? (int)(6 * olcek) : 0;
            int resimGen = b.Image != null ? b.Image.Width : 0;
            int toplam = resimGen + bosluk + yaziBoyu.Width;
            int x = Math.Max(4, (b.Width - toplam) / 2);
            if (b.Image != null)
            {
                Rectangle hedef = new Rectangle(x, (b.Height - b.Image.Height) / 2, b.Image.Width, b.Image.Height);
                if (b.Enabled) g.DrawImage(b.Image, hedef);
                else g.DrawImage(b.Image, hedef, 0, 0, b.Image.Width, b.Image.Height, GraphicsUnit.Pixel, YariSaydam);
            }
            Rectangle yaziAlani = new Rectangle(x + resimGen + bosluk, 0, b.Width - (x + resimGen + bosluk) - 4, b.Height);
            TextRenderer.DrawText(g, b.Text, b.Font, yaziAlani, yazi,
                bicim | TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }

        /// <summary>İki rengi verilen oranda karıştırır (0 = ilk renk, 1 = ikinci renk).</summary>
        private static Color Karistir(Color a, Color b, float oran)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * oran), (int)(a.G + (b.G - a.G) * oran), (int)(a.B + (b.B - a.B) * oran));
        }

        /// <summary>Yumuşatılmış çizim için ondalıklı yuvarlak köşeli dikdörtgen.</summary>
        public static GraphicsPath YuvarlakYol(RectangleF r, float yaricap)
        {
            float d = Math.Min(yaricap * 2, Math.Min(r.Width, r.Height));
            GraphicsPath yol = new GraphicsPath();
            yol.AddArc(r.X, r.Y, d, d, 180, 90);
            yol.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            yol.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            yol.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            yol.CloseFigure();
            return yol;
        }

        /// <summary>
        /// DataGridView (0.9): açık gri başlık, 44 px ferah satırlar, ince yatay çizgiler, açık yeşil seçili satır,
        /// "Durum" sütununda hap şeklinde renkli rozet. Çift tamponlama açıktır (titreme ve kaydırma kasması olmaz).
        /// </summary>
        public static void TabloBoya(DataGridView g)
        {
            g.BackgroundColor = Yuzey;
            g.BorderStyle = BorderStyle.None;
            g.GridColor = H("#EDF1EF");
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.ColumnHeadersDefaultCellStyle.BackColor = SatirZemini;
            g.ColumnHeadersDefaultCellStyle.ForeColor = IkincilMetin;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = SatirZemini;
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = IkincilMetin;
            g.ColumnHeadersDefaultCellStyle.Font = KalinYazi;
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 40;
            g.DefaultCellStyle.BackColor = Yuzey;
            g.DefaultCellStyle.ForeColor = Metin;
            g.DefaultCellStyle.SelectionBackColor = AcikVurgu;
            g.DefaultCellStyle.SelectionForeColor = Metin;
            g.DefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
            g.AlternatingRowsDefaultCellStyle.BackColor = Yuzey;
            g.AlternatingRowsDefaultCellStyle.ForeColor = Metin;
            g.RowTemplate.Height = 44;
            foreach (DataGridViewRow r in g.Rows) r.Height = 44;
            g.RowHeadersVisible = false;

            // Titreme olmasın diye çift tamponlama (korumalı özellik; yansıma ile açılır)
            typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(g, true, null);

            g.DefaultCellStyle.FormatProvider = Tr;   // sayı ve tarihler bilgisayarın dilinden bağımsız Türkçe yazılsın

            g.CellPainting -= SeciliYaziRengi;
            g.CellPainting += SeciliYaziRengi;
            g.RowPostPaint -= SeciliSatirSeridi;
            g.RowPostPaint += SeciliSatirSeridi;
            g.DataBindingComplete -= SutunBicimleri;
            g.DataBindingComplete += SutunBicimleri;
            g.CellFormatting -= DurumHucresi;
            g.CellFormatting += DurumHucresi;
            g.CellPainting -= DurumRozeti;
            g.CellPainting += DurumRozeti;
            g.DataBindingComplete -= DurumSutunuGenislet;
            g.DataBindingComplete += DurumSutunuGenislet;
        }

        private static readonly System.Globalization.CultureInfo Tr = new System.Globalization.CultureInfo("tr-TR");

        /// <summary>
        /// Biçimi verilmemiş sütunları veri türüne göre biçimler: tarih gg.aa.yyyy (değerlerde saat varsa saatiyle),
        /// para (decimal) iki ondalıklı. Formun elle verdiği biçime dokunmaz. Liste boşken tarih sütununda saat
        /// olup olmadığı bilinemediği için karar dolu listeye bırakılır.
        /// </summary>
        private static void SutunBicimleri(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            DataGridView g = (DataGridView)sender;
            foreach (DataGridViewColumn c in g.Columns)
            {
                if (c.ValueType == null || !string.IsNullOrEmpty(c.DefaultCellStyle.Format)) continue;
                Type tur = Nullable.GetUnderlyingType(c.ValueType) ?? c.ValueType;
                if (tur == typeof(decimal)) c.DefaultCellStyle.Format = "N2";
                else if (tur == typeof(DateTime) && g.Rows.Count > 0)
                {
                    bool saatVar = false;
                    foreach (DataGridViewRow r in g.Rows)
                    {
                        object v = r.Cells[c.Index].Value;
                        if (v is DateTime && ((DateTime)v).TimeOfDay != TimeSpan.Zero) { saatVar = true; break; }
                    }
                    c.DefaultCellStyle.Format = saatVar ? "dd.MM.yyyy HH:mm" : "dd.MM.yyyy";
                }
            }
        }

        /// <summary>Renkli yazılmış hücre (ör. kırmızı kalan gün) satır seçilince de rengini korur.</summary>
        private static void SeciliYaziRengi(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex >= 0) e.CellStyle.SelectionForeColor = e.CellStyle.ForeColor;
        }

        /// <summary>Seçili satırın solunda 3 px yeşil şerit. Seçimi göstermeyen tablolarda (seçim rengi = zemin) çizilmez.</summary>
        private static void SeciliSatirSeridi(object sender, DataGridViewRowPostPaintEventArgs e)
        {
            DataGridView g = (DataGridView)sender;
            if ((e.State & DataGridViewElementStates.Selected) == 0) return;
            if (g.DefaultCellStyle.SelectionBackColor.ToArgb() == g.DefaultCellStyle.BackColor.ToArgb()) return;
            using (SolidBrush b = new SolidBrush(Ana))
                e.Graphics.FillRectangle(b, g.DisplayRectangle.Left, e.RowBounds.Top, 3, e.RowBounds.Height - 1);
        }

        /// <summary>
        /// Verilen sütunlarda hücreleri ve başlığı aynı tarafa hizalar (sayılar sağa, sayaçlar ortaya).
        /// Sıralanabilir başlık, sıralama oku için yazının sağında yer ayırır; bu yüzden sağa/ortaya hizalı başlık
        /// hücrelerden kayık görünürdü. Sıralama açık kalsın diye bu başlıklar <see cref="BaslikCiz"/> ile çizilir:
        /// yazı hücrelerle aynı dolguyla hizalanır, ok yazının üstüne binmeyen ayrı bir köşeye konur.
        /// Sütunlar her DataSource bağlamasında yeniden oluştuğu için bağlamadan SONRA çağrılmalıdır.
        /// Listede olmayan sütun adı atlanır.
        /// </summary>
        public static void SutunHizala(DataGridView g, DataGridViewContentAlignment hiza, params string[] sutunlar)
        {
            foreach (string ad in sutunlar)
            {
                if (!g.Columns.Contains(ad)) continue;
                DataGridViewColumn c = g.Columns[ad];
                c.DefaultCellStyle.Alignment = hiza;
                c.HeaderCell.Style.Alignment = hiza;
            }
            g.CellPainting -= BaslikCiz;
            g.CellPainting += BaslikCiz;
        }

        /// <summary>
        /// <see cref="SutunHizala"/> ile sağa ya da ortaya hizalanmış sütun başlığını çizer. Yazı, WinForms'un çizdiği
        /// başlıkla aynı yere (dolgu + aynı kenar payları, aynı dikey ortalama) konur; böylece sıralama oku görünse de görünmese de hücrelerle aynı
        /// çizgide biter/ortalanır. Ok: sağa hizalıda en geniş satırın hemen solunda (yer yoksa sol dolgunun içinde),
        /// ortalıda sağ dolgu içinde. Yazı alanı ok için daraltılmaz; sıralama yazının satırlara bölünüşünü değiştirmez.
        /// Tablo bütün hücreler için aynı Graphics nesnesini kullandığından çizim durumu Save/Restore ile korunur.
        /// </summary>
        private static void BaslikCiz(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex != -1 || e.ColumnIndex < 0) return;
            DataGridView g = (DataGridView)sender;
            DataGridViewColumn c = g.Columns[e.ColumnIndex];
            DataGridViewContentAlignment hiza = c.HeaderCell.Style.Alignment;
            bool sag = hiza == DataGridViewContentAlignment.MiddleRight;
            bool orta = hiza == DataGridViewContentAlignment.MiddleCenter;
            if (!sag && !orta) return;

            // Yatayda dolgu + 2 px kenar payı (hücrelerle aynı çizgi). Dikeyde WinForms başlık yazısına üstte ve altta
            // 1 px pay bırakır (DrawToBitmap ile piksel karşılaştırılarak doğrulandı); aynısı yapılınca yazı diğer başlıklarla aynı hizada.
            const int solPay = 2, sagPay = 2, dikeyPay = 1, okGen = 9, okYuk = 7, okBosluk = 4;
            e.PaintBackground(e.CellBounds, false);
            e.Paint(e.CellBounds, DataGridViewPaintParts.Border);

            Rectangle h = e.CellBounds;
            Padding d = e.CellStyle.Padding;
            Rectangle yaziAlani = new Rectangle(h.X + d.Left + solPay, h.Y + d.Top + dikeyPay,
                h.Width - d.Horizontal - solPay - sagPay, h.Height - d.Vertical - 2 * dikeyPay);

            string yazi = e.FormattedValue == null ? "" : e.FormattedValue.ToString();
            // Biçim de WinForms'unkiyle aynı: kaydırma açıksa (başlıklarda varsayılan) WordBreak, kapalıysa tek satır + "…".
            // SingleLine'da Windows dikey ortalamayı farklı yuvarladığı için yazı 1-2 px yukarıda kalıyordu.
            TextFormatFlags bicim = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping
                                    | (e.CellStyle.WrapMode == DataGridViewTriState.False
                                        ? TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis
                                        : TextFormatFlags.WordBreak)
                                    | (sag ? TextFormatFlags.Right : TextFormatFlags.HorizontalCenter);
            SortOrder yon = c.HeaderCell.SortGlyphDirection;
            Rectangle ok = Rectangle.Empty;
            if (yon != SortOrder.None)
            {
                // Sağa hizalı başlıkta ok yazının hemen solunda (hücrenin solunda olunca soldaki sütuna aitmiş gibi görünüyordu)
                int okX = h.Right - okGen - 2;
                if (sag)
                {
                    int yaziGen = TextRenderer.MeasureText(e.Graphics, yazi, e.CellStyle.Font, yaziAlani.Size, bicim).Width;
                    // En fazla yazı alanının soluna kadar kayar: orası sol dolgu olduğundan yazıya binmez. Yazı alanı daraltılırsa
                    // tek satır ölçülen başlık çizilirken ikiye bölünüyor, ok da yazıdan uzakta kalıyordu.
                    okX = Math.Max(yaziAlani.X - okGen, yaziAlani.Right - Math.Min(yaziGen, yaziAlani.Width) - okBosluk - okGen);
                }
                ok = new Rectangle(okX, h.Y + (h.Height - okYuk) / 2, okGen, okYuk);
            }
            if (yaziAlani.Width > 0)
                TextRenderer.DrawText(e.Graphics, yazi, e.CellStyle.Font, yaziAlani, e.CellStyle.ForeColor, bicim);

            if (yon != SortOrder.None)
            {
                Point[] uclar = yon == SortOrder.Ascending
                    ? new[] { new Point(ok.Left, ok.Bottom), new Point(ok.Right, ok.Bottom), new Point(ok.Left + okGen / 2, ok.Top) }
                    : new[] { new Point(ok.Left, ok.Top), new Point(ok.Right, ok.Top), new Point(ok.Left + okGen / 2, ok.Bottom) };
                GraphicsState durum = e.Graphics.Save();
                try
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (SolidBrush b = new SolidBrush(e.CellStyle.ForeColor))
                        e.Graphics.FillPolygon(b, uclar);
                }
                finally
                {
                    e.Graphics.Restore(durum);
                }
            }
            e.Handled = true;
        }

        /// <summary>Rozet kırpılmasın: "Durum" sütunu en az 130 px.</summary>
        private static void DurumSutunuGenislet(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            foreach (DataGridViewColumn c in ((DataGridView)sender).Columns)
                if (c.HeaderText == "Durum" && c.MinimumWidth < 130) { c.MinimumWidth = 130; if (c.Width < 130) c.Width = 130; }
        }

        /// <summary>Durum yazısına göre rozet renkleri (yazı, zemin); durum değilse false.</summary>
        private static bool DurumRenkleri(string d, out Color yazi, out Color zemin)
        {
            switch (d)
            {
                case "Aktif": case "Onaylandi": case "Onaylandı":
                    yazi = Basari; zemin = BasariZemini; return true;
                case "Beklemede":
                    yazi = Uyari; zemin = UyariZemini; return true;
                case "Iptal": case "İptal": case "Reddedildi": case "SuresiDoldu": case "Süresi doldu":
                    yazi = Hata; zemin = HataZemini; return true;
                default:
                    yazi = Metin; zemin = Yuzey; return false;
            }
        }

        /// <summary>
        /// "Durum" sütununda kod değerlerini düzgün Türkçe yazar ("Iptal" → "İptal"). Hücrenin asıl değeri değişmez;
        /// dışa aktarma (Excel/PDF) bu gösterilen yazıyı alır. Rengi <see cref="DurumRozeti"/> çizer.
        /// </summary>
        private static void DurumHucresi(object sender, DataGridViewCellFormattingEventArgs e)
        {
            DataGridView g = (DataGridView)sender;
            if (e.ColumnIndex < 0 || e.RowIndex < 0 || e.Value == null) return;
            if (g.Columns[e.ColumnIndex].HeaderText != "Durum") return;

            string d = e.Value.ToString(), ad = DurumAdi(d);
            if (ad != d) { e.Value = ad; e.FormattingApplied = true; }
        }

        /// <summary>Durum kodunun ekranda görünen Türkçe adı ("SuresiDoldu" → "Süresi doldu"); kod değilse aynısı.</summary>
        public static string DurumAdi(string kod)
        {
            switch (kod)
            {
                case "Iptal": return "İptal";
                case "SuresiDoldu": return "Süresi doldu";
                case "Onaylandi": return "Onaylandı";
                default: return kod;
            }
        }

        /// <summary>Rozetin ince çerçevesi: zemin renginin yazı rengine doğru koyulaşmış tonu.</summary>
        internal static Color RozetKenari(Color zemin, Color yazi) { return Karistir(zemin, yazi, 0.25f); }

        /// <summary>
        /// "Durum" hücresini hap şeklinde renkli rozet olarak çizer (Aktif yeşil, Beklemede turuncu, İptal kırmızı…).
        /// Tablo bütün hücreler için aynı Graphics nesnesini kullanır; bu yüzden yumuşatma ayarı çizimden sonra
        /// eski hâline döndürülür (yoksa sonraki hücrelerin zemini yumuşatılıp dikey çizgi/çerçeve gibi görünüyordu).
        /// </summary>
        private static void DurumRozeti(object sender, DataGridViewCellPaintingEventArgs e)
        {
            DataGridView g = (DataGridView)sender;
            if (e.ColumnIndex < 0 || e.RowIndex < 0 || g.Columns[e.ColumnIndex].HeaderText != "Durum") return;
            string yazi = e.FormattedValue == null ? "" : e.FormattedValue.ToString();
            Color yaziRengi, zemin;
            if (!DurumRenkleri(yazi, out yaziRengi, out zemin)) return;

            e.PaintBackground(e.CellBounds, (e.State & DataGridViewElementStates.Selected) != 0);
            e.Paint(e.CellBounds, DataGridViewPaintParts.Border);   // alt yatay çizgi diğer hücrelerle aynı olsun
            Size boy = TextRenderer.MeasureText(e.Graphics, yazi, KalinYazi, Size.Empty, TextFormatFlags.NoPadding);
            int yuk = boy.Height + 8, gen = boy.Width + 22;
            Rectangle r = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + (e.CellBounds.Height - yuk) / 2, gen, yuk);
            GraphicsState durum = e.Graphics.Save();
            try
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath yol = YuvarlakYol(r, yuk / 2f))
                {
                    using (SolidBrush b = new SolidBrush(zemin)) e.Graphics.FillPath(b, yol);
                    using (Pen p = new Pen(RozetKenari(zemin, yaziRengi))) e.Graphics.DrawPath(p, yol);
                }
            }
            finally
            {
                e.Graphics.Restore(durum);
            }
            TextRenderer.DrawText(e.Graphics, yazi, KalinYazi, r, yaziRengi,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            e.Handled = true;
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
            // Sekme sayısı ve boyu sonradan değişince bölge eski kalıp gri çizgiyi gösteriyordu
            t.Layout -= SekmeKirpYerlesim;
            t.Layout += SekmeKirpYerlesim;
            t.SelectedIndexChanged -= SekmeKirp;
            t.SelectedIndexChanged += SekmeKirp;
            SekmeKirp(t, EventArgs.Empty);
            t.Disposed -= BolgeyiKapat;
            t.Disposed += BolgeyiKapat;
        }

        /// <summary>Kontrol kapanınca kırpma bölgesini de kapatır (WinForms, son verilen Region'ı kendisi kapatmaz).</summary>
        internal static void BolgeyiKapat(object sender, EventArgs e)
        {
            Region bolge = ((Control)sender).Region;
            if (bolge != null) bolge.Dispose();
        }

        private static void SekmeKirpYerlesim(object sender, LayoutEventArgs e) { SekmeKirp(sender, e); }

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
                    {
                    Rectangle sekme = t.GetTabRect(e.Index);   // kırpılan alanın içinde kalsın (seçili sekmenin çizim alanı daha büyük gelir)
                    e.Graphics.FillRectangle(cizgi, sekme.X + 2, sekme.Bottom - 5, sekme.Width - 4, 3);
                }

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
