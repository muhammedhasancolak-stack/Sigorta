using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Yönetici: kullanıcı ekle/düzenle. Kullanıcı adı sonradan değişmez; şifre yalnız eklerken istenir.</summary>
    public class KullaniciDetayForm : Form
    {
        private readonly KullaniciYonetimi islemler = new KullaniciYonetimi();
        private readonly KullaniciBilgisi kullanici;   // yeni kayıtta null
        private readonly string[] roller;
        private DegisiklikIzleyici izleyici;

        private readonly TextBox txtKullaniciAdi = new TextBox { Name = "txtKullaniciAdi", MaxLength = 30, TabIndex = 0 };
        private readonly TextBox txtAdSoyad = new TextBox { Name = "txtAdSoyad", MaxLength = 80, TabIndex = 1 };
        private readonly TextBox txtEposta = new TextBox { Name = "txtEposta", MaxLength = 100, TabIndex = 2 };
        private readonly ComboBox cmbRol = new ComboBox { Name = "cmbRol", DropDownStyle = ComboBoxStyle.DropDownList, TabIndex = 3 };
        private readonly TextBox txtSifre = new TextBox { Name = "txtSifre", MaxLength = 50, TabIndex = 4 };
        private readonly Button btnKaydet = new Button { Name = "btnKaydet", Text = "Kaydet", TabIndex = 0 };
        private readonly Button btnVazgec = new Button { Name = "btnVazgec", Text = "Vazgeç", TabIndex = 1, DialogResult = DialogResult.Cancel };

        public KullaniciDetayForm() : this(0) { }

        /// <param name="kullaniciId">Düzenlenecek kullanıcı; yeni kullanıcı için 0.</param>
        public KullaniciDetayForm(int kullaniciId)
        {
            Oturum.YetkiIste();
            kullanici = kullaniciId == 0 ? null : islemler.Getir(kullaniciId);
            bool musteri = kullanici != null && kullanici.MusteriMi;
            roller = musteri ? new[] { kullanici.Rol } : KullaniciYonetimi.PersonelRolleri;

            Text = kullanici == null ? "Yeni kullanıcı" : "Kullanıcıyı düzenle";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            foreach (string r in roller) cmbRol.Items.Add(KullaniciYonetimi.RolAdi(r));
            if (kullanici != null)
            {
                txtKullaniciAdi.Text = kullanici.KullaniciAdi;
                txtAdSoyad.Text = kullanici.AdSoyad;
                txtEposta.Text = kullanici.Eposta ?? "";
                cmbRol.SelectedIndex = Array.IndexOf(roller, kullanici.Rol);
            }

            Controls.AddRange(new Control[] { txtKullaniciAdi, txtAdSoyad, txtEposta, cmbRol, btnKaydet, btnVazgec });
            if (kullanici == null) Controls.Add(txtSifre);
            AcceptButton = btnKaydet;
            CancelButton = btnVazgec;
            Tema.Uygula(this);
            KartDuzeni(musteri);
            if (kullanici != null)
            {
                KutuCercevesi.Kilitle(txtKullaniciAdi, true);
                if (musteri || kullaniciId == Oturum.KullaniciId) KutuCercevesi.Kilitle(cmbRol, true);
                ActiveControl = txtAdSoyad;
            }

            btnKaydet.Click += btnKaydet_Click;
            Load += (s, e) => izleyici = DegisiklikIzleyici.Baslat(this);
        }

        private void KartDuzeni(bool musteri)
        {
            SuspendLayout();
            PencereBasligi baslik = new PencereBasligi();
            AltCubuk altCubuk = new AltCubuk();
            Panel icerik = PencereDuzeni.IcerikAlani();
            const int pencereGenisligi = 500;

            KartPanel kart = new KartPanel { Text = "Hesap bilgileri", TabIndex = 0 };
            List<Control> alanlar = new List<Control>
            {
                Yazi("Kullanıcı adı *"), txtKullaniciAdi, Yazi("Ad soyad *"), txtAdSoyad,
                Yazi(musteri ? "E-posta *" : "E-posta"), txtEposta, Yazi("Rol *"), cmbRol
            };
            if (kullanici == null) alanlar.AddRange(new Control[] { Yazi("İlk şifre *"), txtSifre });
            PencereDuzeni.KartDoldur(kart, pencereGenisligi - 2 * PencereDuzeni.Kenar, alanlar.ToArray());
            PencereDuzeni.AraliklariAc(kart, PencereDuzeni.HataPayi);
            kart.Location = new Point(PencereDuzeni.Kenar, PencereDuzeni.UstBosluk);
            icerik.Controls.Add(kart);
            altCubuk.SagaEkle(btnKaydet, btnVazgec);

            PencereDuzeni.Kur(this, pencereGenisligi, kart.Bottom, baslik, icerik, altCubuk);
            baslik.Ayarla(Text, kullanici == null ? "İlk şifreyi kişiye siz iletin; girişten sonra değiştirebilir."
                : musteri ? "Müşteri hesabının rolü değiştirilemez."
                : kullanici.KullaniciId == Oturum.KullaniciId ? "Kendi rolünüzü değiştiremezsiniz."
                : "Rol değişikliği kişinin bir sonraki girişinde geçerli olur.", null);
            ResumeLayout(true);
        }

        private static Label Yazi(string metin) { return new Label { Text = metin, Font = Tema.Yazi, BackColor = Tema.Yuzey, UseMnemonic = false }; }

        private Control AlanBul(string ad)
        {
            switch (ad)
            {
                case "kullaniciAdi": return txtKullaniciAdi;
                case "adSoyad": return txtAdSoyad;
                case "eposta": return txtEposta;
                case "rol": return cmbRol;
                case "sifre": return txtSifre;
                default: return null;
            }
        }

        private void btnKaydet_Click(object sender, EventArgs e)
        {
            KutuCercevesi.HatalariTemizle(this);
            string rol = cmbRol.SelectedIndex < 0 ? null : roller[cmbRol.SelectedIndex];
            List<KeyValuePair<string, string>> hatalar = kullanici == null
                ? KullaniciYonetimi.Denetle(txtKullaniciAdi.Text, txtAdSoyad.Text, txtEposta.Text, rol, txtSifre.Text)
                : KullaniciYonetimi.BilgiDenetle(txtAdSoyad.Text, txtEposta.Text, kullanici.MusteriMi);
            if (hatalar.Count > 0) { PencereDuzeni.HatalariGoster(this, hatalar, AlanBul); return; }
            try
            {
                if (kullanici == null) islemler.Ekle(txtKullaniciAdi.Text, txtAdSoyad.Text, txtEposta.Text, rol, txtSifre.Text);
                else islemler.Guncelle(kullanici.KullaniciId, txtAdSoyad.Text, txtEposta.Text, rol);
                if (izleyici != null) izleyici.Temizle();
                Mesaj.Bilgi(this, txtAdSoyad.Text.Trim() + (kullanici == null ? " eklendi." : " güncellendi."));
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                PencereDuzeni.HatayiGoster(this, "Kullanıcı kaydedilemedi", ex, AlanBul);
            }
        }
    }
}
