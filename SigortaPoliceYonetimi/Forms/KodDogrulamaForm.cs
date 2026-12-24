using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading.Tasks;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// E-postaya gelen 6 haneli kodun girildiği pencere (yeni hesabın e-postasını doğrular). Açılınca kod ister;
    /// e-posta ayarı yoksa kodu sarı "test modu" kutusunda gösterir. Kod doğruysa sonuç OK olur.
    /// </summary>
    public class KodDogrulamaForm : HesapPenceresi
    {
        private readonly DogrulamaIslemleri islemler = new DogrulamaIslemleri();
        private readonly int kullaniciId;
        private readonly string eposta;
        private readonly Label lblAciklama, lblDurum;
        private readonly KodAlani alan;
        private readonly Button btnDogrula;

        public KodDogrulamaForm(int kullaniciId, string eposta)
        {
            this.kullaniciId = kullaniciId;
            this.eposta = eposta;
            Text = "Sigorta360 – E-posta doğrulama";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(440, 392);

            YaziEkle(this, "Kodu yazın", BaslikYazisi, Tema.Metin, 30, 24, 380);
            lblAciklama = YaziEkle(this, "Kod hazırlanıyor…", AltYazi, Tema.IkincilMetin, 30, 64, 380);
            lblAciklama.Height = 42;
            alan = new KodAlani { Bounds = new Rectangle(30 - KodAlani.Kenar, 112, 380 + 2 * KodAlani.Kenar, KodAlani.Boy), TabIndex = 0 };
            alan.YenidenIste += async (s, e) => await KodIste();
            Controls.Add(alan);
            btnDogrula = DugmeEkle(this, "Doğrula", 30, alan.Bottom + 8, 380, 1, true);
            btnDogrula.Click += btnDogrula_Click;
            lblDurum = YaziEkle(this, "", Tema.Yazi, Tema.Hata, 30, btnDogrula.Bottom + 8, 380);
            lblDurum.Height = 34;
            AcceptButton = btnDogrula;
            ActiveControl = alan.Kutu;
        }

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);
            await KodIste();
        }

        /// <summary>Yeni kod üretir; e-posta ayarlıysa gönderir, değilse ekranda gösterir.</summary>
        private async Task KodIste()
        {
            lblDurum.Text = "";
            if (string.IsNullOrEmpty(eposta))
            {
                lblAciklama.Text = "Hesabınızda e-posta adresi yok. Yöneticinize başvurun.";
                btnDogrula.Enabled = false;
                return;
            }
            alan.Bekliyor();
            try
            {
                string kod = await Task.Run(() => islemler.KodUret(kullaniciId, DogrulamaIslemleri.Kayit));
                if (Kapandi) return;
                alan.Temizle();
                alan.GeriSay(DogrulamaIslemleri.BeklemeSaniye);
                if (!EpostaGonderici.Ayarli)
                {
                    lblAciklama.Text = "Hesabınızı kullanmak için aşağıdaki 6 haneli kodu yazın.";
                    alan.TestNotu("TEST MODU – e-posta ayarı yapılmadığı için kod burada gösteriliyor: " + kod);
                    return;
                }
                lblAciklama.Text = "Kod gönderiliyor…";
                await EpostaGonderici.KodGonderAsync(eposta, kod, DogrulamaIslemleri.Kayit);
                if (!Kapandi) lblAciklama.Text = EpostaGonderici.Maskele(eposta) + " adresine kod gönderildi. Kod "
                    + DogrulamaIslemleri.GecerlilikDakika + " dakika geçerlidir.";
            }
            catch (KodBeklemeException ex)   // pencere kapatılıp hemen yeniden açıldı
            {
                if (Kapandi) return;
                lblAciklama.Text = "Az önce bir kod istediniz; o kod hâlâ geçerli. Elinizde değilse süre dolunca yeni kod isteyin.";
                alan.GeriSay(ex.KalanSaniye);
            }
            catch (InvalidOperationException ex)   // e-posta gönderilemedi (mesajlar EpostaGonderici'de)
            {
                LogYazici.HataYaz(ex);
                if (Kapandi) return;
                lblAciklama.Text = "Kod gönderilemedi.";
                lblDurum.Text = ex.Message;
            }
            catch (Exception ex)
            {
                if (Kapandi) return;
                lblAciklama.Text = "Kod hazırlanamadı.";
                alan.GeriSay(0);
                BeklenmeyenHata("Kod hazırlanamadı", ex);
            }
        }

        private async void btnDogrula_Click(object sender, EventArgs e)
        {
            string kod = alan.Kod;
            if (kod.Length != 6) { alan.HataGoster("6 haneli kodu yazın."); return; }
            btnDogrula.Enabled = false;
            try
            {
                bool tamam = await Task.Run(() => islemler.Dogrula(kullaniciId, DogrulamaIslemleri.Kayit, kod));
                int kalan = tamam ? 0 : await Task.Run(() => islemler.KalanDeneme(kullaniciId, DogrulamaIslemleri.Kayit));
                if (Kapandi) return;
                if (tamam) { DialogResult = DialogResult.OK; return; }
                alan.HataGoster(kalan > 0 ? "Kod hatalı. Kalan deneme hakkı: " + kalan : "Bu kod artık geçerli değil. Yeni kod isteyin.");
            }
            catch (Exception ex)
            {
                if (!Kapandi) BeklenmeyenHata("Kod doğrulanamadı", ex);
            }
            finally
            {
                if (!Kapandi) btnDogrula.Enabled = true;
            }
        }
    }

    /// <summary>
    /// Kod girişi parçası: test modu kutusu, 6 haneli kod kutusu ve geri sayımlı "Yeni kod iste" bağlantısı.
    /// Kod doğrulama ve şifre sıfırlama pencereleri ortak kullanır.
    /// </summary>
    internal sealed class KodAlani : Panel
    {
        /// <summary>Kutunun iki yanındaki boşluk (kutu altındaki hata yazısı için gerekir).</summary>
        public const int Kenar = 4;
        public const int Boy = 176;
        private const int NotBoyu = 66;

        private readonly TextBox txtKod;
        private readonly BaglantiYazisi lnkYeniden = new BaglantiYazisi("Yeni kod iste", "Yeni kod iste") { TabIndex = 1 };
        private readonly Label lblNot, lblSure;
        private readonly Timer sayac = new Timer { Interval = 500 };
        private DateTime bitis;

        public event EventHandler YenidenIste;

        /// <summary>Odaklanılacak yazı kutusu.</summary>
        public Control Kutu { get { return txtKod; } }

        public string Kod { get { return txtKod.Text; } }

        public KodAlani()
        {
            BackColor = Tema.Yuzey;
            lblNot = new Label
            {
                Font = Tema.KalinYazi, ForeColor = Tema.Uyari, BackColor = Tema.UyariZemini, Padding = new Padding(12, 0, 12, 0),
                TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, Visible = false
            };
            lblNot.Paint += NotuCiz;
            Controls.Add(lblNot);

            // Yapıştırılan "123 456" da kabul edilsin diye sınır 6'dan büyük; fazlası Ayikla'da atılır
            txtKod = new TextBox
            {
                Font = new Font("Segoe UI Semibold", 16F), MaxLength = 20, TextAlign = HorizontalAlignment.Center, TabIndex = 0,
                BackColor = Tema.Yuzey, ForeColor = Tema.Metin, AccessibleName = "6 haneli kod"
            };
            txtKod.TextChanged += Ayikla;
            Controls.Add(txtKod);
            KutuCercevesi.Ekle(txtKod);

            lnkYeniden.LinkClicked += (s, e) => { if (YenidenIste != null) YenidenIste(this, EventArgs.Empty); };
            Controls.Add(lnkYeniden);
            lblSure = new Label { Font = lnkYeniden.Font, ForeColor = Tema.IkincilMetin, UseMnemonic = false, Visible = false };
            Controls.Add(lblSure);
            sayac.Tick += (s, e) => SureyiYaz();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (lblSure == null) return;
            lblNot.SetBounds(Kenar, 0, Width - 2 * Kenar, NotBoyu);
            txtKod.SetBounds(Kenar + KutuCercevesi.PayX, NotBoyu + 16, Width - 2 * (Kenar + KutuCercevesi.PayX), txtKod.PreferredHeight);
            lnkYeniden.SetBounds(Kenar - 3, Boy - 26, Width - 2 * Kenar, 22);
            lblSure.SetBounds(Kenar - 3, Boy - 26, Width - 2 * Kenar, 22);
        }

        /// <summary>Test notunu yuvarlak köşeli sarı kutu olarak çizer.</summary>
        private void NotuCiz(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Tema.Yuzey);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var yol = Tema.YuvarlakYol(new RectangleF(0.5f, 0.5f, lblNot.Width - 1.5f, lblNot.Height - 1.5f), 10f))
            {
                using (SolidBrush b = new SolidBrush(Tema.UyariZemini)) g.FillPath(b, yol);
                using (Pen p = new Pen(Tema.RozetKenari(Tema.UyariZemini, Tema.Uyari))) g.DrawPath(p, yol);
            }
            TextRenderer.DrawText(g, lblNot.Text, lblNot.Font, new Rectangle(14, 0, lblNot.Width - 28, lblNot.Height), Tema.Uyari,
                TextFormatFlags.WordBreak | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        /// <summary>Kutuda yalnız ilk 6 rakam kalır.</summary>
        private void Ayikla(object sender, EventArgs e)
        {
            string temiz = "";
            foreach (char c in txtKod.Text) if (c >= '0' && c <= '9' && temiz.Length < 6) temiz += c;
            if (temiz == txtKod.Text) return;
            txtKod.Text = temiz;
            txtKod.SelectionStart = temiz.Length;
        }

        public void HataGoster(string mesaj)
        {
            txtKod.SelectAll();
            KutuCercevesi.HataGoster(txtKod, mesaj);
        }

        public void Temizle()
        {
            KutuCercevesi.HatalariTemizle(this);
            txtKod.Clear();
            txtKod.Focus();
        }

        /// <summary>Sarı test modu kutusunu gösterir (null: gizler).</summary>
        public void TestNotu(string yazi)
        {
            lblNot.Text = yazi ?? "";
            lblNot.Visible = yazi != null;
        }

        /// <summary>Kod istenirken bağlantı kapanır (iki kez istenmesin).</summary>
        public void Bekliyor()
        {
            sayac.Stop();
            lnkYeniden.Visible = lblSure.Visible = false;
        }

        /// <summary>Yeni kod istenebilecek ana kadar geri sayar, sonra bağlantıyı açar.</summary>
        public void GeriSay(int saniye)
        {
            bitis = DateTime.UtcNow.AddSeconds(saniye);
            sayac.Start();
            SureyiYaz();
        }

        private void SureyiYaz()
        {
            int kalan = (int)Math.Ceiling((bitis - DateTime.UtcNow).TotalSeconds);
            if (kalan <= 0) sayac.Stop();
            lblSure.Text = "Yeni kodu " + kalan + " saniye sonra isteyebilirsiniz.";
            lblSure.Visible = kalan > 0;
            lnkYeniden.Visible = kalan <= 0;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) sayac.Dispose();
            base.Dispose(disposing);
        }
    }
}
