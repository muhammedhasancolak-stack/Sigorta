using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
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
        /// <summary>Uygulama sürümü (Hesap ayarları ve Hakkında'da görünür).</summary>
        public const string Surum = "1.0";

        /// <summary>Kullanıcı "Oturumu kapat" dediyse true; Program giriş ekranına döner.</summary>
        public bool OturumKapatildi { get; private set; }

        /// <summary>Oturumu kapatır: ana pencere kapanır, giriş ekranına dönülür.</summary>
        public void OturumuKapat()
        {
            OturumKapatildi = true;
            Close();
        }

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
            public string Grup, Anahtar, Baslik;   // Grup: sol menüdeki bölüm başlığı (Genel / Kayıtlar / Finans)
            public char Ikon;
            public bool Gorunur;
            public bool MenudeGoster = true;   // false: sol menüde yok (ör. Hesap ayarları, hesap kartından açılır)
            public Func<Control> Olustur;   // null ise yalnızca Tikla çalışır
            public MenuOgesi Oge;
        }

        private readonly List<Sayfa> sayfalar = new List<Sayfa>();
        private readonly string ilkSayfa;
        private bool sayfaDegisiyor;
        private Label lblBaglanti;   // veritabanına bağlanılamazsa üst çubukta kırmızı uyarı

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
            statusStrip1.Visible = false;   // 0.9: alt durum çubuğu kaldırıldı (bilgiler Hesap ayarları'nda)
            UstCubuguKur();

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

        /// <summary>Veritabanına bağlanılamıyorsa üst çubukta kırmızı uyarı gösterir.</summary>
        private void DurumuYaz()
        {
            bool bagli;
            try { bagli = new VeriTabani().BaglantiyiTest(); }
            catch (Exception) { bagli = false; }
            lblBaglanti.Visible = !bagli;
        }

        /// <summary>Üst çubuk: solda sayfa başlığı, sağda bildirim zili.</summary>
        private void UstCubuguKur()
        {
            Panel ust = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Tema.Yuzey, Tag = Tema.TemaDisi };
            ust.Paint += (o, e) =>
            {
                using (Pen p = new Pen(Tema.Kenarlik)) e.Graphics.DrawLine(p, 0, ust.Height - 1, ust.Width, ust.Height - 1);
            };
            pnlIcerik.Controls.Remove(lblSayfaBaslik);
            lblSayfaBaslik.Dock = DockStyle.Fill;
            lblSayfaBaslik.Padding = new Padding(28, 0, 0, 0);
            lblSayfaBaslik.ForeColor = Tema.Metin;
            lblSayfaBaslik.BackColor = Tema.Yuzey;

            // Sağ taraf ayrı panelde: başlık yazısıyla üst üste binmez
            Panel sag = new Panel { Dock = DockStyle.Right, Width = 96, BackColor = Tema.Yuzey };
            // Sayı rozeti düğmenin sağ üstüne taşar: kontrol 6 px daha yüksek ve geniştir
            zil = new ZilButonu();
            zil.Location = new Point(sag.Width - 28 - ZilButonu.Dugme, (ust.Height - ZilButonu.Dugme) / 2 - ZilButonu.Tasma);
            sag.Controls.Add(zil);
            BildirimleriBagla();

            lblBaglanti = new Label
            {
                Text = "Veritabanına ulaşılamıyor", Visible = false,
                ForeColor = Tema.Hata, BackColor = Tema.Yuzey, Font = Tema.KalinYazi, Dock = DockStyle.Right,
                AutoSize = false, Width = 340, TextAlign = ContentAlignment.MiddleRight
            };

            ust.Controls.Add(lblSayfaBaslik);
            ust.Controls.Add(lblBaglanti);
            ust.Controls.Add(sag);
            ust.TabIndex = 0;   // Tab sırası: sol menü, zil, sayfa
            pnlSayfa.TabIndex = 1;
            pnlIcerik.Controls.Add(ust);
            ust.SendToBack();   // Dock sırası: üst çubuk en üstte, sayfa altında dolsun
        }

        // ---------------- Bildirimler (zil) ----------------

        private const int ZilPaneliAdet = 5;
        private ZilButonu zil;
        private Timer zilSaati;
        private Task zilSirasi = Task.FromResult(0);   // bildirim işleri sırayla çalışır; eski sonuç yenisinin üstüne yazılmaz

        /// <summary>Zilin olaylarını ve 60 saniyelik yenilemeyi kurar; form kapanınca yenileme durur.</summary>
        private void BildirimleriBagla()
        {
            zil.Aciliyor += () => BildirimIsi(null, false);
            zil.TumunuOkunduSay += () => BildirimIsi((b, ben) => b.TumunuOkunduYap(ben), true);
            zil.TumunuGor += TumBildirimleriAc;
            zil.Secildi += b =>
            {
                if (!b.Okundu) BildirimIsi((i, ben) => i.OkunduYap(ben, b.BildirimId), true);
                SayfaAc(b.HedefSayfa);   // sayfa bu rolde yoksa bir şey açılmaz
            };

            zilSaati = new Timer { Interval = 60000 };
            zilSaati.Tick += (o, e) => { if (zilSirasi.IsCompleted) BildirimIsi(null, false); };
            Shown += (o, e) => { BildirimIsi(null, false); zilSaati.Start(); };
            FormClosed += (o, e) => zilSaati.Stop();
            Disposed += (o, e) => zilSaati.Dispose();
        }

        /// <summary>
        /// Arka planda verilen işi yapar, eksik bildirimleri yazar, sonra zili yeniler. Veritabanı yoksa zil olduğu gibi kalır;
        /// yalnız kullanıcının başlattığı iş yapılamazsa uyarı gösterilir.
        /// </summary>
        private async void BildirimIsi(Action<BildirimIslemleri, int> once, bool kullaniciIstedi)
        {
            Kullanici ben = Oturum.Aktif;
            if (ben == null) return;
            int sayi = 0;
            List<Bildirim> son = null;
            Task gorev = zilSirasi.ContinueWith(t =>
            {
                BildirimIslemleri b = new BildirimIslemleri();
                if (once != null) once(b, ben.KullaniciId);
                else b.Uret(ben);
                sayi = b.OkunmamisSayisi(ben.KullaniciId);
                son = b.SonBildirimler(ben.KullaniciId, ZilPaneliAdet);
            }, TaskScheduler.Default);
            zilSirasi = gorev;
            try
            {
                await gorev;
                if (!IsDisposed && !Disposing) zil.Goster(son, sayi);
            }
            catch (Exception)
            {
                if (kullaniciIstedi && !IsDisposed && !Disposing && Visible)
                    Mesaj.Uyari(this, "Bildirimler güncellenemedi", "Veritabanı bağlantısını kontrol edip yeniden deneyin.");
            }
        }

        private void TumBildirimleriAc()
        {
            string sayfa;
            using (TumBildirimlerForm f = new TumBildirimlerForm(a => sayfalar.Any(s => s.Anahtar == a && s.Gorunur)))
            {
                f.ShowDialog(this);
                sayfa = f.SecilenSayfa;
            }
            BildirimIsi(null, false);
            if (sayfa != null) SayfaAc(sayfa);
        }

        /// <summary>Rol bazlı menü: kullanıcının yetkisi olmayan ekranlar menüde hiç görünmez.</summary>
        private void SayfalariTanimla()
        {
            bool acente = Oturum.Yetkili(KullaniciRolu.Acente);
            bool yonetici = Oturum.Yetkili();   // yalnızca yönetici için true
            if (Oturum.MusteriMi) { MusteriSayfalariniTanimla(); return; }
            // Poliçe listesi, prim listesi ve hasarlar tüm rollere açık (hasar uzmanı inceleme yapar).

            Ekle(GrupGenel, "Özet", "Özet", Tema.Ikon.Ev, true, () =>
            {
                OzetPaneli p = new OzetPaneli();
                p.SayfaIstendi += SayfaAc;
                return p;
            });
            Ekle(GrupKayitlar, "Müşteriler", "Müşteriler", Tema.Ikon.Kisiler, acente, () => new MusteriListeForm());
            Ekle(GrupKayitlar, "Poliçeler", "Poliçeler", Tema.Ikon.Belge, true, () => new PoliceListeForm());
            Ekle(GrupKayitlar, "Prim listesi", "Prim listesi", Tema.Ikon.Liste, true, () => new PrimListesiForm());
            Ekle(GrupKayitlar, "Hasarlar", "Hasarlar", Tema.Ikon.Araba, true, () => new HasarListeForm());
            Ekle(GrupFinans, "Ödemeler", "Ödemeler", Tema.Ikon.Kart, acente, () => new OdemeListeForm());
            Ekle(GrupFinans, "Raporlar", "Raporlar", Tema.Ikon.Rapor, yonetici, () => new RaporForm());
            Ekle(GrupFinans, "Tarifeler", "Prim tarifeleri", Tema.Ikon.Etiket, yonetici, () => new TarifeForm());
            Ekle(GrupYonetim, "Kullanıcılar", "Kullanıcılar", Tema.Ikon.Hesap, yonetici, () => new KullaniciListeForm());
            Ekle(GrupGenel, "Hesap ayarları", "Hesap ayarları", Tema.Ikon.Ayar, true, () => new HesapAyarlariPaneli()).MenudeGoster = false;
        }

        /// <summary>Müşteri menüsü: personel ekranlarından ayrı, yalnız kendi kayıtları. Ana sayfanın anahtarı "Özet"tir (varsayılan sayfa).</summary>
        private void MusteriSayfalariniTanimla()
        {
            Ekle(GrupGenel, "Özet", "Ana sayfa", Tema.Ikon.Ev, true, () =>
            {
                MusteriOzetPaneli p = new MusteriOzetPaneli();
                p.SayfaIstendi += SayfaAc;
                return p;
            });
            Ekle(GrupKayitlar, "Poliçelerim", "Poliçelerim", Tema.Ikon.Belge, true, () => new MusteriKayitlarPaneli("Poliçelerim"));
            Ekle(GrupKayitlar, "Hasarlarım", "Hasarlarım", Tema.Ikon.Araba, true, () => new MusteriKayitlarPaneli("Hasarlarım"));
            Ekle(GrupKayitlar, "Ödemelerim", "Ödemelerim", Tema.Ikon.Kart, true, () => new MusteriKayitlarPaneli("Ödemelerim"));
            Ekle(GrupGenel, "Hesap ayarları", "Hesap ayarları", Tema.Ikon.Ayar, true, () => new HesapAyarlariPaneli()).MenudeGoster = false;
        }

        private Sayfa Ekle(string grup, string anahtar, string baslik, char ikon, bool gorunur, Func<Control> olustur)
        {
            Sayfa s = new Sayfa { Grup = grup, Anahtar = anahtar, Baslik = baslik, Ikon = ikon, Gorunur = gorunur, Olustur = olustur };
            sayfalar.Add(s);
            return s;
        }

        // ---------------- Sol menü (Öneri A: beyaz aktif hap + ikon kutuları + grup başlıkları) ----------------

        private const string GrupGenel = "Genel", GrupKayitlar = "Kayıtlar", GrupFinans = "Finans", GrupYonetim = "Yönetim";

        /// <summary>Sol menü renkleri: açık modda yeşil, koyu modda lacivert tonlar (Tema.Koyu'ya göre).</summary>
        private static class MenuRenk
        {
            private static Color Sec(string acik, string koyu) { return ColorTranslator.FromHtml(Tema.Koyu ? koyu : acik); }

            public static Color Yazi { get { return Sec("#F1F8F5", "#E3E9F4"); } }
            public static Color IkonKutusu { get { return Sec("#125A45", "#151F33"); } }
            public static Color Ikon { get { return Sec("#E3F2EC", "#C3CFE3"); } }
            public static Color UzerindeZemin { get { return Sec("#125A45", "#151F33"); } }
            public static Color UzerindeCerceve { get { return Sec("#2A7A61", "#2A3B5C"); } }
            public static Color UzerindeIkonKutusu { get { return Sec("#17664F", "#1B2A45"); } }
            public static Color AktifZemin { get { return Sec("#FFFFFF", "#E8EEF8"); } }
            public static Color AktifYazi { get { return Sec("#0B4F3C", "#0B1220"); } }
            public static Color AktifIkonKutusu { get { return Sec("#0E7C5A", "#3B5F9E"); } }
            public static Color AktifIkon { get { return Color.White; } }
            public static Color GrupYazi { get { return Sec("#A9D3C2", "#8796B0"); } }
            public static Color GrupCizgi { get { return Sec("#2A7A61", "#1E2B44"); } }
            public static Color LogoCizgi { get { return Sec("#1D6852", "#1E2B44"); } }
            public static Color LogoAltYazi { get { return Sec("#9FCBB9", "#8796B0"); } }
            public static Color Rozet { get { return ColorTranslator.FromHtml("#E2A93B"); } }
            public static Color RozetYazi { get { return ColorTranslator.FromHtml("#3A2600"); } }
            public static Color AktifRozet { get { return ColorTranslator.FromHtml("#9A6A12"); } }   // beyaz hapta koyu sarı
            public static Color AktifRozetYazi { get { return Color.White; } }
        }

        private void MenuyuOlustur()
        {
            pnlMenu.Controls.Clear();
            pnlMenu.Width = 240;   // Hasarlar sayfası 1366 genişlikte ancak bu genişlikle sığıyor
            DoubleBufferedYap(pnlMenu);

            // Üst: logo ve uygulama adı, altında ince çizgi
            Panel logo = new Panel { Dock = DockStyle.Top, Height = 86, BackColor = Tema.MenuZemini };
            logo.Paint += (o, e) =>
            {
                using (Pen p = new Pen(MenuRenk.LogoCizgi)) e.Graphics.DrawLine(p, 18, logo.Height - 1, logo.Width - 18, logo.Height - 1);
            };
            PictureBox resim = new PictureBox { Image = Logo.Ciz(38), Size = new Size(38, 38), Location = new Point(20, 22), BackColor = Color.Transparent };
            resim.Disposed += (o, e) => resim.Image.Dispose();   // PictureBox resmini kendisi kapatmaz
            Label ad = new Label
            {
                Text = "Sigorta360", AutoSize = true, Location = new Point(66, 18),
                Font = Tema.Baslik, ForeColor = Tema.MenuMetin, BackColor = Color.Transparent
            };
            Label alt = new Label
            {
                Text = "Poliçe yönetimi", AutoSize = true, Location = new Point(68, 46),
                ForeColor = MenuRenk.LogoAltYazi, BackColor = Color.Transparent
            };
            logo.Controls.AddRange(new Control[] { resim, ad, alt });

            // Orta: grup başlığı + o gruptaki ekranlar. Görünürlük rol listesinden (Sayfa.Gorunur) hesaplanır;
            // Control.Visible form gösterilmeden önce false döndüğü için ona bakılmaz.
            // İçinde görünen ekran kalmayan grubun başlığı ve çizgisi hiç eklenmez (ör. hasar uzmanında Finans).
            Panel orta = new Panel { Dock = DockStyle.Fill, BackColor = Tema.MenuZemini, TabIndex = 0 };
            DoubleBufferedYap(orta);
            List<Control> sirali = new List<Control>();   // yukarıdan aşağıya
            string bekleyenHasar = BekleyenHasarSayisi();
            bool ilkGrup = true;
            foreach (string grup in new[] { GrupGenel, GrupKayitlar, GrupFinans, GrupYonetim })
            {
                List<Sayfa> gruptakiler = sayfalar.Where(x => x.Grup == grup && x.Gorunur && x.MenudeGoster).ToList();
                if (gruptakiler.Count == 0) continue;
                sirali.Add(new GrupBasligi(grup, ilkGrup));
                ilkGrup = false;
                foreach (Sayfa s in gruptakiler)
                {
                    Sayfa sayfa = s;
                    s.Oge = new MenuOgesi(s.Ikon, s.Anahtar) { Rozet = s.Anahtar == "Hasarlar" ? bekleyenHasar : null };
                    s.Oge.Click += (o, e) => SayfaAc(sayfa.Anahtar);
                    s.Oge.Gez += asagi => MenudeGez(sayfa.Oge, asagi);
                    sirali.Add(s.Oge);
                }
            }
            for (int i = 0; i < sirali.Count; i++) sirali[i].TabIndex = i;   // Tab ve oklar göründüğü sırayla gezer
            sirali.Reverse();   // Dock=Top öğeler ters sırada eklenir
            orta.Controls.AddRange(sirali.ToArray());
            // Kısa pencerede satırlar daralır: menünün son öğesi hesap kartının altında kalmasın
            orta.Resize += (o, e) => MenuyuSigdir(orta);

            // Alt: hesap kartı (Forms/HesapKarti.cs); tıklanınca üstünde Hesap ayarları ve Oturumu kapat açılır
            HesapKarti hesap = new HesapKarti(Oturum.Aktif == null ? "" : Oturum.Aktif.AdSoyad,
                                              Oturum.Aktif == null ? "" : Oturum.Aktif.RolAdi);
            hesap.Gez += asagi => MenudeGez(hesap, asagi);
            hesap.HesapAyarlari += () => SayfaAc("Hesap ayarları");
            hesap.OturumuKapat += OturumuKapat;
            const int altUst = 8, altAlt = 14;
            Panel altKisim = new Panel
            {
                TabIndex = 1, Dock = DockStyle.Bottom, Height = hesap.KartYuksekligi + altUst + altAlt,
                BackColor = Tema.MenuZemini, Padding = new Padding(12, altUst, 12, altAlt)
            };
            hesap.Dock = DockStyle.Fill;
            hesap.YukseklikDegisti += () => altKisim.Height = hesap.KartYuksekligi + altUst + altAlt;
            altKisim.Controls.Add(hesap);

            pnlMenu.Controls.Add(orta);
            pnlMenu.Controls.Add(altKisim);
            pnlMenu.Controls.Add(logo);
        }

        /// <summary>Menü satırlarını alana sığacak yükseklikte (36-48 px) dizer; en dar hâli de sığmazsa menü kayar.</summary>
        private static void MenuyuSigdir(Panel orta)
        {
            List<MenuOgesi> ogeler = orta.Controls.OfType<MenuOgesi>().ToList();
            if (ogeler.Count == 0 || orta.Height < 50) return;
            int basliklar = orta.Controls.OfType<GrupBasligi>().Sum(b => b.Height);
            int satir = Math.Max(36, Math.Min(MenuOgesi.SatirYuksekligi, (orta.Height - basliklar) / ogeler.Count));
            orta.SuspendLayout();
            foreach (MenuOgesi oge in ogeler) oge.Height = satir;
            orta.AutoScroll = basliklar + satir * ogeler.Count > orta.Height;
            orta.ResumeLayout();
        }

        /// <summary>Panelin çift tamponlu çizimini açar (DoubleBuffered korumalı olduğu için yansıma ile).</summary>
        private static void DoubleBufferedYap(Control c)
        {
            typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(c, true, null);
        }

        /// <summary>Sol menüde Hasarlar'ın yanında görünen bekleyen hasar sayısı (yoksa boş).</summary>
        private static string BekleyenHasarSayisi()
        {
            if (Oturum.MusteriMi) return null;   // tüm şirketin sayısı müşteriye gösterilmez
            try
            {
                DataRow ozet = new RaporIslemleri().Ozet();
                int n = ozet == null ? 0 : Convert.ToInt32(ozet["BekleyenHasar"]);
                return n > 0 ? (n > 9 ? "9+" : n.ToString()) : null;
            }
            catch (Exception) { return null; }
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
                return;
            }

            // Menüde klavyeyle geziliyorsa odak menüde kalır; fareyle açıldıysa sayfaya geçer (oklar ve Enter listede çalışsın)
            bool odakMenude = pnlMenu.ContainsFocus;
            Control yeni = null;
            Exception hata = null;
            Cursor = Cursors.WaitCursor;
            pnlSayfa.SuspendLayout();
            sayfaDegisiyor = true;
            try
            {
                Control[] eskiler = pnlSayfa.Controls.Cast<Control>().ToArray();
                yeni = s.Olustur();
                Form f = yeni as Form;
                if (f != null)
                {
                    f.TopLevel = false;
                    f.FormBorderStyle = FormBorderStyle.None;
                    f.Dock = DockStyle.None;
                    // Gizlenen Kapat yer kaplamaz: alt çubuk DisariAktarma.SagaYasliDiz ile yeniden dizilir.
                    foreach (Control kapat in f.Controls.Find("btnKapat", true))
                        kapat.Visible = false;
                    f.FormClosed += (o, e) =>
                    {
                        if (!sayfaDegisiyor && !IsDisposed) BeginInvoke(new Action(() => SayfaAc("Özet")));
                    };
                }
                pnlSayfa.Controls.Add(yeni);
                yeni.Show();

                // Eski sayfa ancak yenisi sorunsuz açılınca kapatılır; hata olursa kullanıcı eski sayfada kalır
                foreach (Control eski in eskiler)
                {
                    pnlSayfa.Controls.Remove(eski);
                    eski.Dispose();
                }
                gomuluForm = f;
                // Formun kendi en küçük genişliği de sayılır: alan ondan darsa form kırpılmaz, kaydırma çubuğu çıkar.
                gerekliGenislik = f == null ? 0 : Math.Max(GerekliGenislik(f), f.MinimumSize.Width);
                pnlSayfa.AutoScroll = f != null;
                AcikSayfa = s.Anahtar;
                lblSayfaBaslik.Text = s.Baslik;
                foreach (Sayfa x in sayfalar.Where(x => x.Oge != null)) x.Oge.Secili = x == s;
            }
            catch (Exception ex)
            {
                hata = ex;
                if (yeni != null)
                {
                    pnlSayfa.Controls.Remove(yeni);
                    yeni.Dispose();
                }
            }
            finally
            {
                sayfaDegisiyor = false;
                SayfayiBoyutla();
                pnlSayfa.ResumeLayout();
                Cursor = Cursors.Default;
            }

            if (hata != null)
                Mesaj.Hata(this, s.Baslik + " açılamadı", "Sayfa yüklenirken bir sorun oluştu. Veritabanı bağlantısını kontrol edip yeniden deneyin.\n\nAyrıntı: " + hata.Message);
            else if (!odakMenude)
                SayfayaOdaklan(yeni);
        }

        /// <summary>Odağı sayfanın tablosuna, tablo yoksa ilk öğesine verir.</summary>
        private static void SayfayaOdaklan(Control sayfa)
        {
            DataGridView tablo = sayfa is Form ? TabloBul(sayfa) : null;
            if (tablo != null) tablo.Focus();
            else sayfa.SelectNextControl(sayfa, true, true, true, false);
        }

        private static DataGridView TabloBul(Control kap)
        {
            foreach (Control c in kap.Controls)
            {
                if (!c.Visible) continue;
                DataGridView g = c as DataGridView ?? TabloBul(c);
                if (g != null && g.CanFocus) return g;
            }
            return null;
        }

        /// <summary>Açık sayfanın kısayolları (F5, Ctrl+F, Enter, Delete, Esc) odak nerede olursa olsun buradan iletilir.</summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Control sayfa = pnlSayfa.Controls.Count > 0 ? pnlSayfa.Controls[0] : null;
            return ListeYardimcisi.TusIsle(sayfa, keyData) || base.ProcessCmdKey(ref msg, keyData);
        }

        /// <summary>Sol menüde ↑/↓ ile önceki/sonraki öğeye geçer; sonda başa döner. Hesap kartı da sıraya dahildir.</summary>
        private void MenudeGez(Control oge, bool asagi)
        {
            pnlMenu.SelectNextControl(oge, asagi, true, true, true);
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
                    if (d.Top < c.Bottom && d.Bottom > c.Top)
                    {
                        // Daralabilen kutu (MinimumSize verilmiş, ör. Hasarlar'daki arama) en dar hâliyle sayılır
                        int sagKenar = d.MinimumSize.Width > 0 && d.MinimumSize.Width < d.Width ? d.Left + d.MinimumSize.Width : d.Right;
                        solSinir = Math.Max(solSinir, sagKenar + (KutuCercevesi.Kayitli(d) ? KutuCercevesi.PayX : 0));   // yuvarlak çerçeve kutudan taşar
                    }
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

        /// <summary>
        /// Sol menüdeki grup başlığı (Genel / Kayıtlar / Finans): küçük kalın yazı ve sağına uzanan ince çizgi.
        /// İlk grubun üst boşluğu biraz daha azdır (logo çizgisine yakın dursun).
        /// </summary>
        private class GrupBasligi : Control
        {
            private readonly Font yaziFont = new Font("Segoe UI Semibold", 9F);   // 12 px

            public GrupBasligi(string baslik, bool ilk)
            {
                Text = baslik;
                Height = ilk ? 30 : 32;   // üst boşluk (10/12) + yazı (16) + alt boşluk (4)
                Dock = DockStyle.Top;
                TabStop = false;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                SetStyle(ControlStyles.Selectable, false);   // klavyeyle gezerken atlanır
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) yaziFont.Dispose();
                base.Dispose(disposing);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Tema.MenuZemini);
                const int sol = 20, sag = 20, yaziYuksekligi = 16;
                int ust = Height - 4 - yaziYuksekligi;
                Size olcu = TextRenderer.MeasureText(g, Text, yaziFont, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, Text, yaziFont, new Rectangle(sol, ust, Width - sol - sag, yaziYuksekligi), MenuRenk.GrupYazi,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                int cizgiBasi = sol + olcu.Width + 8, cizgiY = ust + yaziYuksekligi / 2;
                if (cizgiBasi < Width - sag)
                    using (Pen p = new Pen(MenuRenk.GrupCizgi))
                        g.DrawLine(p, cizgiBasi, cizgiY, Width - sag, cizgiY);
            }
        }

        /// <summary>
        /// Sol menüdeki tek satır: 30 px yuvarlak kutuda ikon + 15 px yazı, isteğe bağlı sayı rozeti.
        /// Seçiliyse beyaz hap (koyu yeşil kalın yazı, koyu ikon kutusu ve rozet); üzerindeyse koyu yeşil zemin + ince çerçeve.
        /// </summary>
        private class MenuOgesi : Control
        {
            public const int SatirYuksekligi = 48;           // 44 px hap + üstte/altta 2 px boşluk; kısa pencerede daralır
            private const int HapSol = 12, HapUst = 2;
            private const int KutuSol = HapSol + 7, IkonBoyu = 18;
            private int HapYuksekligi { get { return Height - 2 * HapUst; } }
            private int KutuBoyu { get { return Math.Min(30, HapYuksekligi - 6); } }

            private readonly char ikon;
            private readonly Font normal = new Font("Segoe UI", 11.25F);            // 15 px
            private readonly Font kalin = new Font("Segoe UI", 11.25F, FontStyle.Bold);
            private readonly Font rozetFont = new Font("Segoe UI", 9.75F, FontStyle.Bold);   // 13 px
            private bool secili, uzerinde;

            /// <summary>Sağda rozette gösterilecek sayı (ör. bekleyen hasar); null ise rozet yok.</summary>
            public string Rozet { get; set; }

            /// <summary>↑ (false) ya da ↓ (true) tuşuna basılınca.</summary>
            public event Action<bool> Gez;

            public MenuOgesi(char ikon, string yazi)
            {
                this.ikon = ikon;
                Text = yazi;
                Height = SatirYuksekligi;
                Dock = DockStyle.Top;
                Cursor = Cursors.Hand;
                AccessibleName = yazi;
                AccessibleRole = AccessibleRole.MenuItem;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            }

            public bool Secili
            {
                get { return secili; }
                set { if (secili == value) return; secili = value; Invalidate(); }
            }

            protected override void OnMouseEnter(EventArgs e) { uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { uzerinde = false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
            protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
            protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

            protected override bool IsInputKey(Keys tus)
            {
                return tus == Keys.Up || tus == Keys.Down || tus == Keys.Enter || base.IsInputKey(tus);
            }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { e.Handled = true; OnClick(EventArgs.Empty); }
                else if ((e.KeyCode == Keys.Up || e.KeyCode == Keys.Down) && Gez != null) { e.Handled = true; Gez(e.KeyCode == Keys.Down); }
            }


            protected override void Dispose(bool disposing)
            {
                if (disposing) { normal.Dispose(); kalin.Dispose(); rozetFont.Dispose(); }
                base.Dispose(disposing);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Tema.MenuZemini);
                System.Drawing.Drawing2D.GraphicsState durum = g.Save();
                try
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    bool vurgulu = !secili && uzerinde && Enabled;

                    // Hap: seçiliyse beyaz, üzerindeyse koyu yeşil + 1 px çerçeve
                    RectangleF hap = new RectangleF(HapSol + 0.5f, HapUst + 0.5f, Width - 2 * HapSol - 1f, HapYuksekligi - 1f);
                    if (secili || vurgulu)
                        using (var yol = Tema.YuvarlakYol(hap, 10f))
                        {
                            using (SolidBrush b = new SolidBrush(secili ? MenuRenk.AktifZemin : MenuRenk.UzerindeZemin))
                                g.FillPath(b, yol);
                            if (vurgulu)
                                using (Pen p = new Pen(MenuRenk.UzerindeCerceve))
                                    g.DrawPath(p, yol);
                        }
                    if (Focused && ShowFocusCues)   // beyaz çerçeve; seçili beyaz hapın üstünde görünsün diye orada yeşil
                        using (var yol = Tema.YuvarlakYol(RectangleF.Inflate(hap, -1.5f, -1.5f), 9f))
                        using (Pen p = new Pen(secili ? Tema.Ana : Color.White, 2f))
                            g.DrawPath(p, yol);

                    // İkon kutusu (30 px, 8 px yuvarlak köşe)
                    Rectangle kutu = new Rectangle(KutuSol, HapUst + (HapYuksekligi - KutuBoyu) / 2, KutuBoyu, KutuBoyu);
                    Color kutuRengi = secili ? MenuRenk.AktifIkonKutusu : vurgulu ? MenuRenk.UzerindeIkonKutusu : MenuRenk.IkonKutusu;
                    using (var yol = Tema.YuvarlakYol(kutu, 8f))
                    using (SolidBrush b = new SolidBrush(kutuRengi))
                        g.FillPath(b, yol);
                    Color ikonRengi = !Enabled ? MenuRenk.GrupYazi : secili ? MenuRenk.AktifIkon : MenuRenk.Ikon;
                    using (Bitmap ik = Tema.IkonResmi(ikon, ikonRengi, IkonBoyu))
                        g.DrawImage(ik, kutu.X + (KutuBoyu - IkonBoyu) / 2, kutu.Y + (KutuBoyu - IkonBoyu) / 2);

                    // Rozet (ör. bekleyen hasar): beyaz hapta koyu varyant
                    int sagBosluk = HapSol + 10;
                    if (!string.IsNullOrEmpty(Rozet))
                    {
                        Size s = TextRenderer.MeasureText(g, Rozet, rozetFont, Size.Empty, TextFormatFlags.NoPadding);
                        int rg = Math.Max(24, s.Width + 14), ry = 22;
                        RectangleF r = new RectangleF(Width - sagBosluk - rg, HapUst + (HapYuksekligi - ry) / 2f, rg, ry);
                        using (var yol = Tema.YuvarlakYol(r, ry / 2f))
                        using (SolidBrush b = new SolidBrush(secili ? MenuRenk.AktifRozet : MenuRenk.Rozet))
                            g.FillPath(b, yol);
                        TextRenderer.DrawText(g, Rozet, rozetFont, Rectangle.Round(r), secili ? MenuRenk.AktifRozetYazi : MenuRenk.RozetYazi,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                        sagBosluk += rg + 6;
                    }

                    // Yazı (15 px; seçiliyse kalın koyu yeşil)
                    int yaziSol = kutu.Right + 12;
                    Color yazi = !Enabled ? MenuRenk.GrupYazi : secili ? MenuRenk.AktifYazi : MenuRenk.Yazi;
                    TextRenderer.DrawText(g, Text, secili ? kalin : normal,
                        new Rectangle(yaziSol, HapUst, Width - yaziSol - sagBosluk, HapYuksekligi), yazi,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
                finally
                {
                    g.Restore(durum);
                }
            }
        }

        /// <summary>
        /// Üst çubuktaki sarı bildirim zili: sağ üstünde kırmızı okunmamış sayısı. Tıklanınca ya da Enter ile altında
        /// son bildirimler paneli açılır (hesap kartındaki gibi ToolStripDropDown; dışarı tıklama ve Esc kapatır).
        /// </summary>
        private class ZilButonu : Control
        {
            /// <summary>Sarı düğmenin kenarı ve sayı rozetinin düğmeden taştığı pay.</summary>
            public const int Dugme = 40, Tasma = 6;

            /// <summary>Panel açılırken (bildirimler tazelensin diye).</summary>
            public event Action Aciliyor;
            public event Action TumunuGor, TumunuOkunduSay;
            public event Action<Bildirim> Secildi;

            private readonly ToolStripDropDown acilir;
            private readonly BildirimPaneli panel = new BildirimPaneli();
            private readonly Font rozetFont = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            private bool uzerinde, acik, klavyeyleAcildi;
            /// <summary>Panel açıkken zile basılınca panel kapanır; ardından gelen tıklama yeniden açmasın.</summary>
            private bool tiklayincaKapandi;
            private int okunmamis;

            /// <summary>Rozetteki sayı; 0 ise rozet görünmez, 9'dan çoksa "9+".</summary>
            public int Okunmamis
            {
                get { return okunmamis; }
                set
                {
                    okunmamis = value;
                    AccessibleName = value > 0 ? "Bildirimler, " + value + " okunmamış" : "Bildirimler";
                    Invalidate();
                }
            }

            public ZilButonu()
            {
                Size = new Size(Dugme + Tasma, Dugme + Tasma);
                Cursor = Cursors.Hand;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                AccessibleName = "Bildirimler";
                AccessibleRole = AccessibleRole.ButtonMenu;

                ToolStripControlHost kap = new ToolStripControlHost(panel) { AutoSize = false, Margin = Padding.Empty, Padding = Padding.Empty };
                acilir = new ToolStripDropDown { AutoClose = true, DropShadowEnabled = false, Padding = Padding.Empty, Margin = Padding.Empty, BackColor = Tema.Yuzey };
                acilir.Items.Add(kap);
                acilir.Opened += (o, e) => { acik = true; panel.Odaklan(klavyeyleAcildi); };
                acilir.Closing += (o, e) =>
                {
                    if (e.CloseReason == ToolStripDropDownCloseReason.AppClicked && ClientRectangle.Contains(PointToClient(Cursor.Position)))
                        tiklayincaKapandi = true;
                };
                acilir.Closed += (o, e) =>
                {
                    acik = false;
                    if (klavyeyleAcildi && e.CloseReason == ToolStripDropDownCloseReason.Keyboard) Focus();
                    klavyeyleAcildi = false;
                };
                panel.Secildi += b => { Kapat(); if (Secildi != null) Secildi(b); };
                panel.TumunuGor += () => { Kapat(); if (TumunuGor != null) TumunuGor(); };
                panel.TumunuOkunduSay += () => { if (TumunuOkunduSay != null) TumunuOkunduSay(); };
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) { acilir.Dispose(); rozetFont.Dispose(); }   // panel açılır kutuyla birlikte kapanır
                base.Dispose(disposing);
            }

            /// <summary>Rozeti ve (açıksa da) paneli yeni bildirimlerle günceller.</summary>
            public void Goster(List<Bildirim> son, int sayi)
            {
                Okunmamis = sayi;
                panel.Goster(son, sayi);
                if (acik) Boyutla();
            }

            private void Boyutla()
            {
                acilir.Items[0].Size = panel.Size;
                acilir.Size = panel.Size;
                Region eski = acilir.Region;
                using (var yol = Tema.YuvarlakYol(new RectangleF(0, 0, panel.Width, panel.Height), BildirimPaneli.Yaricap))
                    acilir.Region = new Region(yol);
                if (eski != null) eski.Dispose();
            }

            private void Ac(bool klavyeyle)
            {
                klavyeyleAcildi = klavyeyle;
                Boyutla();
                acilir.Show(this, new Point(Dugme + Tasma - panel.Width, Height + 6));
                if (Aciliyor != null) Aciliyor();
            }

            private void Kapat() { acilir.Close(ToolStripDropDownCloseReason.ItemClicked); }

            protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
            protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
            protected override bool IsInputKey(Keys tus) { return tus == Keys.Enter || base.IsInputKey(tus); }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                if ((e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) && !acik) { e.Handled = true; Ac(true); }
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                bool kapattiydi = tiklayincaKapandi;
                tiklayincaKapandi = false;
                if (e.Button != MouseButtons.Left || kapattiydi) return;
                if (acik) acilir.Close(); else Ac(false);
            }

            protected override void OnMouseEnter(EventArgs e) { uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { uzerinde = tiklayincaKapandi = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Tema.Yuzey);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var yol = Tema.YuvarlakYol(new RectangleF(0.5f, Tasma + 0.5f, Dugme - 1.5f, Dugme - 1.5f), 10f))
                {
                    using (SolidBrush b = new SolidBrush(ColorTranslator.FromHtml(uzerinde ? "#FFF1CC" : "#FFF8E6"))) g.FillPath(b, yol);
                    using (Pen p = new Pen(ColorTranslator.FromHtml("#F2DDA4"))) g.DrawPath(p, yol);
                }
                if (Focused && ShowFocusCues)   // üst çubuk beyaz olduğu için odak çerçevesi yeşil
                    using (var yol = Tema.YuvarlakYol(new RectangleF(1f, Tasma + 1f, Dugme - 2.5f, Dugme - 2.5f), 9f))
                    using (Pen p = new Pen(Tema.Ana, 2f)) g.DrawPath(p, yol);
                using (Bitmap ik = Tema.IkonResmi(Tema.Ikon.Zil, Tema.Sari, 20))
                    g.DrawImage(ik, (Dugme - 20) / 2, Tasma + (Dugme - 20) / 2);

                if (okunmamis <= 0) return;
                string yazi = okunmamis > 9 ? "9+" : okunmamis.ToString();
                int en = yazi.Length > 1 ? 26 : 20;
                Rectangle r = new Rectangle(Width - en, 0, en, 20);
                using (var yol = Tema.YuvarlakYol(r, 10f))
                using (SolidBrush b = new SolidBrush(Tema.Yuzey)) g.FillPath(b, yol);
                using (var yol = Tema.YuvarlakYol(RectangleF.Inflate(r, -2f, -2f), 8f))
                using (SolidBrush b = new SolidBrush(BildirimListesi.Kirmizi)) g.FillPath(b, yol);
                TextRenderer.DrawText(g, yazi, rozetFont, r, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }
    }
}
