using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Bir taksitin (ya da plansız borcun) alındığını kaydeden pencere. Yalnız tahsilat kaydıdır, karttan çekim yapmaz.</summary>
    public class OdemeAlForm : Form
    {
        private readonly OdemeIslemleri islemler = new OdemeIslemleri();
        private readonly PoliceOdemeleri police;
        private readonly Odeme taksit;
        private DegisiklikIzleyici izleyici;

        private readonly DateTimePicker dtpTarih = new DateTimePicker { Name = "dtpTarih", Format = DateTimePickerFormat.Short, TabIndex = 0 };
        private readonly ComboBox cmbTur = new ComboBox { Name = "cmbTur", DropDownStyle = ComboBoxStyle.DropDownList, TabIndex = 1 };
        private readonly Button btnKaydet = new Button { Name = "btnKaydet", Text = "Ödemeyi kaydet", TabIndex = 0 };
        private readonly Button btnVazgec = new Button { Name = "btnVazgec", Text = "Vazgeç", TabIndex = 1, DialogResult = DialogResult.Cancel };

        /// <param name="taksitNo">Taksit numarası; plansız borç için 0.</param>
        public OdemeAlForm(int policeId, int taksitNo)
        {
            police = islemler.PoliceDurumu(policeId);
            if (police.Iptal) throw new InvalidOperationException("İptal edilmiş poliçe için ödeme alınamaz.");
            taksit = police.Taksitler.FirstOrDefault(o => o.TaksitNo == taksitNo && !o.OdendiMi);
            if (taksit == null) throw new InvalidOperationException("Bu taksit ödenmiş ya da plan değişmiş. Listeyi yenileyin.");

            Text = "Ödeme al";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;

            dtpTarih.MaxDate = DateTime.Today;
            dtpTarih.Value = DateTime.Today;
            foreach (string kod in Odeme.Turler) cmbTur.Items.Add(Odeme.TurAdi(kod));

            Controls.AddRange(new Control[] { dtpTarih, cmbTur, btnKaydet, btnVazgec });
            AcceptButton = btnKaydet;
            CancelButton = btnVazgec;
            Tema.Uygula(this);
            Tema.ButonaIkonKoy(btnKaydet, Tema.Ikon.Onayla);
            KartDuzeni();

            btnKaydet.Click += btnKaydet_Click;
            Load += (s, e) => izleyici = DegisiklikIzleyici.Baslat(this);
        }

        private void KartDuzeni()
        {
            SuspendLayout();
            PencereBasligi baslik = new PencereBasligi();
            AltCubuk altCubuk = new AltCubuk();
            Panel icerik = PencereDuzeni.IcerikAlani();
            const int pencereGenisligi = 500;
            int genislik = pencereGenisligi - 2 * PencereDuzeni.Kenar;

            Label lblTaksit = Yazi(police.TaksitYazisi(taksit)), lblTutar = Yazi(taksit.Tutar.ToString()), lblKalan = Yazi(police.Kalan.ToString());
            Label lblVade = Yazi(!taksit.VadeTarihi.HasValue ? "Belirlenmemiş"
                : taksit.VadeTarihi.Value.ToString("dd.MM.yyyy") + (taksit.GecikmeGunu > 0 ? "  (" + taksit.GecikmeGunu + " gün gecikti)" : ""));
            KartPanel kartTaksit = new KartPanel { Text = "Taksit bilgisi", TabIndex = 1 };
            PencereDuzeni.KartDoldur(kartTaksit, genislik, Yazi("Taksit"), lblTaksit, Yazi("Vade"), lblVade,
                Yazi("Alınacak tutar"), lblTutar, Yazi("Kalan borç"), lblKalan);
            foreach (Label l in new[] { lblTaksit, lblVade, lblTutar, lblKalan }) l.ForeColor = Tema.Metin;
            lblTutar.Font = Tema.KalinYazi;
            if (taksit.GecikmeGunu > 0) lblVade.ForeColor = Tema.Hata;

            KartPanel kartOdeme = new KartPanel { Text = "Ödeme", TabIndex = 0 };
            PencereDuzeni.KartDoldur(kartOdeme, genislik, Yazi("Ödeme tarihi *"), dtpTarih, Yazi("Ödeme türü *"), cmbTur);
            PencereDuzeni.AraliklariAc(kartOdeme, PencereDuzeni.HataPayi);

            kartTaksit.Location = new Point(PencereDuzeni.Kenar, PencereDuzeni.UstBosluk);
            kartOdeme.Location = new Point(PencereDuzeni.Kenar, kartTaksit.Bottom + PencereDuzeni.KartAraligi);
            icerik.Controls.Add(kartTaksit);
            icerik.Controls.Add(kartOdeme);
            altCubuk.SagaEkle(btnKaydet, btnVazgec);

            PencereDuzeni.Kur(this, pencereGenisligi, kartOdeme.Bottom, baslik, icerik, altCubuk);
            baslik.Ayarla("Ödeme al", police.PoliceNo + " · " + police.Musteri, null);
            ResumeLayout(true);
        }

        private static Label Yazi(string metin) { return new Label { Text = metin, Font = Tema.Yazi, BackColor = Tema.Yuzey, UseMnemonic = false }; }

        private Control AlanBul(string parametre)
        {
            return parametre == "tarih" ? dtpTarih : parametre == "tur" ? (Control)cmbTur : null;
        }

        private void btnKaydet_Click(object sender, EventArgs e)
        {
            KutuCercevesi.HatalariTemizle(this);
            if (cmbTur.SelectedIndex < 0)
            {
                KutuCercevesi.HataGoster(cmbTur, "Ödeme türünü seçin.");
                return;
            }
            string neyin = taksit.Plansiz ? "Kalan borç" : police.TaksitYazisi(taksit) + " taksit";
            if (!Mesaj.Onay(this, "Ödeme kaydedilsin mi?", police.PoliceNo + " · " + police.Musteri + "\n" + neyin + ": " + taksit.Tutar
                    + "\n" + cmbTur.Text + ", " + dtpTarih.Value.ToString("dd.MM.yyyy"), "Ödemeyi kaydet"))
                return;
            try
            {
                islemler.OdemeAl(police.PoliceId, taksit.TaksitNo, taksit.Tutar.Tutar, dtpTarih.Value.Date, Odeme.Turler[cmbTur.SelectedIndex]);
                if (izleyici != null) izleyici.Temizle();
                Mesaj.Bilgi(this, police.PoliceNo + " için " + taksit.Tutar + " ödeme kaydedildi.");
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                PencereDuzeni.HatayiGoster(this, "Ödeme kaydedilemedi", ex, AlanBul);
            }
        }
    }
}
