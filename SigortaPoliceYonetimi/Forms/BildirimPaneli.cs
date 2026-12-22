using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Zile tıklayınca açılan son bildirimler paneli (onaylı maket: ZBildirim). Veritabanına kendisi gitmez;
    /// gösterilecekleri <see cref="Goster"/> ile alır. ↑/↓ + Enter ile bildirim seçilir, Tab ile alttaki bağlantılara geçilir.
    /// </summary>
    public class BildirimPaneli : Control
    {
        /// <summary>Bir bildirime tıklanınca (ya da Enter).</summary>
        public event Action<Bildirim> Secildi;
        public event Action TumunuGor, TumunuOkunduSay;

        private const int BaslikY = 48, AltY = 46, BosY = 96;
        private readonly BildirimListesi liste;
        private readonly LinkLabel lnkGor, lnkOkundu;
        private readonly Font baslikFont = new Font("Segoe UI Semibold", 11.25F);
        private readonly Font baglantiFont = new Font("Segoe UI Semibold", 9.75F);

        public BildirimPaneli()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Tema.Yuzey;
            AccessibleName = "Bildirimler";
            Width = 380;

            liste = new BildirimListesi(false) { Location = new Point(1, BaslikY), Width = Width - 2, TabIndex = 0 };
            liste.Secildi += b => { if (Secildi != null) Secildi(b); };
            lnkGor = Baglanti("Tümünü gör");
            lnkGor.LinkClicked += (o, e) => { if (TumunuGor != null) TumunuGor(); };
            lnkOkundu = Baglanti("Tümünü okundu say");
            lnkOkundu.LinkClicked += (o, e) => { if (TumunuOkunduSay != null) TumunuOkunduSay(); };
            Controls.AddRange(new Control[] { liste, lnkGor, lnkOkundu });
            Goster(new List<Bildirim>(), 0);
        }

        private LinkLabel Baglanti(string yazi)
        {
            return new LinkLabel
            {
                Text = yazi, AutoSize = true, Font = baglantiFont, BackColor = Tema.Yuzey,
                LinkColor = Tema.HesapMenuIkon, ActiveLinkColor = Tema.HesapMenuIkon, LinkBehavior = LinkBehavior.HoverUnderline
            };
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) { baslikFont.Dispose(); baglantiFont.Dispose(); }
        }

        /// <summary>Paneli verilen bildirimlerle doldurur; yüksekliği içeriğe göre değişir.</summary>
        public void Goster(IList<Bildirim> bildirimler, int okunmamis)
        {
            // "Tümünü okundu say" gizlenirken odak boşa düşmesin
            if (okunmamis == 0 && lnkOkundu.Focused) lnkGor.Focus();
            liste.Doldur(bildirimler);
            liste.Visible = bildirimler.Count > 0;
            liste.Height = bildirimler.Sum(b => liste.Yukseklik(b));
            lnkOkundu.Visible = okunmamis > 0;
            Height = BaslikY + (bildirimler.Count > 0 ? liste.Height : BosY) + AltY;
            int y = Height - AltY + (AltY - lnkGor.Height) / 2;
            lnkGor.Location = new Point(14, y);
            lnkOkundu.Location = new Point(Width - 14 - lnkOkundu.Width, y);
            Invalidate();
        }

        /// <summary>Panel açılınca odağı listeye verir; klavyeyle açıldıysa ilk bildirim seçili gelir.</summary>
        public void Odaklan(bool klavyeyle)
        {
            if (liste.Items.Count == 0) { lnkGor.Focus(); return; }
            liste.SelectedIndex = klavyeyle ? 0 : -1;
            liste.Focus();
        }

        /// <summary>Tab panelin içinde döner; Esc paneli taşıyan açılır kutuya kalır.</summary>
        protected override bool ProcessDialogKey(Keys tus)
        {
            if ((tus & Keys.KeyCode) == Keys.Tab && (tus & (Keys.Control | Keys.Alt)) == 0)
            {
                List<Control> sira = new Control[] { liste, lnkGor, lnkOkundu }.Where(c => c.CanFocus).ToList();
                if (sira.Count == 0) return true;
                int yon = (tus & Keys.Shift) != 0 ? -1 : 1, simdi = sira.FindIndex(c => c.Focused);
                sira[simdi < 0 ? 0 : (simdi + yon + sira.Count) % sira.Count].Focus();
                return true;
            }
            return base.ProcessDialogKey(tus);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Tema.Yuzey);
            TextRenderer.DrawText(g, "Bildirimler", baslikFont, new Rectangle(14, 0, Width - 28, BaslikY - 1), Tema.Metin,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            using (Pen p = new Pen(Tema.Kenarlik))
            {
                g.DrawLine(p, 0, BaslikY - 1, Width, BaslikY - 1);
                if (liste.Items.Count == 0)
                {
                    TextRenderer.DrawText(g, "Yeni bildirim yok", Tema.Yazi, new Rectangle(0, BaslikY, Width, BosY), Tema.IkincilMetin,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    g.DrawLine(p, 0, BaslikY + BosY, Width, BaslikY + BosY);
                }
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath yol = Tema.YuvarlakYol(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Yaricap))
                    g.DrawPath(p, yol);
            }
        }

        /// <summary>Panelin köşe yarıçapı.</summary>
        internal const float Yaricap = 14f;
    }

    /// <summary>
    /// Bildirim satırlarını çizen liste (zil paneli ve Tüm bildirimler penceresi ortak kullanır): renkli ikon, kalın başlık,
    /// açıklama, göreli zaman; okunmamışta açık sarı zemin ve kırmızı nokta.
    /// </summary>
    internal class BildirimListesi : ListBox
    {
        /// <summary>Tek satırlık açıklamayla bir bildirimin yüksekliği.</summary>
        public const int SatirY = 81;
        private const int Sol = 14, IkonKutusu = 36, YaziSol = Sol + IkonKutusu + 12, SagBosluk = 34;

        public event Action<Bildirim> Secildi;

        /// <summary>Zamanın yanına yazılacak ek (ör. " · Hasarlar'a git"); null ise yazılmaz.</summary>
        public Func<Bildirim, string> ZamanEki;

        private readonly bool kaydirmali;
        private readonly Font baslikFont = new Font("Segoe UI Semibold", 10.5F);
        private readonly Font metinFont = new Font("Segoe UI", 9.75F);
        private readonly Font zamanFont = new Font("Segoe UI", 9F);
        private int uzerindeki = -1;

        /// <param name="kaydirmali">true: sağda kaydırma çubuğuna yer bırakılır.</param>
        public BildirimListesi(bool kaydirmali)
        {
            this.kaydirmali = kaydirmali;
            Tag = Tema.TemaDisi;
            BorderStyle = BorderStyle.None;
            IntegralHeight = false;
            DrawMode = DrawMode.OwnerDrawVariable;   // uzun açıklama alt satıra iner
            ItemHeight = SatirY;
            BackColor = Tema.Yuzey;
            ForeColor = Tema.Metin;
            Cursor = Cursors.Hand;
            AccessibleName = "Bildirim listesi";
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) { baslikFont.Dispose(); metinFont.Dispose(); zamanFont.Dispose(); }
        }

        /// <summary>Listeyi yeniler; seçili bildirim hâlâ listedeyse seçili kalır.</summary>
        public void Doldur(IEnumerable<Bildirim> bildirimler)
        {
            Bildirim secili = SelectedItem as Bildirim;
            int ust = TopIndex;
            BeginUpdate();
            Items.Clear();
            uzerindeki = -1;
            foreach (Bildirim b in bildirimler) Items.Add(b);
            if (secili != null)
                SelectedIndex = Items.Cast<Bildirim>().ToList().FindIndex(b => b.BildirimId == secili.BildirimId);
            if (ust > 0 && ust < Items.Count) TopIndex = ust;
            EndUpdate();
        }

        private int MetinGenisligi { get { return Width - (kaydirmali ? SystemInformation.VerticalScrollBarWidth : 0) - YaziSol - SagBosluk; } }

        protected override void OnMeasureItem(MeasureItemEventArgs e)
        {
            base.OnMeasureItem(e);
            if (e.Index < 0 || e.Index >= Items.Count) return;
            e.ItemHeight = Yukseklik((Bildirim)Items[e.Index]);
        }

        /// <summary>Bildirimin satır yüksekliği (açıklama kaç satıra iniyorsa).</summary>
        public int Yukseklik(Bildirim b)
        {
            int y = TextRenderer.MeasureText(b.Metin, metinFont, new Size(MetinGenisligi, 1000), Sarma).Height;
            return Math.Min(250, SatirY - 18 + Math.Max(18, y));   // Windows'un sınırı 255
        }

        private const TextFormatFlags Sarma = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
        private const TextFormatFlags TekSatir = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

        // ---------------- Seçme ----------------

        private void Sec(int i)
        {
            if (i >= 0 && i < Items.Count && Secildi != null) Secildi((Bildirim)Items[i]);
        }

        private int Satir(Point p)
        {
            int i = Items.Count == 0 ? -1 : IndexFromPoint(p);
            return i >= 0 && i < Items.Count && GetItemRectangle(i).Contains(p) ? i : -1;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Left) Sec(Satir(e.Location));
        }

        protected override bool IsInputKey(Keys tus) { return tus == Keys.Enter || base.IsInputKey(tus); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                e.Handled = e.SuppressKeyPress = true;
                Sec(SelectedIndex);
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); Uzerinde(Satir(e.Location)); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Uzerinde(-1); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        private void Uzerinde(int i)
        {
            if (i == uzerindeki) return;
            int eski = uzerindeki;
            uzerindeki = i;
            if (eski >= 0 && eski < Items.Count) Invalidate(GetItemRectangle(eski));
            if (i >= 0) Invalidate(GetItemRectangle(i));
        }

        // ---------------- Çizim ----------------

        private static Color Renk(string acik, string koyu) { return ColorTranslator.FromHtml(Tema.Koyu ? koyu : acik); }
        /// <summary>Okunmamış sayısı ve noktası.</summary>
        internal static Color Kirmizi { get { return ColorTranslator.FromHtml("#D92D20"); } }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count || e.Bounds.Width <= 0 || e.Bounds.Height <= 0) return;
            // Titremesin diye satır önce belleğe çizilir
            using (Bitmap resim = new Bitmap(e.Bounds.Width, e.Bounds.Height))
            {
                using (Graphics g = Graphics.FromImage(resim))
                    SatirCiz(g, (Bildirim)Items[e.Index], resim.Size, e.Index == uzerindeki, Focused && e.Index == SelectedIndex);
                e.Graphics.DrawImageUnscaled(resim, e.Bounds.Location);
            }
        }

        private void SatirCiz(Graphics g, Bildirim b, Size boy, bool uzerinde, bool odakta)
        {
            Color zemin = b.Okundu ? (uzerinde ? Tema.SatirZemini : Tema.Yuzey)
                                   : uzerinde ? Renk("#FFF5DC", "#352F1E") : Renk("#FFFBF0", "#2A2619");
            g.Clear(zemin);
            using (Pen p = new Pen(Renk("#EDF1EF", "#2B3850"))) g.DrawLine(p, 0, boy.Height - 1, boy.Width, boy.Height - 1);

            char ikon; Color ikonZemini, ikonRengi;
            IkonSec(b, out ikon, out ikonZemini, out ikonRengi);
            Rectangle kutu = new Rectangle(Sol, 12, IkonKutusu, IkonKutusu);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath yol = Tema.YuvarlakYol(kutu, 10f))
            using (SolidBrush f = new SolidBrush(ikonZemini)) g.FillPath(f, yol);
            using (Bitmap ik = Tema.IkonResmi(ikon, ikonRengi, 22)) g.DrawImage(ik, kutu.X + 7, kutu.Y + 7, 22, 22);
            if (!b.Okundu)
                using (SolidBrush f = new SolidBrush(Kirmizi)) g.FillEllipse(f, boy.Width - 22, 18, 8, 8);
            if (odakta)
                using (GraphicsPath yol = Tema.YuvarlakYol(new RectangleF(2.5f, 2.5f, boy.Width - 6f, boy.Height - 7f), 8f))
                using (Pen p = new Pen(Tema.Ana, 2f)) g.DrawPath(p, yol);
            g.SmoothingMode = SmoothingMode.None;

            int w = MetinGenisligi;
            TextRenderer.DrawText(g, b.Baslik, baslikFont, new Rectangle(YaziSol, 10, w, 21), Tema.Metin, zemin, TekSatir);
            TextRenderer.DrawText(g, b.Metin, metinFont, new Rectangle(YaziSol, 32, w, boy.Height - SatirY + 18), Tema.IkincilMetin, zemin, Sarma);
            string zaman = Bildirim.GoreliZaman(b.Tarih, DateTime.Now) + (ZamanEki == null ? "" : ZamanEki(b));
            TextRenderer.DrawText(g, zaman, zamanFont, new Rectangle(YaziSol, boy.Height - 29, w, 18), Renk("#66756F", "#8796B0"), zemin, TekSatir);
        }

        private static void IkonSec(Bildirim b, out char ikon, out Color zemin, out Color renk)
        {
            zemin = Tema.HataZemini; renk = Tema.Hata;   // kırmızı: ret, poliçe bitişi, gecikme
            switch (b.Tur)
            {
                case "YeniHasar":
                    ikon = Tema.Ikon.Uyari; zemin = Renk("#FFF4D6", "#3A2C12"); renk = Tema.Sari; break;
                case "HasarKarar":
                    bool ret = b.Baslik.IndexOf("redd", StringComparison.OrdinalIgnoreCase) >= 0;
                    ikon = ret ? Tema.Ikon.Vazgec : Tema.Ikon.Onayla;
                    if (!ret) { zemin = Tema.BasariZemini; renk = Tema.Basari; }
                    break;
                case "PoliceBitis": ikon = Tema.Ikon.Takvim; break;
                case "Odeme": ikon = Tema.Ikon.Kart; break;
                default: ikon = Tema.Ikon.Kilit; zemin = Tema.HesapMenuIkonZemini; renk = Tema.HesapMenuIkon; break;
            }
        }
    }
}
