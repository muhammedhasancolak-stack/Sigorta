using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Hesap ayarları: şifre değiştirme. Şifre değişince sonuç OK olur.</summary>
    public class SifreDegistirForm : HesapPenceresi
    {
        private readonly TextBox txtEski, txtYeni, txtYeni2;

        public SifreDegistirForm()
        {
            Text = "Şifre değiştir";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(440, 406);
            YaziEkle(this, "Şifre değiştir", BaslikYazisi, Tema.Metin, 30, 20, 380);
            YaziEkle(this, "Yeni şifre en az 8 karakter olmalı; harf ve rakam içermeli.", Tema.Yazi, Tema.IkincilMetin, 30, 62, 380);
            txtEski = KutuEkle(this, "Şu anki şifre", 30, 96, 380, 50, 0);
            txtYeni = KutuEkle(this, "Yeni şifre", 30, 96 + SatirBoyu, 380, 50, 1);
            txtYeni2 = KutuEkle(this, "Yeni şifre (tekrar)", 30, 96 + 2 * SatirBoyu, 380, 50, 2);
            foreach (TextBox t in new[] { txtEski, txtYeni, txtYeni2 }) t.UseSystemPasswordChar = true;
            Button btn = DugmeEkle(this, "Şifreyi değiştir", 30, 102 + 3 * SatirBoyu, 380, 3, true);
            btn.Click += Degistir_Click;
            AcceptButton = btn;
        }

        private async void Degistir_Click(object sender, EventArgs e)
        {
            KutuCercevesi.HatalariTemizle(this);
            string eski = txtEski.Text, yeni = txtYeni.Text, kural = HesapIslemleri.SifreKurali(yeni);
            if (eski.Length == 0) { KutuCercevesi.HataGoster(txtEski, "Şu anki şifrenizi yazın."); return; }
            if (kural != null) { KutuCercevesi.HataGoster(txtYeni, kural); return; }
            if (yeni != txtYeni2.Text) { KutuCercevesi.HataGoster(txtYeni2, "Şifreler aynı değil."); return; }

            int id = Oturum.KullaniciId ?? 0;
            Mesgul(true);
            try
            {
                await Task.Run(() => new HesapIslemleri().SifreDegistir(id, eski, yeni));
                if (Kapandi) return;
                Mesgul(false);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                if (Kapandi) return;
                Mesgul(false);
                ArgumentException alan = ex as ArgumentException;
                if (alan != null) KutuCercevesi.HataGoster(alan.ParamName == "eskiSifre" ? txtEski : txtYeni, ListeBicimi.IlkSatir(ex.Message));
                else if (ex is InvalidOperationException || ex is UnauthorizedAccessException) Mesaj.Uyari(this, "Şifre değiştirilemedi", ex.Message);
                else BeklenmeyenHata("Şifre değiştirilemedi", ex);
            }
        }
    }
}
