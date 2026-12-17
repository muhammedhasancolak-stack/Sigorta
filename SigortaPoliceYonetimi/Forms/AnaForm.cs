using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Ana pencere: solda rol bazlı menü, sağda seçilen ekran. Açılışta özet ekranı gelir.
    /// Acente: müşteri, poliçe, hasar bildirimi · Hasar uzmanı: poliçe listesi, hasar kararı · Yönetici: hepsi.
    /// Liste ekranları sağ tarafa yerleşir; ekle/güncelle formları her zaman ayrı pencerede açılır.
    /// </summary>
    public partial class AnaForm : Form
    {
        /// <summary>Kullanıcı "Oturumu kapat" dediyse true; Program giriş ekranına döner.</summary>
        public bool OturumKapatildi { get; private set; }

        /// <summary>Kullanıcı açık/koyu modu değiştirdiyse true; Program pencereyi yeni renklerle yeniden açar.</summary>
        public bool TemaDegisti { get; private set; }

        /// <summary>Pencere kapanırken açık olan ekran (tema değişince aynı ekrana dönülür).</summary>
        public string AcikSayfa { get; private set; }

        // Tema değişince pencere aynı yerde ve boyutta açılsın
        private static Rectangle? sonKonum;
        private static FormWindowState sonDurum = FormWindowState.Maximized;   // ilk açılışta tam ekran

        /// <summary>Sol menüdeki bir ekran.</summary>
        private class Sayfa
        {
            public string Anahtar, Baslik;
            public char Ikon;
            public bool Gorunur;
            public Func<Control> Olustur;   // null ise yalnızca Tikla çalışır
            public Action Tikla;
            public MenuOgesi Oge;
        }

        private readonly List<Sayfa> sayfalar = new List<Sayfa>();
        private readonly string ilkSayfa;
        private bool sayfaDegisiyor;
        private MenuOgesi ogeTema, ogeGoogle;

        public AnaForm() : this(null) { }

        /// <param name="acilacakSayfa">Açılışta gösterilecek ekran; null ise özet.</param>
        public AnaForm(string acilacakSayfa)
        {
            InitializeComponent();
            Tema.Uygula(this);
            ilkSayfa = acilacakSayfa ?? "Özet";

            pnlMenu.BackColor = Tema.MenuZemini;
            pnlIcerik.BackColor = Tema.SayfaZemini;
            pnlSayfa.BackColor = Tema.SayfaZemini;
            pnlSayfa.Padding = new Padding(16, 0, 16, 12);
            pnlSayfa.Resize += (o, e) => SayfayiBoyutla();
            lblSayfaBaslik.ForeColor = Tema.KoyuAna;
            lblSayfaBaslik.BackColor = Tema.SayfaZemini;

            if (sonKonum.HasValue)
            {
                StartPosition = FormStartPosition.Manual;
                Bounds = sonKonum.Value;
            }
            WindowState = sonDurum;
        }

        private void AnaForm_Load(object sender, EventArgs e)
        {
            SayfalariTanimla();
            MenuyuOlustur();
            DurumuYaz();
            SayfaAc(sayfalar.Any(s => s.Anahtar == ilkSayfa && s.Gorunur) ? ilkSayfa : "Özet");
        }

        private void DurumuYaz()
        {
            string baglanti;
            try
            {
                baglanti = new VeriTabani().BaglantiyiTest() ? "Veritabanı bağlı" : "Veritabanına bağlanılamadı (App.config'i kontrol edin)";
            }
            catch (Exception ex)
            {
                baglanti = ex.Message;
            }
            string kullanici = Oturum.Aktif == null ? "Giriş yapılmadı" : Oturum.Aktif.ToString();
            lblDurum.Text = "Kullanıcı: " + kullanici + "  |  " + baglanti + "  |  Sürüm 0.8";
        }

        /// <summary>Rol bazlı menü: kullanıcının yetkisi olmayan ekranlar menüde hiç görünmez.</summary>
        private void SayfalariTanimla()
        {
            bool acente = Oturum.Yetkili(KullaniciRolu.Acente);
            bool yonetici = Oturum.Yetkili();   // yalnızca yönetici için true
            // Poliçe listesi, prim listesi ve hasarlar tüm rollere açık (hasar uzmanı inceleme yapar).

            Ekle("Özet", "Özet", Tema.Ikon.Ev, true, () =>
            {
                OzetPaneli p = new OzetPaneli();
                p.SayfaIstendi += SayfaAc;
                return p;
            });
            Ekle("Müşteriler", "Müşteriler", Tema.Ikon.Kisiler, acente, () => new MusteriListeForm());
            Ekle("Poliçeler", "Poliçeler", Tema.Ikon.Belge, true, () => new PoliceListeForm());
            Ekle("Prim listesi", "Prim listesi (çok şekillilik)", Tema.Ikon.Liste, true, () => new PrimListesiForm());
            Ekle("Hasarlar", "Hasarlar", Tema.Ikon.Araba, true, () => new HasarListeForm());
            Ekle("Ödemeler", "Ödemeler", Tema.Ikon.Kart, acente, null).Tikla = () =>
                MessageBox.Show("Ödemeler ekranı sonraki sürümde eklenecek.", "Geliştirme aşamasında",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            Ekle("Raporlar", "Raporlar", Tema.Ikon.Rapor, yonetici, () => new RaporForm());
            Ekle("Tarifeler", "Prim tarifeleri", Tema.Ikon.Etiket, yonetici, () => new TarifeForm());
        }

        private Sayfa Ekle(string anahtar, string baslik, char ikon, bool gorunur, Func<Control> olustur)
        {
            Sayfa s = new Sayfa { Anahtar = anahtar, Baslik = baslik, Ikon = ikon, Gorunur = gorunur, Olustur = olustur };
            sayfalar.Add(s);
            return s;
        }

        // ---------------- Sol menü ----------------

        private void MenuyuOlustur()
        {
            pnlMenu.Controls.Clear();

            // Üst: logo ve uygulama adı
            Panel logo = new Panel { Dock = DockStyle.Top, Height = 92, BackColor = Tema.MenuZemini };
            PictureBox resim = new PictureBox { Image = Logo.Ciz(44), Size = new Size(44, 44), Location = new Point(20, 24), BackColor = Color.Transparent };
            Label ad = new Label
            {
                Text = "Sigorta360", AutoSize = true, Location = new Point(72, 24),
                Font = new Font("Segoe UI Semibold", 15F), ForeColor = Tema.MenuMetin, BackColor = Color.Transparent
            };
            Label alt = new Label
            {
                Text = "Poliçe yönetimi", AutoSize = true, Location = new Point(74, 52),
                ForeColor = Tema.MenuIkincilMetin, BackColor = Color.Transparent
            };
            logo.Controls.AddRange(new Control[] { resim, ad, alt });

            // Orta: ekranlar (Dock=Top öğeler ters sırada eklenir)
            Panel orta = new Panel { Dock = DockStyle.Fill, BackColor = Tema.MenuZemini, Padding = new Padding(0, 8, 0, 0) };
            foreach (Sayfa s in sayfalar.Where(x => x.Gorunur).Reverse())
            {
                Sayfa sayfa = s;
                s.Oge = new MenuOgesi(s.Ikon, s.Anahtar, 40);
                s.Oge.Click += (o, e) => SayfaAc(sayfa.Anahtar);
                orta.Controls.Add(s.Oge);
            }

            // Alt: kullanıcı bilgisi ve hesap işlemleri
            Panel altKisim = new Panel { Dock = DockStyle.Bottom, Height = 192, BackColor = Tema.MenuZemini };
            MenuOgesi ogeCikis = new MenuOgesi(Tema.Ikon.GirisKapisi, "Oturumu kapat", 32);
            MenuOgesi ogeHakkinda = new MenuOgesi(Tema.Ikon.Bilgi, "Hakkında", 32);
            ogeGoogle = new MenuOgesi(Tema.Ikon.Eposta, "Google hesabımı bağla", 32);
            ogeTema = new MenuOgesi(Tema.Koyu ? Tema.Ikon.Gunes : Tema.Ikon.Ay, Tema.Koyu ? "Açık tema" : "Koyu tema", 32);
            ogeCikis.Click += (o, e) => { OturumKapatildi = true; Close(); };
            ogeHakkinda.Click += (o, e) => Hakkinda();
            ogeGoogle.Click += GoogleBagla_Click;
            MenuOgesi ogeTelefon = new MenuOgesi(Tema.Ikon.Telefon, "Telefonumu bağla", 32);
            ogeTelefon.Click += (o, e) => { using (TelefonBaglaForm f = new TelefonBaglaForm()) f.ShowDialog(this); };
            ogeTema.Click += (o, e) =>
            {
                Tema.KoyuModAyarla(!Tema.Koyu);
                TemaDegisti = true;
                Close();
            };
            // 0.9: koyu tema düğmesi gizli (koyu mod sonra eklenecek)
            foreach (MenuOgesi o in new[] { ogeCikis, ogeHakkinda, ogeTelefon, ogeGoogle }) altKisim.Controls.Add(o);

            Panel kullanici = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Tema.MenuZemini };
            kullanici.Paint += (o, e) =>
            {
                using (Pen p = new Pen(Color.FromArgb(50, 255, 255, 255))) e.Graphics.DrawLine(p, 20, 0, kullanici.Width - 20, 0);
            };
            Label kAd = new Label
            {
                Text = Oturum.Aktif == null ? "" : Oturum.Aktif.AdSoyad, AutoEllipsis = true,
                Location = new Point(20, 12), Size = new Size(200, 22),
                Font = new Font("Segoe UI Semibold", 10F), ForeColor = Tema.MenuMetin
            };
            Label kRol = new Label
            {
                Text = Oturum.Aktif == null ? "" : Oturum.Aktif.RolAdi,
                Location = new Point(20, 35), Size = new Size(200, 20), ForeColor = Tema.MenuIkincilMetin
            };
            kullanici.Controls.AddRange(new Control[] { kAd, kRol });
            altKisim.Controls.Add(kullanici);

            pnlMenu.Controls.Add(orta);
            pnlMenu.Controls.Add(altKisim);
            pnlMenu.Controls.Add(logo);
        }

        /// <summary>
        /// Seçilen ekranı sağ tarafa yerleştirir. Liste formları pencere çerçevesi olmadan gömülür
        /// (kendi "Kapat" butonları gizlenir); formun kendisi ve iş kodu değişmez.
        /// </summary>
        private void SayfaAc(string anahtar)
        {
            Sayfa s = sayfalar.FirstOrDefault(x => x.Anahtar == anahtar && x.Gorunur);
            if (s == null) return;
            if (s.Olustur == null)
            {
                if (s.Tikla != null) s.Tikla();
                return;
            }

            Cursor = Cursors.WaitCursor;
            pnlSayfa.SuspendLayout();
            sayfaDegisiyor = true;
            foreach (Control eski in pnlSayfa.Controls.Cast<Control>().ToArray())
            {
                pnlSayfa.Controls.Remove(eski);
                eski.Dispose();
            }
            sayfaDegisiyor = false;

            Control yeni = s.Olustur();
            Form f = yeni as Form;
            if (f != null)
            {
                f.TopLevel = false;
                f.FormBorderStyle = FormBorderStyle.None;
                f.Dock = DockStyle.None;
                foreach (Control kapat in f.Controls.Find("btnKapat", true))
                {
                    kapat.Visible = false;
                    // "Dışa aktar" hemen solundaysa, boş kalan Kapat yerine kayar
                    foreach (Control aktar in kapat.Parent.Controls.Find("btnDisariAktar", false))
                        if (aktar.Right + 8 == kapat.Left) aktar.Left = kapat.Right - aktar.Width;
                }
                f.FormClosed += (o, e) =>
                {
                    if (!sayfaDegisiyor && !IsDisposed) BeginInvoke(new Action(() => SayfaAc("Özet")));
                };
            }
            pnlSayfa.Controls.Add(yeni);
            yeni.Show();
            gomuluForm = f;
            gerekliGenislik = f == null ? 0 : GerekliGenislik(f);
            pnlSayfa.AutoScroll = f != null;
            SayfayiBoyutla();
            pnlSayfa.ResumeLayout();
            Cursor = Cursors.Default;

            AcikSayfa = s.Anahtar;
            lblSayfaBaslik.Text = s.Baslik;
            foreach (Sayfa x in sayfalar.Where(x => x.Oge != null)) x.Oge.Secili = x == s;
        }

        private Form gomuluForm;
        private int gerekliGenislik;

        /// <summary>
        /// Gömülü formu sağ alana yayar. Alan, formun sıkışmadan sığacağı genişlikten darsa form o genişlikte kalır
        /// ve yatay kaydırma çubuğu çıkar (butonlar üst üste binmez; küçük ekran ve projeksiyon için).
        /// </summary>
        private void SayfayiBoyutla()
        {
            if (gomuluForm == null || gomuluForm.IsDisposed) return;
            Padding p = pnlSayfa.Padding;
            int genislik = pnlSayfa.ClientSize.Width - p.Horizontal;
            int yukseklik = pnlSayfa.ClientSize.Height - p.Vertical;
            bool dar = genislik < gerekliGenislik;
            if (dar) yukseklik -= SystemInformation.HorizontalScrollBarHeight;
            gomuluForm.SetBounds(p.Left + pnlSayfa.AutoScrollPosition.X, p.Top + pnlSayfa.AutoScrollPosition.Y,
                Math.Max(genislik, gerekliGenislik), Math.Max(yukseklik, 360));
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            SayfayiBoyutla();
        }

        /// <summary>
        /// Formun en dar hâli: sağa yapışık butonlar, soldaki kutuların (arama vb.) üstüne binmeyecek kadar geniş olmalı.
        /// İç içe paneller de taranır.
        /// </summary>
        private static int GerekliGenislik(Control kap)
        {
            int gerekli = 0, kapGenislik = kap.ClientSize.Width;
            foreach (Control c in kap.Controls)
            {
                if (!c.Visible) continue;
                bool yayilir = c.Dock == DockStyle.Fill || c.Dock == DockStyle.Top || c.Dock == DockStyle.Bottom
                               || (c.Dock == DockStyle.None && (c.Anchor & AnchorStyles.Left) != 0 && (c.Anchor & AnchorStyles.Right) != 0);
                if (yayilir && c.HasChildren && !(c is DataGridView))
                    gerekli = Math.Max(gerekli, GerekliGenislik(c) + (kapGenislik - c.Width));

                bool sagaYapisik = c.Dock == DockStyle.None && (c.Anchor & AnchorStyles.Right) != 0 && (c.Anchor & AnchorStyles.Left) == 0;
                if (!sagaYapisik) continue;
                int solSinir = 0;
                foreach (Control d in kap.Controls)
                {
                    if (d == c || !d.Visible || d.Dock != DockStyle.None || (d.Anchor & AnchorStyles.Right) != 0) continue;
                    if (d.Top < c.Bottom && d.Bottom > c.Top) solSinir = Math.Max(solSinir, d.Right);
                }
                gerekli = Math.Max(gerekli, solSinir + 10 + (kapGenislik - c.Left));
            }
            return gerekli;
        }

        private void AnaForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            sonDurum = WindowState == FormWindowState.Minimized ? FormWindowState.Normal : WindowState;
            sonKonum = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            AnaForm_FormClosing(this, e);
            base.OnFormClosing(e);
        }

        // ---------------- Hesap işlemleri ----------------

        /// <summary>Oturumdaki kullanıcıya Gmail hesabını bağlar; sonraki girişlerde "Google ile giriş" kullanılabilir.</summary>
        private async void GoogleBagla_Click(object sender, EventArgs e)
        {
            if (Oturum.Aktif == null || !ogeGoogle.Enabled) return;
            if (!GoogleGiris.Ayarli)
            {
                MessageBox.Show("Google ile giriş henüz ayarlanmamış (GoogleGiris.config, bkz. docs/GOOGLE_GIRIS.md).",
                    "Google hesabı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            KullaniciIslemleri islemler = new KullaniciIslemleri();
            string mevcut = islemler.BagliGoogleHesabi(Oturum.Aktif.KullaniciId);
            if (mevcut != null && MessageBox.Show("Bu kullanıcıya bağlı Google hesabı: " + mevcut
                    + "\n\nBaşka bir hesapla değiştirmek ister misiniz?", "Google hesabı",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            ogeGoogle.Enabled = false;
            lblDurum.Text = "Tarayıcıda Google girişi bekleniyor…";
            try
            {
                string eposta = await new GoogleGiris().EpostaAlAsync(TimeSpan.FromMinutes(2));
                Activate();
                islemler.GoogleHesabiBagla(Oturum.Aktif.KullaniciId, eposta);
                MessageBox.Show(eposta + " hesabı " + Oturum.Aktif.AdSoyad + " kullanıcısına bağlandı.\n"
                    + "Artık giriş ekranında \"Google ile giriş yap\" düğmesini kullanabilirsiniz.",
                    "Google hesabı bağlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (OperationCanceledException)
            {
                MessageBox.Show("Google girişi iptal edildi.", "Google hesabı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Google hesabı bağlanamadı:\n" + ex.Message, "Google hesabı",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                if (!IsDisposed)
                {
                    ogeGoogle.Enabled = true;
                    DurumuYaz();
                }
            }
        }

        private void Hakkinda()
        {
            MessageBox.Show(
                "Sigorta360 – Sigorta Poliçe Yönetimi\n\n" +
                "Nesne Yönelimli Programlama Dersi Projesi\n" +
                "Muhammet Hasan Ali ÇOLAK – 363425016",
                "Hakkında",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        /// <summary>Sol menüdeki tek satır: ikon + yazı; seçiliyse solda mavi çizgi.</summary>
        private class MenuOgesi : Control
        {
            private readonly char ikon;
            private readonly Font kalin;
            private bool secili, uzerinde;

            public MenuOgesi(char ikon, string yazi, int yukseklik)
            {
                this.ikon = ikon;
                Text = yazi;
                Height = yukseklik;
                Dock = DockStyle.Top;
                Cursor = Cursors.Hand;
                Font = new Font("Segoe UI", yukseklik >= 40 ? 10.5F : 9.5F);
                kalin = new Font(Font, FontStyle.Bold);
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            }

            public bool Secili
            {
                get { return secili; }
                set { secili = value; Invalidate(); }
            }

            protected override void OnMouseEnter(EventArgs e) { uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { uzerinde = false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Color zemin = secili ? Tema.MenuSecili : uzerinde && Enabled ? Tema.MenuUzerinde : Tema.MenuZemini;
                e.Graphics.Clear(zemin);
                if (secili)
                    using (SolidBrush b = new SolidBrush(Tema.MenuCizgi)) e.Graphics.FillRectangle(b, 0, 6, 4, Height - 12);

                Color yazi = !Enabled ? Tema.MenuIkincilMetin : secili ? Tema.MenuMetin : Color.FromArgb(225, 235, 248);
                int ikonBoyu = Height >= 40 ? 20 : 18;
                using (Bitmap ik = Tema.IkonResmi(ikon, secili ? Tema.MenuCizgi : yazi, ikonBoyu))
                    e.Graphics.DrawImage(ik, 22, (Height - ikonBoyu) / 2);
                TextRenderer.DrawText(e.Graphics, Text, secili ? kalin : Font,
                    new Rectangle(54, 0, Width - 60, Height), yazi,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            }
        }
    }
}
