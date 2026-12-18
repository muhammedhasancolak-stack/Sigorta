using System;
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
