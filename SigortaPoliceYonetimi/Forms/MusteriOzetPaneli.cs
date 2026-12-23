using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Müşteri paneli ana sayfası: karşılama ve son giriş, hızlı işlemler, sayı kartları (hesap bağlı değilse "Poliçelerimi
    /// bağla" kartı), bitişi yaklaşan poliçe uyarısı, profil halkası ve sigorta türleri.
    /// </summary>
    public class MusteriOzetPaneli : UserControl
    {
        /// <summary>Menü sayfası açma isteği (sayfa anahtarı).</summary>
        public event Action<string> SayfaIstendi;

        private const int YaklasanGun = 30;
        private static readonly Font MerhabaYazisi = new Font("Segoe UI Semibold", 17F);
        private static readonly Font TarihYazisi = new Font("Segoe UI", 10F);
        private static readonly Font BolumYazisi = new Font("Segoe UI Semibold", 11F);

        private readonly MusteriPanelIslemleri islemler = new MusteriPanelIslemleri();
        private MusteriProfil profil;
        private bool yuklendi;

        private readonly Label lblMerhaba = Yazi("", MerhabaYazisi, Tema.Metin, Tema.SayfaZemini);
        private readonly Label lblSonGiris = Yazi("", TarihYazisi, Tema.IkincilMetin, Tema.SayfaZemini);
        private readonly Label lblTurler = Yazi("Sigorta türleri", BolumYazisi, Tema.Metin, Tema.SayfaZemini);
        private readonly Button btnHasar = new Button { Name = "btnHasarBildir", Text = "Hasar bildir", Size = new Size(140, 38), TabIndex = 0 };
        private readonly Button btnTeklif = new Button { Name = "btnTeklif", Text = "Teklif al", Size = new Size(120, 38), TabIndex = 1 };
        private readonly KartPanel kartBagla = new KartPanel { TabIndex = 2, Visible = false };
        private readonly Button btnBagla = new Button { Name = "btnBagla", Text = "Poliçelerimi bağla", Size = new Size(180, 38) };
        private readonly OzetKarti kartPolice = new OzetKarti(Tema.Ikon.Belge, "Etkin poliçe", Tema.Ana, Tema.BasariZemini) { TabIndex = 3 };
        private readonly OzetKarti kartHasar = new OzetKarti(Tema.Ikon.Uyari, "Bekleyen hasar", Tema.Uyari, Tema.UyariZemini) { TabIndex = 4 };
        private readonly OzetKarti kartOdeme = new OzetKarti(Tema.Ikon.Kart, "Sıradaki ödeme", Tema.Ana, Tema.BasariZemini) { TabIndex = 5 };
        private readonly OzetKarti kartBitis = new OzetKarti(Tema.Ikon.Takvim, "", Tema.Uyari, Tema.UyariZemini) { TabIndex = 6, Visible = false };
        private readonly KartPanel kartProfil = new KartPanel { TabIndex = 7 };
        private readonly ProfilGostergesi gosterge = new ProfilGostergesi();
        private readonly Button btnProfil = new Button { Name = "btnProfil", Text = "Bilgileri tamamla", Size = new Size(180, 36) };
        private readonly OzetKarti[] turler;

        public MusteriOzetPaneli()
        {
            Text = "Ana sayfa";
            Dock = DockStyle.Fill;
            BackColor = Tema.SayfaZemini;
            Font = Tema.Yazi;
            DoubleBuffered = true;
            AutoScroll = true;

            turler = new[]
            {
                TurKarti(Tema.Ikon.Araba, "Kasko", "Aracınızı çarpma, hırsızlık ve doğal afetlere karşı korur.", true),
                TurKarti(Tema.Ikon.Belge, "Trafik", "Karşı tarafa verdiğiniz zararı öder; zorunludur.", true),
                TurKarti(Tema.Ikon.Ev, "Konut", "Evinizi deprem ve benzeri zararlara karşı korur.", true),
                TurKarti('\uE95E', "Sağlık", "Muayene ve tedavi giderleri için.", false),
                TurKarti('\uE709', "Seyahat", "Yurt içi ve yurt dışı yolculuklar için.", false)
            };
            BaglamaKartiniKur();
            kartProfil.Controls.Add(Yerinde(Yazi("Profiliniz", BolumYazisi, Tema.Metin, Tema.Yuzey), 18, 16));
            gosterge.SetBounds(18, 50, 304, 140);
            btnProfil.Location = new Point(18, 202);
            kartProfil.Controls.Add(gosterge);
            kartProfil.Controls.Add(btnProfil);

            Controls.AddRange(new Control[] { lblMerhaba, lblSonGiris, btnHasar, btnTeklif, kartBagla, kartPolice, kartHasar, kartOdeme, kartBitis, kartProfil, lblTurler });
            for (int i = 0; i < turler.Length; i++) turler[i].TabIndex = 8 + i;
            Controls.AddRange(turler);
            Tema.ButonBoya(btnHasar);
            Tema.ButonBoya(btnTeklif);
            Tema.ButonaIkonKoy(btnTeklif, Tema.Ikon.Hesap);
            Tema.ButonBoya(btnProfil);
            Tema.ButonaIkonKoy(btnProfil, Tema.Ikon.Duzenle);

            btnHasar.Click += (s, e) => BagliyleAc("Hasar bildirimi açılamadı", () => new MusteriHasarForm());
            btnTeklif.Click += (s, e) => Ac("Teklif açılamadı", () => new TeklifForm());
            btnBagla.Click += (s, e) => Ac("Poliçe bağlanamadı", () => new MusteriBaglaForm());
            btnProfil.Click += (s, e) => BagliyleAc("Bilgiler açılamadı", () => new MusteriIletisimForm());
            kartPolice.Click += (s, e) => SayfaIste("Poliçelerim");
            kartBitis.Click += (s, e) => SayfaIste("Poliçelerim");
            kartHasar.Click += (s, e) => SayfaIste("Hasarlarım");
            kartOdeme.Click += (s, e) => SayfaIste("Ödemelerim");
            ListeYardimcisi.Kisayollar(this, null, null, Yenile, null, null);
            Resize += (s, e) => Yerlestir();
        }

        private OzetKarti TurKarti(char ikon, string tur, string aciklama, bool etkin)
        {
            OzetKarti k = new OzetKarti(ikon, tur, etkin ? Tema.Ana : Tema.IkincilMetin, etkin ? Tema.BasariZemini : Tema.SatirZemini);
            k.AciklamaYap(aciklama, etkin);
            if (etkin) k.Click += (s, e) => Ac("Teklif açılamadı", () => new TeklifForm(tur));
            return k;
        }

        private void BaglamaKartiniKur()
        {
            kartBagla.Cerceve = Tema.Ana;
            kartBagla.Controls.Add(new IkonKutusu(Tema.Ikon.Belge, Tema.BasariZemini, Tema.Ana, 46) { Location = new Point(20, 29) });
            kartBagla.Controls.Add(Yerinde(Yazi("Poliçelerinizi hesabınıza bağlayın", BolumYazisi, Tema.Metin, Tema.Yuzey), 82, 28));
            kartBagla.Controls.Add(Yerinde(Yazi("TC kimlik ve poliçe numaranızla poliçe, hasar ve ödemelerinizi buradan izleyin.", Tema.Yazi, Tema.IkincilMetin, Tema.Yuzey), 83, 54));
            kartBagla.Controls.Add(btnBagla);
            Tema.ButonBoya(btnBagla, Tema.ButonTuru.Birincil);
            kartBagla.Resize += (s, e) => btnBagla.Location = new Point(kartBagla.Width - btnBagla.Width - 24, (kartBagla.Height - btnBagla.Height) / 2);
        }

        private static Label Yazi(string metin, Font font, Color renk, Color zemin)
        {
            return new Label { Text = metin, Font = font, ForeColor = renk, BackColor = zemin, AutoSize = true, UseMnemonic = false };
        }

        private static Control Yerinde(Control c, int x, int y) { c.Location = new Point(x, y); return c; }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Yenile();
        }

        // ---------------- Yerleşim ----------------

        /// <summary>Üstte karşılama, altında sayı kartları (ya da bağlama kartı) ve uyarı, en altta solda profil, sağda türler.</summary>
        private void Yerlestir()
        {
            const int kenar = 28, aralik = 16, profilGen = 340;
            int sx = AutoScrollPosition.X, sy = AutoScrollPosition.Y, x = kenar + sx;
            int gen = Math.Max(ClientSize.Width - 2 * kenar, 900);

            lblMerhaba.Location = new Point(x, 22 + sy);
            lblSonGiris.Location = new Point(x + 2, 58 + sy);
            btnHasar.Location = new Point(x + gen - btnHasar.Width, 34 + sy);
            btnTeklif.Location = new Point(btnHasar.Left - 10 - btnTeklif.Width, 34 + sy);

            int y = 98 + sy;
            if (kartBagla.Visible)
            {
                kartBagla.SetBounds(x, y, gen, 104);
                y += 104 + aralik;
            }
            else
            {
                int kartGen = (gen - 2 * aralik) / 3;
                OzetKarti[] kartlar = { kartPolice, kartHasar, kartOdeme };
                for (int i = 0; i < 3; i++) kartlar[i].SetBounds(x + i * (kartGen + aralik), y, kartGen, 96);
                y += 96 + aralik;
            }
            if (kartBitis.Visible)
            {
                kartBitis.SetBounds(x, y, gen, 78);
                y += 78 + aralik;
            }

            lblTurler.Location = new Point(x + profilGen + aralik, y + 4);
            int turX = x + profilGen + aralik, turGen = (gen - profilGen - 3 * aralik) / 3;
            for (int i = 0; i < turler.Length; i++)
                turler[i].SetBounds(turX + i % 3 * (turGen + aralik), y + 36 + i / 3 * (126 + aralik), turGen, 126);
            kartProfil.SetBounds(x, y, profilGen, 36 + 2 * 126 + aralik);
            AutoScrollMinSize = new Size(0, kartProfil.Bottom - sy + 24);
            KaydirmaDuzeni.YatayiTemizle(this, gen + 2 * kenar);
        }

        // ---------------- Veri ----------------

        /// <summary>Bütün kartları veritabanından yeniden okur.</summary>
        public void Yenile()
        {
            lblMerhaba.Text = "Hoş geldiniz" + (Oturum.Aktif == null ? "" : ", " + Oturum.Aktif.AdSoyad);
            lblSonGiris.ForeColor = Tema.IkincilMetin;
            try
            {
                profil = islemler.ProfilDurumu();
                lblSonGiris.Text = profil.SonGiris.HasValue ? "Son girişiniz: " + profil.SonGiris.Value.ToString("d MMMM yyyy, HH:mm", ListeBicimi.Tr)
                    : DateTime.Today.ToString("d MMMM yyyy, dddd", ListeBicimi.Tr);
                gosterge.Ayarla(profil);
                btnProfil.Text = profil.Tamamlanan == MusteriProfil.Toplam ? "Bilgileri düzenle" : "Bilgileri tamamla";
                KartlariGoster(profil.PoliceBagli);
                if (profil.PoliceBagli) SayilariYaz();
                yuklendi = true;
            }
            catch (Exception ex)
            {
                LogYazici.HataYaz(ex);
                if (!yuklendi) KartlariGoster(true);
                foreach (OzetKarti k in new[] { kartPolice, kartHasar, kartOdeme }) k.Ayarla("–", "", Tema.IkincilMetin);
                kartBitis.Visible = false;
                lblSonGiris.Text = ex is UnauthorizedAccessException ? ex.Message
                    : "Bilgiler yüklenemedi. Veritabanı bağlantısını denetleyip F5 ile yeniden deneyin.";
                lblSonGiris.ForeColor = Tema.Hata;
            }
            Yerlestir();
        }

        private void KartlariGoster(bool bagli)
        {
            kartBagla.Visible = !bagli;
            kartPolice.Visible = kartHasar.Visible = kartOdeme.Visible = bagli;
            if (!bagli) kartBitis.Visible = false;
        }

        private void SayilariYaz()
        {
            List<DataRow> policeler = islemler.Policelerim().Rows.Cast<DataRow>().ToList();
            List<DataRow> etkin = policeler.Where(r => r["Durum"].ToString() == "Aktif" && Convert.ToDateTime(r["Başlangıç"]) <= DateTime.Today).ToList();
            kartPolice.Ayarla(etkin.Count.ToString(), policeler.Count + " poliçeden", Tema.Ana);

            List<DataRow> hasarlar = islemler.Hasarlarim().Rows.Cast<DataRow>().ToList();
            int bekleyen = hasarlar.Count(r => r["Durum"].ToString() == Hasar.Beklemede);
            kartHasar.Ayarla(bekleyen.ToString(), bekleyen == 0 ? "Bekleyen yok" : "İnceleniyor", Tema.Uyari);

            // Vadesi en yakın (geciken varsa en eski) borç; taksite bağlanmamış borç en sona kalır
            DataRow odeme = islemler.Odemelerim().Rows.Cast<DataRow>().Where(r => r["Durum"].ToString() != Odeme.Odendi)
                .OrderBy(r => r["Vade"] == DBNull.Value ? DateTime.MaxValue : (DateTime)r["Vade"]).FirstOrDefault();
            if (odeme == null) kartOdeme.Ayarla("Yok", "Ödenmemiş borcunuz yok", Tema.Ana);
            else
            {
                bool gecikti = odeme["Durum"].ToString() == Odeme.Gecikmis;
                kartOdeme.Ayarla(ListeBicimi.ParaYaz((decimal)odeme["Tutar"]), odeme["Vade"] == DBNull.Value ? "Vade belirlenmemiş"
                    : "Vade: " + ((DateTime)odeme["Vade"]).ToString("dd.MM.yyyy") + (gecikti ? " (gecikti)" : ""), gecikti ? Tema.Hata : Tema.Ana);
            }

            List<DataRow> biten = etkin.Where(r => Convert.ToInt32(r["Kalan Gün"]) <= YaklasanGun).OrderBy(r => Convert.ToInt32(r["Kalan Gün"])).ToList();
            kartBitis.Visible = biten.Count > 0;
            if (biten.Count == 0) return;
            int gun = Convert.ToInt32(biten[0]["Kalan Gün"]);
            kartBitis.UyariYap(biten[0]["Poliçe No"] + " numaralı " + biten[0]["Tür"].ToString().ToLower(ListeBicimi.Tr) + " poliçeniz "
                + (gun == 0 ? "bugün" : gun + " gün sonra") + " bitiyor", (biten.Count > 1 ? "Yakında biten " + (biten.Count - 1) + " poliçeniz daha var. " : "")
                + "Yenilemek için acentenize başvurun.");
        }

        // ---------------- İşlemler ----------------

        /// <summary>Sayfa değişince bu panel kapatılır; tıklama olayı bitsin diye istek hemen ardından iletilir.</summary>
        private void SayfaIste(string sayfa)
        {
            BeginInvoke(new Action(() => { if (SayfaIstendi != null) SayfaIstendi(sayfa); }));
        }

        private bool Ac(string hataBasligi, Func<Form> olustur)
        {
            bool tamam = false;
            ListeBicimi.Calistir(FindForm(), hataBasligi, () =>
            {
                using (Form f = olustur()) tamam = f.ShowDialog(FindForm()) == DialogResult.OK;
                if (tamam) Yenile();
            });
            return tamam;
        }

        /// <summary>Müşteri kaydı gerektiren pencereler: hesap bağlı değilse önce bağlama penceresi açılır.</summary>
        private void BagliyleAc(string hataBasligi, Func<Form> olustur)
        {
            bool bagli = false;
            if (!ListeBicimi.Calistir(FindForm(), hataBasligi, () => bagli = islemler.BagliMi())) return;
            if (bagli || Ac("Poliçe bağlanamadı", () => new MusteriBaglaForm())) Ac(hataBasligi, olustur);
        }

        // ---------------- Parçalar ----------------

        /// <summary>
        /// Tıklanan kart: sayı kartı, tek satırlık uyarı ya da tür kartı. Düğme gibi davranır: Tab ile odaklanır, Enter ya da
        /// boşluk tuşuyla açılır. Etkin olmayan tür kartı "Yakında" rozeti taşır, tıklanmaz ve odak almaz.
        /// </summary>
        private sealed class OzetKarti : KartPanel
        {
            private static readonly Font SayiYazisi = new Font("Segoe UI Semibold", 18F), KucukYazi = new Font("Segoe UI", 8.5F);
            private const TextFormatFlags Tek = TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            private readonly char ikon;
            private readonly Color vurgu, ikonZemin;
            private string baslik, deger = "…", alt = "";
            private Color altRenk;
            private bool aciklamali, tiklanir = true;

            public OzetKarti(char ikon, string baslik, Color vurgu, Color ikonZemin)
            {
                this.ikon = ikon;
                this.baslik = baslik;
                this.vurgu = vurgu;
                this.ikonZemin = ikonZemin;
                altRenk = vurgu;
                SetStyle(ControlStyles.Selectable, true);
                TabStop = true;
                Cursor = Cursors.Hand;
                AccessibleRole = AccessibleRole.PushButton;
                AccessibleName = baslik;
            }

            public void Ayarla(string yeniDeger, string yeniAlt, Color renk)
            {
                deger = yeniDeger;
                alt = yeniAlt;
                altRenk = renk;
                AccessibleName = baslik + ": " + deger + (alt == "" ? "" : ", " + alt);
                Invalidate();
            }

            public void UyariYap(string metin, string aciklama)
            {
                baslik = metin;
                deger = null;
                Cerceve = Tema.Uyari;
                Ayarla(null, aciklama, Tema.IkincilMetin);
                AccessibleName = metin + ". " + aciklama;
            }

            public void AciklamaYap(string aciklama, bool etkin)
            {
                aciklamali = true;
                tiklanir = etkin;
                alt = aciklama;
                AccessibleName = baslik + " sigortası" + (etkin ? ": teklif al" : ", yakında");
                AccessibleDescription = aciklama;
                if (etkin) return;
                SetStyle(ControlStyles.Selectable, false);
                TabStop = false;
                Cursor = Cursors.Default;
                AccessibleRole = AccessibleRole.StaticText;
            }

            protected override bool IsInputKey(Keys tus) { return tus == Keys.Enter || tus == Keys.Space || base.IsInputKey(tus); }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                if (!tiklanir || (e.KeyCode != Keys.Enter && e.KeyCode != Keys.Space)) return;
                e.Handled = true;
                OnClick(EventArgs.Empty);
            }

            private bool uzerinde;
            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); uzerinde = tiklanir; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); uzerinde = false; Invalidate(); }
            protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
            protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                Graphics g = e.Graphics;
                int boy = aciklamali ? 36 : 46, ix = aciklamali ? 16 : 20, iy = aciklamali ? 16 : (Height - boy) / 2;
                using (GraphicsPath yol = Tema.YuvarlakYol(new RectangleF(ix, iy, boy, boy), 11f))
                using (SolidBrush b = new SolidBrush(ikonZemin)) g.FillPath(b, yol);
                int ib = boy == 36 ? 18 : 22;
                using (Bitmap bmp = Tema.IkonResmi(ikon, vurgu, ib)) g.DrawImage(bmp, ix + (boy - ib) / 2, iy + (boy - ib) / 2);

                int x = ix + boy + (aciklamali ? 12 : 16), gen = Width - x - 14;
                if (aciklamali)
                {
                    TextRenderer.DrawText(g, baslik, BolumYazisi, new Rectangle(x, iy, gen, boy), tiklanir ? Tema.Metin : Tema.IkincilMetin, Tek | TextFormatFlags.VerticalCenter);
                    if (!tiklanir) RozetCiz(g, iy + boy / 2);
                    TextRenderer.DrawText(g, alt, KucukYazi, new Rectangle(ix, 62, Width - 2 * ix, Height - 70), Tema.IkincilMetin,
                        TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                }
                else if (deger == null)
                {
                    TextRenderer.DrawText(g, baslik, BolumYazisi, new Rectangle(x, Height / 2 - 24, gen, 24), Tema.Metin, Tek | TextFormatFlags.VerticalCenter);
                    TextRenderer.DrawText(g, alt, Tema.Yazi, new Rectangle(x, Height / 2 + 2, gen, 20), altRenk, Tek | TextFormatFlags.VerticalCenter);
                }
                else
                {
                    TextRenderer.DrawText(g, baslik, Tema.Yazi, new Rectangle(x, 13, gen, 18), Tema.IkincilMetin, Tek | TextFormatFlags.VerticalCenter);
                    TextRenderer.DrawText(g, deger, SayiYazisi, new Rectangle(x, 31, gen, 36), Tema.Metin, Tek | TextFormatFlags.VerticalCenter);
                    TextRenderer.DrawText(g, alt, KucukYazi, new Rectangle(x, 68, gen, 18), altRenk, Tek | TextFormatFlags.VerticalCenter);
                }

                bool odak = Focused && ShowFocusCues;   // odak halkası yalnız klavyeyle gezinirken
                if (!odak && !uzerinde) return;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float ic = odak ? 2.5f : 0.5f;
                using (GraphicsPath yol = Tema.YuvarlakYol(new RectangleF(ic, ic, Width - 2 * ic - 1, Height - 2 * ic - 1), odak ? 12f : 14f))
                using (Pen p = new Pen(Tema.Ana, odak ? 2f : 1f)) g.DrawPath(p, yol);
            }

            private void RozetCiz(Graphics g, int orta)
            {
                const string yazi = "Yakında";
                Size s = TextRenderer.MeasureText(g, yazi, KucukYazi, Size.Empty, TextFormatFlags.NoPadding);
                Rectangle r = new Rectangle(Width - s.Width - 16 - 14, orta - 11, s.Width + 16, 22);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath yol = Tema.YuvarlakYol(r, 11f))
                using (SolidBrush b = new SolidBrush(Tema.UyariZemini)) g.FillPath(b, yol);
                TextRenderer.DrawText(g, yazi, KucukYazi, r, Tema.Uyari, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }

        /// <summary>Solda "3/5" halkası, sağda profil adımları (✓ tamam, ○ eksik).</summary>
        private sealed class ProfilGostergesi : Control
        {
            private static readonly Font HalkaYazisi = new Font("Segoe UI Semibold", 17F), IsaretYazisi = new Font("Segoe UI Symbol", 9.5F);
            private KeyValuePair<string, bool>[] adimlar = new KeyValuePair<string, bool>[0];
            private int tamam;

            public ProfilGostergesi()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
                SetStyle(ControlStyles.Selectable, false);
                TabStop = false;
                AccessibleRole = AccessibleRole.StaticText;
            }

            public void Ayarla(MusteriProfil p)
            {
                adimlar = new[]
                {
                    new KeyValuePair<string, bool>("E-posta doğrulandı", p.EpostaDogrulandi), new KeyValuePair<string, bool>("Poliçe bağlandı", p.PoliceBagli),
                    new KeyValuePair<string, bool>("Telefon", !string.IsNullOrWhiteSpace(p.Telefon)), new KeyValuePair<string, bool>("Adres", !string.IsNullOrWhiteSpace(p.Adres)),
                    new KeyValuePair<string, bool>("Doğum tarihi", p.DogumTarihi.HasValue)
                };
                tamam = p.Tamamlanan;
                string eksik = string.Join(", ", adimlar.Where(a => !a.Value).Select(a => a.Key));
                AccessibleName = "Profil: " + tamam + "/" + MusteriProfil.Toplam + " tamamlandı" + (eksik == "" ? "" : ". Eksik: " + eksik);
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Tema.Yuzey);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle halka = new Rectangle(8, 18, 100, 100);
                using (Pen p = new Pen(Tema.Kenarlik, 10f)) g.DrawEllipse(p, halka);
                if (tamam > 0)
                    using (Pen p = new Pen(Tema.Ana, 10f)) g.DrawArc(p, halka, -90, 360f * tamam / MusteriProfil.Toplam);
                TextRenderer.DrawText(g, tamam + "/" + MusteriProfil.Toplam, HalkaYazisi, halka, Tema.Metin,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                int y = 6;
                foreach (KeyValuePair<string, bool> a in adimlar)
                {
                    TextRenderer.DrawText(g, a.Value ? "✓" : "○", IsaretYazisi, new Rectangle(132, y, 20, 24), a.Value ? Tema.Basari : Tema.IkincilMetin,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    TextRenderer.DrawText(g, a.Key, Tema.Yazi, new Rectangle(154, y, Width - 154, 24), a.Value ? Tema.Metin : Tema.IkincilMetin,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                    y += 25;
                }
            }
        }
    }

    /// <summary>"Bilgileri tamamla": müşterinin kendi telefon, adres ve doğum tarihi.</summary>
    internal sealed class MusteriIletisimForm : Form
    {
        private readonly MusteriPanelIslemleri islemler = new MusteriPanelIslemleri();
        private DegisiklikIzleyici izleyici;
        private readonly TextBox txtTelefon = new TextBox { Name = "txtTelefon", MaxLength = 15, TabIndex = 0 };
        private readonly TextBox txtAdres = new TextBox { Name = "txtAdres", Multiline = true, Height = 56, MaxLength = 250, TabIndex = 1 };
        private readonly DateTimePicker dtpDogum = new DateTimePicker
        {
            Name = "dtpDogum", Format = DateTimePickerFormat.Short, ShowCheckBox = true, MinDate = new DateTime(1900, 1, 1), TabIndex = 2
        };
        private readonly Button btnKaydet = new Button { Name = "btnKaydet", Text = "Kaydet", TabIndex = 0 };
        private readonly Button btnVazgec = new Button { Name = "btnVazgec", Text = "Vazgeç", TabIndex = 1, DialogResult = DialogResult.Cancel };

        public MusteriIletisimForm()
        {
            Musteri m = islemler.Bilgilerim();
            Text = "Bilgilerim";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            txtTelefon.Text = m.Telefon;
            txtAdres.Text = m.Adres;
            dtpDogum.MaxDate = DateTime.Today;
            dtpDogum.Value = m.DogumTarihi ?? DateTime.Today.AddYears(-30);
            dtpDogum.Checked = m.DogumTarihi.HasValue;

            Controls.AddRange(new Control[] { txtTelefon, txtAdres, dtpDogum, btnKaydet, btnVazgec });
            AcceptButton = btnKaydet;
            CancelButton = btnVazgec;
            Tema.Uygula(this);
            KartDuzeni(m);
            btnKaydet.Click += btnKaydet_Click;
            Load += (s, e) => izleyici = DegisiklikIzleyici.Baslat(this);
        }

        private void KartDuzeni(Musteri m)
        {
            SuspendLayout();
            PencereBasligi baslik = new PencereBasligi();
            AltCubuk altCubuk = new AltCubuk();
            Panel icerik = PencereDuzeni.IcerikAlani();
            const int pencereGenisligi = 500;
            KartPanel kart = new KartPanel { Text = "İletişim bilgileri" };
            PencereDuzeni.KartDoldur(kart, pencereGenisligi - 2 * PencereDuzeni.Kenar, Yazi("Telefon"), txtTelefon, Yazi("Adres"), txtAdres,
                Yazi("Doğum tarihi"), dtpDogum, null, Yazi("Ad, soyad ve TC kimlik no değişikliği için acentenize başvurun."));
            PencereDuzeni.AraliklariAc(kart, PencereDuzeni.HataPayi);
            kart.Location = new Point(PencereDuzeni.Kenar, PencereDuzeni.UstBosluk);
            icerik.Controls.Add(kart);
            altCubuk.SagaEkle(btnKaydet, btnVazgec);
            PencereDuzeni.Kur(this, pencereGenisligi, kart.Bottom, baslik, icerik, altCubuk);
            baslik.Ayarla("Bilgilerim", m.AdSoyad + " · " + Musteri.TcMaskele(m.TcKimlikNo), null);
            ResumeLayout(true);
        }

        private static Label Yazi(string metin) { return new Label { Text = metin, Font = Tema.Yazi, BackColor = Tema.Yuzey, UseMnemonic = false }; }

        private Control AlanBul(string parametre)
        {
            return parametre == "Telefon" ? txtTelefon : parametre == "Adres" ? txtAdres : parametre == "DogumTarihi" ? (Control)dtpDogum : null;
        }

        private void btnKaydet_Click(object sender, EventArgs e)
        {
            KutuCercevesi.HatalariTemizle(this);
            try
            {
                islemler.IletisimGuncelle(txtTelefon.Text, txtAdres.Text, dtpDogum.Checked ? dtpDogum.Value.Date : (DateTime?)null);
                if (izleyici != null) izleyici.Temizle();
                Mesaj.Bilgi(this, "Bilgileriniz kaydedildi.");
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                PencereDuzeni.HatayiGoster(this, "Bilgiler kaydedilemedi", ex, AlanBul);
            }
        }
    }
}
