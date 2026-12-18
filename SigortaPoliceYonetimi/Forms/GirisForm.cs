using System;
using System.Drawing;
using System.Drawing.Drawing2D;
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
        private int hataliDeneme;

        /// <summary>Maketteki slogan rengi (koyu yeşil zemin üstünde soluk yeşil).</summary>
        private static readonly Color SloganRengi = ColorTranslator.FromHtml("#9FCBB9");
        /// <summary>Maketteki özellik listesinin tik rengi (logonun kalkan kenarıyla aynı yeşil).</summary>
        private static readonly Color TikRengi = ColorTranslator.FromHtml("#43B794");

        /// <summary>Sol alandaki kısa özellik listesi (şimdilik kalsın; Hiro).</summary>
        private static readonly string[] Ozellikler =
        {
            "Gerçek piyasa tarifeleriyle prim hesabı",
            "Telefondan fotoğraflı hasar bildirimi",
            "Excel ve PDF çıktısı"
        };

        // Bir kez oluşturulup form kapanınca bırakılan çizim kaynakları
        private readonly Bitmap logoResmi = Logo.Ciz(84);
        private readonly Bitmap tikResmi = Tema.IkonResmi(Tema.Ikon.Onayla, TikRengi, 18);
        private readonly Font ozellikFontu = new Font("Segoe UI", 10.5F);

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

            Yerlestir();

            // Boyutlar kesinleşti: ikonlar genişliğe göre yeniden konsun
            Tema.ButonBoya(btnGiris);
            Tema.ButonBoya(btnGoogle);
            Tema.ButonBoya(btnQr);

            lblVeya.Paint += VeyaCizgileri;
            pnlBaslik.Paint += OzellikleriCiz;
            ActiveControl = txtKullanici;
        }

        /// <summary>
        /// Bütün konum ve boyutları piksel olarak verir (pencere sabit boyutlu, 960 x 568).
        /// Sağdaki form sütunu 380 px genişliğinde, yatayda ve dikeyde ortalıdır; kontroller tek bir
        /// "y" sayacıyla alt alta dizilir, böylece hiçbiri diğerinin üstüne binmez.
        /// </summary>
        private void Yerlestir()
        {
            const int solGenislik = 380, sutunGenislik = 380, toplamYukseklik = 474;
            ClientSize = new Size(960, 568);
            pnlBaslik.Width = solGenislik;

            // Sol marka alanı: 44 px üst, 40 px yan boşluk
            picLogo.SetBounds(40, 44, 84, 84);
            lblLogo.Location = new Point(36, picLogo.Bottom + 14);
            lblSlogan.MaximumSize = new Size(300, 0);
            lblSlogan.Location = new Point(38, lblLogo.Bottom + 2);
            // Özellik listesi pnlBaslik'in altına çizilir (OzellikleriCiz)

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
            diz(lblHata, 4, 20);
            diz(btnGiris, 6, 42);
            diz(lblVeya, 14, 18);
            diz(btnGoogle, 14, 42);
            diz(btnQr, 14, 42);
            diz(lblIpucu, 12, 20);

            // Label yazıyı birkaç piksel içeriden çizer; sol kenarlar kutu ve butonlarla hizalansın
            lblGirisBaslik.Left -= 5;
            lblAltBaslik.Left -= 3;
            lblKullanici.Left -= 3;
            lblSifre.Left -= 3;
            lblHata.Left -= 3;
        }

        /// <summary>Sol alanın altına tik ikonlu özellik listesini çizer (44 px alt boşluk, satırlar arası 12 px).</summary>
        private void OzellikleriCiz(object sender, PaintEventArgs e)
        {
            const int satir = 20, bosluk = 12, solX = 40;
            int y = pnlBaslik.ClientSize.Height - 44 - (Ozellikler.Length * satir + (Ozellikler.Length - 1) * bosluk);
            foreach (string ozellik in Ozellikler)
            {
                e.Graphics.DrawImage(tikResmi, solX, y + (satir - tikResmi.Height) / 2, tikResmi.Width, tikResmi.Height);
                TextRenderer.DrawText(e.Graphics, ozellik, ozellikFontu, new Rectangle(solX + 28, y, 300 - 28, satir),
                    Tema.MenuIkincilMetin, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine
                    | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                y += satir + bosluk;
            }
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

        /// <summary>Esc ile giriş ekranı kapanır (eski "Vazgeç" butonunun yaptığı iş).</summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        /// <summary>Form kapanınca kodla oluşturulan resim ve yazı tipini bırakır.</summary>
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            picLogo.Image = null;
            logoResmi.Dispose();
            tikResmi.Dispose();
            ozellikFontu.Dispose();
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
                    using (Pen p = new Pen(kutu.Focused ? Tema.Ana : Tema.KutuKenari, 1f)) g.DrawPath(p, yol);
                }
            }
        }

        private void btnGiris_Click(object sender, EventArgs e)
        {
            lblHata.Text = "";
            try
            {
                Kullanici k = islemler.GirisYap(txtKullanici.Text, txtSifre.Text);
                if (k == null)
                {
                    hataliDeneme++;
                    lblHata.Text = "Kullanıcı adı veya şifre hatalı.";
                    txtSifre.Clear();
                    txtSifre.Focus();
                    if (hataliDeneme >= 3)
                    {
                        MessageBox.Show("3 kez hatalı giriş yapıldı. Uygulama kapanacak.", "Giriş engellendi",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        DialogResult = DialogResult.Cancel;
                    }
                    return;
                }
                DialogResult = DialogResult.OK;
            }
            catch (ArgumentException ex)
            {
                lblHata.Text = ex.Message;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Veritabanına bağlanılamadı. SQL Server'ın çalıştığını ve App.config'i kontrol edin.\n\n"
                    + ex.Message, "Bağlantı hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>QR girişinde kayıtlı telefonun Bluetooth ile aranacağı en uzun süre (saniye).</summary>
        public const int BluetoothBeklemeSaniye = 10;

        /// <summary>
        /// QR + Bluetooth ile giriş (Windows'taki telefonla giriş gibi): QR telefonla okutulup onaylanır,
        /// ardından kullanıcının kayıtlı telefonunun Bluetooth ile yakında olduğu kontrol edilir.
        /// </summary>
        private async void btnQr_Click(object sender, EventArgs e)
        {
            lblHata.Text = "";
            try
            {
                if (QrForm.GirisIcin(this) && await BluetoothOnayi()) DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                Oturum.Kapat();
                MessageBox.Show("QR ile giriş yapılamadı:\n" + ex.Message, "Telefonla giriş",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>
        /// QR onayından sonra Bluetooth yakınlık kontrolü. Hesaba bağlı telefon yoksa uyarıyla geçilir;
        /// varsa ve telefon yakında bulunamazsa açılan oturum kapatılır.
        /// </summary>
        private async System.Threading.Tasks.Task<bool> BluetoothOnayi()
        {
            string cihazAdi;
            string adres = islemler.BagliTelefon(Oturum.Aktif.KullaniciId, out cihazAdi);
            if (adres == null)
            {
                MessageBox.Show("Hesabınıza bağlı telefon olmadığı için Bluetooth kontrolü yapılmadı.\n\n"
                    + "Daha güvenli giriş için sol menüdeki \"Telefonumu bağla\" ile telefonunuzu bağlayın.",
                    "Telefonla giriş", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return true;
            }

            bool yakinda = false;
            string neden = "Telefonunuz yakında bulunamadı. Telefonun Bluetooth'u açık ve yanınızda mı?";
            if (!BluetoothYakinlik.BluetoothAcikMi())
            {
                neden = "Bu bilgisayarın Bluetooth'u kapalı. Açıp tekrar deneyin.";
            }
            else
            {
                btnQr.Enabled = btnGiris.Enabled = btnGoogle.Enabled = false;
                string eskiMetin = btnQr.Text;
                btnQr.Text = "Telefonun Bluetooth ile aranıyor…";
                UseWaitCursor = true;
                try
                {
                    yakinda = await new BluetoothYakinlik().YakindaMiAsync(adres, TimeSpan.FromSeconds(BluetoothBeklemeSaniye));
                }
                finally
                {
                    UseWaitCursor = false;
                    btnQr.Text = eskiMetin;
                    btnQr.Enabled = btnGiris.Enabled = btnGoogle.Enabled = true;
                }
            }

            islemler.BluetoothKontrolLogla(yakinda);
            if (!yakinda)
            {
                Oturum.Kapat();
                lblHata.Text = "Bluetooth doğrulaması başarısız.";
                MessageBox.Show(neden, "Bluetooth doğrulaması", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            return yakinda;
        }

        /// <summary>Tarayıcıda Google girişi açılır; dönen Gmail adresi bir kullanıcıya bağlıysa oturum açılır.</summary>
        private async void btnGoogle_Click(object sender, EventArgs e)
        {
            lblHata.Text = "";
            if (!GoogleGiris.Ayarli)
            {
                MessageBox.Show("Google ile giriş henüz ayarlanmamış.\n\nUygulama klasöründeki GoogleGiris.config dosyasına "
                    + "Google Cloud'dan alınan Client ID yazılmalıdır (docs/GOOGLE_GIRIS.md).",
                    "Google ile giriş", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            btnGoogle.Enabled = btnGiris.Enabled = false;
            btnGoogle.Text = "Tarayıcıda Google girişi bekleniyor…";
            try
            {
                string eposta = await new GoogleGiris().EpostaAlAsync(TimeSpan.FromMinutes(2));
                Activate();   // tarayıcıdan uygulamaya geri dön

                Kullanici k = islemler.GoogleIleGiris(eposta);
                if (k == null)
                {
                    lblHata.Text = "Bu Google hesabı bir kullanıcıya bağlı değil.";
                    MessageBox.Show(eposta + " hesabı henüz bir kullanıcıya bağlanmamış.\n\n"
                        + "Önce kullanıcı adı ve şifreyle giriş yapıp sol menüdeki \"Google hesabımı bağla\" öğesini kullanın.",
                        "Google ile giriş", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                DialogResult = DialogResult.OK;
            }
            catch (OperationCanceledException)
            {
                lblHata.Text = "Google girişi iptal edildi.";
            }
            catch (TimeoutException ex)
            {
                lblHata.Text = ex.Message;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Google ile giriş yapılamadı:\n" + ex.Message, "Google ile giriş",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                if (!IsDisposed && DialogResult != DialogResult.OK)
                {
                    btnGoogle.Enabled = btnGiris.Enabled = true;
                    btnGoogle.Text = "Google ile giriş";
                }
            }
        }
    }
}
