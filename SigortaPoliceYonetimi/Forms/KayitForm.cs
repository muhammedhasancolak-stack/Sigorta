using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Kayıt ol penceresi (onaylı maket: ZKayit): solda yeşil adım paneli, sağda form. Hesap açılınca kod penceresi
    /// gelir; e-posta doğrulanırsa sonuç OK olur.
    /// </summary>
    public class KayitForm : HesapPenceresi
    {
        private const int SolGenislik = 340, Sutun = 480, Ara = 12;

        private readonly TextBox txtAdSoyad, txtEposta, txtKullanici, txtSifre, txtSifre2;
        private readonly CheckBox chkKvkk = new CheckBox(), chkSozlesme = new CheckBox();
        private readonly Panel pnlForm = new Panel { Dock = DockStyle.Fill, TabIndex = 0 };
        private readonly Panel pnlOnay = new Panel { TabIndex = 5 };
        private readonly Label lblOnayHata;
        private readonly Button btnKayit;
        private readonly Bitmap logo = Logo.Ciz(72);
        private bool onayHatali;

        /// <summary>Hesap açıldıysa kullanıcı numarası (e-posta henüz doğrulanmamış olabilir), açılmadıysa null.</summary>
        public int? KullaniciId { get; private set; }

        /// <summary>Açılan hesabın kullanıcı adı.</summary>
        public string KullaniciAdi { get; private set; }

        public KayitForm()
        {
            Text = "Sigorta360 – Kayıt ol";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(960, 626);
            pnlForm.BackColor = Tema.Yuzey;
            Controls.Add(pnlForm);   // Fill önce eklenir: önce sol panel yerleşir
            Controls.Add(SolPanel());

            int x = (ClientSize.Width - SolGenislik - Sutun) / 2, yarim = (Sutun - Ara) / 2, sag = x + yarim + Ara, y = 34;
            YaziEkle(pnlForm, "Kayıt ol", BaslikYazisi, Tema.Metin, x, y, Sutun);
            YaziEkle(pnlForm, "Birkaç bilgiyle hesabınızı açın.", AltYazi, Tema.IkincilMetin, x, y + 38, Sutun);
            y += 72;
            txtAdSoyad = KutuEkle(pnlForm, "Ad soyad", x, y, Sutun, 80, 0);
            y += SatirBoyu;
            txtEposta = KutuEkle(pnlForm, "E-posta", x, y, yarim, 100, 1);
            txtKullanici = KutuEkle(pnlForm, "Kullanıcı adı", sag, y, yarim, 30, 2);
            y += SatirBoyu;
            txtSifre = KutuEkle(pnlForm, "Şifre", x, y, yarim, 50, 3);
            txtSifre2 = KutuEkle(pnlForm, "Şifre (tekrar)", sag, y, yarim, 50, 4);
            txtSifre.UseSystemPasswordChar = txtSifre2.UseSystemPasswordChar = true;
            y += SatirBoyu;
            YaziEkle(pnlForm, "En az 8 karakter; harf ve rakam içermeli.", Tema.Yazi, Tema.IkincilMetin, x, y, Sutun);

            // Zorunlu onaylar
            pnlOnay.SetBounds(x, y + 26, Sutun, 128);
            pnlOnay.Paint += OnayPaneliCiz;
            pnlForm.Controls.Add(pnlOnay);
            OnaySatiri(chkKvkk, 10, 0, "KVKK Aydınlatma Metni'ni okudum; kişisel verilerimin bu metinde belirtilen amaçlarla işlenmesini kabul ediyorum. *",
                "KVKK Aydınlatma Metni", HesapMetinleri.Kvkk);
            OnaySatiri(chkSozlesme, 54, 2, "Kullanıcı Sözleşmesi'ni ve Gizlilik Politikası'nı kabul ediyorum. *",
                "Kullanıcı Sözleşmesi", HesapMetinleri.Sozlesme, "Gizlilik Politikası", HesapMetinleri.Gizlilik);
            lblOnayHata = YaziEkle(pnlOnay, "", Tema.KalinYazi, Tema.Hata, 12, 84, Sutun - 24);
            lblOnayHata.Height = 36;
            lblOnayHata.TextAlign = ContentAlignment.MiddleLeft;

            y = pnlOnay.Bottom + 12;
            btnKayit = DugmeEkle(pnlForm, "Kayıt ol", x, y, Sutun, 6, true);
            btnKayit.Click += btnKayit_Click;
            BaglantiYazisi giris = new BaglantiYazisi("Zaten hesabınız var mı? Giriş yapın", "Giriş yapın") { TabIndex = 7, TextAlign = ContentAlignment.MiddleCenter };
            giris.SetBounds(x, y + 52, Sutun, 22);
            giris.LinkClicked += (s, e) => Close();
            pnlForm.Controls.Add(giris);

            AcceptButton = btnKayit;
            ActiveControl = txtAdSoyad;
        }

        /// <summary>Koyu yeşil sol alan: logo, tanıtım cümlesi ve üç adım.</summary>
        private Panel SolPanel()
        {
            Panel p = new Panel { Dock = DockStyle.Left, Width = SolGenislik, BackColor = Tema.MenuZemini, TabStop = false };
            Tema.MarkaSusle(p);
            p.Controls.Add(new PictureBox { Image = logo, BackColor = Tema.MenuZemini, Bounds = new Rectangle(36, 44, 72, 72) });
            YaziEkle(p, "Sigorta360", new Font("Segoe UI Semibold", 21F), Tema.MenuMetin, 32, 130, 280);
            Label slogan = YaziEkle(p, "Hesabınızı oluşturun; poliçelerinizi ve hasar başvurularınızı tek yerden takip edin.",
                new Font("Segoe UI", 11.25F), Tema.HesapRolMetin, 33, 174, 272);
            slogan.Height = 70;
            string[] adimlar = { "Bilgilerinizi girin", "E-postanıza gelen 6 haneli kodu yazın", "Giriş yapıp poliçelerinizi bağlayın" };
            int y = ClientSize.Height - 44 - 3 * 32;
            for (int i = 0; i < 3; i++)
                p.Controls.Add(new Adim(i + 1, adimlar[i], i == 0) { Bounds = new Rectangle(36, y + i * 32, 272, 24) });
            return p;
        }

        /// <summary>Onay kutusu ve yanındaki bağlantılı yazı. Bağlantı metni açar, düz yazıya tıklamak kutuyu işaretler.</summary>
        private void OnaySatiri(CheckBox kutu, int y, int sekme, string yazi, params string[] baglantilar)
        {
            string[] adlar = new string[baglantilar.Length / 2];
            for (int i = 0; i < adlar.Length; i++) adlar[i] = baglantilar[2 * i];

            kutu.Text = "";
            kutu.AccessibleName = yazi;
            kutu.AutoSize = false;
            kutu.TabIndex = sekme;
            kutu.SetBounds(11, y - 1, 24, 24);
            kutu.CheckedChanged += (s, e) => { if (onayHatali) OnayHatasi(null); };
            kutu.Cursor = Cursors.Hand;
            kutu.Paint += OnayKutusuCiz;
            pnlOnay.Controls.Add(kutu);

            BaglantiYazisi l = new BaglantiYazisi(yazi, adlar) { TabIndex = sekme + 1, LinkBehavior = LinkBehavior.AlwaysUnderline };
            l.SetBounds(40, y, Sutun - 52, 40);
            l.DuzYaziTiklandi += (s, e) => { kutu.Checked = !kutu.Checked; kutu.Focus(); };
            l.LinkClicked += (s, e) =>
            {
                int i = Array.IndexOf(adlar, (string)e.Link.LinkData);
                using (MetinPenceresi m = new MetinPenceresi(adlar[i], baglantilar[2 * i + 1])) m.ShowDialog(this);
            };
            pnlOnay.Controls.Add(l);
        }

        /// <summary>Onay kutusunu uygulamanın diğer kutuları gibi çizer; odaktayken çevresine yeşil çerçeve koyar.</summary>
        private void OnayKutusuCiz(object sender, PaintEventArgs e)
        {
            CheckBox c = (CheckBox)sender;
            e.Graphics.Clear(pnlOnay.BackColor);
            Tema.OnayKutusuCiz(e.Graphics, new Point(3, 3), c.Checked ? 2 : 0, c.Enabled);
            if (c.Focused) using (Pen p = new Pen(Tema.Ana)) e.Graphics.DrawRectangle(p, 0, 0, c.Width - 1, c.Height - 1);
        }

        private void OnayPaneliCiz(object sender, PaintEventArgs e)
        {
            e.Graphics.Clear(pnlForm.BackColor);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath yol = Tema.YuvarlakYol(new RectangleF(0.5f, 0.5f, pnlOnay.Width - 1.5f, pnlOnay.Height - 1.5f), 10f))
            using (SolidBrush b = new SolidBrush(pnlOnay.BackColor))
            using (Pen p = new Pen(onayHatali ? Tema.Hata : Tema.Kenarlik))
            {
                e.Graphics.FillPath(b, yol);
                e.Graphics.DrawPath(p, yol);
            }
        }

        /// <summary>Onay alanındaki kırmızı uyarıyı gösterir (null: kaldırır).</summary>
        private void OnayHatasi(string mesaj)
        {
            onayHatali = mesaj != null;
            lblOnayHata.Text = mesaj ?? "";
            pnlOnay.BackColor = onayHatali ? Tema.HataZemini : Tema.Yuzey;
            pnlOnay.Invalidate(true);
        }

        /// <summary>Hataları kutularının altında gösterir; odak ilk hatalı kutuya gider.</summary>
        private void HatalariGoster(IEnumerable<KayitHatasiException> hatalar, bool sifrelerFarkli)
        {
            KutuCercevesi.HatalariTemizle(pnlForm);
            OnayHatasi(null);
            Control ilk = null;
            string onay = null;
            bool sifreHatali = false;
            foreach (KayitHatasiException h in hatalar)
            {
                Control kutu;
                switch (h.Alan)
                {
                    case KayitIslemleri.AlanAdSoyad: kutu = txtAdSoyad; break;
                    case KayitIslemleri.AlanEposta: kutu = txtEposta; break;
                    case KayitIslemleri.AlanKullaniciAdi: kutu = txtKullanici; break;
                    case KayitIslemleri.AlanSifre: kutu = txtSifre; sifreHatali = true; break;
                    default:
                        if (ilk == null) ilk = h.Alan == KayitIslemleri.AlanKvkk ? chkKvkk : chkSozlesme;
                        onay = onay == null ? h.Message : "Devam etmek için iki kutuyu da işaretlemeniz gerekir.";
                        continue;
                }
                KutuCercevesi.HataGoster(kutu, h.Message);
                if (ilk == null) ilk = kutu;
            }
            if (sifrelerFarkli && !sifreHatali)
            {
                KutuCercevesi.HataGoster(txtSifre2, "Şifreler aynı değil.");
                if (ilk == null || ilk == chkKvkk || ilk == chkSozlesme) ilk = txtSifre2;
            }
            if (onay != null) OnayHatasi(onay);
            if (ilk != null) ilk.Focus();
        }

        private async void btnKayit_Click(object sender, EventArgs e)
        {
            string ad = txtAdSoyad.Text, eposta = txtEposta.Text.Trim(), kullanici = txtKullanici.Text.Trim(), sifre = txtSifre.Text;
            bool kvkk = chkKvkk.Checked, sozlesme = chkSozlesme.Checked, farkli = sifre != txtSifre2.Text;
            List<KayitHatasiException> hatalar = KayitIslemleri.Denetle(ad, eposta, kullanici, sifre, kvkk, sozlesme);
            HatalariGoster(hatalar, farkli);
            if (hatalar.Count > 0 || farkli) return;

            Mesgul(true);
            try
            {
                KullaniciId = await System.Threading.Tasks.Task.Run(() => new KayitIslemleri().KayitOl(ad, eposta, kullanici, sifre, kvkk, sozlesme));
                KullaniciAdi = kullanici;
            }
            catch (KayitHatasiException ex)
            {
                if (Kapandi) return;
                Mesgul(false);
                HatalariGoster(new[] { ex }, false);
                return;
            }
            catch (Exception ex)
            {
                if (Kapandi) return;
                Mesgul(false);
                BeklenmeyenHata("Hesap açılamadı", ex);
                return;
            }
            if (Kapandi) return;

            Mesgul(false);
            using (KodDogrulamaForm kod = new KodDogrulamaForm(KullaniciId.Value, eposta))
                DialogResult = kod.ShowDialog(this) == DialogResult.OK ? DialogResult.OK : DialogResult.Cancel;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) logo.Dispose();
            base.Dispose(disposing);
        }

        /// <summary>Sol paneldeki numaralı adım; ilk adım dolu yuvarlakla gösterilir.</summary>
        private sealed class Adim : Control
        {
            private readonly int no;
            private readonly bool secili;

            public Adim(int no, string yazi, bool secili)
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
                SetStyle(ControlStyles.Selectable, false);
                this.no = no;
                this.secili = secili;
                Text = yazi;
                TabStop = false;
                Font = new Font("Segoe UI", 9.75F);
                BackColor = Tema.MenuZemini;
                ForeColor = Tema.MenuIkincilMetin;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.Clear(BackColor);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 1, 22, 22);
                if (secili) using (SolidBrush b = new SolidBrush(Tema.MenuCizgi)) e.Graphics.FillEllipse(b, r);
                else using (Pen p = new Pen(Tema.MenuCizgi)) e.Graphics.DrawEllipse(p, r.X + 0.5f, r.Y + 0.5f, 21, 21);
                TextRenderer.DrawText(e.Graphics, no.ToString(), Tema.KalinYazi, new Rectangle(0, 1, 23, 22), secili ? Color.White : ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(32, 0, Width - 32, Height), ForeColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }
        }

        /// <summary>KVKK, sözleşme ve gizlilik metinlerini gösteren kaydırılabilir pencere.</summary>
        private sealed class MetinPenceresi : HesapPenceresi
        {
            public MetinPenceresi(string baslik, string metin)
            {
                Text = baslik;
                StartPosition = FormStartPosition.CenterParent;
                ClientSize = new Size(600, 520);
                BackColor = Tema.Yuzey;
                YaziEkle(this, baslik, BaslikYazisi, Tema.Metin, 24, 18, 552);
                TextBox kutu = new TextBox
                {
                    Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, Font = AltYazi,
                    BackColor = Tema.Yuzey, ForeColor = Tema.Metin, Text = HesapMetinleri.Ibare + "\r\n\r\n" + metin, AccessibleName = baslik,
                    Bounds = new Rectangle(24, 66, 560, 384), TabIndex = 1
                };
                Controls.Add(kutu);
                kutu.Select(0, 0);
                Button kapat = DugmeEkle(this, "Kapat", 476, 464, 100, 0, true);
                kapat.DialogResult = DialogResult.OK;
                AcceptButton = CancelButton = kapat;
                ActiveControl = kapat;
            }
        }
    }

    /// <summary>
    /// Kayıt, kod ve şifre sıfırlama pencerelerinin ortak tabanı: sabit boyutlu pencere, etiketli kutu, düğme,
    /// meşgul durumu ve beklenmeyen hata mesajı. Esc pencereyi kapatır.
    /// </summary>
    public class HesapPenceresi : Form
    {
        protected static readonly Font BaslikYazisi = new Font("Segoe UI Semibold", 19.5F);
        protected static readonly Font AltYazi = new Font("Segoe UI", 10.5F);
        protected static readonly Font EtiketYazisi = new Font("Segoe UI Semibold", 9.75F);
        protected static readonly Font DugmeYazisi = new Font("Segoe UI Semibold", 10.5F);

        /// <summary>Etiket + kutu + altındaki hata satırının toplam yüksekliği.</summary>
        protected const int SatirBoyu = 78;
        private bool mesgul;
        private const int KutuBoyu = KutuCercevesi.Yukseklik;

        /// <summary>Pencere kapandı mı? (Arka plandaki iş bitince kapalı pencereye dokunulmasın.)</summary>
        protected bool Kapandi { get; private set; }

        public HesapPenceresi()
        {
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            Font = Tema.Yazi;
            BackColor = Tema.Yuzey;
            ForeColor = Tema.Metin;
            if (Tema.UygulamaIkonu != null) Icon = Tema.UygulamaIkonu;
        }

        protected static Label YaziEkle(Control kap, string yazi, Font font, Color renk, int x, int y, int gen)
        {
            int pay = font.Size > 15 ? 5 : 3;   // Label yazıyı birkaç piksel içeriden çizer; sol kenarlar kutularla hizalansın
            Label l = new Label { Text = yazi, Font = font, ForeColor = renk, BackColor = Color.Transparent, UseMnemonic = false };
            l.SetBounds(x - pay, y, gen + 2 * pay, font.Height + 2);
            kap.Controls.Add(l);
            return l;
        }

        /// <summary>Etiketli, yuvarlak çerçeveli yazı kutusu ekler.</summary>
        protected static TextBox KutuEkle(Control kap, string etiket, int x, int y, int gen, int sinir, int sekme)
        {
            YaziEkle(kap, etiket, EtiketYazisi, Tema.IkincilMetin, x, y, gen);
            TextBox k = new TextBox { Font = AltYazi, MaxLength = sinir, TabIndex = sekme, AccessibleName = etiket, BackColor = Tema.Yuzey, ForeColor = Tema.Metin };
            kap.Controls.Add(k);
            KutuCercevesi.Ekle(k);
            k.SetBounds(x + KutuCercevesi.PayX, y + 22 + (KutuBoyu - k.PreferredHeight) / 2, gen - 2 * KutuCercevesi.PayX, k.PreferredHeight);
            return k;
        }

        protected static Button DugmeEkle(Control kap, string yazi, int x, int y, int gen, int sekme, bool birincil)
        {
            Button b = new Button { Text = yazi, Font = DugmeYazisi, TabIndex = sekme };
            b.SetBounds(x, y, gen, birincil ? 42 : 36);
            Tema.ButonBoya(b, birincil ? Tema.ButonTuru.Birincil : Tema.ButonTuru.Ikincil);
            kap.Controls.Add(b);
            return b;
        }

        /// <summary>İşlem sürerken kontroller kapatılır (iki kez basılmasın), imleç beklemeye döner.</summary>
        protected void Mesgul(bool mesgul)
        {
            this.mesgul = mesgul;
            foreach (Control c in Controls) c.Enabled = !mesgul;
            UseWaitCursor = mesgul;
        }

        /// <summary>Beklenmeyen hata: ayrıntı dosyaya yazılır, kullanıcıya ne yapacağı söylenir.</summary>
        protected void BeklenmeyenHata(string baslik, Exception ex)
        {
            LogYazici.HataYaz(ex);
            Mesaj.Hata(this, baslik, ex is System.Data.SqlClient.SqlException
                ? "Veritabanına ulaşılamadı. Biraz bekleyip tekrar deneyin."
                : "Beklenmeyen bir sorun oluştu. Tekrar deneyin.");
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { DialogResult = DialogResult.Cancel; return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        /// <summary>Kayıt yazılırken pencere kapanmaz; yoksa sonucu kullanıcı göremezdi.</summary>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (mesgul && e.CloseReason != CloseReason.WindowsShutDown) e.Cancel = true;
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Kapandi = true;
            base.OnFormClosed(e);
        }
    }

    /// <summary>
    /// Tema renkli bağlantı yazısı. Sekmeyle gezilir; Enter ve boşluk bağlantıyı açar (LinkLabel'da Enter normalde
    /// pencerenin varsayılan düğmesine gider).
    /// </summary>
    public class BaglantiYazisi : LinkLabel
    {
        private bool baglantiAcildi;

        /// <summary>Bağlantı olmayan yazıya tıklandı.</summary>
        public event EventHandler DuzYaziTiklandi;

        public BaglantiYazisi() : this("") { }

        /// <param name="baglantilar">Yazının içinde bağlantı olacak parçalar; LinkData olarak da saklanır.</param>
        public BaglantiYazisi(string yazi, params string[] baglantilar)
        {
            Text = yazi;
            UseMnemonic = false;
            Font = new Font("Segoe UI", 9.75F);
            BackColor = Color.Transparent;
            ForeColor = Tema.IkincilMetin;
            LinkColor = VisitedLinkColor = Tema.Ana;
            ActiveLinkColor = Tema.AnaUzerinde;
            LinkBehavior = LinkBehavior.HoverUnderline;
            TabStop = true;
            Links.Clear();
            foreach (string b in baglantilar) Links.Add(yazi.IndexOf(b, StringComparison.Ordinal), b.Length, b);
        }

        protected override bool IsInputKey(Keys keyData) { return keyData == Keys.Enter || base.IsInputKey(keyData); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e.KeyCode == Keys.Space ? new KeyEventArgs(Keys.Enter) : e);
        }

        protected override void OnLinkClicked(LinkLabelLinkClickedEventArgs e)
        {
            baglantiAcildi = true;
            if (e.Button != MouseButtons.Right) base.OnLinkClicked(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            baglantiAcildi = false;
            base.OnMouseUp(e);
            if (!baglantiAcildi && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location) && DuzYaziTiklandi != null)
                DuzYaziTiklandi(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Kayıt ekranındaki örnek metinler (ders projesi için yazıldı). Değişirse <see cref="KayitIslemleri.MetinSurumu"/> yükseltilir.
    /// </summary>
    internal static class HesapMetinleri
    {
        public const string Ibare = "Örnek metin – hukuki belge değildir (NYP dersi projesi)";

        public const string Kvkk =
            "1. Bu metin ne anlatır?\r\n" +
            "Sigorta360'ta hesap açtığınızda hangi bilgilerinizin tutulduğunu ve neden tutulduğunu anlatır.\r\n\r\n" +
            "2. Hangi bilgiler tutulur?\r\n" +
            "• Kayıtta yazdığınız ad soyad, e-posta adresi ve kullanıcı adı\r\n" +
            "• Şifrenizin geri çevrilemeyen özeti (şifrenin kendisi tutulmaz)\r\n" +
            "• Hesabınıza bağlanan poliçe, hasar ve ödeme kayıtları\r\n" +
            "• Giriş zamanları ve hesabınızda yapılan işlemler\r\n\r\n" +
            "3. Neden tutulur?\r\n" +
            "Hesabınızı açmak, sizi tanımak, poliçe ve hasar işlemlerinizi yürütmek ve hesabınızı korumak için.\r\n\r\n" +
            "4. Kimler görebilir?\r\n" +
            "Yalnız işini yapmak için gereken acente çalışanı, hasar uzmanı ve yönetici. Bilgiler reklam için kullanılmaz.\r\n\r\n" +
            "5. Ne kadar süre tutulur?\r\n" +
            "Hesabınız açık olduğu sürece. Hesap silme isteği hesap ayarlarından yapılabilir; istek yöneticiye iletilir.\r\n\r\n" +
            "6. Haklarınız\r\n" +
            "Bilgilerinizin ne olduğunu sorabilir, yanlış olanın düzeltilmesini ve hesabınızın silinmesini isteyebilirsiniz.";

        public const string Sozlesme =
            "1. Hesap\r\n" +
            "Kayıtta doğru bilgi verirsiniz. Her kişi kendi hesabını kullanır; şifrenizi ve size gelen kodları kimseyle paylaşmazsınız.\r\n\r\n" +
            "2. Neler yapabilirsiniz?\r\n" +
            "Size ait poliçeleri, hasar başvurularını ve ödemeleri görebilir, yeni hasar bildirebilirsiniz.\r\n\r\n" +
            "3. Neler yapılmamalı?\r\n" +
            "Başkasının bilgisiyle hesap açmak, gerçek olmayan hasar bildirmek ve başka kişilerin kayıtlarına ulaşmaya çalışmak yasaktır.\r\n\r\n" +
            "4. Prim ve hasar tutarları\r\n" +
            "Ekrandaki prim teklifleri bilgi amaçlıdır. Kesin tutar, poliçe düzenlendiğinde belli olur.\r\n\r\n" +
            "5. Hesabın kapatılması\r\n" +
            "Kurallara uyulmazsa yönetici hesabı kapatabilir. Siz de istediğiniz zaman hesabınızın silinmesini isteyebilirsiniz.\r\n\r\n" +
            "6. Değişiklikler\r\n" +
            "Bu metin değişirse yeni sürüm için onayınız yeniden istenir.";

        public const string Gizlilik =
            "1. Şifreniz\r\n" +
            "Şifreniz yalnız özet olarak tutulur; çalışanlar dahil kimse göremez.\r\n\r\n" +
            "2. Doğrulama kodları\r\n" +
            "E-posta doğrulama ve şifre sıfırlama kodları 10 dakika geçerlidir ve bir kez kullanılır.\r\n\r\n" +
            "3. Hesap güvenliği\r\n" +
            "Art arda 5 hatalı girişte hesap 15 dakika kilitlenir. Şifreniz değiştiğinde bilgilendirilirsiniz.\r\n\r\n" +
            "4. E-posta adresiniz\r\n" +
            "Yalnız hesap işlemleri için kullanılır; tanıtım e-postası gönderilmez.\r\n\r\n" +
            "5. Paylaşım\r\n" +
            "Bilgileriniz başka kişi veya kurumlara satılmaz. E-posta gönderimi açıksa kodlar bir e-posta hizmeti üzerinden iletilir.\r\n\r\n" +
            "6. Soru ve istekler\r\n" +
            "Bilgilerinizle ilgili isteklerinizi yöneticiye iletebilirsiniz.";
    }
}
