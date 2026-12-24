using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Tüm bildirimler penceresi (onaylı maket: ZBildirimTum). Bildirime tıklanınca okundu olur; ilgili sayfa
    /// kullanıcının menüsünde varsa pencere kapanır ve sayfa <see cref="SecilenSayfa"/> ile bildirilir.
    /// </summary>
    public class TumBildirimlerForm : Form
    {
        private static readonly string[] Sekmeler =
        {
            BildirimIslemleri.SekmeTumu, BildirimIslemleri.SekmeOkunmamis, BildirimIslemleri.SekmeHasarlar,
            BildirimIslemleri.SekmePoliceler, BildirimIslemleri.SekmeOdemeler
        };

        /// <summary>Açılacak sayfanın menü adı; bildirim seçilmeden kapatıldıysa null.</summary>
        public string SecilenSayfa { get; private set; }

        private readonly BildirimIslemleri islemler = new BildirimIslemleri();
        private readonly Func<string, bool> sayfaVar;
        private readonly BildirimListesi liste;
        private readonly SekmeHapi[] haplar = new SekmeHapi[Sekmeler.Length];
        private readonly LinkLabel lnkOkundu;
        private readonly Label lblBos;
        private readonly Font baslikFont = new Font("Segoe UI Semibold", 15F);
        private readonly Font bosFont = new Font("Segoe UI", 10.5F);

        public TumBildirimlerForm() : this(null) { }

        /// <param name="sayfaVar">Verilen menü sayfası bu kullanıcıda açılabiliyor mu? null ise sayfa açılmaz.</param>
        public TumBildirimlerForm(Func<string, bool> sayfaVar)
        {
            this.sayfaVar = sayfaVar ?? (s => false);
            Text = "Bildirimler";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(560, 640);
            Tema.Uygula(this);
            BackColor = Tema.Yuzey;

            Label baslik = new Label
            {
                Text = "Tüm bildirimler", Font = baslikFont, ForeColor = Tema.Metin, AutoSize = true, Location = new Point(12, 14)
            };
            lnkOkundu = new LinkLabel
            {
                Text = "Tümünü okundu say", AutoSize = true, Font = new Font("Segoe UI", 9.75F), LinkColor = Tema.HesapMenuIkon,
                ActiveLinkColor = Tema.HesapMenuIkon,
                LinkBehavior = LinkBehavior.HoverUnderline, TabIndex = 2
            };
            lnkOkundu.LinkClicked += (o, e) => TumunuOkunduSay();

            Panel sekmePaneli = new Panel { Location = new Point(16, 54), Size = new Size(528, 34), BackColor = Tema.Yuzey, TabIndex = 0 };
            for (int i = 0; i < Sekmeler.Length; i++)
            {
                haplar[i] = new SekmeHapi { Text = Sekmeler[i], Checked = i == 0, TabIndex = i, Height = 32 };
                haplar[i].CheckedChanged += (o, e) => { if (((SekmeHapi)o).Checked && IsHandleCreated) Yenile(); };
            }
            sekmePaneli.Controls.AddRange(haplar);

            liste = new BildirimListesi(true) { Location = new Point(0, 101), Size = new Size(560, 640 - 101 - 41), TabIndex = 1 };
            liste.ZamanEki = b => this.sayfaVar(b.HedefSayfa) ? " · " + Yonelme(b.HedefSayfa) + " git" : "";
            liste.Secildi += Sec;
            lblBos = new Label
            {
                Bounds = liste.Bounds, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Tema.IkincilMetin, Font = bosFont, Visible = false
            };
            Label alt = new Label
            {
                Text = "Bildirime tıklayınca ilgili sayfa açılır.", ForeColor = Tema.IkincilMetin,
                Bounds = new Rectangle(14, 600, 532, 40), TextAlign = ContentAlignment.MiddleLeft
            };
            Controls.AddRange(new Control[] { sekmePaneli, liste, lblBos, lnkOkundu, baslik, alt });
            lnkOkundu.Location = new Point(546 - lnkOkundu.Width, 20);
        }

        protected override void Dispose(bool disposing)
        {
            Font baglanti = lnkOkundu.Font;
            base.Dispose(disposing);
            if (disposing) { baslikFont.Dispose(); bosFont.Dispose(); baglanti.Dispose(); }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Yenile();
            ActiveControl = liste.Visible ? (Control)liste : haplar[0];
            if (liste.Visible) liste.SelectedIndex = 0;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen p = new Pen(Tema.Kenarlik))
            {
                e.Graphics.DrawLine(p, 0, 100, Width, 100);
                e.Graphics.DrawLine(p, 0, 599, Width, 599);
            }
        }

        protected override bool ProcessDialogKey(Keys tus)
        {
            if (tus == Keys.Escape) { Close(); return true; }
            return base.ProcessDialogKey(tus);
        }

        private void Yenile() { ListeBicimi.Calistir(this, "Bildirimler yüklenemedi", Listele); }

        private void Listele()
        {
            int ben = Oturum.KullaniciId ?? 0;
            int secili = Math.Max(0, Array.FindIndex(haplar, h => h.Checked));
            List<Bildirim> tumu = islemler.Tumu(ben, BildirimIslemleri.SekmeTumu);
            List<Bildirim> gosterilen = secili == 0 ? tumu : islemler.Tumu(ben, Sekmeler[secili]);
            int okunmamis = tumu.FindAll(b => !b.Okundu).Count;

            haplar[0].Text = Sekmeler[0] + " (" + tumu.Count + ")";
            haplar[1].Text = Sekmeler[1] + " (" + okunmamis + ")";
            int x = 0;
            foreach (SekmeHapi h in haplar)
            {
                h.Width = h.TercihEdilenGenislik;
                h.Left = x;
                x += h.Width + 8;
            }
            if (okunmamis == 0 && lnkOkundu.Focused) haplar[secili].Focus();
            lnkOkundu.Visible = okunmamis > 0;

            bool bos = gosterilen.Count == 0;
            if (bos && liste.Focused) haplar[secili].Focus();
            liste.Doldur(gosterilen);
            liste.Visible = !bos;
            lblBos.Text = secili == 0 || secili == 1 ? "Yeni bildirim yok" : "Bu bölümde bildirim yok";
            lblBos.Visible = bos;
        }

        private void Sec(Bildirim b)
        {
            bool acilir = sayfaVar(b.HedefSayfa);
            bool tamam = ListeBicimi.Calistir(this, "Bildirim güncellenemedi", () =>
            {
                if (!b.Okundu) islemler.OkunduYap(Oturum.KullaniciId ?? 0, b.BildirimId);
                if (!acilir) Listele();
            });
            if (!tamam || !acilir) return;
            SecilenSayfa = b.HedefSayfa;
            Close();
        }

        private void TumunuOkunduSay()
        {
            ListeBicimi.Calistir(this, "Bildirimler güncellenemedi", () =>
            {
                islemler.TumunuOkunduYap(Oturum.KullaniciId ?? 0);
                Listele();
            });
        }

        /// <summary>"Hasarlar" → "Hasarlar'a" (… git).</summary>
        private static string Yonelme(string sayfa)
        {
            switch (sayfa)
            {
                case "Poliçeler": case "Ödemeler": case "Poliçelerim": case "Ödemelerim": return sayfa + "'e";
                case "Hesap ayarları": return "Hesap ayarları'na";
                default: return sayfa + "'a";
            }
        }

        /// <summary>Hap biçimli sekme: seçiliyse dolu yeşil. Oklarla gezilir (RadioButton).</summary>
        private class SekmeHapi : RadioButton
        {
            private static readonly Font Normal = new Font("Segoe UI", 9.75F), Kalin = new Font("Segoe UI Semibold", 9.75F);
            private bool uzerinde;

            public SekmeHapi()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
                AutoSize = false;
                Cursor = Cursors.Hand;
            }

            public int TercihEdilenGenislik
            {
                get { return TextRenderer.MeasureText(Text, Kalin, Size.Empty, TextFormatFlags.NoPadding).Width + 28; }
            }

            protected override void OnMouseEnter(EventArgs e) { uzerinde = true; base.OnMouseEnter(e); Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { uzerinde = false; base.OnMouseLeave(e); Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Tema.Yuzey);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath yol = Tema.YuvarlakYol(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), (Height - 2) / 2f))
                using (SolidBrush b = new SolidBrush(Checked ? Tema.Ana : uzerinde ? Tema.SatirZemini : Tema.Yuzey))
                using (Pen p = new Pen(Checked ? Tema.Ana : Tema.Koyu ? Tema.Kenarlik : Tema.KutuKenari))
                {
                    g.FillPath(b, yol);
                    g.DrawPath(p, yol);
                }
                if (Focused && ShowFocusCues)
                    using (GraphicsPath yol = Tema.YuvarlakYol(new RectangleF(3f, 3f, Width - 6.5f, Height - 6.5f), (Height - 7) / 2f))
                    using (Pen p = new Pen(Checked ? Color.White : Tema.Ana, 1.5f)) g.DrawPath(p, yol);
                TextRenderer.DrawText(g, Text, Checked ? Kalin : Normal, ClientRectangle, Checked ? Color.White : Tema.Metin,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
        }
    }
}
