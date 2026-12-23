using System;
using System.Drawing;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Hesap silme isteği (onaylı maket: ZHesapSil). İstek kaydedilince sonuç OK olur; oturumu çağıran kapatır.</summary>
    public class HesapSilForm : HesapPenceresi
    {
        private static readonly Font SoruYazisi = new Font("Segoe UI Semibold", 13.5F);
        private readonly CheckBox chkOnay;
        private readonly Button btnSil;

        public HesapSilForm()
        {
            Text = "Hesabı sil";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(520, 336);

            chkOnay = new CheckBox
            {
                Name = "chkOnay", Text = "Okudum, anladım. Hesabımın silinmesini istiyorum.", AutoSize = false,
                Bounds = new Rectangle(28, 222, 464, 26), TabIndex = 0
            };
            Controls.Add(chkOnay);
            Tema.Uygula(this);   // onay kutusunun ortak çizimi; diğer parçalar kendi renkleriyle sonra eklenir
            BackColor = chkOnay.BackColor = Tema.Yuzey;

            Controls.Add(new IkonKutusu(Tema.Ikon.Uyari, Tema.HataZemini, Tema.Hata, 48) { Location = new Point(28, 24), TabStop = false });
            YaziEkle(this, "Hesabınızı silmek istediğinize emin misiniz?", SoruYazisi, Tema.Metin, 90, 22, 402);
            YaziEkle(this, Oturum.Aktif == null ? "" : Oturum.Aktif.AdSoyad + " · " + Oturum.Aktif.KullaniciAdi, Tema.Yazi, Tema.IkincilMetin, 90, 52, 402);

            Panel uyari = new Panel { Bounds = new Rectangle(28, 90, 464, 116), BackColor = Tema.HataZemini, AccessibleRole = AccessibleRole.Alert };
            uyari.Paint += (s, e) => { using (Pen p = new Pen(Tema.RozetKenari(Tema.HataZemini, Tema.Hata))) e.Graphics.DrawRectangle(p, 0, 0, uyari.Width - 1, uyari.Height - 1); };
            YaziEkle(uyari, "Silme isteğiniz kaydedilir ve oturumunuz kapanır.", EtiketYazisi, Tema.Hata, 16, 12, 432);
            YaziEkle(uyari, HesapIslemleri.SilmeBeklemeGun + " gün içinde yeniden giriş yaparsanız istek iptal olur. Giriş yapmazsanız hesabınızı "
                + "yönetici kalıcı olarak siler; kalıcı silme geri alınamaz. Bu sürede hiçbir bilginiz silinmez.",
                Tema.Yazi, Tema.Metin, 16, 38, 432).Height = 66;
            Controls.Add(uyari);

            Panel cubuk = new Panel { Bounds = new Rectangle(0, 272, 520, 64), BackColor = Tema.SayfaZemini, TabIndex = 1 };
            cubuk.Paint += (s, e) => { using (Pen p = new Pen(Tema.Kenarlik)) e.Graphics.DrawLine(p, 0, 0, cubuk.Width, 0); };
            btnSil = DugmeEkle(cubuk, "Evet, hesabımı sil", 322, 14, 170, 1, false);
            Tema.ButonBoya(btnSil, Tema.ButonTuru.Tehlike);
            btnSil.Name = "btnHesapSil";
            btnSil.Enabled = false;
            Button btnVazgec = DugmeEkle(cubuk, "Vazgeç", 222, 14, 90, 0, false);
            btnVazgec.DialogResult = DialogResult.Cancel;
            CancelButton = btnVazgec;
            Controls.Add(cubuk);

            chkOnay.CheckedChanged += (s, e) => btnSil.Enabled = chkOnay.Checked;
            btnSil.Click += (s, e) =>
            {
                if (!chkOnay.Checked || Oturum.Aktif == null) return;
                if (ListeBicimi.Calistir(this, "Silme isteği kaydedilemedi", () => new HesapIslemleri().SilmeIste(Oturum.Aktif.KullaniciId)))
                    DialogResult = DialogResult.OK;
            };
        }
    }
}
