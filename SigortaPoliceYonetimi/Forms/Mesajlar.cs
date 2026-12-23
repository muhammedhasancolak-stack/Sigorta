using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Uygulamanın tüm bilgi, uyarı, onay ve kısa girdi pencereleri. Formlar MessageBox yerine bunu kullanır.
    /// </summary>
    public static class Mesaj
    {
        /// <summary>Kısa süre görünüp kaybolan "kaydedildi" bildirimi; işi durdurmaz.</summary>
        public static void Bilgi(Control sahip, string metin) { Bilgi(sahip, metin, null, null); }

        /// <summary>Üzerinde bir eylem düğmesi olan kısa bildirim (ör. "Aç").</summary>
        public static void Bilgi(Control sahip, string metin, string dugme, Action eylem)
        {
            BildirimPenceresi.Goster(AnaPencere(sahip), metin ?? "", eylem == null ? null : dugme, eylem);
        }

        public static void Uyari(IWin32Window sahip, string baslik, string metin)
        {
            Goster(sahip, new MesajPenceresi(baslik, metin, Tema.Ikon.Uyari, Tema.UyariZemini, Tema.Uyari, "Tamam", null, false));
        }

        public static void Hata(IWin32Window sahip, string baslik, string metin)
        {
            Goster(sahip, new MesajPenceresi(baslik, metin, Tema.Ikon.Engel, Tema.HataZemini, Tema.Hata, "Tamam", null, false));
        }

        /// <summary>Onay penceresi. Düğme yazısı fiildir ("Poliçeyi sil"); diğer düğme "Vazgeç". Onaylandıysa true.</summary>
        public static bool Onay(IWin32Window sahip, string baslik, string metin, string evet, bool tehlikeli = false)
        {
            return Goster(sahip, new MesajPenceresi(baslik, metin, tehlikeli ? Tema.Ikon.Uyari : Tema.Ikon.Bilgi,
                tehlikeli ? Tema.HataZemini : Tema.AcikVurgu, tehlikeli ? Tema.Hata : Tema.Ana, evet, "Vazgeç", tehlikeli)) == DialogResult.OK;
        }

        /// <summary>
        /// Tek değer soran pencere. <paramref name="dogrula"/> hata metni döndürürse pencere kapanmaz, hata kutunun altında
        /// görünür. Vazgeçilirse null döner.
        /// </summary>
        public static string Girdi(IWin32Window sahip, string baslik, string metin, string evet, string ilkDeger = "",
            Func<string, string> dogrula = null, bool cokSatirli = false)
        {
            string sonuc = null;
            MesajPenceresi p = new MesajPenceresi(baslik, metin, Tema.Ikon.Duzenle, Tema.AcikVurgu, Tema.Ana, evet, "Vazgeç", false);
            p.GirdiEkle(ilkDeger, dogrula, cokSatirli);
            p.FormClosed += (s, e) => { if (p.DialogResult == DialogResult.OK) sonuc = p.Girilen; };
            Goster(sahip, p);
            return sonuc;
        }

        private static DialogResult Goster(IWin32Window sahip, MesajPenceresi pencere)
        {
            using (pencere)
            {
                IWin32Window ust = UstPencere(sahip);
                pencere.ShowInTaskbar = ust == null;   // açılışta tek başına çıkan mesaj arkada kalırsa bulunabilsin
                pencere.StartPosition = ust == null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
                return ust == null ? pencere.ShowDialog() : pencere.ShowDialog(ust);
            }
        }

        /// <summary>Sahibin içinde durduğu gerçek pencere (gömülü sayfada ana pencere); verilmemişse etkin pencere.</summary>
        private static IWin32Window UstPencere(IWin32Window sahip)
        {
            Control c = sahip as Control;
            if (c == null && sahip != null) return sahip;
            Form f = c == null || c.IsDisposed ? null : c.TopLevelControl as Form;
            if (f == null || !f.Visible) f = Form.ActiveForm;
            return f != null && f.Visible && !f.IsDisposed ? f : null;
        }

        /// <summary>Bildirimin üzerinde duracağı pencere: detay pencerelerinin en üstteki sahibi, yoksa açık ana pencere.</summary>
        private static Form AnaPencere(Control sahip)
        {
            Form f = sahip == null || sahip.IsDisposed ? null : sahip.TopLevelControl as Form;
            while (f != null && f.Owner != null) f = f.Owner;
            if (f == null || !f.Visible)
                f = Application.OpenForms.OfType<AnaForm>().LastOrDefault(a => a.Visible) ?? Form.ActiveForm;
            while (f != null && f.Owner != null) f = f.Owner;
            return f;
        }
    }

    /// <summary>
    /// Ortak uyarı, onay ve girdi penceresi (420 px): solda ikon, başlık ve metin; altta düğme çubuğu.
    /// Metin uzunsa pencere büyür, ekranın yarısını aşarsa metin kayar.
    /// </summary>
    internal sealed class MesajPenceresi : Form
    {
        private const int Gen = 420, Kenar = 20, IkonBoyu = 36, YaziSol = Kenar + IkonBoyu + 14, CubukBoyu = 62;
        private static readonly Font BaslikYazisi = new Font("Segoe UI Semibold", 11F);

        private readonly Panel govde = new Panel { BackColor = Tema.Yuzey };
        private readonly Panel cubuk = new Panel { BackColor = Tema.SayfaZemini };
        private readonly Button btnEvet = new Button(), btnHayir;
        private readonly bool tehlikeli;
        private int icerikAlt;   // gövdede son öğenin alt kenarı

        private TextBox kutu;
        private Label lblHata;
        private Func<string, string> dogrula;

        /// <summary>Girdi penceresinde yazılan değer.</summary>
        public string Girilen { get { return kutu == null ? null : kutu.Text; } }

        public MesajPenceresi(string baslik, string metin, char ikon, Color ikonZemini, Color ikonRengi, string evet, string hayir, bool tehlikeli)
        {
            this.tehlikeli = tehlikeli;
            Text = "Sigorta360";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            KeyPreview = true;
            Font = Tema.Yazi;
            BackColor = Tema.Yuzey;
            ForeColor = Tema.Metin;
            if (Tema.UygulamaIkonu != null) Icon = Tema.UygulamaIkonu;
            AccessibleName = baslik;
            AccessibleDescription = metin;

            int yaziGen = Gen - YaziSol - Kenar;
            Label lblBaslik = Yazi(baslik, BaslikYazisi, Tema.Metin, YaziSol, Kenar - 2, yaziGen);
            Label lblMetin = Yazi(metin, Tema.Yazi, Tema.IkincilMetin, YaziSol, lblBaslik.Bottom + 6, yaziGen);
            int enCok = Math.Max(200, Screen.PrimaryScreen.WorkingArea.Height / 2);
            if (lblMetin.Height > enCok)
            {
                // Çok uzun metin kendi alanında kayar; düğmeler ekranda kalır
                int cubukGen = SystemInformation.VerticalScrollBarWidth;
                Panel kayan = new Panel { AutoScroll = true, BackColor = Tema.Yuzey, Bounds = new Rectangle(YaziSol, lblMetin.Top, yaziGen, enCok) };
                Label uzun = Yazi(metin, Tema.Yazi, Tema.IkincilMetin, 0, 0, yaziGen - cubukGen - 2);
                kayan.Controls.Add(uzun);
                lblMetin.Dispose();
                govde.Controls.Add(kayan);
                icerikAlt = kayan.Bottom;
            }
            else
            {
                govde.Controls.Add(lblMetin);
                icerikAlt = lblMetin.Bottom;
            }
            govde.Controls.Add(lblBaslik);
            govde.Controls.Add(new IkonKutusu(ikon, ikonZemini, ikonRengi, IkonBoyu) { Location = new Point(Kenar, Kenar), TabStop = false });
            icerikAlt = Math.Max(icerikAlt, Kenar + IkonBoyu);

            DugmeKur(btnEvet, string.IsNullOrEmpty(evet) ? "Tamam" : evet, tehlikeli ? Tema.ButonTuru.Tehlike : Tema.ButonTuru.Birincil);
            btnEvet.Click += (s, e) => Onayla();
            if (hayir != null)
            {
                btnHayir = new Button { DialogResult = DialogResult.Cancel };
                DugmeKur(btnHayir, hayir, Tema.ButonTuru.Ikincil);
            }
            btnEvet.TabIndex = 0;
            if (btnHayir != null) btnHayir.TabIndex = 1;
            cubuk.Paint += (s, e) => { using (Pen p = new Pen(Tema.Kenarlik)) e.Graphics.DrawLine(p, 0, 0, cubuk.Width, 0); };
            govde.TabIndex = 0;
            cubuk.TabIndex = 1;
            Controls.Add(govde);
            Controls.Add(cubuk);

            AcceptButton = btnEvet;
            CancelButton = btnHayir ?? btnEvet;
            Boyutla();
        }

        private static Label Yazi(string metin, Font font, Color renk, int x, int y, int gen)
        {
            Label l = new Label { Text = metin ?? "", Font = font, ForeColor = renk, BackColor = Tema.Yuzey, AutoSize = false, UseMnemonic = false };
            Size s;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                s = TextRenderer.MeasureText(g, l.Text, font, new Size(gen, int.MaxValue),
                    TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix);
            // Etiketin kendi hesabı da sorulur: satır sonu ölçümden farklı düşerse son satır kesilmesin
            l.SetBounds(x, y, gen, Math.Max(s.Height, l.GetPreferredSize(new Size(gen, 0)).Height) + 2);
            return l;
        }

        private void DugmeKur(Button b, string yazi, Tema.ButonTuru tur)
        {
            b.Text = yazi;
            b.UseMnemonic = false;
            b.Font = Tema.Yazi;
            b.Size = new Size(Math.Max(92, TextRenderer.MeasureText(yazi, Tema.Yazi).Width + 32), 34);
            Tema.ButonBoya(b, tur);
            cubuk.Controls.Add(b);
        }

        /// <summary>Metnin altına giriş kutusu ekler (pencere gösterilmeden önce).</summary>
        public void GirdiEkle(string ilkDeger, Func<string, string> dogrulama, bool cokSatirli)
        {
            dogrula = dogrulama;
            int gen = Gen - YaziSol - Kenar - 2 * KutuCercevesi.PayX;
            kutu = new TextBox
            {
                Multiline = cokSatirli, AcceptsReturn = cokSatirli, Font = Tema.Yazi, BackColor = Tema.Yuzey, ForeColor = Tema.Metin,
                ScrollBars = cokSatirli ? ScrollBars.Vertical : ScrollBars.None, MaxLength = 500, TabIndex = 0,
                AccessibleName = AccessibleDescription
            };
            govde.Controls.Add(kutu);
            KutuCercevesi.Ekle(kutu);
            int ust = icerikAlt + 10, boy = cokSatirli ? 84 : KutuCercevesi.Yukseklik;
            if (cokSatirli) kutu.SetBounds(YaziSol + KutuCercevesi.PayX, ust + KutuCercevesi.PayY, gen, boy - 2 * KutuCercevesi.PayY);
            else kutu.SetBounds(YaziSol + KutuCercevesi.PayX, ust + (boy - kutu.PreferredHeight) / 2, gen, kutu.PreferredHeight);
            kutu.Text = ilkDeger ?? "";
            kutu.SelectAll();
            kutu.TextChanged += (s, e) => HataYaz(null);
            icerikAlt = ust + boy;
            Boyutla();
        }

        private void HataYaz(string hata)
        {
            if (lblHata != null) { govde.Controls.Remove(lblHata); lblHata.Dispose(); lblHata = null; }
            if (!string.IsNullOrEmpty(hata))
            {
                lblHata = Yazi(hata, Tema.Yazi, Tema.Hata, YaziSol, icerikAlt + 4, Gen - YaziSol - Kenar);
                govde.Controls.Add(lblHata);
                KutuCercevesi.HataIsaretle(kutu);
                kutu.Focus();
            }
            Boyutla();
        }

        private void Onayla()
        {
            string hata = kutu != null && dogrula != null ? dogrula(kutu.Text) : null;
            if (!string.IsNullOrEmpty(hata)) { HataYaz(hata); return; }
            DialogResult = DialogResult.OK;
        }

        /// <summary>Pencere içeriğe göre boyutlanır; düğmeler sağda, asıl düğme en sağdadır.</summary>
        private void Boyutla()
        {
            int govdeBoyu = (lblHata != null ? lblHata.Bottom : icerikAlt) + Kenar;
            ClientSize = new Size(Gen, govdeBoyu + CubukBoyu);
            govde.SetBounds(0, 0, Gen, govdeBoyu);
            cubuk.SetBounds(0, govdeBoyu, Gen, CubukBoyu);
            int y = (CubukBoyu - btnEvet.Height) / 2 + 1;
            btnEvet.Location = new Point(Gen - Kenar - btnEvet.Width, y);
            if (btnHayir != null) btnHayir.Location = new Point(btnEvet.Left - 8 - btnHayir.Width, y);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // Tehlikeli işlemde odak "Vazgeç"tedir: alışkanlıkla basılan Enter kaydı silmesin
            if (kutu != null) kutu.Focus();
            else if (tehlikeli && btnHayir != null) btnHayir.Focus();
            else btnEvet.Focus();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            // Çok satırlı kutuda Enter alt satıra geçer; onay Ctrl+Enter ile
            if (e.KeyCode == Keys.Enter && e.Control && kutu != null && kutu.Multiline)
            {
                e.SuppressKeyPress = true;
                Onayla();
                return;
            }
            base.OnKeyDown(e);
        }
    }

    /// <summary>
    /// Ana pencerenin sağ altında 4 sn görünen kısa bildirim. Odağı almaz, görev çubuğunda görünmez; art arda gelenler
    /// üst üste dizilir. Fare üzerindeyken kapanmaz; tıklanınca kapanır. Açık/kapalı listesi pencere başına tutulur.
    /// </summary>
    internal sealed class BildirimPenceresi : Form
    {
        private const int Gen = 340, EnAzBoy = 60, KenarBoslugu = 20, Aralik = 8, YaziSol = 58, Sure = 4000;
        private static readonly List<BildirimPenceresi> acik = new List<BildirimPenceresi>();

        private readonly Form ana;
        private readonly string metin, dugme;
        private readonly Action eylem;
        private readonly Timer sayac = new Timer { Interval = Sure };
        private readonly Rectangle dugmeAlani;
        private bool dugmeUzerinde;

        /// <summary>Bildirimi gösterir; ana pencere yoksa ekranın sağ altında çıkar.</summary>
        public static void Goster(Form ana, string metin, string dugme, Action eylem)
        {
            BildirimPenceresi b = new BildirimPenceresi(ana, metin, dugme, eylem);
            acik.Add(b);
            Diz(ana);
            if (ana != null) b.Show(ana); else b.Show();
            // Açık bir detay penceresi varsa onun da önünde görünsün (etkinleştirmeden)
            SetWindowPos(b.Handle, IntPtr.Zero, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE);
            b.sayac.Start();
        }

        private BildirimPenceresi(Form ana, string metin, string dugme, Action eylem)
        {
            this.ana = ana;
            this.metin = metin;
            this.dugme = dugme;
            this.eylem = eylem;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            Font = Tema.Yazi;
            BackColor = Tema.Yuzey;
            Text = metin;
            AccessibleName = metin;
            AccessibleRole = AccessibleRole.Alert;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);

            int dugmeGen = string.IsNullOrEmpty(dugme) ? 0 : TextRenderer.MeasureText(dugme, Tema.KalinYazi).Width + 20;
            int yaziGen = Gen - YaziSol - 14 - (dugmeGen > 0 ? dugmeGen + 8 : 0);
            int yaziBoyu = TextRenderer.MeasureText(metin, Tema.Yazi, new Size(yaziGen, int.MaxValue), YaziBicimi).Height;
            Size = new Size(Gen, Math.Min(Math.Max(EnAzBoy, yaziBoyu + 28), 160));
            if (dugmeGen > 0) dugmeAlani = new Rectangle(Gen - 12 - dugmeGen, (Height - 30) / 2, dugmeGen, 30);

            sayac.Tick += (s, e) =>
            {
                if (Bounds.Contains(Cursor.Position)) return;   // okunurken kapanmasın; sonraki turda yeniden bakılır
                Close();
            };
            if (ana != null)
            {
                ana.LocationChanged += AnaDegisti;
                ana.SizeChanged += AnaDegisti;
            }
        }

        /// <summary>Sayfanın sağ alttaki düğmelerini (Dışa aktar) kapatmasın diye bırakılan pay.</summary>
        private const int AltCubukPayi = 48;

        private const TextFormatFlags YaziBicimi = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl
            | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;

        // ---------------- Yerleşim ----------------

        /// <summary>Aynı pencerenin bildirimlerini sağ alttan yukarı dizer (en yeni en altta).</summary>
        private static void Diz(Form ana)
        {
            Rectangle alan = ana != null && ana.WindowState != FormWindowState.Minimized
                ? ana.RectangleToScreen(ana.ClientRectangle)
                : Screen.PrimaryScreen.WorkingArea;
            alan.Intersect(ana != null && ana.WindowState != FormWindowState.Minimized
                ? Screen.FromControl(ana).WorkingArea : Screen.PrimaryScreen.WorkingArea);
            int alt = alan.Bottom - KenarBoslugu - (ana != null ? AltCubukPayi : 0);
            foreach (BildirimPenceresi b in Enumerable.Reverse(acik).Where(x => x.ana == ana))
            {
                b.Location = new Point(alan.Right - KenarBoslugu - b.Width, alt - b.Height);
                alt -= b.Height + Aralik;
            }
        }

        private void AnaDegisti(object sender, EventArgs e) { Diz(ana); }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Birak();
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { Birak(); sayac.Dispose(); }
            base.Dispose(disposing);
        }

        /// <summary>Listeden çıkar ve ana pencerenin olaylarını çözer (ana pencere kapatılırken de çalışır).</summary>
        private void Birak()
        {
            sayac.Stop();
            if (!acik.Remove(this)) return;
            if (ana == null) return;
            ana.LocationChanged -= AnaDegisti;
            ana.SizeChanged -= AnaDegisti;
            if (!ana.IsDisposed && !ana.Disposing) Diz(ana);
        }

        // ---------------- Odak almama ----------------

        private const int WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOOLWINDOW = 0x80, WM_MOUSEACTIVATE = 0x21, MA_NOACTIVATE = 3;
        private const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOACTIVATE = 0x10;

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr pencere, IntPtr sonra, int x, int y, int gen, int boy, uint bayrak);

        protected override bool ShowWithoutActivation { get { return true; } }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr pencere, int ozellik, ref int deger, int boyut);

        private bool yuvarlak;   // Windows 11 köşeleri yuvarlatıp gölge verdi mi? (eski sürümde ince çerçeve çizilir)

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            const int koseTercihi = 33;
            int yuvarla = 2;
            try { yuvarlak = DwmSetWindowAttribute(Handle, koseTercihi, ref yuvarla, sizeof(int)) == 0; }
            catch (DllNotFoundException) { yuvarlak = false; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p = base.CreateParams;
                p.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
                return p;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_MOUSEACTIVATE) { m.Result = (IntPtr)MA_NOACTIVATE; return; }
            base.WndProc(ref m);
        }

        // ---------------- Fare ve çizim ----------------

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool u = dugmeAlani.Contains(e.Location);
            if (u != dugmeUzerinde) { dugmeUzerinde = u; Cursor = u ? Cursors.Hand : Cursors.Default; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { dugmeUzerinde = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            bool calistir = eylem != null && dugmeAlani.Contains(e.Location);
            Close();
            if (calistir) eylem();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Tema.Yuzey);
            if (!yuvarlak) using (Pen p = new Pen(Tema.KutuKenari)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            GraphicsState once = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath yol = Tema.YuvarlakYol(new RectangleF(14, (Height - 32) / 2f, 32, 32), 9f))
            using (SolidBrush b = new SolidBrush(Tema.BasariZemini)) g.FillPath(b, yol);
            g.Restore(once);
            using (Bitmap ik = Tema.IkonResmi(Tema.Ikon.Onayla, Tema.Ana, 18)) g.DrawImage(ik, 21, (Height - 18) / 2);

            int sag = dugmeAlani.IsEmpty ? Width - 14 : dugmeAlani.Left - 8;
            int gen = sag - YaziSol;
            int boy = Math.Min(Height - 16, TextRenderer.MeasureText(g, metin, Tema.Yazi, new Size(gen, int.MaxValue), YaziBicimi).Height);
            TextRenderer.DrawText(g, metin, Tema.Yazi, new Rectangle(YaziSol, (Height - boy) / 2, gen, boy), Tema.Metin, YaziBicimi);

            if (dugmeAlani.IsEmpty) return;
            GraphicsState durum = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath yol = Tema.YuvarlakYol(dugmeAlani, 8f))
                using (SolidBrush b = new SolidBrush(dugmeUzerinde ? Tema.HesapMenuUzerinde : Tema.AcikVurgu)) g.FillPath(b, yol);
            }
            finally { g.Restore(durum); }
            TextRenderer.DrawText(g, dugme, Tema.KalinYazi, dugmeAlani, Tema.AnaUzerinde,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}
