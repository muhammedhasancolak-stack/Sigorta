using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Müşteri ekleme ve güncelleme formu. Yetkisiz kullanıcı için salt okunur açılır.</summary>
    public partial class MusteriDetayForm : Form
    {
        private readonly MusteriIslemleri islemler = new MusteriIslemleri();
        private readonly int musteriId;   // 0 ise yeni kayıt
        private DegisiklikIzleyici izleyici;

        // Kart düzeni (onaylı maket): üst başlık, kaydırılabilir kart alanı, alt buton çubuğu
        private PencereBasligi baslik;
        private AltCubuk altCubuk;
        private Panel icerik;
        private KartPanel kartKisisel, kartIletisim;

        /// <summary>Yeni müşteri eklemek için.</summary>
        public MusteriDetayForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            Text = "Yeni müşteri";
            KartDuzeni();
        }

        /// <summary>Var olan müşteriyi düzenlemek için.</summary>
        public MusteriDetayForm(int musteriId) : this()
        {
            this.musteriId = musteriId;
            Text = "Müşteri düzenle";
        }

        /// <summary>
        /// Kart düzeni: "Kişisel bilgiler" ve "İletişim bilgileri" kartları alt alta; altta Vazgeç + Kaydet.
        /// Kontroller (adları, olayları) tasarımcıdakilerle aynıdır; yalnızca yerleri değişir.
        /// </summary>
        private void KartDuzeni()
        {
            SuspendLayout();
            baslik = new PencereBasligi();
            altCubuk = new AltCubuk();
            icerik = PencereDuzeni.IcerikAlani();

            const int pencereGenisligi = 560;
            int genislik = pencereGenisligi - 2 * PencereDuzeni.Kenar;

            // Kartlar tema boyamasından sonra oluşturulur; içine taşınan kutular zaten boyanmıştır.
            kartKisisel = new KartPanel { Font = Tema.Yazi, Text = "Kişisel bilgiler", TabIndex = 0 };
            kartIletisim = new KartPanel { Font = Tema.Yazi, Text = "İletişim bilgileri", TabIndex = 1 };
            PencereDuzeni.KartDoldur(kartKisisel, genislik, lblAd, txtAd, lblSoyad, txtSoyad, lblTc, txtTc, lblDogum, dtpDogum);
            PencereDuzeni.KartDoldur(kartIletisim, genislik, lblTelefon, txtTelefon, lblEposta, txtEposta, lblAdres, txtAdres);

            PencereDuzeni.AraliklariAc(kartKisisel, PencereDuzeni.HataPayi);
            PencereDuzeni.AraliklariAc(kartIletisim, PencereDuzeni.HataPayi);

            int x = PencereDuzeni.Kenar, y = PencereDuzeni.UstBosluk;
            kartKisisel.Location = new Point(x, y);
            kartIletisim.Location = new Point(x, kartKisisel.Bottom + PencereDuzeni.KartAraligi);
            icerik.Controls.Add(kartKisisel);
            icerik.Controls.Add(kartIletisim);

            altCubuk.SagaEkle(btnKaydet, btnVazgec);   // Kaydet en sağda

            PencereDuzeni.Kur(this, pencereGenisligi, kartIletisim.Bottom, baslik, icerik, altCubuk);
            baslik.Ayarla("Yeni müşteri", "Yıldızlı (*) alanlar zorunludur.", null);
            ResumeLayout(true);
        }

        private void MusteriDetayForm_Load(object sender, EventArgs e)
        {
            try
            {
                bool yetkili = Oturum.Aktif == null || Oturum.Yetkili(KullaniciRolu.Acente);
                if (musteriId != 0) MusteriyiYukle(yetkili);
                if (!yetkili) SaltOkunurYap();
                izleyici = DegisiklikIzleyici.Baslat(this);
            }
            catch (Exception ex)
            {
                Mesaj.Hata(this, "Müşteri açılamadı", PencereDuzeni.HataMetni(ex));
                Close();
            }
        }

        private void MusteriyiYukle(bool yetkili)
        {
            Musteri m = islemler.Getir(musteriId);
            if (m == null) throw new InvalidOperationException("Müşteri bulunamadı. Listeyi yenileyin.");

            txtAd.Text = m.Ad;
            txtSoyad.Text = m.Soyad;
            txtTc.Text = yetkili ? m.TcKimlikNo : Musteri.TcMaskele(m.TcKimlikNo);
            txtTelefon.Text = m.Telefon;
            txtEposta.Text = m.Eposta;
            txtAdres.Text = m.Adres;
            if (m.DogumTarihi.HasValue)
            {
                dtpDogum.Value = m.DogumTarihi.Value;
                dtpDogum.Checked = true;
            }
            baslik.Ayarla(yetkili ? "Müşteri düzenle" : "Müşteri",
                PoliceDetayForm.AltBaslikYazisi(m.AdSoyad, "TC " + Musteri.TcMaskele(m.TcKimlikNo), m.Telefon), null);
        }

        private void SaltOkunurYap()
        {
            PencereDuzeni.Kilitle(kartKisisel);
            PencereDuzeni.Kilitle(kartIletisim);
            PencereDuzeni.AraliklariAc(kartKisisel, -PencereDuzeni.HataPayi);   // hata açıklamasına yer gerekmez
            PencereDuzeni.AraliklariAc(kartIletisim, -PencereDuzeni.HataPayi);
            kartIletisim.Top = kartKisisel.Bottom + PencereDuzeni.KartAraligi;
            btnKaydet.Visible = false;
            btnVazgec.Text = "Kapat";
            AcceptButton = btnVazgec;
            baslik.NedenYaz("Yalnızca görüntüleme: müşterileri acente ve yönetici değiştirebilir.");
            PencereDuzeni.BoyuAyarla(this, kartIletisim.Bottom, baslik, altCubuk);
            ActiveControl = btnVazgec;
        }

        /// <summary>
        /// Formdaki bilgilerden müşteri nesnesi kurar; doğrulama Musteri sınıfının kurucusunda ve property'lerindedir.
        /// </summary>
        /// <param name="atla">Hatası bulunan alanlar; yerlerine geçerli bir örnek konur ki sonraki hatalar da bulunsun.</param>
        private Musteri NesneOlustur(HashSet<string> atla)
        {
            string tc = txtTc.Text.Trim();
            if (!atla.Contains("TcKimlikNo") && !Musteri.TcGecerliMi(tc))
                throw new ArgumentException(TcHatasi(tc), "TcKimlikNo");
            if (!atla.Contains("DogumTarihi") && dtpDogum.Checked && dtpDogum.Value.Date > DateTime.Today)
                throw new ArgumentException("Doğum tarihi gelecekte olamaz.", "DogumTarihi");

            Musteri m = new Musteri(atla.Contains("Ad") ? "-" : txtAd.Text, atla.Contains("Soyad") ? "-" : txtSoyad.Text,
                atla.Contains("TcKimlikNo") ? "10000000146" : tc, atla.Contains("Telefon") ? "" : txtTelefon.Text, txtAdres.Text);
            m.Eposta = atla.Contains("Eposta") ? "" : txtEposta.Text;
            m.DogumTarihi = dtpDogum.Checked && !atla.Contains("DogumTarihi") ? dtpDogum.Value.Date : (DateTime?)null;
            m.MusteriId = musteriId;
            return m;
        }

        /// <summary>TC'nin neden kabul edilmediği: boş, 11 hane değil ya da numara geçersiz.</summary>
        private static string TcHatasi(string tc)
        {
            if (tc.Length == 0) return "TC kimlik no girin.";
            foreach (char c in tc)
                if (c < '0' || c > '9') return "TC kimlik no yalnızca rakamlardan oluşur.";
            if (tc.Length != 11) return "TC kimlik no 11 haneli olmalı (" + tc.Length + " hane yazıldı).";
            return "Bu TC kimlik no geçersiz. Rakamları kontrol edin.";
        }

        private Control AlanBul(string parametre)
        {
            switch (parametre)
            {
                case "Ad": return txtAd;
                case "Soyad": return txtSoyad;
                case "TcKimlikNo": return txtTc;
                case "Telefon": return txtTelefon;
                case "Eposta": return txtEposta;
                case "DogumTarihi": return dtpDogum;
                case "Adres": return txtAdres;
                default: return null;
            }
        }

        private void btnKaydet_Click(object sender, EventArgs e)
        {
            try
            {
                KutuCercevesi.HatalariTemizle(this);
                Musteri m = null;
                List<KeyValuePair<string, string>> hatalar = PencereDuzeni.HatalariTopla(atla => m = NesneOlustur(atla));
                if (hatalar.Count == 0 && islemler.TcKayitliMi(m.TcKimlikNo, musteriId))
                    hatalar.Add(new KeyValuePair<string, string>("TcKimlikNo", "Bu TC kimlik no başka bir müşteride kayıtlı."));
                if (hatalar.Count > 0)
                {
                    PencereDuzeni.HatalariGoster(this, hatalar, AlanBul);
                    return;
                }

                if (musteriId == 0) islemler.Ekle(m);
                else islemler.Guncelle(m);

                if (izleyici != null) izleyici.Temizle();
                Mesaj.Bilgi(this, m.AdSoyad + " kaydedildi.");
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                PencereDuzeni.HatayiGoster(this, "Müşteri kaydedilemedi", ex, AlanBul);
            }
        }

        private void btnVazgec_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
