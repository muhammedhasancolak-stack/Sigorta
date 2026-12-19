using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Ana pencere: solda rol bazlı menü, sağda seçilen ekran. Açılışta özet ekranı gelir.
    /// Acente: müşteri, poliçe, hasar bildirimi · Hasar uzmanı: poliçe listesi, hasar kararı · Yönetici: hepsi.
    /// Liste ekranları sağ tarafa yerleşir; ekle/güncelle formları her zaman ayrı pencerede açılır.
    /// </summary>
    public partial class AnaForm : Form
    {
        /// <summary>Kullanıcı "Oturumu kapat" dediyse true; Program giriş ekranına döner.</summary>
        /// <summary>Uygulama sürümü (Hesap ayarları ve Hakkında'da görünür).</summary>
        public const string Surum = "0.9";

        public bool OturumKapatildi { get; private set; }

        /// <summary>Kullanıcı açık/koyu modu değiştirdiyse true; Program pencereyi yeni renklerle yeniden açar.</summary>
        public bool TemaDegisti { get; private set; }

        /// <summary>Pencere kapanırken açık olan ekran (tema değişince aynı ekrana dönülür).</summary>
        public string AcikSayfa { get; private set; }

        // Tema değişince pencere aynı yerde ve boyutta açılsın
        private static Rectangle? sonKonum;
        private static FormWindowState sonDurum = FormWindowState.Maximized;   // ilk açılışta tam ekran

        /// <summary>Sol menüdeki bir ekran.</summary>
        private class Sayfa
        {
            public string Anahtar, Baslik;
            public char Ikon;
            public bool Gorunur;
            public bool MenudeGoster = true;   // false: sol menüde yok (ör. Hesap ayarları, hesap kartından açılır)
            public Func<Control> Olustur;   // null ise yalnızca Tikla çalışır
            public Action Tikla;
            public MenuOgesi Oge;
        }

        private readonly List<Sayfa> sayfalar = new List<Sayfa>();
        private readonly string ilkSayfa;
        private bool sayfaDegisiyor;
        private Label lblBaglanti;   // veritabanına bağlanılamazsa üst çubukta kırmızı uyarı

        public AnaForm() : this(null) { }

        /// <param name="acilacakSayfa">Açılışta gösterilecek ekran; null ise özet.</param>
        public AnaForm(string acilacakSayfa)
        {
            InitializeComponent();
            Tema.Uygula(this);
            ilkSayfa = acilacakSayfa ?? "Özet";

            pnlMenu.BackColor = Tema.MenuZemini;
            pnlIcerik.BackColor = Tema.SayfaZemini;
            pnlSayfa.BackColor = Tema.SayfaZemini;
            pnlSayfa.Padding = new Padding(16, 0, 16, 12);
            pnlSayfa.Resize += (o, e) => SayfayiBoyutla();
            statusStrip1.Visible = false;   // 0.9: alt durum çubuğu kaldırıldı (bilgiler Hesap ayarları'nda)
            UstCubuguKur();

            if (sonKonum.HasValue)
            {
                StartPosition = FormStartPosition.Manual;
                Bounds = sonKonum.Value;
            }
            WindowState = sonDurum;
        }

        private void AnaForm_Load(object sender, EventArgs e)
        {
            SayfalariTanimla();
            MenuyuOlustur();
            DurumuYaz();
            SayfaAc(sayfalar.Any(s => s.Anahtar == ilkSayfa && s.Gorunur) ? ilkSayfa : "Özet");
        }

        /// <summary>Veritabanına bağlanılamıyorsa üst çubukta kırmızı uyarı gösterir.</summary>
        private void DurumuYaz()
        {
            bool bagli;
            try { bagli = new VeriTabani().BaglantiyiTest(); }
            catch (Exception) { bagli = false; }
            lblBaglanti.Visible = !bagli;
        }

        /// <summary>Üst çubuk: solda sayfa başlığı, sağda bildirim zili (bildirimler 1.2'de).</summary>
        private void UstCubuguKur()
        {
            Panel ust = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Tema.Yuzey, Tag = Tema.TemaDisi };
            ust.Paint += (o, e) =>
            {
                using (Pen p = new Pen(Tema.Kenarlik)) e.Graphics.DrawLine(p, 0, ust.Height - 1, ust.Width, ust.Height - 1);
            };
            pnlIcerik.Controls.Remove(lblSayfaBaslik);
            lblSayfaBaslik.Dock = DockStyle.Fill;
            lblSayfaBaslik.Padding = new Padding(28, 0, 0, 0);
            lblSayfaBaslik.Font = new Font("Segoe UI Semibold", 15F);
            lblSayfaBaslik.ForeColor = Tema.Metin;
            lblSayfaBaslik.BackColor = Tema.Yuzey;

            // Sağ taraf ayrı panelde: başlık yazısıyla üst üste binmez
            Panel sag = new Panel { Dock = DockStyle.Right, Width = 96, BackColor = Tema.Yuzey };
            ZilButonu zil = new ZilButonu();
            zil.Location = new Point(sag.Width - 28 - zil.Width, (ust.Height - zil.Height) / 2);
            sag.Controls.Add(zil);
            zil.Click += (o, e) => MessageBox.Show("Bildirimler sürüm 1.2'de gelecek: poliçe bitişi, hasar kararı, yeni hasar bildirimi…",
                "Bildirimler", MessageBoxButtons.OK, MessageBoxIcon.Information);

            lblBaglanti = new Label
            {
                Text = "Veritabanına bağlanılamadı (App.config'i kontrol edin)", Visible = false,
                ForeColor = Tema.Hata, BackColor = Tema.Yuzey, Font = Tema.KalinYazi, Dock = DockStyle.Right,
                AutoSize = false, Width = 340, TextAlign = ContentAlignment.MiddleRight
            };

            ust.Controls.Add(lblSayfaBaslik);
            ust.Controls.Add(lblBaglanti);
            ust.Controls.Add(sag);
            pnlIcerik.Controls.Add(ust);
            ust.SendToBack();   // Dock sırası: üst çubuk en üstte, sayfa altında dolsun
        }

        /// <summary>Rol bazlı menü: kullanıcının yetkisi olmayan ekranlar menüde hiç görünmez.</summary>
        private void SayfalariTanimla()
        {
            bool acente = Oturum.Yetkili(KullaniciRolu.Acente);
            bool yonetici = Oturum.Yetkili();   // yalnızca yönetici için true
            // Poliçe listesi, prim listesi ve hasarlar tüm rollere açık (hasar uzmanı inceleme yapar).

            Ekle("Özet", "Özet", Tema.Ikon.Ev, true, () =>
            {
                OzetPaneli p = new OzetPaneli();
                p.SayfaIstendi += SayfaAc;
                return p;
            });
            Ekle("Müşteriler", "Müşteriler", Tema.Ikon.Kisiler, acente, () => new MusteriListeForm());
            Ekle("Poliçeler", "Poliçeler", Tema.Ikon.Belge, true, () => new PoliceListeForm());
            Ekle("Prim listesi", "Prim listesi", Tema.Ikon.Liste, true, () => new PrimListesiForm());
            Ekle("Hasarlar", "Hasarlar", Tema.Ikon.Araba, true, () => new HasarListeForm());
            Ekle("Ödemeler", "Ödemeler", Tema.Ikon.Kart, acente, null).Tikla = () =>
                MessageBox.Show("Ödemeler ekranı sonraki sürümde eklenecek.", "Geliştirme aşamasında",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            Ekle("Raporlar", "Raporlar", Tema.Ikon.Rapor, yonetici, () => new RaporForm());
            Ekle("Tarifeler", "Prim tarifeleri", Tema.Ikon.Etiket, yonetici, () => new TarifeForm());
            Ekle("Hesap ayarları", "Hesap ayarları", Tema.Ikon.Ayar, true, () => new HesapAyarlariPaneli()).MenudeGoster = false;
        }

        private Sayfa Ekle(string anahtar, string baslik, char ikon, bool gorunur, Func<Control> olustur)
        {
            Sayfa s = new Sayfa { Anahtar = anahtar, Baslik = baslik, Ikon = ikon, Gorunur = gorunur, Olustur = olustur };
            sayfalar.Add(s);
            return s;
        }

        // ---------------- Sol menü ----------------

        private void MenuyuOlustur()
        {
            pnlMenu.Controls.Clear();
            pnlMenu.Width = 240;

            // Üst: logo ve uygulama adı, altında ince çizgi
            Panel logo = new Panel { Dock = DockStyle.Top, Height = 86, BackColor = Tema.MenuZemini };
            logo.Paint += (o, e) =>
            {
                using (Pen p = new Pen(ColorTranslator.FromHtml("#1D6852"))) e.Graphics.DrawLine(p, 16, logo.Height - 1, logo.Width - 16, logo.Height - 1);
            };
            PictureBox resim = new PictureBox { Image = Logo.Ciz(38), Size = new Size(38, 38), Location = new Point(20, 22), BackColor = Color.Transparent };
            Label ad = new Label
            {
                Text = "Sigorta360", AutoSize = true, Location = new Point(66, 18),
                Font = new Font("Segoe UI Semibold", 14F), ForeColor = Tema.MenuMetin, BackColor = Color.Transparent
            };
            Label alt = new Label
            {
                Text = "Poliçe yönetimi", AutoSize = true, Location = new Point(68, 46),
                ForeColor = ColorTranslator.FromHtml("#9FCBB9"), BackColor = Color.Transparent
            };
            logo.Controls.AddRange(new Control[] { resim, ad, alt });

            // Orta: ekranlar (Dock=Top öğeler ters sırada eklenir)
            Panel orta = new Panel { Dock = DockStyle.Fill, BackColor = Tema.MenuZemini, Padding = new Padding(0, 10, 0, 0) };
            string bekleyenHasar = BekleyenHasarSayisi();
            foreach (Sayfa s in sayfalar.Where(x => x.Gorunur && x.MenudeGoster).Reverse())
            {
                Sayfa sayfa = s;
                s.Oge = new MenuOgesi(s.Ikon, s.Anahtar, 42) { Rozet = s.Anahtar == "Hasarlar" ? bekleyenHasar : null };
                s.Oge.Click += (o, e) => SayfaAc(sayfa.Anahtar);
                orta.Controls.Add(s.Oge);
            }

            // Alt: hesap kartı; tıklanınca içinde Hesap ayarları ve Oturumu kapat açılır
            HesapKarti hesap = new HesapKarti(Oturum.Aktif == null ? "" : Oturum.Aktif.AdSoyad,
                                              Oturum.Aktif == null ? "" : Oturum.Aktif.RolAdi);
            hesap.HesapAyarlari += () => SayfaAc("Hesap ayarları");
            hesap.OturumuKapat += () => { OturumKapatildi = true; Close(); };
            Panel altKisim = new Panel { Dock = DockStyle.Bottom, Height = hesap.Height + 28, BackColor = Tema.MenuZemini, Padding = new Padding(14, 14, 14, 14) };
            hesap.Dock = DockStyle.Fill;
            hesap.YukseklikDegisti += () => altKisim.Height = hesap.KartYuksekligi + 28;
            altKisim.Controls.Add(hesap);

            pnlMenu.Controls.Add(orta);
            pnlMenu.Controls.Add(altKisim);
            pnlMenu.Controls.Add(logo);
        }

        /// <summary>Sol menüde Hasarlar'ın yanında görünen bekleyen hasar sayısı (yoksa boş).</summary>
        private static string BekleyenHasarSayisi()
        {
            try
            {
                DataRow ozet = new RaporIslemleri().Ozet();
                int n = ozet == null ? 0 : Convert.ToInt32(ozet["BekleyenHasar"]);
                return n > 0 ? (n > 9 ? "9+" : n.ToString()) : null;
            }
            catch (Exception) { return null; }
        }

        /// <summary>
        /// Seçilen ekranı sağ tarafa yerleştirir. Liste formları pencere çerçevesi olmadan gömülür
        /// (kendi "Kapat" butonları gizlenir); formun kendisi ve iş kodu değişmez.
        /// </summary>
        private void SayfaAc(string anahtar)
        {
            Sayfa s = sayfalar.FirstOrDefault(x => x.Anahtar == anahtar && x.Gorunur);
            if (s == null) return;
            if (s.Olustur == null)
            {
                if (s.Tikla != null) s.Tikla();
                return;
            }

            Cursor = Cursors.WaitCursor;
            pnlSayfa.SuspendLayout();
            sayfaDegisiyor = true;
            foreach (Control eski in pnlSayfa.Controls.Cast<Control>().ToArray())
            {
                pnlSayfa.Controls.Remove(eski);
                eski.Dispose();
            }
            sayfaDegisiyor = false;

            Control yeni = s.Olustur();
            Form f = yeni as Form;
            if (f != null)
            {
                f.TopLevel = false;
                f.FormBorderStyle = FormBorderStyle.None;
                f.Dock = DockStyle.None;
                // Gizlenen Kapat yer kaplamaz: alt çubuk DisariAktarma.SagaYasliDiz ile yeniden dizilir.
                foreach (Control kapat in f.Controls.Find("btnKapat", true))
                    kapat.Visible = false;
                f.FormClosed += (o, e) =>
                {
                    if (!sayfaDegisiyor && !IsDisposed) BeginInvoke(new Action(() => SayfaAc("Özet")));
                };
            }
            pnlSayfa.Controls.Add(yeni);
            yeni.Show();
            gomuluForm = f;
            // Formun kendi en küçük genişliği de sayılır: alan ondan darsa form kırpılmaz, kaydırma çubuğu çıkar.
            gerekliGenislik = f == null ? 0 : Math.Max(GerekliGenislik(f), f.MinimumSize.Width);
            pnlSayfa.AutoScroll = f != null;
            SayfayiBoyutla();
            pnlSayfa.ResumeLayout();
            Cursor = Cursors.Default;

            AcikSayfa = s.Anahtar;
            lblSayfaBaslik.Text = s.Baslik;
            foreach (Sayfa x in sayfalar.Where(x => x.Oge != null)) x.Oge.Secili = x == s;
        }

        private Form gomuluForm;
        private int gerekliGenislik;

        /// <summary>
        /// Gömülü formu sağ alana yayar. Alan, formun sıkışmadan sığacağı genişlikten darsa form o genişlikte kalır
        /// ve yatay kaydırma çubuğu çıkar (butonlar üst üste binmez; küçük ekran ve projeksiyon için).
        /// </summary>
        private void SayfayiBoyutla()
        {
            if (gomuluForm == null || gomuluForm.IsDisposed) return;
            Padding p = pnlSayfa.Padding;
            int genislik = pnlSayfa.ClientSize.Width - p.Horizontal;
            int yukseklik = pnlSayfa.ClientSize.Height - p.Vertical;
            bool dar = genislik < gerekliGenislik;
            if (dar) yukseklik -= SystemInformation.HorizontalScrollBarHeight;
            gomuluForm.SetBounds(p.Left + pnlSayfa.AutoScrollPosition.X, p.Top + pnlSayfa.AutoScrollPosition.Y,
                Math.Max(genislik, gerekliGenislik), Math.Max(yukseklik, 360));
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            SayfayiBoyutla();
        }

        /// <summary>
        /// Formun en dar hâli: sağa yapışık butonlar, soldaki kutuların (arama vb.) üstüne binmeyecek kadar geniş olmalı.
        /// İç içe paneller de taranır.
        /// </summary>
        private static int GerekliGenislik(Control kap)
        {
            int gerekli = 0, kapGenislik = kap.ClientSize.Width;
            foreach (Control c in kap.Controls)
            {
                if (!c.Visible) continue;
                bool yayilir = c.Dock == DockStyle.Fill || c.Dock == DockStyle.Top || c.Dock == DockStyle.Bottom
                               || (c.Dock == DockStyle.None && (c.Anchor & AnchorStyles.Left) != 0 && (c.Anchor & AnchorStyles.Right) != 0);
                if (yayilir && c.HasChildren && !(c is DataGridView))
                    gerekli = Math.Max(gerekli, GerekliGenislik(c) + (kapGenislik - c.Width));

                bool sagaYapisik = c.Dock == DockStyle.None && (c.Anchor & AnchorStyles.Right) != 0 && (c.Anchor & AnchorStyles.Left) == 0;
                if (!sagaYapisik) continue;
                int solSinir = 0;
                foreach (Control d in kap.Controls)
                {
                    if (d == c || !d.Visible || d.Dock != DockStyle.None || (d.Anchor & AnchorStyles.Right) != 0) continue;
                    if (d.Top < c.Bottom && d.Bottom > c.Top)
                    {
                        // Daralabilen kutu (MinimumSize verilmiş, ör. Hasarlar'daki arama) en dar hâliyle sayılır
                        int sagKenar = d.MinimumSize.Width > 0 && d.MinimumSize.Width < d.Width ? d.Left + d.MinimumSize.Width : d.Right;
                        solSinir = Math.Max(solSinir, sagKenar + (KutuCercevesi.Kayitli(d) ? KutuCercevesi.PayX : 0));   // yuvarlak çerçeve kutudan taşar
                    }
                }
                gerekli = Math.Max(gerekli, solSinir + 10 + (kapGenislik - c.Left));
            }
            return gerekli;
        }

        private void AnaForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            sonDurum = WindowState == FormWindowState.Minimized ? FormWindowState.Normal : WindowState;
            sonKonum = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            AnaForm_FormClosing(this, e);
            base.OnFormClosing(e);
        }

        /// <summary>Sol menüdeki tek satır: ikon + yazı; seçiliyse yuvarlak köşeli koyu yeşil zemin, isteğe bağlı sayı rozeti.</summary>
        private class MenuOgesi : Control
        {
            private readonly char ikon;
            private readonly Font kalin;
            private bool secili, uzerinde;

            /// <summary>Sağda sarı rozette gösterilecek sayı (ör. bekleyen hasar); null ise rozet yok.</summary>
            public string Rozet { get; set; }

            public MenuOgesi(char ikon, string yazi, int yukseklik)
            {
                this.ikon = ikon;
                Text = yazi;
                Height = yukseklik;
                Dock = DockStyle.Top;
                Cursor = Cursors.Hand;
                Font = new Font("Segoe UI", 10.5F);
                kalin = new Font("Segoe UI Semibold", 10.5F);
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            }

            public bool Secili
            {
                get { return secili; }
                set { secili = value; Invalidate(); }
            }

            protected override void OnMouseEnter(EventArgs e) { uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { uzerinde = false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

            protected override void Dispose(bool disposing)
            {
                if (disposing) kalin.Dispose();
                base.Dispose(disposing);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Tema.MenuZemini);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                if (secili || (uzerinde && Enabled))
                    using (var yol = Tema.YuvarlakYol(new RectangleF(14, 2, Width - 28, Height - 4), 8f))
                    using (SolidBrush b = new SolidBrush(secili ? Tema.MenuSecili : Tema.MenuUzerinde))
                        g.FillPath(b, yol);

                Color yazi = !Enabled ? Tema.MenuIkincilMetin : secili ? Tema.MenuMetin : Tema.MenuIkincilMetin;
                const int ikonBoyu = 19;
                using (Bitmap ik = Tema.IkonResmi(ikon, yazi, ikonBoyu))
                    g.DrawImage(ik, 28, (Height - ikonBoyu) / 2);
                int sagBosluk = 26;
                if (!string.IsNullOrEmpty(Rozet))
                {
                    Size s = TextRenderer.MeasureText(Rozet, Tema.KalinYazi);
                    int rg = Math.Max(22, s.Width + 10), ry = 20;
                    RectangleF r = new RectangleF(Width - 26 - rg, (Height - ry) / 2f, rg, ry);
                    using (var yol = Tema.YuvarlakYol(r, ry / 2f))
                    using (SolidBrush b = new SolidBrush(ColorTranslator.FromHtml("#E2A93B")))
                        g.FillPath(b, yol);
                    TextRenderer.DrawText(g, Rozet, Tema.KalinYazi, Rectangle.Round(r), ColorTranslator.FromHtml("#3A2600"),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    sagBosluk += rg + 6;
                }
                TextRenderer.DrawText(g, Text, secili ? kalin : Font,
                    new Rectangle(58, 0, Width - 58 - sagBosluk, Height), yazi,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            }
        }

        /// <summary>
        /// Sol alttaki hesap kartı: avatar, ad, rol ve ok. Tıklanınca kartın içinde yukarı doğru
        /// "Hesap ayarları" ve "Oturumu kapat" açılır; tekrar tıklanınca kapanır.
        /// </summary>
        private class HesapKarti : Control
        {
            public event Action HesapAyarlari, OturumuKapat, YukseklikDegisti;

            private readonly string adSoyad, rol, basHarf;
            private readonly Font adFont = new Font("Segoe UI Semibold", 10F);
            private readonly Font kucukFont = new Font("Segoe UI", 8.5F);
            private readonly Font harfFont = new Font("Segoe UI Semibold", 10F);
            private bool acik;
            private int uzerindeki = -1;   // 0: Hesap ayarları, 1: Oturumu kapat, 2: kart başı

            private const int SatirY = 40, KartBasi = 60;

            public int KartYuksekligi { get { return acik ? KartBasi + 2 * SatirY + 8 : KartBasi; } }

            public HesapKarti(string adSoyad, string rol)
            {
                this.adSoyad = adSoyad;
                this.rol = rol;
                basHarf = Avatar.BasHarfler(adSoyad);
                Height = KartBasi;
                Cursor = Cursors.Hand;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) { adFont.Dispose(); kucukFont.Dispose(); harfFont.Dispose(); }
                base.Dispose(disposing);
            }

            private int Bolge(Point p)
            {
                if (!acik) return 2;
                if (p.Y < 4 + SatirY) return 0;
                if (p.Y < 4 + 2 * SatirY) return 1;
                return 2;
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                int b = Bolge(e.Location);
                if (b != uzerindeki) { uzerindeki = b; Invalidate(); }
                base.OnMouseMove(e);
            }

            protected override void OnMouseLeave(EventArgs e) { uzerindeki = -1; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                int b = Bolge(e.Location);
                if (b == 0) { Kapat(); if (HesapAyarlari != null) HesapAyarlari(); }
                else if (b == 1) { if (OturumuKapat != null) OturumuKapat(); }
                else { acik = !acik; if (YukseklikDegisti != null) YukseklikDegisti(); Invalidate(); }
            }

            private void Kapat()
            {
                if (!acik) return;
                acik = false;
                if (YukseklikDegisti != null) YukseklikDegisti();
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Tema.MenuZemini);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                Color kart = ColorTranslator.FromHtml(acik ? "#17664F" : "#0B4F3C");
                Color cerceve = ColorTranslator.FromHtml(acik ? "#2A7A61" : "#1D6852");
                using (var yol = Tema.YuvarlakYol(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 12f))
                {
                    using (SolidBrush b = new SolidBrush(kart)) g.FillPath(b, yol);
                    using (Pen p = new Pen(cerceve)) g.DrawPath(p, yol);
                }

                int y = 0;
                if (acik)
                {
                    string[] yazilar = { "Hesap ayarları", "Oturumu kapat" };
                    char[] ikonlar = { Tema.Ikon.Ayar, Tema.Ikon.GirisKapisi };
                    for (int i = 0; i < 2; i++)
                    {
                        Rectangle r = new Rectangle(6, 4 + i * SatirY, Width - 12, SatirY - 2);
                        if (uzerindeki == i)
                            using (var yol = Tema.YuvarlakYol(r, 8f))
                            using (SolidBrush b = new SolidBrush(ColorTranslator.FromHtml("#1D7359"))) g.FillPath(b, yol);
                        Color renk = i == 1 ? ColorTranslator.FromHtml("#FFB4A9") : ColorTranslator.FromHtml("#E3F2EC");
                        using (Bitmap ik = Tema.IkonResmi(ikonlar[i], renk, 17)) g.DrawImage(ik, r.X + 10, r.Y + (r.Height - 17) / 2);
                        TextRenderer.DrawText(g, yazilar[i], Font, new Rectangle(r.X + 38, r.Y, r.Width - 40, r.Height), renk,
                            TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
                    }
                    y = 4 + 2 * SatirY + 4;
                    using (Pen p = new Pen(cerceve)) g.DrawLine(p, 1, y, Width - 2, y);
                }

                // Kart başı: avatar, ad, rol, ok
                Rectangle bas = new Rectangle(0, y, Width, KartBasi);
                if (!acik && uzerindeki == 2)
                    using (var yol = Tema.YuvarlakYol(new RectangleF(1, 1, Width - 3, Height - 3), 11f))
                    using (SolidBrush b = new SolidBrush(ColorTranslator.FromHtml("#125A45"))) g.FillPath(b, yol);
                Rectangle av = new Rectangle(10, bas.Y + (KartBasi - 38) / 2, 38, 38);
                using (SolidBrush b = new SolidBrush(ColorTranslator.FromHtml("#DDF0E8"))) g.FillEllipse(b, av);
                TextRenderer.DrawText(g, basHarf, harfFont, av, ColorTranslator.FromHtml("#0B5D46"),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, adSoyad, adFont, new Rectangle(56, bas.Y + 11, Width - 90, 20), Color.White,
                    TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, rol, kucukFont, new Rectangle(56, bas.Y + 31, Width - 90, 18), ColorTranslator.FromHtml("#9FCBB9"),
                    TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                using (Bitmap ok = Tema.IkonResmi(acik ? Tema.Ikon.Asagi : Tema.Ikon.Yukari, Color.White, 14))
                    g.DrawImage(ok, Width - 28, bas.Y + (KartBasi - 14) / 2);
            }

            protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); Invalidate(); }
        }

        /// <summary>Üst çubuktaki sarı bildirim zili (yuvarlak köşeli kare buton).</summary>
        private class ZilButonu : Control
        {
            private bool uzerinde;

            public ZilButonu()
            {
                Size = new Size(40, 40);
                Cursor = Cursors.Hand;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                AccessibleName = "Bildirimler";
            }

            protected override void OnMouseEnter(EventArgs e) { uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { uzerinde = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Tema.Yuzey);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var yol = Tema.YuvarlakYol(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 10f))
                {
                    using (SolidBrush b = new SolidBrush(ColorTranslator.FromHtml(uzerinde ? "#FFF1CC" : "#FFF8E6"))) g.FillPath(b, yol);
                    using (Pen p = new Pen(ColorTranslator.FromHtml("#F2DDA4"))) g.DrawPath(p, yol);
                }
                using (Bitmap ik = Tema.IkonResmi(Tema.Ikon.Zil, Tema.Sari, 20))
                    g.DrawImage(ik, (Width - 20) / 2, (Height - 20) / 2);
            }
        }
    }
}
