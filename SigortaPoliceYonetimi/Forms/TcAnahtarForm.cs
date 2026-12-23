using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// TC şifreleme anahtarının parolalı yedeği: yönetici yedek alır (Hesap ayarları), anahtar bu bilgisayarda yoksa
    /// açılışta yedekten yüklenir.
    /// </summary>
    public class TcAnahtarForm : HesapPenceresi
    {
        private const string Suzgec = "Sigorta360 anahtar yedeği (*.s360anahtar)|*.s360anahtar";
        private readonly bool yukle;
        private readonly TextBox txtParola, txtParola2;

        /// <param name="yukle">true: yedekten yükle; false: yedek al.</param>
        /// <param name="neden">Yüklemede pencerenin neden açıldığı.</param>
        public TcAnahtarForm(bool yukle, string neden)
        {
            this.yukle = yukle;
            Text = "Sigorta360 – TC anahtarı";
            StartPosition = yukle ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
            ShowInTaskbar = yukle;   // açılışta tek başına çıkar
            YaziEkle(this, yukle ? "Anahtarı yükleyin" : "Anahtar yedeği alın", BaslikYazisi, Tema.Metin, 30, 20, 380);
            Label l = YaziEkle(this, yukle
                ? neden + " Müşterilerin TC kimlik numaraları şifreli; açmak için daha önce aldığınız anahtar yedeği gerekir."
                : "Yedek, belirlediğiniz parolayla korunur. Dosyayı USB bellek gibi ayrı bir yerde saklayın. Parolayı unutursanız yedek açılamaz.",
                Tema.Yazi, Tema.IkincilMetin, 30, 62, 380);
            l.Height = 52;
            txtParola = KutuEkle(this, yukle ? "Yedeğin parolası" : "Parola (en az 8 karakter)", 30, 122, 380, 100, 0);
            txtParola.UseSystemPasswordChar = true;
            int y = 122 + SatirBoyu;
            if (!yukle)
            {
                txtParola2 = KutuEkle(this, "Parola (tekrar)", 30, y, 380, 100, 1);
                txtParola2.UseSystemPasswordChar = true;
                y += SatirBoyu;
            }
            Button btn = DugmeEkle(this, yukle ? "Yedek dosyasını seç" : "Yedeği kaydet", 30, y + 6, 380, 2, true);
            btn.Click += Calistir;
            AcceptButton = btn;
            ClientSize = new Size(440, y + 78);
        }

        private async void Calistir(object sender, EventArgs e)
        {
            KutuCercevesi.HatalariTemizle(this);
            string parola = txtParola.Text;
            if (parola.Length < 8) { KutuCercevesi.HataGoster(txtParola, "Parola en az 8 karakter olmalı."); return; }
            if (!yukle && parola != txtParola2.Text) { KutuCercevesi.HataGoster(txtParola2, "Parolalar aynı değil."); return; }

            string dosya;
            using (FileDialog d = yukle ? (FileDialog)new OpenFileDialog() : new SaveFileDialog { FileName = "Sigorta360-TC-anahtari-" + DateTime.Today.ToString("yyyyMMdd") })
            {
                d.Filter = Suzgec;
                if (d.ShowDialog(this) != DialogResult.OK) return;
                dosya = d.FileName;
            }

            Mesgul(true);
            try
            {
                await Task.Run(() =>
                {
                    if (yukle) TcSifreleme.YedektenYukle(File.ReadAllBytes(dosya), parola, TcIslemleri.Ornek());
                    else File.WriteAllBytes(dosya, TcSifreleme.YedekOlustur(parola));
                });
                if (Kapandi) return;
                Mesgul(false);
                if (!yukle)
                {
                    using (LogYazici log = new LogYazici()) log.Yaz("TcAnahtarYedegi", "TC şifreleme anahtarının yedeği alındı.");
                    Mesaj.Bilgi(Owner, "Anahtar yedeği kaydedildi: " + Path.GetFileName(dosya));
                }
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                if (Kapandi) return;
                Mesgul(false);
                if (ex is ArgumentException) KutuCercevesi.HataGoster(txtParola, ListeBicimi.IlkSatir(ex.Message));
                else if (ex is TcAnahtariYokException) Mesaj.Uyari(this, "Anahtar okunamadı", ex.Message);
                else BeklenmeyenHata(yukle ? "Anahtar yüklenemedi" : "Yedek alınamadı", ex);
            }
        }
    }
}
