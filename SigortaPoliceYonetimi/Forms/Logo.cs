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
        private static readonly Color KalkanRengi = ColorTranslator.FromHtml("#1F5FAF");
        private static readonly Color KalkanKenari = ColorTranslator.FromHtml("#5B9BF0");

        /// <summary>Logoyu <paramref name="boyut"/> x <paramref name="boyut"/> piksel çizer. 40 pikselden küçükse "360" yazılmaz.</summary>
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
                    if (boyut >= 32)
                        using (Pen kenar = new Pen(KalkanKenari, Math.Max(1f, s * 0.025f))) g.DrawPath(kenar, kalkan);
                }

                // 360° halkası: sağ üstte boşluk bırakan yay + ucunda ok
                float r = s * 0.25f, cx = s * 0.5f, cy = s * 0.47f;
                float kalinlik = Math.Max(1.5f, s * (boyut >= 40 ? 0.05f : 0.08f));
                using (Pen halka = new Pen(Color.White, kalinlik) { StartCap = LineCap.Round })
                    g.DrawArc(halka, cx - r, cy - r, 2 * r, 2 * r, -40, 300);

                double bitis = (-40 + 300) * Math.PI / 180.0;             // yayın bittiği açı
                PointF uc = new PointF(cx + r * (float)Math.Cos(bitis), cy + r * (float)Math.Sin(bitis));
                float ok = kalinlik * 1.6f;
                PointF[] okUcu =
                {
                    new PointF(uc.X + ok * 1.3f, uc.Y),                  // saat yönünde ilerleyen uç
                    new PointF(uc.X - ok * 0.4f, uc.Y - ok),
                    new PointF(uc.X - ok * 0.4f, uc.Y + ok)
                };
                using (SolidBrush beyaz = new SolidBrush(Color.White)) g.FillPolygon(beyaz, okUcu);

                // "360" yazısı (büyük boyutlarda)
                if (boyut >= 40)
                {
                    using (Font f = new Font("Segoe UI", s * 0.15f, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (SolidBrush beyaz = new SolidBrush(Color.White))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                        g.DrawString("360", f, beyaz, new RectangleF(0, cy - s * 0.12f, s, s * 0.25f), sf);
                }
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
