using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Sol alttaki hesap kartı (Öneri A): baş harf avatarı, ad, rol ve ok. Tıklanınca kartın ÜSTÜNDE ayrı beyaz
    /// bir panel açılır: "Hesap ayarları" ve çizgiyle ayrılmış kırmızı "Oturumu kapat".
    /// Panel bir <see cref="ToolStripDropDown"/> içinde durduğu için menünün içinde kırpılmaz, başka kontrollerin
    /// arkasında kalmaz; dışarı tıklanınca, Esc'ye basılınca ya da pencere pasifleşince kendiliğinden kapanır.
    /// Kartın yüksekliği sabittir (panel kartın dışında açılır).
    /// </summary>
    internal class HesapKarti : Control
    {
        /// <summary>"Hesap ayarları" satırına tıklanınca.</summary>
        public event Action HesapAyarlari;
        /// <summary>"Oturumu kapat" satırına tıklanınca.</summary>
        public event Action OturumuKapat;
        /// <summary>↑ (false) ya da ↓ (true) tuşuna basılınca (sol menüde gezinme).</summary>
        public event Action<bool> Gez;
#pragma warning disable 0067   // panel kartın dışında açıldığından yükseklik artık değişmiyor; olay API uyumu için duruyor
        /// <summary>Kart yüksekliği değişince (şu an tetiklenmez; kart yüksekliği sabit).</summary>
        public event Action YukseklikDegisti;
#pragma warning restore 0067

        private const int KartBasi = 60;       // kart yüksekliği
        private const int PanelBoslugu = 8;    // panel ile kart arası

        private readonly string adSoyad, rol, basHarf;
        private readonly Font adFont = new Font("Segoe UI Semibold", 10F);
        private readonly Font kucukFont = new Font("Segoe UI", 8.5F);
        private readonly Font harfFont = new Font("Segoe UI Semibold", 10F);

        private readonly ToolStripDropDown acilir;
        private readonly HesapMenuPaneli panel;
        private bool menuAcik, uzerinde;
        /// <summary>Menü açıkken karta tıklanınca menü fare basılır basılmaz kapanır; ardından gelen tıklama yeniden açmasın.</summary>
        private bool kartaTiklayincaKapandi;
        /// <summary>Menü klavyeyle açıldı: ilk satır seçili gelir, kapanınca odak karta döner.</summary>
        private bool klavyeyleAcildi;

        /// <summary>Kartın yüksekliği (sabit).</summary>
        public int KartYuksekligi { get { return KartBasi; } }

        public HesapKarti(string adSoyad, string rol)
        {
            this.adSoyad = adSoyad ?? "";
            this.rol = rol ?? "";
            basHarf = Avatar.BasHarfler(this.adSoyad);
            Height = KartBasi;
            Cursor = Cursors.Hand;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            AccessibleName = "Hesap menüsü";
            AccessibleRole = AccessibleRole.ButtonMenu;

            panel = new HesapMenuPaneli();
            panel.SatirSecildi += SatirSecildi;
            ToolStripControlHost kap = new ToolStripControlHost(panel)
            {
                AutoSize = false,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            acilir = new ToolStripDropDown
            {
                AutoClose = true,
                DropShadowEnabled = false,     // tasarım: gölgesiz, yalnız 1 px çerçeve
                Padding = Padding.Empty,
                Margin = Padding.Empty,
                Renderer = new SadeCizici()
            };
            acilir.Items.Add(kap);
            acilir.Opened += (s, e) => { menuAcik = true; panel.Focus(); if (klavyeyleAcildi) panel.IlkiniSec(); Invalidate(); };
            acilir.Closing += AcilirKapaniyor;
            acilir.Closed += (s, e) =>
            {
                menuAcik = false;
                panel.Sifirla();
                if (klavyeyleAcildi && e.CloseReason == ToolStripDropDownCloseReason.Keyboard) Focus();
                klavyeyleAcildi = false;
                Invalidate();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                acilir.Dispose();   // içindeki ToolStripControlHost ve paneli de serbest bırakır
                adFont.Dispose(); kucukFont.Dispose(); harfFont.Dispose();
            }
            base.Dispose(disposing);
        }

        // ---------------- Menü ----------------

        private void MenuyuAc()
        {
            kartaTiklayincaKapandi = false;
            panel.Size = new Size(Width, panel.TercihEdilenYukseklik);
            ((ToolStripControlHost)acilir.Items[0]).Size = panel.Size;
            acilir.Show(this, new Point(0, -(panel.Height + PanelBoslugu)));
        }

        private void AcilirKapaniyor(object sender, ToolStripDropDownClosingEventArgs e)
        {
            if (e.CloseReason == ToolStripDropDownCloseReason.AppClicked &&
                ClientRectangle.Contains(PointToClient(Cursor.Position)))
                kartaTiklayincaKapandi = true;
        }

        /// <summary>Paneldeki satıra tıklanınca: önce panel kapanır, sonra ilgili olay tetiklenir.</summary>
        private void SatirSecildi(int satir)
        {
            acilir.Close(ToolStripDropDownCloseReason.ItemClicked);
            if (satir == 0) { if (HesapAyarlari != null) HesapAyarlari(); }
            else if (satir == 1) { if (OturumuKapat != null) OturumuKapat(); }
        }

        // ---------------- Klavye ----------------

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override bool IsInputKey(Keys tus)
        {
            return tus == Keys.Up || tus == Keys.Down || tus == Keys.Enter || base.IsInputKey(tus);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if ((e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) && !menuAcik)
            {
                e.Handled = true;
                klavyeyleAcildi = true;
                MenuyuAc();
            }
            else if ((e.KeyCode == Keys.Up || e.KeyCode == Keys.Down) && Gez != null)
            {
                e.Handled = true;
                Gez(e.KeyCode == Keys.Down);
            }
        }

        // ---------------- Fare ----------------


        protected override void OnMouseEnter(EventArgs e) { uzerinde = true; Invalidate(); base.OnMouseEnter(e); }

        protected override void OnMouseLeave(EventArgs e)
        {
            uzerinde = false;
            kartaTiklayincaKapandi = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            bool kapattiydi = kartaTiklayincaKapandi;
            kartaTiklayincaKapandi = false;
            if (e.Button != MouseButtons.Left || kapattiydi) return;   // bu tıklama menüyü zaten kapattı
            if (menuAcik) acilir.Close(); else MenuyuAc();
        }

        protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); Invalidate(); }

        // ---------------- Çizim ----------------

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Tema.MenuZemini);
            Color zemin = menuAcik || uzerinde ? Tema.HesapKartAcik : Tema.HesapKartZemini;
            Color cerceve = menuAcik ? Tema.HesapKartAcikCerceve : Tema.HesapKartCerceve;

            GraphicsState durum = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath yol = Tema.YuvarlakYol(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 12f))
                {
                    using (SolidBrush b = new SolidBrush(zemin)) g.FillPath(b, yol);
                    using (Pen p = new Pen(cerceve)) g.DrawPath(p, yol);
                }
                if (Focused && ShowFocusCues)
                    using (GraphicsPath yol = Tema.YuvarlakYol(new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f), 11f))
                    using (Pen p = new Pen(Color.White, 2f)) g.DrawPath(p, yol);
                Rectangle av = new Rectangle(10, (Height - 38) / 2, 38, 38);
                using (SolidBrush b = new SolidBrush(Tema.HesapAvatarZemini)) g.FillEllipse(b, av);
            }
            finally
            {
                g.Restore(durum);
            }

            Rectangle avatar = new Rectangle(10, (Height - 38) / 2, 38, 38);
            TextRenderer.DrawText(g, basHarf, harfFont, avatar, Tema.HesapAvatarMetin,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            int ust = (Height - KartBasi) / 2;
            TextRenderer.DrawText(g, adSoyad, adFont, new Rectangle(58, ust + 11, Width - 92, 20), Tema.MenuMetin,
                TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, rol, kucukFont, new Rectangle(58, ust + 31, Width - 92, 18),
                menuAcik ? Tema.HesapRolMetinAcik : Tema.HesapRolMetin,
                TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            using (Bitmap ok = Tema.IkonResmi(menuAcik ? Tema.Ikon.Asagi : Tema.Ikon.Yukari, Tema.MenuMetin, 14))
                g.DrawImage(ok, Width - 28, (Height - 14) / 2);
        }

        /// <summary>Açılır kutunun kendi zeminini ve çerçevesini çizmez; köşelerde menü rengi görünür.</summary>
        private class SadeCizici : ToolStripRenderer
        {
            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                using (SolidBrush b = new SolidBrush(Tema.MenuZemini)) e.Graphics.FillRectangle(b, e.AffectedBounds);
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) { /* çerçeveyi panel çizer */ }
        }

        /// <summary>
        /// Kartın üstünde açılan beyaz panel: 1 px çerçeve, yuvarlak köşe, gölgesiz. Satırlar: "Hesap ayarları" ve
        /// ince çizgiyle ayrılmış kırmızı "Oturumu kapat". Fare ile ya da ↑/↓ + Enter ile seçilir.
        /// </summary>
        private class HesapMenuPaneli : Control
        {
            /// <summary>Seçilen satır: 0 Hesap ayarları, 1 Oturumu kapat.</summary>
            public event Action<int> SatirSecildi;

            private const int Dolgu = 6, SatirY = 42, AyiriciY = 5, IkonKutusu = 28, IkonBoyu = 16;
            private static readonly string[] Yazilar = { "Hesap ayarları", "Oturumu kapat" };
            private static readonly char[] Ikonlar = { Tema.Ikon.Ayar, Tema.Ikon.GirisKapisi };

            private readonly Font satirFont = new Font("Segoe UI Semibold", 10.5F);
            private int uzerindeki = -1;

            public int TercihEdilenYukseklik { get { return 2 * Dolgu + 2 * SatirY + AyiriciY; } }

            public HesapMenuPaneli()
            {
                Cursor = Cursors.Hand;
                DoubleBuffered = true;
                TabStop = true;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
                Size = new Size(200, TercihEdilenYukseklik);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) satirFont.Dispose();
                base.Dispose(disposing);
            }

            /// <summary>Panel kapanınca üzerinde gösterilen satırı temizler.</summary>
            public void Sifirla() { uzerindeki = -1; Invalidate(); }

            /// <summary>İlk satırı seçili gösterir (menü klavyeyle açılınca).</summary>
            public void IlkiniSec() { uzerindeki = 0; Invalidate(); }

            private Rectangle SatirAlani(int i)
            {
                int y = Dolgu + (i == 0 ? 0 : SatirY + AyiriciY);
                return new Rectangle(Dolgu, y, Width - 2 * Dolgu, SatirY);
            }

            private int Bolge(Point p)
            {
                for (int i = 0; i < 2; i++) if (SatirAlani(i).Contains(p)) return i;
                return -1;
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
                if (e.Button == MouseButtons.Left && b >= 0 && SatirSecildi != null) SatirSecildi(b);
            }

            protected override bool IsInputKey(Keys keyData)
            {
                return keyData == Keys.Up || keyData == Keys.Down || keyData == Keys.Enter || base.IsInputKey(keyData);
            }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down)
                {
                    uzerindeki = uzerindeki < 0 ? (e.KeyCode == Keys.Up ? 1 : 0) : 1 - uzerindeki;
                    Invalidate();
                    e.Handled = true;
                }
                else if ((e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) && uzerindeki >= 0)
                {
                    e.Handled = true;
                    if (SatirSecildi != null) SatirSecildi(uzerindeki);
                }
                base.OnKeyDown(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Tema.MenuZemini);   // yuvarlak köşelerin dışı menü rengiyle aynı

                GraphicsState durum = g.Save();
                try
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (GraphicsPath yol = Tema.YuvarlakYol(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 12f))
                    {
                        using (SolidBrush b = new SolidBrush(Tema.HesapMenuZemini)) g.FillPath(b, yol);
                        using (Pen p = new Pen(Tema.HesapMenuKenar)) g.DrawPath(p, yol);
                    }
                    for (int i = 0; i < 2; i++)
                    {
                        Rectangle r = SatirAlani(i);
                        bool tehlike = i == 1;
                        if (uzerindeki == i)
                            using (GraphicsPath yol = Tema.YuvarlakYol(r, 8f))
                            using (SolidBrush b = new SolidBrush(tehlike ? Tema.HesapMenuTehlikeUzerinde : Tema.HesapMenuUzerinde))
                                g.FillPath(b, yol);
                        Rectangle kutu = new Rectangle(r.X + 10, r.Y + (r.Height - IkonKutusu) / 2, IkonKutusu, IkonKutusu);
                        using (GraphicsPath yol = Tema.YuvarlakYol(kutu, 7f))
                        using (SolidBrush b = new SolidBrush(tehlike ? Tema.HataZemini : Tema.HesapMenuIkonZemini))
                            g.FillPath(b, yol);
                    }
                }
                finally
                {
                    g.Restore(durum);
                }

                // Satırlar arasındaki ince çizgi
                int cizgiY = Dolgu + SatirY + AyiriciY / 2;
                using (Pen p = new Pen(Tema.HesapMenuAyirici)) g.DrawLine(p, Dolgu + 6, cizgiY, Width - Dolgu - 7, cizgiY);

                for (int i = 0; i < 2; i++)
                {
                    Rectangle r = SatirAlani(i);
                    bool tehlike = i == 1;
                    Color ikonRengi = tehlike ? Tema.Hata : Tema.HesapMenuIkon;
                    int kutuX = r.X + 10, kutuY = r.Y + (r.Height - IkonKutusu) / 2;
                    using (Bitmap ik = Tema.IkonResmi(Ikonlar[i], ikonRengi, IkonBoyu))
                        g.DrawImage(ik, kutuX + (IkonKutusu - IkonBoyu) / 2, kutuY + (IkonKutusu - IkonBoyu) / 2);
                    int yaziX = kutuX + IkonKutusu + 12;
                    TextRenderer.DrawText(g, Yazilar[i], satirFont, new Rectangle(yaziX, r.Y, r.Right - yaziX - 6, r.Height),
                        tehlike ? Tema.Hata : Tema.Metin,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }
        }
    }
}
