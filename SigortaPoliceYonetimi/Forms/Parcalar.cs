using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Yeni görünümün (0.9) küçük ortak parçaları: yuvarlak köşeli beyaz kart, hap şeklinde rozet ve
    /// renkli zeminli ikon kutusu. Hepsi kendi çizimimizdir; çift tamponlama açıktır (titreme olmaz).
    /// </summary>
    public class KartPanel : Panel
    {
        /// <summary>Kartın çerçeve rengi; boşsa temanın kenarlık rengi.</summary>
        public Color Cerceve { get; set; }

        public KartPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Tema.Yuzey;
            Tag = Tema.TemaDisi;   // içindekiler tek tek boyanır
        }

        /// <summary>Yuvarlak çerçevesi kart tarafından çizilen giriş kutuları (yazı, sayı, liste, tarih).</summary>
        private readonly List<Control> kutular = new List<Control>();

        /// <summary>Giriş kutusunun kendi kenarlığına göre çerçevenin kutudan taşma payı (yatay, dikey).</summary>
        public const int KutuPayX = 9, KutuPayY = 6;

        /// <summary>Tek satırlı kutuların çerçeve yüksekliği: kutu türü ne olursa olsun çerçeveler aynı boyda, kutu ortada.</summary>
        public const int KutuYuksekligi = 34;

        /// <summary>
        /// Giriş kutusunu yuvarlak çerçeveli yapar: kutunun kendi köşeli kenarlığı kaldırılır (tarih seçicide
        /// kırpılır), çerçeveyi kart çizer (8 px köşe, odakta yeşil, salt okunur/pasifte gri zemin).
        /// Kutunun adı, yeri, olayları değişmez; çerçeve kutunun çevresine <see cref="KutuPayX"/>/<see cref="KutuPayY"/> kadar taşar,
        /// bu yüzden yerleşimde kutular arasında bu kadar boşluk bırakılmalıdır.
        /// </summary>
        public void KutuEkle(Control kutu)
        {
            if (kutu == null || kutular.Contains(kutu)) return;
            kutular.Add(kutu);
            if (kutu is TextBox) ((TextBox)kutu).BorderStyle = BorderStyle.None;
            else if (kutu is NumericUpDown) ((NumericUpDown)kutu).BorderStyle = BorderStyle.None;
            else if (kutu is ListBox) ((ListBox)kutu).BorderStyle = BorderStyle.None;
            if (kutu is DateTimePicker || kutu is NumericUpDown || kutu is ComboBox) { kutu.SizeChanged += KenarKirp; KenarKirp(kutu, EventArgs.Empty); }

            EventHandler yenile = (s, e) => Invalidate();
            kutu.GotFocus += yenile; kutu.LostFocus += yenile;
            kutu.Enter += yenile; kutu.Leave += yenile;
            kutu.VisibleChanged += yenile; kutu.EnabledChanged += yenile;
            kutu.LocationChanged += yenile; kutu.SizeChanged += yenile;
            kutu.BackColorChanged += yenile;
            Invalidate();
        }

        /// <summary>
        /// Kenarlığı tam kapatılamayan kutular (tarih seçici 2 px; sayı kutusu ve pasif açılır liste 1 px)
        /// kenarlıklarından bölgeyle (Region) kırpılır; çerçeveyi kart çizer.
        /// </summary>
        private static void KenarKirp(object sender, EventArgs e)
        {
            Control c = (Control)sender;
            int p = c is DateTimePicker ? 2 : 1;
            Region eski = c.Region;
            c.Region = new Region(new Rectangle(p, p, Math.Max(1, c.Width - 2 * p), Math.Max(1, c.Height - 2 * p)));
            if (eski != null) eski.Dispose();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Tema.SayfaZemini);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float olcek = DeviceDpi / 96f;
            using (GraphicsPath yol = Tema.YuvarlakYol(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 14f * olcek))
            {
                using (SolidBrush b = new SolidBrush(Tema.Yuzey)) g.FillPath(b, yol);
                using (Pen p = new Pen(Cerceve.IsEmpty ? Tema.Kenarlik : Cerceve)) g.DrawPath(p, yol);
            }

            foreach (Control k in kutular)
            {
                if (!k.Visible || k.Parent != this) continue;
                bool odak = k.ContainsFocus;
                bool soluk = !k.Enabled || KutuSaltOkunur(k);
                int cerceveBoyu = Math.Max(k.Height + 2 * KutuPayY, KutuYuksekligi);
                float ust = k.Top + k.Height / 2f - cerceveBoyu / 2f;
                RectangleF r = new RectangleF(k.Left - KutuPayX + 0.5f, ust + 0.5f, k.Width + 2 * KutuPayX - 1f, cerceveBoyu - 1f);
                using (GraphicsPath yol = Tema.YuvarlakYol(r, 8f * olcek))
                {
                    using (SolidBrush b = new SolidBrush(soluk ? Tema.SatirZemini : k.BackColor)) g.FillPath(b, yol);
                    using (Pen p = new Pen(odak ? Tema.Ana : Tema.KutuKenari, odak ? 1.5f : 1f)) g.DrawPath(p, yol);
                }
            }
        }

        private static bool KutuSaltOkunur(Control k)
        {
            TextBoxBase t = k as TextBoxBase;
            if (t != null) return t.ReadOnly;
            NumericUpDown n = k as NumericUpDown;
            return n != null && n.ReadOnly;
        }
    }

    /// <summary>Hap şeklinde durum rozeti (ör. "Bağlı", "Bağlı değil", "Aktif").</summary>
    public class Rozet : Control
    {
        public Color Zemin { get; set; }

        public Rozet(string yazi, Color zemin, Color yaziRengi)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Font = Tema.KalinYazi;
            Ayarla(yazi, zemin, yaziRengi);
        }

        /// <summary>Yazıyı ve renkleri değiştirir, boyutu yazıya göre ayarlar.</summary>
        public void Ayarla(string yazi, Color zemin, Color yaziRengi)
        {
            Text = yazi;
            Zemin = zemin;
            ForeColor = yaziRengi;
            Size s = TextRenderer.MeasureText(yazi, Font);
            Size = new Size(s.Width + 18, s.Height + 8);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Tema.Yuzey);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath yol = Tema.YuvarlakYol(new RectangleF(0, 0, Width - 1, Height - 1), Height / 2f))
            using (SolidBrush b = new SolidBrush(Zemin))
                g.FillPath(b, yol);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>Renkli zeminli, yuvarlak köşeli kare içinde ikon (kartlardaki satır ikonları).</summary>
    public class IkonKutusu : Control
    {
        private readonly char ikon;
        private readonly Color zemin, renk;

        public IkonKutusu(char ikon, Color zemin, Color renk, int boyut)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            this.ikon = ikon;
            this.zemin = zemin;
            this.renk = renk;
            Size = new Size(boyut, boyut);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Tema.Yuzey);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath yol = Tema.YuvarlakYol(new RectangleF(0, 0, Width - 1, Height - 1), Width * 0.28f))
            using (SolidBrush b = new SolidBrush(zemin))
                g.FillPath(b, yol);
            int ib = (int)(Width * 0.5f);
            using (Bitmap bmp = Tema.IkonResmi(ikon, renk, ib))
                g.DrawImage(bmp, (Width - ib) / 2, (Height - ib) / 2);
        }
    }
}
