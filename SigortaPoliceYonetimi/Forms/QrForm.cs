using System;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Telefonla okutulacak QR kodu gösterir. Üç kullanım:
    ///   Giriş     → telefon onaylayınca masaüstü oturumu açılır (2 dk geçerli, süresi dolunca yenilenir)
    ///   Fotoğraf  → telefondan seçili hasara fotoğraf eklenir (15 dk geçerli, gelen fotoğraflar sayılır)
    ///   Hasar     → müşterinin telefondan hasar bildirim sayfası (sabit adres)
    /// </summary>
    public partial class QrForm : Form
    {
        private enum Tur { Giris, Fotograf, Hasar }

        private readonly QrIslemleri qr = new QrIslemleri();
        private readonly Tur tur;
        private readonly int hasarId;
        private string token;
        private int ilkFotografSayisi;
        private DateTime bitis;

        private QrForm(Tur tur, int hasarId)
        {
            InitializeComponent();
            Tema.Uygula(this);
            lblBaslik.ForeColor = Tema.KoyuAna;
            lblAciklama.ForeColor = Tema.IkincilMetin;
            this.tur = tur;
            this.hasarId = hasarId;
        }

        // ---------------- Açma yöntemleri ----------------

        /// <summary>QR ile giriş penceresi. Giriş tamamlanırsa true döner (oturum açılmıştır).</summary>
        public static bool GirisIcin(IWin32Window sahip)
        {
            if (!SunucuHazir(sahip)) return false;
            using (QrForm f = new QrForm(Tur.Giris, 0))
                return f.ShowDialog(sahip) == DialogResult.OK;
        }

        /// <summary>Seçili hasara telefondan fotoğraf ekleme. Gelen fotoğraf sayısını döndürür.</summary>
        public static int FotografIcin(IWin32Window sahip, int hasarId)
        {
            if (!SunucuHazir(sahip)) return 0;
            using (QrForm f = new QrForm(Tur.Fotograf, hasarId))
            {
                f.ShowDialog(sahip);
                return f.YeniFotograf;
            }
        }

        /// <summary>Müşterinin telefondan hasar bildirimi sayfasının QR kodu.</summary>
        public static void HasarBildirimIcin(IWin32Window sahip)
        {
            if (!SunucuHazir(sahip)) return;
            using (QrForm f = new QrForm(Tur.Hasar, 0))
                f.ShowDialog(sahip);
        }

        private static bool SunucuHazir(IWin32Window sahip)
        {
            Cursor.Current = Cursors.WaitCursor;
            bool hazir = MobilBaglanti.SunucuyuHazirla();
            Cursor.Current = Cursors.Default;
            if (!hazir)
                MessageBox.Show(sahip,
                    "Telefon sunucusu (Sigorta360 Mobil) çalışmıyor.\n\n"
                    + "Visual Studio'da SigortaPoliceYonetimi.Mobil projesini başlatın ya da "
                    + "masaüstündeki \"Sigorta360 Mobil\" kısayolunu açın.",
                    "Telefon bağlantısı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return hazir;
        }

        /// <summary>Fotoğraf modunda bu pencere açıkken telefondan gelen fotoğraf sayısı.</summary>
        public int YeniFotograf { get; private set; }

        // ---------------- Pencere ----------------

        private void QrForm_Load(object sender, EventArgs e)
        {
            try
            {
                switch (tur)
                {
                    case Tur.Giris:
                        Text = "Telefonla giriş";
                        lblBaslik.Text = "Telefonla QR ile giriş";
                        lblAciklama.Text = "Telefonunuzun kamerasıyla kodu okutun, açılan sayfada kullanıcı bilgilerinizle onaylayın.";
                        break;
                    case Tur.Fotograf:
                        Text = "Telefondan fotoğraf ekle";
                        lblBaslik.Text = "Hasar #" + hasarId + " – telefondan fotoğraf";
                        lblAciklama.Text = "Kodu telefonla okutun, hasarın fotoğrafını çekip gönderin. Fotoğraflar bu hasara eklenir.";
                        ilkFotografSayisi = qr.FotografSayisi(hasarId);
                        break;
                    default:
                        Text = "Telefonla hasar bildirimi";
                        lblBaslik.Text = "Telefonla hasar bildir";
                        lblAciklama.Text = "Müşteri kodu okutup TC ve poliçe numarasıyla hasarını, fotoğraflarıyla birlikte bildirir.";
                        break;
                }
                YeniKod();
            }
            catch (Exception ex)
            {
                MessageBox.Show("QR kod hazırlanamadı:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
            }
        }

        private void YeniKod()
        {
            string adres;
            if (tur == Tur.Hasar)
            {
                adres = MobilBaglanti.TelefonAdresi("/hasar");
                lblDurum.Text = "Telefon ve bilgisayar aynı Wi-Fi ağında olmalı.";
            }
            else
            {
                if (token != null) qr.Iptal(token);
                TimeSpan sure = tur == Tur.Giris ? TimeSpan.FromMinutes(2) : TimeSpan.FromMinutes(15);
                token = qr.Olustur(tur == Tur.Giris ? QrIslemleri.Giris : QrIslemleri.Fotograf,
                    tur == Tur.Fotograf ? (int?)hasarId : null, sure);
                bitis = DateTime.Now.Add(sure);
                adres = MobilBaglanti.TelefonAdresi((tur == Tur.Giris ? "/q/" : "/foto/") + token);
                zamanlayici.Start();
            }

            QrResminiBirak();   // önce bırakılır: yeni kod alınamazsa iptal edilmiş eski kod ekranda kalmasın
            picQr.Image = MobilBaglanti.QrResmi(adres);
            txtAdres.Text = adres;
            DurumYaz();
        }

        /// <summary>Her 2 saniyede bir: giriş onaylandı mı, yeni fotoğraf geldi mi, süre doldu mu?</summary>
        private void zamanlayici_Tick(object sender, EventArgs e)
        {
            try
            {
                string durum = qr.Durum(token);
                if (tur == Tur.Giris && durum == "Onaylandi")
                {
                    zamanlayici.Stop();
                    qr.GirisiTamamla(token);
                    token = null;
                    DialogResult = DialogResult.OK;
                    return;
                }
                if (tur == Tur.Fotograf)
                    YeniFotograf = qr.FotografSayisi(hasarId) - ilkFotografSayisi;

                if (durum == "SuresiDoldu") YeniKod();   // kod kendiliğinden yenilenir
                else DurumYaz();
            }
            catch (Exception ex)
            {
                lblDurum.ForeColor = Tema.Hata;
                lblDurum.Text = "Veritabanına ulaşılamadı: " + ex.Message;
            }
        }

        private void DurumYaz()
        {
            if (tur == Tur.Hasar) return;
            TimeSpan kalan = bitis - DateTime.Now;
            if (kalan < TimeSpan.Zero) kalan = TimeSpan.Zero;
            string sure = "Kod " + (int)kalan.TotalMinutes + ":" + kalan.Seconds.ToString("00") + " geçerli";

            lblDurum.ForeColor = Tema.IkincilMetin;
            if (tur == Tur.Giris)
                lblDurum.Text = "Telefondan onay bekleniyor…  " + sure;
            else if (YeniFotograf > 0)
            {
                lblDurum.ForeColor = Tema.Basari;
                lblDurum.Text = YeniFotograf + " yeni fotoğraf geldi ✓   " + sure;
            }
            else
                lblDurum.Text = "Fotoğraf bekleniyor…  " + sure;
        }

        private void btnKapat_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void QrForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            zamanlayici.Stop();
            try { if (token != null) qr.Iptal(token); }
            catch (Exception) { /* kapanışı engelleme */ }
            QrResminiBirak();
        }

        /// <summary>Gösterilen QR resmini kutudan çıkarıp kapatır (kapatılmış resim kutuda kalırsa çizimde hata verir).</summary>
        private void QrResminiBirak()
        {
            System.Drawing.Image eski = picQr.Image;
            picQr.Image = null;
            if (eski != null) eski.Dispose();
        }
    }
}
