using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Telefonla okutulacak QR kodu gösterir (kart düzeni). Üç kullanım:
    ///   Giriş     → telefon onaylayınca giriş tamamlanır (2 dk geçerli; bilgisayar adı ve eşleşme kodu görünür)
    ///   Fotoğraf  → telefondan seçili hasara fotoğraf eklenir (15 dk geçerli, gelen fotoğraflar sayılır)
    ///   Hasar     → müşterinin telefondan hasar bildirim sayfası (sabit adres)
    /// Sunucu ve veritabanı işleri arka planda yapılır; pencere hemen açılır ve donmaz.
    /// </summary>
    public partial class QrForm : Form
    {
        private enum Tur { Giris, Fotograf, Hasar }

        private readonly QrIslemleri qr = new QrIslemleri();
        private readonly Tur tur;
        private readonly int hasarId;
        private string token;                 // ekrandaki kodun anahtarı; kod yoksa null
        private int? ilkFotografSayisi;
        private DateTime bitis;
        private bool yoklaniyor, kapandi;     // yoklama sürüyor / pencere kapandı
        private int tik;

        private PencereBasligi baslik;
        private AltCubuk altCubuk;

        private QrForm(Tur tur, int hasarId)
        {
            this.tur = tur;
            this.hasarId = hasarId;
            InitializeComponent();
            kart.Tag = null;   // KartPanel tema dışı başlar; içindekiler de boyansın
            Tema.Uygula(this);
            KartDuzeni();
        }

        // ---------------- Açma yöntemleri ----------------

        /// <summary>QR ile giriş penceresi. Telefondan onaylayan kullanıcının numarasını döndürür; giriş yapılmadıysa null.</summary>
        public static int? GirisIcin(IWin32Window sahip)
        {
            using (QrForm f = new QrForm(Tur.Giris, 0))
                return f.ShowDialog(sahip) == DialogResult.OK ? f.onaylayanKullanici : null;
        }

        /// <summary>Seçili hasara telefondan fotoğraf ekleme. Gelen fotoğraf sayısını döndürür.</summary>
        public static int FotografIcin(IWin32Window sahip, int hasarId)
        {
            using (QrForm f = new QrForm(Tur.Fotograf, hasarId))
            {
                f.ShowDialog(sahip);
                return f.YeniFotograf;
            }
        }

        /// <summary>Müşterinin telefondan hasar bildirimi sayfasının QR kodu.</summary>
        public static void HasarBildirimIcin(IWin32Window sahip)
        {
            using (QrForm f = new QrForm(Tur.Hasar, 0))
                f.ShowDialog(sahip);
        }

        private int? onaylayanKullanici;

        /// <summary>Fotoğraf modunda bu pencere açıkken telefondan gelen fotoğraf sayısı.</summary>
        public int YeniFotograf { get; private set; }

        // ---------------- Yerleşim ----------------

        /// <summary>Üstte başlık, ortada tek kart (açıklama, QR, eşleşme kodu, adres, durum), altta düğmeler.</summary>
        private void KartDuzeni()
        {
            const int genislik = 460, qrBoyu = 272;
            int kartGen = genislik - 2 * PencereDuzeni.Kenar, ic = PencereDuzeni.IcBosluk, gen = kartGen - 2 * ic;

            SuspendLayout();
            baslik = new PencereBasligi();
            altCubuk = new AltCubuk();
            Panel icerik = PencereDuzeni.IcerikAlani();

            string aciklama;
            switch (tur)
            {
                case Tur.Giris:
                    Text = "Telefonla giriş";
                    baslik.Ayarla("Telefonla giriş", "Bilgisayar: " + Environment.MachineName, null);
                    aciklama = "Kodu telefonunuzun kamerasıyla okutun, açılan sayfada kullanıcı bilgilerinizle onaylayın.";
                    break;
                case Tur.Fotograf:
                    Text = "Telefondan fotoğraf ekle";
                    baslik.Ayarla("Telefondan fotoğraf ekle", "Hasar #" + hasarId, null);
                    aciklama = "Kodu telefonla okutun, hasarın fotoğrafını çekip gönderin. Fotoğraflar bu hasara eklenir.";
                    break;
                default:
                    Text = "Telefonla hasar bildirimi";
                    baslik.Ayarla("Telefonla hasar bildirimi", "Müşterinin telefonundan", null);
                    aciklama = "Müşteri kodu okutur; TC kimlik ve poliçe numarasıyla hasarını fotoğraflarıyla birlikte bildirir.";
                    break;
            }

            int y = ic;
            Action<Control, int, int> diz = (c, yukseklik, bosluk) =>
            {
                c.SetBounds(ic, y, gen, yukseklik);
                y = c.Bottom + bosluk;
            };
            kart.Width = kartGen;
            lblAciklama.Text = aciklama;
            lblAciklama.ForeColor = Tema.IkincilMetin;
            diz(lblAciklama, 36, 10);

            picQr.SetBounds((kartGen - qrBoyu) / 2, y, qrBoyu, qrBoyu);
            lblMesaj.Bounds = picQr.Bounds;   // kod yokken aynı yerde açıklama görünür
            lblMesaj.ForeColor = Tema.IkincilMetin;
            y = picQr.Bottom + 8;

            lblKod.Visible = lblKodAciklama.Visible = tur == Tur.Giris;
            if (tur == Tur.Giris)
            {
                diz(lblKod, 38, 0);
                diz(lblKodAciklama, 18, 8);
                lblKod.ForeColor = Tema.KoyuAna;
                lblKodAciklama.ForeColor = Tema.IkincilMetin;
            }
            txtAdres.BorderStyle = BorderStyle.None;
            txtAdres.BackColor = Tema.Yuzey;
            txtAdres.ForeColor = Tema.IkincilMetin;
            diz(txtAdres, txtAdres.PreferredHeight, 8);
            diz(lblDurum, 20, 0);
            kart.Height = y + ic;
            kart.Location = new Point(PencereDuzeni.Kenar, PencereDuzeni.UstBosluk);

            Controls.Remove(kart);
            icerik.Controls.Add(kart);
            altCubuk.SagaEkle(btnKapat);
            altCubuk.SolaEkle(btnYenile);   // genişlik, en uzun yazısına göre ("Yeniden dene") ayarlanır
            PencereDuzeni.Kur(this, genislik, kart.Bottom, baslik, icerik, altCubuk);
            btnYenile.Visible = false;
            ResumeLayout(true);
        }

        // ---------------- Kodun hazırlanması ----------------

        private async void QrForm_Load(object sender, EventArgs e)
        {
            await KodHazirla();
        }

        private async void btnYenile_Click(object sender, EventArgs e)
        {
            await KodHazirla();
        }

        /// <summary>
        /// Gerekirse telefon sunucusunu başlatır, yeni kod üretir ve gösterir. Hata olursa pencere açık kalır,
        /// nedeni ve "Yeniden dene" düğmesi görünür.
        /// </summary>
        private async Task KodHazirla()
        {
            zamanlayici.Stop();
            btnYenile.Visible = false;
            string eski = token;
            token = null;
            if (eski != null) IptalEt(eski);
            KoduKaldir("Kod hazırlanıyor…");
            Durum("", Tema.IkincilMetin);

            string yeni = null;
            Image resim = null;
            try
            {
                if (!await Task.Run(() => MobilBaglanti.SunucuyuHazirla()))
                {
                    HataDurumu("Telefon bağlantısı başlatılamadı.\n\nMasaüstündeki \"Sigorta360 Mobil\" kısayolunu açıp yeniden deneyin.");
                    return;
                }
                if (kapandi) return;

                TimeSpan sure = tur == Tur.Giris ? TimeSpan.FromMinutes(2) : TimeSpan.FromMinutes(15);
                string adres = MobilBaglanti.TelefonAdresi("/hasar");
                if (tur != Tur.Hasar)
                {
                    yeni = await Task.Run(() =>
                    {
                        if (tur == Tur.Fotograf && ilkFotografSayisi == null) ilkFotografSayisi = qr.FotografSayisi(hasarId);
                        return qr.Olustur(tur == Tur.Giris ? QrIslemleri.Giris : QrIslemleri.Fotograf,
                            tur == Tur.Fotograf ? (int?)hasarId : null, sure);
                    });
                    bitis = DateTime.Now.Add(sure);
                    adres = MobilBaglanti.TelefonAdresi((tur == Tur.Giris ? "/q/" : "/foto/") + yeni);
                }
                resim = await Task.Run(() => MobilBaglanti.QrResmi(adres));
                if (kapandi) return;

                token = yeni;
                yeni = null;
                picQr.Image = resim;
                resim = null;
                picQr.Visible = true;
                lblMesaj.Visible = false;
                txtAdres.Text = adres;
                if (tur == Tur.Hasar)
                {
                    Durum("Telefon ve bilgisayar aynı Wi-Fi ağında olmalı.", Tema.IkincilMetin);
                    return;
                }
                if (tur == Tur.Giris) lblKod.Text = QrIslemleri.EslesmeKodu(token);
                btnYenile.Text = "Yeni kod al";
                btnYenile.Visible = true;
                DurumYaz();
                zamanlayici.Start();
            }
            catch (Exception ex)
            {
                LogYazici.HataYaz(ex);
                HataDurumu("Kod hazırlanamadı.\n\nBiraz bekleyip yeniden deneyin.");
            }
            finally
            {
                if (resim != null) resim.Dispose();
                if (yeni != null) IptalEt(yeni);   // gösterilemeyen kod açıkta kalmasın
            }
        }

        /// <summary>Kod yokken nedenini gösterir ve "Yeniden dene" düğmesini açar.</summary>
        private void HataDurumu(string mesaj)
        {
            if (kapandi) return;
            KoduKaldir(mesaj);
            Durum("", Tema.IkincilMetin);
            btnYenile.Text = "Yeniden dene";
            btnYenile.Visible = true;
        }

        /// <summary>Ekrandaki kodu kaldırır (kapatılmış resim kutuda kalırsa çizimde hata verir), yerine mesaj koyar.</summary>
        private void KoduKaldir(string mesaj)
        {
            Image eski = picQr.Image;
            picQr.Image = null;
            if (eski != null) eski.Dispose();
            picQr.Visible = false;
            lblMesaj.Text = mesaj;
            lblMesaj.Visible = true;
            lblKod.Text = "– –";
            txtAdres.Text = "";
        }

        private void IptalEt(string anahtar)
        {
            Task.Run(() =>
            {
                try { qr.Iptal(anahtar); }
                catch (Exception ex) { LogYazici.HataYaz(ex); }   // iptal edilemeyen kodun süresi kendiliğinden dolar
            });
        }

        // ---------------- Durum takibi ----------------

        /// <summary>Her saniye kalan süreyi yazar; iki saniyede bir giriş onayını ve gelen fotoğrafları sorar.</summary>
        private async void zamanlayici_Tick(object sender, EventArgs e)
        {
            if (yoklaniyor) return;   // önceki soru henüz yanıtlanmadı
            if (++tik % 2 != 0)
            {
                DurumYaz();
                return;
            }

            yoklaniyor = true;
            string sorulan = token;
            try
            {
                int fotograf = 0;
                string durum = await Task.Run(() =>
                {
                    if (tur == Tur.Fotograf) fotograf = qr.FotografSayisi(hasarId) - ilkFotografSayisi.Value;
                    return qr.Durum(sorulan);
                });
                if (kapandi || sorulan != token) return;   // pencere kapandı ya da yeni kod alındı

                if (tur == Tur.Fotograf) YeniFotograf = Math.Max(0, fotograf);
                if (tur == Tur.Giris && durum == "Onaylandi")
                {
                    zamanlayici.Stop();
                    btnYenile.Visible = false;
                    int id = await Task.Run(() => qr.GirisiTamamla(sorulan));
                    if (kapandi) return;
                    token = null;
                    onaylayanKullanici = id;
                    DialogResult = DialogResult.OK;
                }
                else if (durum != "Bekliyor") SureDoldu();
                else DurumYaz();
            }
            catch (GirisReddedildiException)
            {
                if (!kapandi) SureDoldu();
            }
            catch (Exception ex)
            {
                LogYazici.HataYaz(ex);
                if (kapandi) return;
                Durum("Kayıtlara ulaşılamadı, yeniden deneniyor…", Tema.Hata);
                zamanlayici.Start();
            }
            finally { yoklaniyor = false; }
        }

        private void SureDoldu()
        {
            zamanlayici.Stop();
            token = null;
            KoduKaldir("Kodun süresi doldu.\n\nDevam etmek için yeni kod alın.");
            if (YeniFotograf > 0) Durum(YeniFotograf + " yeni fotoğraf geldi ✓", Tema.Basari);
            else Durum("", Tema.IkincilMetin);
            btnYenile.Text = "Yeni kod al";
            btnYenile.Visible = true;
        }

        private void DurumYaz()
        {
            TimeSpan kalan = bitis - DateTime.Now;
            if (kalan < TimeSpan.Zero) kalan = TimeSpan.Zero;
            string sure = "Kod " + (int)kalan.TotalMinutes + ":" + kalan.Seconds.ToString("00") + " geçerli";

            if (tur == Tur.Giris) Durum("Telefondan onay bekleniyor…  " + sure, Tema.IkincilMetin);
            else if (YeniFotograf > 0) Durum(YeniFotograf + " yeni fotoğraf geldi ✓   " + sure, Tema.Basari);
            else Durum("Fotoğraf bekleniyor…  " + sure, Tema.IkincilMetin);
        }

        private void Durum(string yazi, Color renk)
        {
            lblDurum.ForeColor = renk;
            lblDurum.Text = yazi;
        }

        private void btnKapat_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void QrForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            kapandi = true;
            zamanlayici.Stop();
            if (token != null) IptalEt(token);
            KoduKaldir("");
        }
    }
}
