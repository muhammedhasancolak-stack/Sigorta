using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Sigorta360 logosu: kalkan (güvence) + etrafında dönen halka (360°). Resim dosyası yerine kodla çizilir,
    /// böylece her boyutta net görünür. Uygulama ikonu (Sigorta360.ico) da bu çizimden üretildi.
    /// Renkler ve şekil geçicidir (docs/DESIGN.md).
    /// </summary>
    public static class Logo
    {
        private static readonly Color KalkanRengi = ColorTranslator.FromHtml("#1FA37A");
        private static readonly Color KalkanKenari = ColorTranslator.FromHtml("#43B794");

        /// <summary>Logoyu <paramref name="boyut"/> x <paramref name="boyut"/> piksel çizer (0.9: yeşil kalkan, içinde dönen ok).</summary>
        public static Bitmap Ciz(int boyut)
        {
            Bitmap bmp = new Bitmap(boyut, boyut);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Transparent);
                float s = boyut;

                // Kalkan
                using (GraphicsPath kalkan = KalkanYolu(s))
                {
                    using (SolidBrush dolgu = new SolidBrush(KalkanRengi)) g.FillPath(dolgu, kalkan);
                    if (boyut >= 64)
                        using (Pen kenar = new Pen(KalkanKenari, Math.Max(1f, s * 0.025f))) g.DrawPath(kenar, kalkan);
                }

                // 360° halkası (0.9 maketi): sağ üstten başlayıp saat yönünde 300° dönen yay, tepede sağa bakan dolu ok
                float r = s * 0.15f, cx = s * 0.5f, cy = s * 0.479f;
                float kalinlik = Math.Max(1.5f, s * 0.062f);
                using (Pen halka = new Pen(Color.White, kalinlik) { StartCap = LineCap.Round, EndCap = LineCap.Flat })
                    g.DrawArc(halka, cx - r, cy - r, 2 * r, 2 * r, -30, 300);

                PointF uc = new PointF(cx, cy - r);                       // yayın bittiği nokta (tepe)
                float boy = s * 0.088f, yari = s * 0.067f;
                PointF[] okUcu =
                {
                    new PointF(uc.X + boy, uc.Y),                          // saat yönünde ilerleyen uç
                    new PointF(uc.X - s * 0.004f, uc.Y - yari),
                    new PointF(uc.X - s * 0.004f, uc.Y + yari)
                };
                using (SolidBrush beyaz = new SolidBrush(Color.White)) g.FillPolygon(beyaz, okUcu);
            }
            return bmp;
        }

        /// <summary>Kalkan şekli: düz üst kenar, aşağıda sivrilen yanlar.</summary>
        private static GraphicsPath KalkanYolu(float s)
        {
            GraphicsPath p = new GraphicsPath();
            p.AddLine(s * 0.50f, s * 0.04f, s * 0.89f, s * 0.16f);
            p.AddLine(s * 0.89f, s * 0.16f, s * 0.89f, s * 0.47f);
            p.AddBezier(s * 0.89f, s * 0.47f, s * 0.89f, s * 0.74f, s * 0.70f, s * 0.88f, s * 0.50f, s * 0.97f);
            p.AddBezier(s * 0.50f, s * 0.97f, s * 0.30f, s * 0.88f, s * 0.11f, s * 0.74f, s * 0.11f, s * 0.47f);
            p.AddLine(s * 0.11f, s * 0.47f, s * 0.11f, s * 0.16f);
            p.CloseFigure();
            return p;
        }
    }
}
