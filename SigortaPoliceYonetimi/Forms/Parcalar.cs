using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Elle yerleştirilen, kayan sayfaların ortak düzeltmesi.</summary>
    internal static class KaydirmaDuzeni
    {
        /// <summary>
        /// Pencere küçülünce Windows, sayfa artık sığdığı halde yatay kaydırma çubuğunu bırakabiliyor. İçerik sığıyorsa
        /// kaydırma kapatılıp açılır, çubuk kalkar.
        /// </summary>
        public static void YatayiTemizle(ScrollableControl sayfa, int gerekliGenislik)
        {
            if (!sayfa.AutoScroll || !sayfa.HorizontalScroll.Visible || gerekliGenislik > sayfa.ClientSize.Width) return;
            sayfa.AutoScroll = false;   // kapalıyken gelen yeniden yerleşim çağrısı yukarıda döner
            sayfa.AutoScroll = true;
        }
    }

    /// <summary>
    /// Yeni görünümün (0.9) küçük ortak parçaları: yuvarlak köşeli beyaz kart, hap şeklinde rozet ve
    /// renkli zeminli ikon kutusu. Hepsi kendi çizimimizdir; çift tamponlama açıktır (titreme olmaz).
    /// </summary>
    public class KartPanel : Panel
    {
        /// <summary>Kartın çerçeve rengi; boşsa temanın kenarlık rengi.</summary>
        public Color Cerceve { get; set; }

        /// <summary>Kartın zemin rengi (uyarı kutuları için); boşsa beyaz.</summary>
        public Color Dolgu { get; set; }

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
                using (SolidBrush b = new SolidBrush(Dolgu.IsEmpty ? Tema.Yuzey : Dolgu)) g.FillPath(b, yol);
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

        // ---------------- Hata gösterme ----------------

        /// <summary>Hatalı kutular ve açıklamaları (açıklama boşsa yalnız çerçeve çizilir).</summary>
        private static readonly Dictionary<Control, string> hatalar = new Dictionary<Control, string>();
        /// <summary>Açıklama kutunun altına sığmadığında kullanılan ipucu.</summary>
        private static readonly ToolTip hataIpucu = new ToolTip { ShowAlways = true };
        private static readonly Font hataYazisi = new Font("Segoe UI", 9F);
        private static int sonHataAni;

        /// <summary>Kutuyu hatalı gösterir (kırmızı çerçeve, altında açıklama) ve odağı ona verir. Değer değişince kendiliğinden kalkar.</summary>
        public static void HataGoster(Control kutu, string mesaj)
        {
            if (kutu == null || kutu.IsDisposed) return;
            HataKaldir(kutu);
            if (string.IsNullOrWhiteSpace(mesaj)) return;
            Isaretle(kutu, mesaj);

            // Aynı denetimde art arda birkaç kutu işaretlenirse odak ilk hatalı kutuda kalır
            bool pesPese = hatalar.Count > 1 && unchecked(Environment.TickCount - sonHataAni) < 150;
            sonHataAni = Environment.TickCount;
            if (!pesPese) GorunurYapVeOdaklan(kutu);

            hataIpucu.SetToolTip(kutu, mesaj);
            if (!pesPese && kutu.Parent != null && !AciklamaSigar(kutu, mesaj) && kutu.IsHandleCreated && kutu.Visible)
                hataIpucu.Show(mesaj, kutu, -PayX, kutu.Height + PayY + 2, 6000);
        }

        /// <summary>Yalnız kırmızı çerçeve koyar; açıklamayı kendisi yazan pencereler içindir.</summary>
        internal static void HataIsaretle(Control kutu)
        {
            HataKaldir(kutu);
            Isaretle(kutu, "");
        }

        /// <summary>Verilen kapsayıcıdaki tüm kutuların hata işaretini kaldırır.</summary>
        public static void HatalariTemizle(Control kapsayici)
        {
            if (kapsayici == null) return;
            foreach (Control k in new List<Control>(hatalar.Keys))
                if (k == kapsayici || kapsayici.Contains(k)) HataKaldir(k);
        }

        private static void Isaretle(Control kutu, string mesaj)
        {
            hatalar[kutu] = mesaj;
            OlaylariBagla(kutu, HataliKutuDegisti, true);
            kutu.Disposed += HataliKutuKapandi;
            CizimiBagla(kutu.Parent);
            if (kutu.Parent != null) kutu.Parent.Invalidate();
        }

        private static void HataKaldir(Control kutu)
        {
            if (!hatalar.Remove(kutu)) return;
            OlaylariBagla(kutu, HataliKutuDegisti, false);
            kutu.Disposed -= HataliKutuKapandi;
            hataIpucu.Hide(kutu);
            hataIpucu.SetToolTip(kutu, null);
            if (kutu.Parent != null) kutu.Parent.Invalidate();
        }

        private static void HataliKutuDegisti(object sender, EventArgs e) { HataKaldir((Control)sender); }
        private static void HataliKutuKapandi(object sender, EventArgs e)
        {
            hatalar.Remove((Control)sender);
            hataIpucu.SetToolTip((Control)sender, null);   // ortak ipucu kapanan pencereyi bellekte tutmasın
        }

        /// <summary>Kutunun değeri değişince çalışacak olayı bağlar ya da çözer.</summary>
        private static void OlaylariBagla(Control k, EventHandler olay, bool bagla)
        {
            if (bagla) k.TextChanged += olay; else k.TextChanged -= olay;
            if (k is ComboBox) { if (bagla) ((ComboBox)k).SelectedIndexChanged += olay; else ((ComboBox)k).SelectedIndexChanged -= olay; }
            else if (k is NumericUpDown) { if (bagla) ((NumericUpDown)k).ValueChanged += olay; else ((NumericUpDown)k).ValueChanged -= olay; }
            else if (k is DateTimePicker) { if (bagla) ((DateTimePicker)k).ValueChanged += olay; else ((DateTimePicker)k).ValueChanged -= olay; }
            else if (k is CheckBox) { if (bagla) ((CheckBox)k).CheckedChanged += olay; else ((CheckBox)k).CheckedChanged -= olay; }
            else if (k is ListBox) { if (bagla) ((ListBox)k).SelectedIndexChanged += olay; else ((ListBox)k).SelectedIndexChanged -= olay; }
        }

        /// <summary>Kutunun sekmesini açar, kaydırılan alanda görünür yere getirir ve odağı verir.</summary>
        private static void GorunurYapVeOdaklan(Control kutu)
        {
            for (Control p = kutu.Parent; p != null; p = p.Parent)
            {
                TabPage sayfa = p as TabPage;
                if (sayfa != null && sayfa.Parent is TabControl) ((TabControl)sayfa.Parent).SelectedTab = sayfa;
                ScrollableControl kayan = p as ScrollableControl;
                if (kayan != null && kayan.AutoScroll) kayan.ScrollControlIntoView(kutu);
            }
            if (kutu.CanFocus) kutu.Focus();
        }

        /// <summary>Kutunun çerçevesinin (kayıtlı değilse kendisinin) panel üzerindeki yeri.</summary>
        private static RectangleF CerceveAlani(Control k)
        {
            if (!kayitli.Contains(k)) return new RectangleF(k.Left - 1.5f, k.Top - 1.5f, k.Width + 2f, k.Height + 2f);
            int boy = Math.Max(k.Height + 2 * PayY, Yukseklik);
            float ust = k.Top + k.Height / 2f - boy / 2f;
            return new RectangleF(k.Left - PayX + 0.5f, ust + 0.5f, k.Width + 2 * PayX - 1f, boy - 1f);
        }

        private static Rectangle AciklamaAlani(Control kutu, string mesaj)
        {
            RectangleF c = CerceveAlani(kutu);
            int gen = Math.Max((int)c.Width, TextRenderer.MeasureText(mesaj, hataYazisi, Size.Empty, TextFormatFlags.NoPadding).Width + 2);
            return new Rectangle((int)c.Left + 1, (int)Math.Ceiling(c.Bottom) + 1, gen, hataYazisi.Height);
        }

        /// <summary>Çerçevenin altında açıklama için boş yer var mı ve yazı genişliğe sığıyor mu?</summary>
        private static bool AciklamaSigar(Control kutu, string mesaj)
        {
            Rectangle alan = AciklamaAlani(kutu, mesaj);
            if (alan.Bottom > kutu.Parent.DisplayRectangle.Bottom + 1 && alan.Bottom > kutu.Parent.ClientSize.Height) return false;
            if (alan.Right > kutu.Parent.ClientSize.Width - 2) return false;
            foreach (Control k in kutu.Parent.Controls)
            {
                if (k == kutu || !k.Visible) continue;
                Rectangle dolu = kayitli.Contains(k) ? Rectangle.Ceiling(CerceveAlani(k)) : k.Bounds;
                if (dolu.IntersectsWith(alan)) return false;
            }
            return true;
        }

        // ---------------- Kilitli kutu ----------------

        /// <summary>Kilitli kutular ve değerlerini çizen örtüleri (yazı kutusunda örtü yoktur).</summary>
        private static readonly Dictionary<Control, KilitOrtusu> kilitliler = new Dictionary<Control, KilitOrtusu>();

        /// <summary>Kutu <see cref="Kilitle"/> ile salt okunur yapıldı mı?</summary>
        public static bool KilitliMi(Control kutu) { return kilitliler.ContainsKey(kutu); }

        /// <summary>
        /// Kutuyu salt okunur yapar: gri zemin, koyu ve okunaklı yazı (Enabled=false gibi soluk değil).
        /// Yazı kutusunda metin seçilip kopyalanabilir; diğer kutularda değeri kutunun üstündeki örtü çizer.
        /// </summary>
        public static void Kilitle(Control kutu, bool kilitli)
        {
            if (kutu == null || kutu.IsDisposed) return;
            TextBoxBase yazi = kutu as TextBoxBase;
            if (yazi != null) yazi.ReadOnly = kilitli;
            else kutu.Enabled = !kilitli;
            bool girisKutusu = yazi != null || kutu is ComboBox || kutu is NumericUpDown || kutu is DateTimePicker || kutu is ListBox;
            if (girisKutusu)
            {
                kutu.BackColor = kilitli ? Tema.SatirZemini : Tema.Yuzey;
                kutu.ForeColor = Tema.Metin;
            }

            KilitOrtusu ortu;
            if (kilitli && !kilitliler.ContainsKey(kutu))
            {
                ortu = kutu is ComboBox || kutu is NumericUpDown || kutu is DateTimePicker ? new KilitOrtusu(kutu) : null;
                kilitliler[kutu] = ortu;
                kutu.Disposed += KilitliKutuKapandi;
                HataKaldir(kutu);
            }
            else if (!kilitli && kilitliler.TryGetValue(kutu, out ortu))
            {
                kilitliler.Remove(kutu);
                kutu.Disposed -= KilitliKutuKapandi;
                if (ortu != null) ortu.Dispose();
            }
            kutu.Invalidate();
            if (kutu.Parent != null) kutu.Parent.Invalidate();
        }

        private static void KilitliKutuKapandi(object sender, EventArgs e) { kilitliler.Remove((Control)sender); }

        /// <summary>
        /// Kilitli kutunun içini kaplayan örtü: gri zemin üstüne kutunun değerini koyu yazar. Windows pasif kutuyu
        /// soluk yazdığı için gerekir. Kutunun içinde durur; panelin yerleşimini etkilemez.
        /// </summary>
        private sealed class KilitOrtusu : Control
        {
            private readonly Control kutu;

            public KilitOrtusu(Control kutu)
            {
                this.kutu = kutu;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
                SetStyle(ControlStyles.Selectable, false);
                TabStop = false;
                Bounds = kutu.ClientRectangle;
                kutu.Controls.Add(this);
                BringToFront();
                kutu.SizeChanged += Yenile;
                OlaylariBagla(kutu, Yenile, true);
                AltPencereler(false);
            }

            /// <summary>
            /// Kutunun kendi iç pencerelerini (sayı kutusunun yazı alanı ve okları, yazılabilen listenin kutusu) gizler ya da
            /// gösterir; yoksa örtünün üstüne soluk yazılarını çizerler. Pencereler yeniden oluşunca tekrar uygulanır.
            /// </summary>
            private void AltPencereler(bool goster)
            {
                if (!kutu.IsHandleCreated) return;
                for (IntPtr p = GetWindow(kutu.Handle, 5); p != IntPtr.Zero; p = GetWindow(p, 2))   // 5: ilk çocuk, 2: sonraki
                    if (!IsHandleCreated || p != Handle) ShowWindow(p, goster ? 5 : 0);             // 5: göster, 0: gizle
            }

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            private static extern IntPtr GetWindow(IntPtr pencere, int yon);

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            private static extern bool ShowWindow(IntPtr pencere, int durum);

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                BeginInvoke(new Action(() => { if (!IsDisposed) AltPencereler(false); }));   // iç pencereler örtüden sonra oluşabilir
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    kutu.SizeChanged -= Yenile;
                    OlaylariBagla(kutu, Yenile, false);
                    if (!kutu.Disposing && !kutu.IsDisposed) AltPencereler(true);
                }
                base.Dispose(disposing);
            }

            private void Yenile(object sender, EventArgs e)
            {
                Bounds = kutu.ClientRectangle;
                BringToFront();
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.Clear(Tema.SatirZemini);
                DateTimePicker tarih = kutu as DateTimePicker;
                NumericUpDown sayi = kutu as NumericUpDown;
                string deger = tarih != null && tarih.ShowCheckBox && !tarih.Checked ? "-" : kutu.Text;
                TextFormatFlags yon = sayi != null && sayi.TextAlign == HorizontalAlignment.Right ? TextFormatFlags.Right : TextFormatFlags.Left;
                TextRenderer.DrawText(e.Graphics, deger, kutu.Font, ClientRectangle, Tema.Metin,
                    yon | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        /// <summary>
        /// Açılır liste, tarih ve sayı kutusunun eski Windows oklarının üstüne çizilen sade ok / takvim ikonu. Yalnız
        /// görüntüdür: fare tıklaması altındaki gerçek düğmeye geçer, klavye kullanımı değişmez.
        /// </summary>
        private sealed class OkOrtusu : Control
        {
            private const int WM_NCHITTEST = 0x84, HTTRANSPARENT = -1, GWL_STYLE = -16, WS_CLIPCHILDREN = 0x02000000;
            private readonly Control kutu;
            private readonly Control sayiOku;   // sayı kutusunun gerçek ok düğmeleri

            public OkOrtusu(Control kutu)
            {
                this.kutu = kutu;
                if (kutu is NumericUpDown) sayiOku = kutu.Controls[0];   // örtü eklenince sıra değişir, baştan alınır
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
                SetStyle(ControlStyles.Selectable, false);
                TabStop = false;
                AccessibleRole = AccessibleRole.None;
                Yerles(null, null);
                kutu.Controls.Add(this);
                BringToFront();
                kutu.SizeChanged += Yerles;
                kutu.BackColorChanged += Boya;
                kutu.EnabledChanged += Boya;
                kutu.HandleCreated += Kirp;
                if (kutu.IsHandleCreated) Kirp(null, null);
            }

            private void Boya(object sender, EventArgs e) { Invalidate(); }

            private void Yerles(object sender, EventArgs e)
            {
                // Sayı kutusunda gerçek ok düğmeleri kadar yer kaplar; sağa yaslı tutarın son hanesi örtülmesin
                int gen = kutu is DateTimePicker ? 36 : kutu is NumericUpDown ? sayiOku.Width + 1 : 21;
                Bounds = new Rectangle(kutu.ClientSize.Width - gen, 0, gen, kutu.ClientSize.Height);
            }

            /// <summary>Kutu kendini çizerken ikonun yerini atlasın (yoksa eski ok üstüne çizilir).</summary>
            private void Kirp(object sender, EventArgs e)
            {
                SetWindowLong(kutu.Handle, GWL_STYLE, GetWindowLong(kutu.Handle, GWL_STYLE) | WS_CLIPCHILDREN);
            }

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            private static extern int GetWindowLong(IntPtr pencere, int sira);

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            private static extern int SetWindowLong(IntPtr pencere, int sira, int deger);

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_NCHITTEST) { m.Result = (IntPtr)HTTRANSPARENT; return; }
                base.WndProc(ref m);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(kutu.BackColor);
                Color renk = kutu.Enabled ? Tema.IkincilMetin : Tema.KutuKenari;
                if (kutu is NumericUpDown)
                {
                    IkonCiz(g, Tema.Ikon.Yukari, renk, 12, Height / 2 - 11);
                    IkonCiz(g, Tema.Ikon.Asagi, renk, 12, Height / 2 - 1);
                }
                else if (kutu is DateTimePicker) IkonCiz(g, Tema.Ikon.Takvim, renk, 20, (Height - 20) / 2);
                else IkonCiz(g, Tema.Ikon.Asagi, renk, 16, (Height - 16) / 2);
            }

            private void IkonCiz(Graphics g, char ikon, Color renk, int boy, int y)
            {
                using (Bitmap b = Tema.IkonResmi(ikon, renk, boy)) g.DrawImage(b, Width - boy - (kutu is NumericUpDown ? 3 : 4), y, boy, boy);
            }
        }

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
            if (kutu is ComboBox) Tema.AcilirListeBoya((ComboBox)kutu);   // kart içindeki kutulara Tema.Uygula inmez
            if (kutu is ListBox) Tema.ListeKutusuBoya((ListBox)kutu);
            if (kutu is DateTimePicker || kutu is NumericUpDown || kutu is ComboBox)
            {
                kutu.SizeChanged += KenarKirp;
                kutu.Disposed += Tema.BolgeyiKapat;
                KenarKirp(kutu, EventArgs.Empty);
                new OkOrtusu(kutu);
            }

            EventHandler yenile = (s, e) => { if (((Control)s).Parent != null) ((Control)s).Parent.Invalidate(); };
            kutu.GotFocus += yenile; kutu.LostFocus += yenile;
            kutu.Enter += yenile; kutu.Leave += yenile;
            kutu.VisibleChanged += yenile; kutu.EnabledChanged += yenile;
            kutu.LocationChanged += yenile; kutu.SizeChanged += yenile;
            kutu.BackColorChanged += yenile;

            CizimiBagla(kutu.Parent);
            kutu.Parent.Invalidate();
        }

        /// <summary>Panelin çizim olayına çerçeveleri bağlar (bir kez; KartPanel çerçeveleri kendisi çizer).</summary>
        private static void CizimiBagla(Control panel)
        {
            if (panel == null) return;
            if (!(panel is KartPanel) && !paneller.Contains(panel))
            {
                paneller.Add(panel);
                panel.Disposed += (s, e) => paneller.Remove((Control)s);
                typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .SetValue(panel, true, null);   // çerçeve çizilirken titreme olmasın
                panel.Paint += (s, e) => Ciz((Control)s, e.Graphics);
            }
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
                    string hata;
                    bool hatali = hatalar.TryGetValue(k, out hata), cerceveli = kayitli.Contains(k);
                    if (!k.Visible || (!cerceveli && !hatali)) continue;
                    bool odak = k.ContainsFocus, kilit = kilitliler.ContainsKey(k);
                    Color kenar = hatali ? Tema.Hata : odak ? Tema.Ana : kilit ? Tema.KutuKenari : Tema.GirisKenari;
                    using (GraphicsPath yol = Tema.YuvarlakYol(CerceveAlani(k), cerceveli ? 8f * olcek : 3f))
                    {
                        if (cerceveli)
                            using (SolidBrush b = new SolidBrush(k.BackColor)) g.FillPath(b, yol);
                        using (Pen p = new Pen(kenar, hatali ? 1.5f : odak ? 2f : 1f)) g.DrawPath(p, yol);
                    }
                    if (hatali && hata.Length > 0 && AciklamaSigar(k, hata))
                        TextRenderer.DrawText(g, hata, hataYazisi, AciklamaAlani(k, hata), Tema.Hata,
                            TextFormatFlags.NoPadding | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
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
            Text = yazi = Tema.DurumAdi(yazi);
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
            using (GraphicsPath yol = Tema.YuvarlakYol(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Height / 2f))
            {
                using (SolidBrush b = new SolidBrush(Zemin)) g.FillPath(b, yol);
                using (Pen p = new Pen(Tema.RozetKenari(Zemin, ForeColor))) g.DrawPath(p, yol);
            }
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
