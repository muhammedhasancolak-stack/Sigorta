using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Şifremi unuttum: tek pencerede üç adım (e-posta, kod, yeni şifre). Mesajlar, adresin bir hesaba ait olup
    /// olmadığını söylemez. Şifre değişince sonuç OK olur.
    /// </summary>
    public class SifreSifirlaForm : HesapPenceresi
    {
        /// <summary>Her adımda pencere yüksekliği.</summary>
        private static readonly int[] Boylar = { 290, 440, 344 };

        private readonly KullaniciIslemleri islemler = new KullaniciIslemleri();
        private readonly Panel[] adimlar = new Panel[3];
        private readonly Label lblBaslik, lblAdim, lblKodAciklama;
        private readonly TextBox txtEposta, txtSifre, txtSifre2;
        private readonly KodAlani alan;
        private readonly Button btnKodGonder, btnDogrula, btnDegistir;
        private string kod;

        /// <summary>Şifresi sıfırlanan e-posta (giriş ekranına yazılır).</summary>
        public string Eposta { get; private set; }

        public SifreSifirlaForm() : this("") { }

        /// <param name="eposta">Giriş ekranında yazılmış e-posta; varsa hazır gelir.</param>
        public SifreSifirlaForm(string eposta)
        {
            Text = "Sigorta360 – Şifremi unuttum";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(440, Boylar[0]);
            lblAdim = YaziEkle(this, "", Tema.KalinYazi, Tema.Ana, 30, 20, 380);
            lblBaslik = YaziEkle(this, "", BaslikYazisi, Tema.Metin, 30, 38, 380);
            for (int i = 0; i < 3; i++)
            {
                adimlar[i] = new Panel { Bounds = new Rectangle(20, 80, 400, 366), BackColor = Tema.Yuzey, TabIndex = i, Visible = i == 0 };
                Controls.Add(adimlar[i]);
            }

            // 1) E-posta
            Panel p = adimlar[0];
            Label l = YaziEkle(p, "Hesabınızın e-posta adresini yazın; size 6 haneli bir kod verelim.", AltYazi, Tema.IkincilMetin, 10, 0, 380);
            l.Height = 42;
            txtEposta = KutuEkle(p, "E-posta", 10, 54, 380, 100, 0);
            txtEposta.Text = KayitIslemleri.EpostaUygun(eposta) ? eposta.Trim() : "";
            btnKodGonder = DugmeEkle(p, "Kod iste", 10, 138, 380, 1, true);
            btnKodGonder.Click += async (s, e) => await KodIste();

            // 2) Kod
            p = adimlar[1];
            lblKodAciklama = YaziEkle(p, "", AltYazi, Tema.IkincilMetin, 10, 0, 380);
            lblKodAciklama.Height = 62;
            alan = new KodAlani { Bounds = new Rectangle(10 - KodAlani.Kenar, 68, 380 + 2 * KodAlani.Kenar, KodAlani.Boy), TabIndex = 0 };
            alan.YenidenIste += async (s, e) => await KodIste();
            p.Controls.Add(alan);
            btnDogrula = DugmeEkle(p, "Devam et", 10, alan.Bottom + 8, 380, 1, true);
            btnDogrula.Click += btnDogrula_Click;
            BaglantiYazisi geri = new BaglantiYazisi("Farklı bir e-posta yaz", "Farklı bir e-posta yaz") { TabIndex = 2 };
            geri.SetBounds(7, btnDogrula.Bottom + 12, 380, 22);
            geri.LinkClicked += (s, e) => AdimaGec(0);
            p.Controls.Add(geri);

            // 3) Yeni şifre
            p = adimlar[2];
            YaziEkle(p, "En az 8 karakter; harf ve rakam içermeli.", AltYazi, Tema.IkincilMetin, 10, 0, 380);
            txtSifre = KutuEkle(p, "Yeni şifre", 10, 36, 380, 50, 0);
            txtSifre2 = KutuEkle(p, "Yeni şifre (tekrar)", 10, 36 + SatirBoyu, 380, 50, 1);
            txtSifre.UseSystemPasswordChar = txtSifre2.UseSystemPasswordChar = true;
            btnDegistir = DugmeEkle(p, "Şifreyi değiştir", 10, 42 + 2 * SatirBoyu, 380, 2, true);
            btnDegistir.Click += btnDegistir_Click;

            AdimaGec(0);
        }

        private void AdimaGec(int adim)
        {
            string[] basliklar = { "Şifremi unuttum", "Kodu yazın", "Yeni şifrenizi belirleyin" };
            lblAdim.Text = "Adım " + (adim + 1) + " / 3";
            lblBaslik.Text = basliklar[adim];
            ClientSize = new Size(ClientSize.Width, Boylar[adim]);
            for (int i = 0; i < 3; i++) adimlar[i].Visible = i == adim;
            AcceptButton = adim == 0 ? btnKodGonder : adim == 1 ? btnDogrula : btnDegistir;
            Control ilk = adim == 0 ? txtEposta : adim == 1 ? alan.Kutu : txtSifre;
            if (IsHandleCreated) ilk.Focus(); else ActiveControl = ilk;
        }

        /// <summary>Kod ister ve ikinci adıma geçer. Adres kayıtlı olsun olmasın aynı açıklama gösterilir.</summary>
        private async Task KodIste()
        {
            string eposta = txtEposta.Text.Trim();
            if (!KayitIslemleri.EpostaUygun(eposta))
            {
                KutuCercevesi.HataGoster(txtEposta, "Geçerli bir e-posta adresi yazın.");
                return;
            }
            Mesgul(true);
            try
            {
                string testKodu = await Task.Run(() => islemler.SifirlamaKoduIste(eposta));
                if (Kapandi) return;
                Mesgul(false);
                Eposta = eposta;
                AdimaGec(1);
                alan.Temizle();
                alan.GeriSay(DogrulamaIslemleri.BeklemeSaniye);
                if (EpostaGonderici.Ayarli)
                {
                    lblKodAciklama.Text = EpostaGonderici.Maskele(eposta) + " bir hesaba aitse kod gönderildi. Birkaç dakika içinde gelmezse "
                        + "adresi kontrol edip yeni kod isteyin.";
                    alan.TestNotu(null);
                }
                else
                {
                    lblKodAciklama.Text = "Adres bir müşteri hesabına aitse kod aşağıda görünür; görünmüyorsa adresi kontrol edin ya da "
                        + "1 dakika sonra yeniden isteyin. Personel şifresini yönetici sıfırlar.";
                    alan.TestNotu("TEST MODU – e-posta ayarı yapılmadığı için " + (testKodu == null
                        ? "kod ekranda gösterilir. Bu adres için gösterilecek kod yok." : "kod burada gösteriliyor: " + testKodu));
                }
            }
            catch (Exception ex)
            {
                if (Kapandi) return;
                Mesgul(false);
                BeklenmeyenHata("Kod istenemedi", ex);
            }
        }

        private async void btnDogrula_Click(object sender, EventArgs e)
        {
            string girilen = alan.Kod;
            if (girilen.Length != 6) { alan.HataGoster("6 haneli kodu yazın."); return; }
            btnDogrula.Enabled = false;
            try
            {
                bool tamam = await Task.Run(() => islemler.SifirlamaKoduDogru(Eposta, girilen));
                if (Kapandi) return;
                if (tamam) { kod = girilen; AdimaGec(2); }
                else alan.HataGoster("Kod hatalı ya da süresi doldu.");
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

        private async void btnDegistir_Click(object sender, EventArgs e)
        {
            string yeni = txtSifre.Text, kural = HesapIslemleri.SifreKurali(yeni);
            KutuCercevesi.HatalariTemizle(this);
            if (kural != null) { KutuCercevesi.HataGoster(txtSifre, kural); return; }
            if (yeni != txtSifre2.Text) { KutuCercevesi.HataGoster(txtSifre2, "Şifreler aynı değil."); return; }

            Mesgul(true);
            try
            {
                bool tamam = await Task.Run(() => islemler.SifreSifirla(Eposta, kod, yeni));
                if (Kapandi) return;
                Mesgul(false);
                if (tamam) { DialogResult = DialogResult.OK; return; }
                AdimaGec(1);   // yeni şifre yazılırken kodun 10 dakikası doldu
                alan.HataGoster("Kodun süresi doldu. Yeni kod isteyin.");
            }
            catch (Exception ex)
            {
                if (Kapandi) return;
                Mesgul(false);
                BeklenmeyenHata("Şifre değiştirilemedi", ex);
            }
        }
    }
}
