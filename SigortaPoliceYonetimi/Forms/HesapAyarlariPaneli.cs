using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Hesap ayarları sayfası (sol alttaki hesap kartından açılır): profil bilgisi, Google hesabı ve
    /// telefon (QR + Bluetooth) bağlama, şifre değiştirme, giriş geçmişi, uygulama bilgisi ve hesap silme isteği.
    /// Kartlar ortalanır, en çok 1040 piksel genişlikte durur. Kontroller kodla oluşturulur.
    /// </summary>
    public class HesapAyarlariPaneli : UserControl
    {
        // Sayfa her açıldığında yeniden oluşturulmasın diye bir kez oluşturulan yazı tipleri
        private static readonly Font DegerYazisi = new Font("Segoe UI Semibold", 10.5F);
        private static readonly Font KartBaslikYazisi = new Font("Segoe UI Semibold", 11F);
        private static readonly Font SatirBaslikYazisi = new Font("Segoe UI Semibold", 10F);

        private readonly KullaniciIslemleri kullanicilar = new KullaniciIslemleri();
        private readonly List<KartPanel> kartlar = new List<KartPanel>();
        private readonly HesapIslemleri hesap = new HesapIslemleri();
        private Rozet rozetGoogle, rozetTelefon, rozetEposta;
        private Button btnGoogleBagla;
        private Label lblVeritabani, lblEposta, lblSonGiris;

        public HesapAyarlariPaneli()
        {
            DoubleBuffered = true;
            BackColor = Tema.SayfaZemini;
            Font = Tema.Yazi;
            AutoScroll = true;
            Dock = DockStyle.Fill;

            kartlar.Add(ProfilKarti());
            kartlar.Add(GuvenlikKarti());
            kartlar.Add(UygulamaKarti());
            kartlar.Add(SilmeKarti());
            foreach (KartPanel k in kartlar) Controls.Add(k);

            Load += (s, e) => { DurumlariYenile(); Yerlestir(); };
            Resize += (s, e) => Yerlestir();
        }

        /// <summary>Kartları alt alta, ortalanmış ve en çok 1040 px genişlikte dizer.</summary>
        private void Yerlestir()
        {
            int genislik = Math.Min(ClientSize.Width - 56, 1040);
            if (genislik < 560) genislik = 560;
            int x = Math.Max(28, (ClientSize.Width - genislik) / 2);
            int y = 24 + AutoScrollPosition.Y;
            foreach (KartPanel k in kartlar)
            {
                k.SetBounds(x + AutoScrollPosition.X, y, genislik, k.Height);
                y += k.Height + 16;
            }
        }

        // ---------------- Kartlar ----------------

        private KartPanel ProfilKarti()
        {
            KartPanel k = new KartPanel { Height = 158 };
            Kullanici u = Oturum.Aktif;
            k.Controls.Add(new Avatar(u == null ? "?" : u.AdSoyad, 64) { Location = new Point(22, 26) });
            const int x = 110, sutun = 220;
            Bilgi(k, "Ad soyad", u == null ? "-" : u.AdSoyad, x, 26);
            Bilgi(k, "Kullanıcı adı", u == null ? "-" : u.KullaniciAdi, x + sutun, 26);
            Bilgi(k, "Rol", u == null ? "-" : u.RolAdi, x + 2 * sutun, 26);
            lblEposta = Bilgi(k, "E-posta", "-", x, 88);
            lblEposta.MaximumSize = new Size(300, 0);
            lblEposta.AutoEllipsis = true;
            rozetEposta = new Rozet("Doğrulandı", Tema.BasariZemini, Tema.Basari) { Visible = false };
            k.Controls.Add(rozetEposta);
            lblSonGiris = Bilgi(k, "Önceki giriş", "-", x + 2 * sutun, 88);
            return k;
        }

        /// <summary>Profil kartında başlık ve altında değer; değerin etiketini döndürür.</summary>
        private static Label Bilgi(KartPanel k, string baslik, string deger, int x, int y)
        {
            k.Controls.Add(new Label { Text = baslik, Location = new Point(x, y), AutoSize = true, ForeColor = Tema.IkincilMetin, BackColor = Tema.Yuzey });
            Label l = new Label { Text = deger, Location = new Point(x, y + 20), AutoSize = true, UseMnemonic = false, Font = DegerYazisi, ForeColor = Tema.Metin, BackColor = Tema.Yuzey };
            k.Controls.Add(l);
            return l;
        }

        private KartPanel GuvenlikKarti()
        {
            KartPanel k = new KartPanel { Height = 340 };
            k.Controls.Add(KartBasligi("Giriş ve güvenlik"));

            rozetGoogle = new Rozet("Bağlı değil", Tema.HataZemini, Tema.Hata);
            btnGoogleBagla = Buton("btnGoogleBagla", "Bağla", 96);
            btnGoogleBagla.Click += GoogleBagla_Click;
            Satir(k, 52, Tema.Ikon.Eposta, "Google hesabı", "Doğrulanmış e-postanızın Google hesabıyla giriş yapabilirsiniz.", rozetGoogle, btnGoogleBagla);

            rozetTelefon = new Rozet("Bağlı değil", Tema.HataZemini, Tema.Hata);
            Button btnTelefon = Buton("btnTelefonBagla", "Telefonumu bağla", 150);
            btnTelefon.Click += (s, e) =>
            {
                using (TelefonBaglaForm f = new TelefonBaglaForm()) f.ShowDialog(FindForm());
                DurumlariYenile();
            };
            Satir(k, 124, Tema.Ikon.Telefon, "Telefonum (QR + Bluetooth)",
                "QR ile girişte telefonunuzun yakında olduğu Bluetooth ile kontrol edilir.", rozetTelefon, btnTelefon);

            Button btnSifre = Buton("btnSifre", "Değiştir", 96);
            btnSifre.Click += (s, e) =>
            {
                using (SifreDegistirForm f = new SifreDegistirForm())
                    if (f.ShowDialog(FindForm()) == DialogResult.OK) Mesaj.Bilgi(this, "Şifreniz değişti.");
            };
            Satir(k, 196, Tema.Ikon.Kilit, "Şifre değiştir", "Yeni şifre için şu anki şifreniz sorulur.", null, btnSifre);

            Button btnGecmis = Buton("btnGirisGecmisi", "Göster", 96);
            btnGecmis.Click += (s, e) => { using (GirisGecmisiForm f = new GirisGecmisiForm()) f.ShowDialog(FindForm()); };
            Satir(k, 268, Tema.Ikon.Takvim, "Giriş geçmişi", "Son girişleriniz ve reddedilen denemeler.", null, btnGecmis);
            return k;
        }

        private KartPanel UygulamaKarti()
        {
            bool yonetici = Oturum.Aktif != null && Oturum.Aktif.Rol == KullaniciRolu.Yonetici;
            KartPanel k = new KartPanel { Height = yonetici ? 196 : 124 };
            k.Controls.Add(KartBasligi("Uygulama"));
            Button btnHakkinda = Buton("btnHakkinda", "Hakkında", 110);
            btnHakkinda.Click += (s, e) => BilgiPenceresi("Sigorta360 · Sürüm " + AnaForm.Surum,
                "Sigorta poliçe yönetimi\nNesne Yönelimli Programlama Dersi Projesi\nMuhammet Hasan Ali ÇOLAK – 363425016");
            Satir(k, 52, Tema.Ikon.Bilgi, "Sigorta360 · Sürüm " + AnaForm.Surum, "NYP dersi final projesi", null, btnHakkinda);
            lblVeritabani = (Label)k.Controls[k.Controls.Count - 2];   // satırın açıklama yazısı
            if (yonetici)
            {
                Button btnAnahtar = Buton("btnTcAnahtar", "Yedek al", 110);
                btnAnahtar.Click += (s, e) => { using (TcAnahtarForm f = new TcAnahtarForm(false, null)) f.ShowDialog(FindForm()); };
                Satir(k, 124, Tema.Ikon.Kilit, "TC şifreleme anahtarı", "Bilgisayar bozulursa TC'ler yalnız bu yedekle açılır.", null, btnAnahtar);
            }
            return k;
        }

        private KartPanel SilmeKarti()
        {
            KartPanel k = new KartPanel { Height = 76, Cerceve = Tema.RozetKenari(Tema.HataZemini, Tema.Hata) };
            Button btnSil = Buton("btnSil", "Hesabımı sil", 130);   // "btnSil": tema dolu kırmızı çizer
            btnSil.Click += (s, e) => HesabiSil();
            Satir(k, 12, Tema.Ikon.Sil, "Hesabımı sil", "Silme isteğiniz kaydedilir; " + HesapIslemleri.SilmeBeklemeGun
                + " gün içinde giriş yaparsanız iptal olur. Kayıtlarınız silinmez, hesabı yönetici kapatır.", null, btnSil, Tema.HataZemini, Tema.Hata);
            return k;
        }

        /// <summary>Silme isteğini alır; kaydedildiyse ana pencereyi kapatarak oturumu sonlandırır (çıkışı Program loglar).</summary>
        private void HesabiSil()
        {
            using (HesapSilForm f = new HesapSilForm())
                if (f.ShowDialog(FindForm()) != DialogResult.OK) return;
            BilgiPenceresi("Silme isteğiniz kaydedildi", "Oturumunuz şimdi kapanacak. Vazgeçerseniz " + HesapIslemleri.SilmeBeklemeGun
                + " gün içinde yeniden giriş yapmanız yeterlidir.");
            AnaForm ana = TopLevelControl as AnaForm;
            if (ana != null) ana.OturumuKapat();
        }

        private void BilgiPenceresi(string baslik, string metin)
        {
            using (MesajPenceresi p = new MesajPenceresi(baslik, metin, Tema.Ikon.Bilgi, Tema.AcikVurgu, Tema.Ana, "Tamam", null, false))
            {
                p.StartPosition = FormStartPosition.CenterParent;
                p.ShowDialog(FindForm());
            }
        }

        // ---------------- Yardımcılar ----------------

        private static Label KartBasligi(string yazi)
        {
            return new Label
            {
                Text = yazi, Location = new Point(22, 18), AutoSize = true,
                Font = KartBaslikYazisi, ForeColor = Tema.Metin, BackColor = Tema.Yuzey
            };
        }

        private static Button Buton(string ad, string yazi, int genislik)
        {
            Button b = new Button { Name = ad, Text = yazi, Size = new Size(genislik, 34), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            Tema.ButonBoya(b);
            return b;
        }

        /// <summary>Kart içinde bir satır: ikon kutusu, başlık + açıklama, sağda rozet ve buton.</summary>
        private static void Satir(KartPanel k, int y, char ikon, string baslik, string aciklama,
                                  Rozet rozet, Button buton, Color? ikonZemin = null, Color? baslikRengi = null)
        {
            k.Controls.Add(new IkonKutusu(ikon, ikonZemin ?? Tema.BasariZemini, baslikRengi ?? Tema.Ana, 42) { Location = new Point(22, y + 6) });
            k.Controls.Add(new Label
            {
                Text = baslik, Location = new Point(78, y + 6), AutoSize = true, Font = SatirBaslikYazisi,
                ForeColor = baslikRengi ?? Tema.Metin, BackColor = Tema.Yuzey
            });
            k.Controls.Add(new Label
            {
                Text = aciklama, Location = new Point(78, y + 28), AutoSize = true,
                ForeColor = Tema.IkincilMetin, BackColor = Tema.Yuzey
            });

            int sag = k.Width > 0 ? k.Width : 1000;
            buton.Location = new Point(sag - 22 - buton.Width, y + 10);
            k.Controls.Add(buton);
            if (rozet != null)
            {
                rozet.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                rozet.Location = new Point(buton.Left - 12 - rozet.Width, y + 10 + (buton.Height - rozet.Height) / 2);
                k.Controls.Add(rozet);
            }
        }

        /// <summary>E-posta, önceki giriş, Google ve telefon durumlarını ve veritabanı bağlantısını gösterir.</summary>
        private void DurumlariYenile()
        {
            if (Oturum.Aktif == null) return;
            int id = Oturum.Aktif.KullaniciId;
            try
            {
                bool dogrulandi;
                string eposta = hesap.Eposta(id, out dogrulandi);
                lblEposta.Text = eposta ?? "Eklenmemiş";
                rozetEposta.Visible = eposta != null;
                rozetEposta.Ayarla(dogrulandi ? "Doğrulandı" : "Doğrulanmadı", dogrulandi ? Tema.BasariZemini : Tema.UyariZemini,
                    dogrulandi ? Tema.Basari : Tema.Uyari);
                rozetEposta.Location = new Point(lblEposta.Right + 8, lblEposta.Top + (lblEposta.Height - rozetEposta.Height) / 2);
                DateTime? onceki = hesap.OncekiGiris(id);
                lblSonGiris.Text = onceki.HasValue ? onceki.Value.ToString("dd.MM.yyyy HH:mm") : "İlk girişiniz";

                // Doğrulanmamış adresle Google girişi kabul edilmez; doğrulanmış adres ayrıca bağlanmadan da kullanılabilir
                RozetAyarla(rozetGoogle, dogrulandi, dogrulandi ? "Girişe açık: " + eposta : "Kapalı");
                btnGoogleBagla.Text = dogrulandi ? "Değiştir" : "Bağla";

                string cihaz;
                string adres = kullanicilar.BagliTelefon(id, out cihaz);
                RozetAyarla(rozetTelefon, adres != null, adres != null ? "Bağlı" : "Bağlı değil");

                lblVeritabani.Text = "Veritabanı bağlı · NYP dersi final projesi";
                lblVeritabani.ForeColor = Tema.IkincilMetin;
            }
            catch (Exception ex)
            {
                LogYazici.HataYaz(ex);
                lblVeritabani.Text = "Hesap bilgileri okunamadı. Veritabanı bağlantısını denetleyin.";
                lblVeritabani.ForeColor = Tema.Hata;
            }
        }

        /// <summary>Bağlı = yumuşak yeşil, bağlı değil = yumuşak kırmızı. Rozet sağa yaslı kalır.</summary>
        private static void RozetAyarla(Rozet r, bool bagli, string yazi)
        {
            int sag = r.Right;
            r.Ayarla(yazi, bagli ? Tema.BasariZemini : Tema.HataZemini, bagli ? Tema.Basari : Tema.Hata);
            r.Left = sag - r.Width;
        }

        /// <summary>Oturumdaki kullanıcıya Gmail hesabını bağlar; sonraki girişlerde "Google ile giriş" kullanılabilir.</summary>
        private async void GoogleBagla_Click(object sender, EventArgs e)
        {
            if (Oturum.Aktif == null) return;
            if (!GoogleGiris.Ayarli)
            {
                Mesaj.Uyari(FindForm(), "Google hesabı", "Google ile giriş bu bilgisayarda henüz ayarlanmamış. Yöneticinize başvurun.");
                return;
            }

            // Tarayıcı beklenirken oturum değişebilir: hesap, düğmeye basan kullanıcıya bağlanmalı
            int kullaniciId = Oturum.Aktif.KullaniciId;
            btnGoogleBagla.Enabled = false;
            try
            {
                string mevcut = kullanicilar.BagliGoogleHesabi(kullaniciId);
                if (mevcut != null && !Mesaj.Onay(FindForm(), "E-posta adresi değişsin mi?", "Hesabınızın e-posta adresi: " + mevcut
                        + "\n\nBaşka bir Google hesabı seçerseniz bu adresin yerine o yazılır.", "Google hesabı seç"))
                    return;

                btnGoogleBagla.Text = "Tarayıcı bekleniyor…";
                string eposta = await new GoogleGiris().EpostaAlAsync(TimeSpan.FromMinutes(2));
                if (Oturum.Aktif == null || Oturum.Aktif.KullaniciId != kullaniciId)
                {
                    Mesaj.Uyari(FindForm(), "Google hesabı bağlanmadı", "Beklerken oturum değiştiği için Google hesabı bağlanmadı.");
                    return;
                }
                Form f = FindForm();
                if (f != null) f.Activate();
                kullanicilar.GoogleHesabiBagla(kullaniciId, eposta);
                Mesaj.Bilgi(this, eposta + " bağlandı. Giriş ekranında \"Google ile giriş\" düğmesini kullanabilirsiniz.");
            }
            catch (OperationCanceledException)
            {
                if (!IsDisposed) Mesaj.Bilgi(this, "Google girişi iptal edildi.");
            }
            catch (InvalidOperationException ex)
            {
                Mesaj.Uyari(FindForm(), "Google hesabı bağlanamadı", ex.Message);
            }
            catch (Exception ex)
            {
                LogYazici.HataYaz(ex);
                Mesaj.Hata(FindForm(), "Google hesabı bağlanamadı", "İnternet ve veritabanı bağlantınızı denetleyip yeniden deneyin.");
            }
            finally
            {
                if (!IsDisposed)
                {
                    btnGoogleBagla.Enabled = true;
                    DurumlariYenile();
                }
            }
        }
    }

    /// <summary>Baş harfli yuvarlak avatar (ör. "DK").</summary>
    public class Avatar : Control
    {
        private readonly Font harfYazisi;   // boyuta göre değiştiği için her avatarın kendi yazı tipi

        public Avatar(string adSoyad, int boyut)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(boyut, boyut);
            Text = BasHarfler(adSoyad);
            harfYazisi = new Font("Segoe UI Semibold", boyut * 0.3f, GraphicsUnit.Pixel);
            Font = harfYazisi;
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) harfYazisi.Dispose();
        }

        /// <summary>"Deniz Korkmaz" → "DK".</summary>
        public static string BasHarfler(string adSoyad)
        {
            string[] p = (adSoyad ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length == 0) return "?";
            return (p[0].Substring(0, 1) + (p.Length > 1 ? p[p.Length - 1].Substring(0, 1) : "")).ToUpper(new System.Globalization.CultureInfo("tr-TR"));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Tema.Yuzey);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(ColorTranslator.FromHtml("#DDF0E8"))) g.FillEllipse(b, 0, 0, Width - 1, Height - 1);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, ColorTranslator.FromHtml("#0B5D46"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}
