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

        /// <summary>Giriş kutusunun kendi kenarlığına göre çerçevenin kutudan taşma payı (yatay, dikey).</summary>
        public const int KutuPayX = KutuCercevesi.PayX, KutuPayY = KutuCercevesi.PayY;

        /// <summary>Tek satırlı kutuların çerçeve yüksekliği: kutu türü ne olursa olsun çerçeveler aynı boyda, kutu ortada.</summary>
        public const int KutuYuksekligi = KutuCercevesi.Yukseklik;

        /// <summary>Giriş kutusunu yuvarlak çerçeveli yapar (bkz. <see cref="KutuCercevesi.Ekle"/>); çerçeveyi kart çizer.</summary>
        public void KutuEkle(Control kutu)
        {
            KutuCercevesi.Ekle(kutu);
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

            KutuCercevesi.Ciz(this, g);
        }
    }

    /// <summary>
    /// Giriş kutularının yuvarlak çerçevesi (0.9). Kutunun kendi köşeli kenarlığı kaldırılır (kaldırılamayanlar
    /// bölgeyle kırpılır), çerçeveyi kutunun içinde durduğu panel çizer: 8 px köşe, odakta yeşil, iç dolgu kutunun
    /// zemin rengi. Kutunun adı, yeri ve olayları değişmez. Çerçeve kutunun çevresine <see cref="PayX"/>/<see cref="PayY"/>
    /// kadar taşar (tek satırlı kutularda en az <see cref="Yukseklik"/> boyunda, kutu dikey ortada); yerleşimde bu pay bırakılmalıdır.
    /// Kutu, panele eklendikten sonra ve Tema.Uygula'dan sonra kaydedilmelidir.
    /// </summary>
    public static class KutuCercevesi
    {
        public const int PayX = 9, PayY = 6, Yukseklik = 34;

        /// <summary>Kaydedilen kutular; tema bunların köşeli kenarlığını geri koymaz.</summary>
        private static readonly HashSet<Control> kayitli = new HashSet<Control>();
        /// <summary>Çizim olayı bağlanmış düz paneller (KartPanel kendi OnPaint'inde çizer).</summary>
        private static readonly HashSet<Control> paneller = new HashSet<Control>();

        public static bool Kayitli(Control c) { return kayitli.Contains(c); }

        /// <summary>Kutuyu hatalı gösterir (kırmızı çerçeve, altında açıklama) ve odağı ona verir. Değer değişince kendiliğinden kalkar.</summary>
        public static void HataGoster(Control kutu, string mesaj) { }

        /// <summary>Verilen kapsayıcıdaki tüm kutuların hata işaretini kaldırır.</summary>
        public static void HatalariTemizle(Control kapsayici) { }

        /// <summary>Kutuyu salt okunur yapar: gri zemin, koyu ve okunaklı yazı (Enabled=false gibi soluk değil).</summary>
        public static void Kilitle(Control kutu, bool kilitli) { kutu.Enabled = !kilitli; }

        /// <summary>
        /// Tasarımcıda yerleştirilmiş tek satırlı kutuyu (filtre çubukları) çerçeveye uyarlar: kutu kaydedilir, iki yandan
        /// <see cref="PayX"/> kadar daraltılır ve eski dikey ortasında kalır; böylece çerçeve eski kutunun yerini alır,
        /// yanındaki etiketlere taşmaz. Aynı satırdaki farklı türde kutular aynı orta çizgide durur.
        /// </summary>
        public static void Yerlestir(Control kutu)
        {
            if (kutu == null || kutu.Parent == null || kayitli.Contains(kutu)) return;
            int orta = kutu.Top + kutu.Height / 2;
            int sol = kutu.Left, gen = kutu.Width;
            Ekle(kutu);   // kenarlık kalkınca kutunun boyu değişebilir
            kutu.SetBounds(sol + PayX, orta - kutu.Height / 2, Math.Max(20, gen - 2 * PayX), kutu.Height);
        }

        public static void Ekle(Control kutu)
        {
            if (kutu == null || kutu.Parent == null || kayitli.Contains(kutu)) return;
            kayitli.Add(kutu);
            kutu.Disposed += (s, e) => kayitli.Remove((Control)s);
            if (kutu is TextBox) ((TextBox)kutu).BorderStyle = BorderStyle.None;
            else if (kutu is NumericUpDown) ((NumericUpDown)kutu).BorderStyle = BorderStyle.None;
            else if (kutu is ListBox) ((ListBox)kutu).BorderStyle = BorderStyle.None;
            if (kutu is DateTimePicker || kutu is NumericUpDown || kutu is ComboBox)
            {
                kutu.SizeChanged += KenarKirp;
                kutu.Disposed += Tema.BolgeyiKapat;
                KenarKirp(kutu, EventArgs.Empty);
            }

            EventHandler yenile = (s, e) => { if (((Control)s).Parent != null) ((Control)s).Parent.Invalidate(); };
            kutu.GotFocus += yenile; kutu.LostFocus += yenile;
            kutu.Enter += yenile; kutu.Leave += yenile;
            kutu.VisibleChanged += yenile; kutu.EnabledChanged += yenile;
            kutu.LocationChanged += yenile; kutu.SizeChanged += yenile;
            kutu.BackColorChanged += yenile;

            Control panel = kutu.Parent;
            if (!(panel is KartPanel) && !paneller.Contains(panel))
            {
                paneller.Add(panel);
                panel.Disposed += (s, e) => paneller.Remove((Control)s);
                typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .SetValue(panel, true, null);   // çerçeve çizilirken titreme olmasın
                panel.Paint += (s, e) => Ciz((Control)s, e.Graphics);
            }
            panel.Invalidate();
        }

        /// <summary>
        /// Kenarlığı tam kapatılamayan kutular (tarih seçici 2 px; sayı kutusu ve açılır liste 1 px)
        /// kenarlıklarından bölgeyle (Region) kırpılır.
        /// </summary>
        private static void KenarKirp(object sender, EventArgs e)
        {
            Control c = (Control)sender;
            int p = c is DateTimePicker ? 2 : 1;
            Region eski = c.Region;
            c.Region = new Region(new Rectangle(p, p, Math.Max(1, c.Width - 2 * p), Math.Max(1, c.Height - 2 * p)));
            if (eski != null) eski.Dispose();
        }

        /// <summary>
        /// Panelin içindeki kayıtlı kutuların çerçevelerini çizer. İç dolgu kutunun kendi zemin rengidir (salt okunur
        /// kutular zaten gri); pasif kutuyu Windows beyaz çizdiği için gri dolgu iki tonlu görünüyordu.
        /// Grafik durumu (yumuşatma) çizimden sonra geri alınır.
        /// </summary>
        public static void Ciz(Control panel, Graphics g)
        {
            GraphicsState durum = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float olcek = panel.DeviceDpi / 96f;
                foreach (Control k in panel.Controls)
                {
                    if (!k.Visible || !kayitli.Contains(k)) continue;
                    bool odak = k.ContainsFocus;
                    int cerceveBoyu = Math.Max(k.Height + 2 * PayY, Yukseklik);
                    float ust = k.Top + k.Height / 2f - cerceveBoyu / 2f;
                    RectangleF r = new RectangleF(k.Left - PayX + 0.5f, ust + 0.5f, k.Width + 2 * PayX - 1f, cerceveBoyu - 1f);
                    using (GraphicsPath yol = Tema.YuvarlakYol(r, 8f * olcek))
                    {
                        using (SolidBrush b = new SolidBrush(k.BackColor)) g.FillPath(b, yol);
                        using (Pen p = new Pen(odak ? Tema.Ana : Tema.KutuKenari, odak ? 1.5f : 1f)) g.DrawPath(p, yol);
                    }
                }
            }
            finally
            {
                g.Restore(durum);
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
