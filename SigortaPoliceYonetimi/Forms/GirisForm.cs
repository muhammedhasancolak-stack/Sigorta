using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Kullanıcı adı ve şifre ile giriş ekranı (0.9 maketi): solda koyu yeşil marka alanı, sağda beyaz giriş formu.
    /// Başarılı girişte oturum açılır. Google ve telefonla (QR + Bluetooth) giriş de buradan yapılır.
    /// </summary>
    public partial class GirisForm : Form
    {
        private readonly KullaniciIslemleri islemler = new KullaniciIslemleri();
        private CancellationTokenSource googleIptal;   // Google girişi beklenirken dolu, diğer zamanlarda null
        private bool kapandi;

        /// <summary>Maketteki slogan rengi (koyu yeşil zemin üstünde soluk yeşil).</summary>
        private static readonly Color SloganRengi = ColorTranslator.FromHtml("#9FCBB9");

        // Bir kez oluşturulup form kapanınca bırakılan çizim kaynağı
        private readonly Bitmap logoResmi = Logo.Ciz(84);

        private GirisKutusu kutuKullanici;
        private GirisKutusu kutuSifre;

        public GirisForm()
        {
            InitializeComponent();
            Tema.Uygula(this);

            // Yuvarlak çerçeveli giriş kutuları temadan sonra eklenir (tema düz kenarlık koymasın)
            kutuKullanici = new GirisKutusu(txtKullanici) { Name = "kutuKullanici", TabIndex = 0 };
            kutuSifre = new GirisKutusu(txtSifre) { Name = "kutuSifre", TabIndex = 1 };
            pnlForm.Controls.Add(kutuKullanici);
            pnlForm.Controls.Add(kutuSifre);

            pnlBaslik.BackColor = Tema.MenuZemini;
            Tema.MarkaSusle(pnlBaslik);
            pnlForm.BackColor = Tema.Yuzey;
            picLogo.Image = logoResmi;
            picLogo.BackColor = Tema.MenuZemini;
            lblLogo.ForeColor = Tema.MenuMetin;
            lblSlogan.ForeColor = SloganRengi;
            lblGirisBaslik.ForeColor = Tema.Metin;
            lblAltBaslik.ForeColor = Tema.IkincilMetin;
            lblKullanici.ForeColor = Tema.IkincilMetin;
            lblSifre.ForeColor = Tema.IkincilMetin;
            lblHata.ForeColor = Tema.Hata;
            lblIpucu.ForeColor = Tema.IkincilMetin;
            lblVeya.ForeColor = Tema.IkincilMetin;

            lnkUnuttum.LinkClicked += lnkUnuttum_LinkClicked;
            lnkKayit.LinkClicked += lnkKayit_LinkClicked;

            Yerlestir();

            // Boyutlar kesinleşti: ikonlar genişliğe göre yeniden konsun
            Tema.ButonBoya(btnGiris);
            Tema.ButonBoya(btnGoogle);
            btnGoogle.Image = Tema.GoogleIkonu(18);   // kapanınca düğme bırakır
            Tema.ButonBoya(btnQr);

            lblVeya.Paint += VeyaCizgileri;
            ActiveControl = txtKullanici;
        }

        /// <summary>
        /// Bütün konum ve boyutları piksel olarak verir (pencere sabit boyutlu, 960 x 568).
        /// Sağdaki form sütunu 380 px genişliğinde, yatayda ve dikeyde ortalıdır; kontroller tek bir
        /// "y" sayacıyla alt alta dizilir, böylece hiçbiri diğerinin üstüne binmez.
        /// </summary>
        private void Yerlestir()
        {
            const int solGenislik = 380, sutunGenislik = 380, toplamYukseklik = 524;
            ClientSize = new Size(960, 568);
            pnlBaslik.Width = solGenislik;

            // Sol marka alanı: logo, ad ve slogan bir blok olarak yatayda ve dikeyde ortalanır
            lblSlogan.MaximumSize = new Size(300, 0);
            lblSlogan.TextAlign = ContentAlignment.TopCenter;   // iki satıra kayarsa satırlar da ortalı olsun
            const int logoBoyu = 84, logoAdBoslugu = 14, adSloganBoslugu = 2;
            int blokYuksekligi = logoBoyu + logoAdBoslugu + lblLogo.Height + adSloganBoslugu + lblSlogan.Height;
            int solY = (ClientSize.Height - blokYuksekligi) / 2;
            picLogo.SetBounds((solGenislik - logoBoyu) / 2, solY, logoBoyu, logoBoyu);
            lblLogo.Location = new Point((solGenislik - lblLogo.Width) / 2, picLogo.Bottom + logoAdBoslugu);
            lblSlogan.Location = new Point((solGenislik - lblSlogan.Width) / 2, lblLogo.Bottom + adSloganBoslugu);

            // Sağ form sütunu
            int x = (ClientSize.Width - solGenislik - sutunGenislik) / 2;
            int y = (ClientSize.Height - toplamYukseklik) / 2;
            Action<Control, int, int> diz = (c, bosluk, yukseklik) =>
            {
                c.SetBounds(x, y + bosluk, sutunGenislik, yukseklik);
                y = c.Bottom;
            };
            diz(lblGirisBaslik, 0, 36);
            diz(lblAltBaslik, 4, 20);
            diz(lblKullanici, 20, 18);
            diz(kutuKullanici, 6, 42);
            diz(lblSifre, 14, 18);
            diz(kutuSifre, 6, 42);
            diz(lnkUnuttum, 4, 20);
            diz(lblHata, 2, 20);
            diz(btnGiris, 6, 42);
            diz(lblVeya, 14, 18);
            diz(btnGoogle, 14, 42);
            diz(btnQr, 14, 42);
            diz(lnkKayit, 8, 20);
            diz(lblIpucu, 6, 20);

            // Label yazıyı birkaç piksel içeriden çizer; sol kenarlar kutu ve butonlarla hizalansın
            lblGirisBaslik.Left -= 5;
            lblAltBaslik.Left -= 3;
            lblKullanici.Left -= 3;
            lblSifre.Left -= 3;
            lblHata.Left -= 3;
            lnkUnuttum.SetBounds(x + sutunGenislik - 120 + 3, lnkUnuttum.Top, 120, 20);   // yalnız sağdaki yazı kadar yer tıklanır
        }

        /// <summary>"veya" yazısının iki yanına ince ayırıcı çizgi çizer.</summary>
        private void VeyaCizgileri(object sender, PaintEventArgs e)
        {
            int yazi = TextRenderer.MeasureText("veya", lblVeya.Font).Width + 16;
            int orta = lblVeya.Height / 2, sol = (lblVeya.Width - yazi) / 2;
            using (Pen p = new Pen(Tema.Kenarlik))
            {
                e.Graphics.DrawLine(p, 0, orta, sol, orta);
                e.Graphics.DrawLine(p, sol + yazi, orta, lblVeya.Width, orta);
            }
        }

        /// <summary>Esc: Google girişi bekleniyorsa beklemeyi bırakır, değilse giriş ekranını kapatır.</summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                if (googleIptal != null) { googleIptal.Cancel(); return true; }
                DialogResult = DialogResult.Cancel;
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        /// <summary>Form kapanınca kodla oluşturulan resim ve yazı tipini bırakır.</summary>
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            kapandi = true;
            if (googleIptal != null) googleIptal.Cancel();
            base.OnFormClosed(e);
            picLogo.Image = null;
            logoResmi.Dispose();
        }

        /// <summary>
        /// Yuvarlak köşeli (8 px) giriş kutusu: içinde kenarlıksız tek satırlık TextBox dikeyde ortalanır.
        /// Odaktayken çerçeve yeşile döner; kutunun boş yerine tıklayınca yazı alanına odaklanır.
        /// (Çok satırlı yapılmadı, çünkü o zaman şifre gizleme çalışmaz.)
        /// </summary>
        private sealed class GirisKutusu : Panel
        {
            private readonly TextBox kutu;

            public GirisKutusu(TextBox kutu)
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                Tag = Tema.TemaDisi;
                BackColor = Tema.Yuzey;
                Cursor = Cursors.IBeam;

                this.kutu = kutu;
                kutu.BorderStyle = BorderStyle.None;
                kutu.BackColor = Tema.Yuzey;
                kutu.ForeColor = Tema.Metin;
                kutu.GotFocus += OdakDegisti;
                kutu.LostFocus += OdakDegisti;
                Controls.Add(kutu);
            }

            private void OdakDegisti(object sender, EventArgs e) { Invalidate(); }

            protected override void OnLayout(LayoutEventArgs levent)
            {
                base.OnLayout(levent);
                kutu.SetBounds(12, (Height - kutu.Height) / 2, Math.Max(10, Width - 24), kutu.Height);
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                kutu.Focus();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Parent != null ? Parent.BackColor : Tema.Yuzey);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float olcek = DeviceDpi / 96f;
                using (GraphicsPath yol = Tema.YuvarlakYol(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 8f * olcek))
                {
                    using (SolidBrush b = new SolidBrush(Tema.Yuzey)) g.FillPath(b, yol);
                    using (Pen p = new Pen(kutu.Focused ? Tema.Ana : Tema.GirisKenari, kutu.Focused ? 2f : 1f)) g.DrawPath(p, yol);
                }
            }
        }

        /// <summary>
        /// Giriş yöntemlerini açar/kapatır: bir yöntem sürerken diğeri başlatılamaz. Beklerken Google düğmesi
        /// açık kalırsa "Vazgeç" işini görür.
        /// </summary>
        private void DugmeleriAyarla(bool acik, bool googleAcik)
        {
            btnGiris.Enabled = btnQr.Enabled = lnkUnuttum.Enabled = lnkKayit.Enabled = acik;
            btnGoogle.Enabled = googleAcik;
        }

        private void btnGiris_Click(object sender, EventArgs e)
        {
            lblHata.Text = "";
            try
            {
                if (islemler.GirisYap(txtKullanici.Text, txtSifre.Text) != null)
                {
                    DialogResult = DialogResult.OK;
                    return;
                }
                SifreyiYenidenIste("Kullanıcı adı, e-posta veya şifre hatalı.");
            }
            catch (EpostaDogrulanmadiException ex)
            {
                EpostaDogrulatVeGir(ex, "Giris");
            }
            catch (GirisReddedildiException ex)   // hesap kilitli (kalan süre mesajda) ya da kapalı
            {
                SifreyiYenidenIste(ex.Message);
            }
            catch (ArgumentException ex)
            {
                lblHata.Text = ex.Message;
            }
            catch (Exception ex)
            {
                HataGoster("Giriş yapılamadı", ex);
            }
        }

        /// <summary>E-postası doğrulanmamış müşteriye kod penceresini açar; kod doğruysa oturum açılır.</summary>
        private void EpostaDogrulatVeGir(EpostaDogrulanmadiException hesap, string logIslem)
        {
            DialogResult sonuc;
            using (KodDogrulamaForm f = new KodDogrulamaForm(hesap.KullaniciId, hesap.Eposta)) sonuc = f.ShowDialog(this);
            if (sonuc == DialogResult.OK) OturumAc(hesap.KullaniciId, logIslem);
            else lblHata.Text = hesap.Message;
        }

        /// <summary>Kodu doğrulanan hesabın oturumunu açar ve giriş ekranını kapatır.</summary>
        private void OturumAc(int kullaniciId, string logIslem)
        {
            try
            {
                islemler.OturumuBaslat(kullaniciId, logIslem);
                DialogResult = DialogResult.OK;
            }
            catch (GirisReddedildiException ex) { lblHata.Text = ex.Message; }
            catch (Exception ex) { HataGoster("Giriş yapılamadı", ex); }
        }

        /// <summary>Kayıt penceresi: e-posta hemen doğrulanırsa oturum açılır, doğrulanmazsa kullanıcı adı hazır gelir.</summary>
        private void lnkKayit_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            lblHata.Text = "";
            using (KayitForm f = new KayitForm())
            {
                DialogResult sonuc = f.ShowDialog(this);
                if (f.KullaniciId == null) return;
                if (sonuc == DialogResult.OK) { OturumAc(f.KullaniciId.Value, "Giris"); return; }
                txtKullanici.Text = f.KullaniciAdi;
                txtSifre.Clear();
                txtSifre.Focus();
                Mesaj.Bilgi(this, "Hesabınız açıldı. Giriş yaptığınızda e-posta kodunu yazabilirsiniz.");
            }
        }

        private void lnkUnuttum_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            lblHata.Text = "";
            using (SifreSifirlaForm f = new SifreSifirlaForm(txtKullanici.Text))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                txtKullanici.Text = f.Eposta;
                txtSifre.Clear();
                txtSifre.Focus();
                Mesaj.Bilgi(this, "Şifreniz değişti. Yeni şifrenizle giriş yapabilirsiniz.");
            }
        }

        private void SifreyiYenidenIste(string mesaj)
        {
            lblHata.Text = mesaj;
            txtSifre.Clear();
            txtSifre.Focus();
        }

        /// <summary>Beklenmeyen hata: ayrıntı dosyaya yazılır, kullanıcıya ne yapacağı söylenir.</summary>
        private void HataGoster(string baslik, Exception ex)
        {
            LogYazici.HataYaz(ex);
            Mesaj.Hata(this, baslik, ex is System.Data.SqlClient.SqlException
                ? "Veritabanına ulaşılamadı. Biraz bekleyip tekrar deneyin; sorun sürerse bilgisayarı yeniden başlatın."
                : "Beklenmeyen bir sorun oluştu. Tekrar deneyin.");
        }

        /// <summary>QR girişinde kayıtlı telefonun Bluetooth ile aranacağı en uzun süre (saniye).</summary>
        public const int BluetoothBeklemeSaniye = 10;

        /// <summary>
        /// QR + Bluetooth ile giriş (Windows'taki telefonla giriş gibi): QR telefonla okutulup onaylanır, ardından
        /// kullanıcının kayıtlı telefonunun yakında olduğu kontrol edilir. Oturum ancak ikisi de geçilince açılır.
        /// </summary>
        private async void btnQr_Click(object sender, EventArgs e)
        {
            lblHata.Text = "";
            try
            {
                int? kullaniciId = QrForm.GirisIcin(this);
                if (kullaniciId == null || !await BluetoothOnayi(kullaniciId.Value)) return;
                if (kapandi || Oturum.Aktif != null) return;   // arama sürerken pencere kapatıldı
                islemler.OturumuBaslat(kullaniciId.Value, "GirisQr");
                DialogResult = DialogResult.OK;
            }
            catch (EpostaDogrulanmadiException ex)
            {
                EpostaDogrulatVeGir(ex, "GirisQr");
            }
            catch (GirisReddedildiException ex)
            {
                lblHata.Text = ex.Message;
            }
            catch (Exception ex)
            {
                if (!kapandi) HataGoster("Telefonla giriş yapılamadı", ex);
            }
        }

        /// <summary>
        /// QR onayından sonra Bluetooth yakınlık kontrolü. Hesaba bağlı telefon yoksa bilgi verilip geçilir;
        /// varsa ve telefon yakında bulunamazsa giriş yapılmaz.
        /// </summary>
        private async Task<bool> BluetoothOnayi(int kullaniciId)
        {
            string cihazAdi;
            string adres = islemler.BagliTelefon(kullaniciId, out cihazAdi);
            if (adres == null)
            {
                Mesaj.Uyari(this, "Telefonla giriş", "Hesabınıza bağlı telefon olmadığı için Bluetooth kontrolü yapılmadı.\n\n"
                    + "Daha güvenli giriş için Hesap ayarları sayfasındaki \"Telefonumu bağla\" ile telefonunuzu bağlayın.");
                return true;
            }

            bool yakinda = false;
            string neden = "Telefonunuz yakında bulunamadı. Telefonun Bluetooth'u açık ve yanınızda mı?";
            string eskiMetin = btnQr.Text;
            DugmeleriAyarla(false, false);
            btnQr.Text = "Telefonunuz Bluetooth ile aranıyor…";
            UseWaitCursor = true;
            try
            {
                if (await Task.Run(() => BluetoothYakinlik.BluetoothAcikMi()))
                    yakinda = await new BluetoothYakinlik().YakindaMiAsync(adres, TimeSpan.FromSeconds(BluetoothBeklemeSaniye));
                else
                    neden = "Bu bilgisayarın Bluetooth'u kapalı. Açıp tekrar deneyin.";
            }
            finally
            {
                if (!kapandi)
                {
                    UseWaitCursor = false;
                    btnQr.Text = eskiMetin;
                    DugmeleriAyarla(true, true);
                }
            }
            if (kapandi) return false;

            islemler.BluetoothKontrolLogla(kullaniciId, yakinda);
            if (!yakinda)
            {
                lblHata.Text = "Bluetooth doğrulaması başarısız.";
                Mesaj.Uyari(this, "Bluetooth doğrulaması", neden);
            }
            return yakinda;
        }

        /// <summary>
        /// Tarayıcıda Google girişi açılır; dönen Gmail adresi bir kullanıcıya bağlıysa oturum açılır.
        /// Beklerken aynı düğme "Vazgeç" olur, diğer giriş yolları kapanır.
        /// </summary>
        private async void btnGoogle_Click(object sender, EventArgs e)
        {
            if (googleIptal != null)
            {
                googleIptal.Cancel();
                return;
            }

            lblHata.Text = "";
            if (!GoogleGiris.Ayarli)
            {
                Mesaj.Uyari(this, "Google ile giriş",
                    "Google ile giriş bu bilgisayarda henüz ayarlanmamış. Kullanıcı adı ve şifrenizle giriş yapabilirsiniz.");
                return;
            }

            string eskiMetin = btnGoogle.Text;
            googleIptal = new CancellationTokenSource();
            DugmeleriAyarla(false, true);
            btnGoogle.Text = "Tarayıcıda giriş bekleniyor…  Vazgeç";
            try
            {
                string eposta = await new GoogleGiris().EpostaAlAsync(TimeSpan.FromMinutes(2), googleIptal.Token);
                // Geç gelen yanıt, kapanmış ekranda ya da açık oturumun üstüne giriş yapmasın
                if (kapandi || googleIptal.IsCancellationRequested || Oturum.Aktif != null) return;
                Activate();   // tarayıcıdan uygulamaya geri dön

                if (islemler.GoogleIleGiris(eposta) != null)
                {
                    DialogResult = DialogResult.OK;
                    return;
                }
                lblHata.Text = "Bu Google hesabı bir kullanıcıya bağlı değil.";
                Mesaj.Uyari(this, "Google ile giriş", eposta + " hesabı henüz bir kullanıcıya bağlanmamış.\n\n"
                    + "Önce kullanıcı adı ve şifreyle giriş yapıp Hesap ayarları sayfasında Google hesabının yanındaki \"Bağla\" düğmesini kullanın.");
            }
            catch (OperationCanceledException)
            {
                if (!kapandi) lblHata.Text = "Google girişi iptal edildi.";
            }
            catch (Exception ex) when (ex is TimeoutException || ex is GirisReddedildiException)
            {
                if (!kapandi) lblHata.Text = ex.Message;
            }
            catch (InvalidOperationException ex)   // Google'a ulaşılamadı, yanıt doğrulanamadı (mesajlar GoogleGiris'te)
            {
                LogYazici.HataYaz(ex);
                if (!kapandi) Mesaj.Uyari(this, "Google ile giriş yapılamadı", ex.Message);
            }
            catch (Exception ex)
            {
                if (!kapandi) HataGoster("Google ile giriş yapılamadı", ex);
            }
            finally
            {
                googleIptal.Dispose();
                googleIptal = null;
                if (!kapandi && DialogResult != DialogResult.OK)
                {
                    DugmeleriAyarla(true, true);
                    btnGoogle.Text = eskiMetin;
                }
            }
        }
    }
}
