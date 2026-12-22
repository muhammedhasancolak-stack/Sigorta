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
    /// telefon (QR + Bluetooth) bağlama, şifre değiştirme (1.0'da), uygulama bilgisi ve hesabı silme (1.0'da).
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
        private Rozet rozetGoogle, rozetTelefon;
        private Button btnGoogleBagla;
        private Label lblVeritabani;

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
            KartPanel k = new KartPanel { Height = 104 };
            Kullanici u = Oturum.Aktif;
            Avatar avatar = new Avatar(u == null ? "?" : u.AdSoyad, 64) { Location = new Point(22, 20) };
            k.Controls.Add(avatar);
            string[,] alanlar = { { "Ad soyad", u == null ? "-" : u.AdSoyad }, { "Kullanıcı adı", u == null ? "-" : u.KullaniciAdi }, { "Rol", u == null ? "-" : u.RolAdi } };
            for (int i = 0; i < 3; i++)
            {
                int ax = 110 + i * 220;
                k.Controls.Add(new Label { Text = alanlar[i, 0], Location = new Point(ax, 30), AutoSize = true, ForeColor = Tema.IkincilMetin, BackColor = Tema.Yuzey });
                k.Controls.Add(new Label { Text = alanlar[i, 1], Location = new Point(ax, 50), AutoSize = true, Font = DegerYazisi, ForeColor = Tema.Metin, BackColor = Tema.Yuzey });
            }
            return k;
        }

        private KartPanel GuvenlikKarti()
        {
            KartPanel k = new KartPanel { Height = 268 };
            k.Controls.Add(KartBasligi("Giriş ve güvenlik"));

            rozetGoogle = new Rozet("Bağlı değil", Tema.HataZemini, Tema.Hata);
            btnGoogleBagla = Buton("btnGoogleBagla", "Bağla", 96);
            btnGoogleBagla.Click += GoogleBagla_Click;
            Satir(k, 52, Tema.Ikon.Eposta, false, "Google hesabı", "Gmail ile tek tıkla giriş yapın.", rozetGoogle, btnGoogleBagla);

            rozetTelefon = new Rozet("Bağlı değil", Tema.HataZemini, Tema.Hata);
            Button btnTelefon = Buton("btnTelefonBagla", "Telefonumu bağla", 150);
            btnTelefon.Click += (s, e) =>
            {
                using (TelefonBaglaForm f = new TelefonBaglaForm()) f.ShowDialog(FindForm());
                DurumlariYenile();
            };
            Satir(k, 124, Tema.Ikon.Telefon, false, "Telefonum (QR + Bluetooth)",
                "QR ile girişte telefonunuzun yakında olduğu Bluetooth ile kontrol edilir.", rozetTelefon, btnTelefon);

            Button btnSifre = Buton("btnSifre", "Değiştir", 96);
            btnSifre.Enabled = false;
            Satir(k, 196, Tema.Ikon.Kilit, true, "Şifre değiştir", "Sürüm 1.0'da gelecek.", null, btnSifre);
            return k;
        }

        private KartPanel UygulamaKarti()
        {
            KartPanel k = new KartPanel { Height = 124 };
            k.Controls.Add(KartBasligi("Uygulama"));
            Button btnHakkinda = Buton("btnHakkinda", "Hakkında", 110);
            btnHakkinda.Click += (s, e) => MessageBox.Show(
                "Sigorta360 – Sigorta Poliçe Yönetimi · Sürüm " + AnaForm.Surum + "\n\n" +
                "Nesne Yönelimli Programlama Dersi Projesi\nMuhammet Hasan Ali ÇOLAK – 363425016",
                "Hakkında", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Satir(k, 52, Tema.Ikon.Bilgi, false, "Sigorta360 · Sürüm " + AnaForm.Surum, "NYP dersi final projesi", null, btnHakkinda);
            lblVeritabani = (Label)k.Controls[k.Controls.Count - 2];   // satırın açıklama yazısı
            return k;
        }

        private KartPanel SilmeKarti()
        {
            KartPanel k = new KartPanel { Height = 76, Cerceve = ColorTranslator.FromHtml("#F3C5BF") };
            Button btnSil = Buton("btnSil", "Hesabımı sil", 130);   // "btnSil": tema dolu kırmızı çizer
            btnSil.Click += (s, e) => MessageBox.Show(
                "Hesap silme sürüm 1.0'da gelecek.\n\nO zaman hesabınız onayınızdan 30 gün sonra silinecek; " +
                "bu sürede giriş yaparsanız silme iptal olacak.", "Hesabımı sil",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            Satir(k, 12, Tema.Ikon.Sil, false, "Hesabımı sil",
                "Hesabınız 30 gün sonra kalıcı olarak silinir. Bu süre içinde giriş yaparsanız silme işlemi iptal olur.",
                null, btnSil, Tema.HataZemini, Tema.Hata);
            return k;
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
        private static void Satir(KartPanel k, int y, char ikon, bool pasif, string baslik, string aciklama,
                                  Rozet rozet, Button buton, Color? ikonZemin = null, Color? baslikRengi = null)
        {
            Color zemin = ikonZemin ?? (pasif ? Tema.SatirZemini : Tema.BasariZemini);
            Color renk = baslikRengi ?? (pasif ? Tema.IkincilMetin : Tema.Ana);
            k.Controls.Add(new IkonKutusu(ikon, zemin, renk, 42) { Location = new Point(22, y + 6) });
            k.Controls.Add(new Label
            {
                Text = baslik, Location = new Point(78, y + 6), AutoSize = true, Font = SatirBaslikYazisi,
                ForeColor = baslikRengi ?? (pasif ? Tema.IkincilMetin : Tema.Metin), BackColor = Tema.Yuzey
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

        /// <summary>Google ve telefon bağlantı durumlarını ve veritabanı bağlantısını gösterir.</summary>
        private void DurumlariYenile()
        {
            if (Oturum.Aktif == null) return;
            try
            {
                string eposta = kullanicilar.BagliGoogleHesabi(Oturum.Aktif.KullaniciId);
                RozetAyarla(rozetGoogle, eposta != null, eposta != null ? "Bağlı: " + eposta : "Bağlı değil");
                btnGoogleBagla.Text = eposta != null ? "Değiştir" : "Bağla";

                string cihaz;
                string adres = kullanicilar.BagliTelefon(Oturum.Aktif.KullaniciId, out cihaz);
                RozetAyarla(rozetTelefon, adres != null, adres != null ? "Bağlı" : "Bağlı değil");

                bool baglanti = new VeriTabani().BaglantiyiTest();
                lblVeritabani.Text = (baglanti ? "Veritabanı bağlı" : "Veritabanına bağlanılamadı") + " · NYP dersi final projesi";
                lblVeritabani.ForeColor = baglanti ? Tema.IkincilMetin : Tema.Hata;
            }
            catch (Exception ex)
            {
                lblVeritabani.Text = "Bilgiler okunamadı: " + ex.Message;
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
                MessageBox.Show("Google ile giriş henüz ayarlanmamış (GoogleGiris.config, bkz. docs/GOOGLE_GIRIS.md).",
                    "Google hesabı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string mevcut = kullanicilar.BagliGoogleHesabi(Oturum.Aktif.KullaniciId);
            if (mevcut != null && MessageBox.Show("Bu kullanıcıya bağlı Google hesabı: " + mevcut
                    + "\n\nBaşka bir hesapla değiştirmek ister misiniz?", "Google hesabı",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            // Tarayıcı beklenirken oturum değişebilir: hesap, düğmeye basan kullanıcıya bağlanmalı
            int kullaniciId = Oturum.Aktif.KullaniciId;
            btnGoogleBagla.Enabled = false;
            btnGoogleBagla.Text = "Tarayıcı bekleniyor…";
            try
            {
                string eposta = await new GoogleGiris().EpostaAlAsync(TimeSpan.FromMinutes(2));
                if (Oturum.Aktif == null || Oturum.Aktif.KullaniciId != kullaniciId)
                {
                    MessageBox.Show("Beklerken oturum değiştiği için Google hesabı bağlanmadı.", "Google hesabı",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Form f = FindForm();
                if (f != null) f.Activate();
                kullanicilar.GoogleHesabiBagla(kullaniciId, eposta);
                MessageBox.Show(eposta + " hesabı " + Oturum.Aktif.AdSoyad + " kullanıcısına bağlandı.\n"
                    + "Artık giriş ekranında \"Google ile giriş\" düğmesini kullanabilirsiniz.",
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
