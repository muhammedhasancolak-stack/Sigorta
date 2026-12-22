using System;
using System.Drawing;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Poliçenin kalan borcunu aylık taksitlere bölen pencere; vadeler ve tutarlar seçim değiştikçe ön izlenir.</summary>
    public class TaksitPlaniForm : Form
    {
        private readonly OdemeIslemleri islemler = new OdemeIslemleri();
        private readonly PoliceOdemeleri police;
        private DegisiklikIzleyici izleyici;

        private readonly ComboBox cmbSayi = new ComboBox { Name = "cmbSayi", DropDownStyle = ComboBoxStyle.DropDownList, TabIndex = 0 };
        private readonly DateTimePicker dtpIlkVade = new DateTimePicker { Name = "dtpIlkVade", Format = DateTimePickerFormat.Short, TabIndex = 1 };
        private readonly DataGridView dgvPlan = new DataGridView
        {
            Name = "dgvPlan", ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
            AllowUserToResizeColumns = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, TabStop = false, ScrollBars = ScrollBars.Vertical
        };
        private readonly Button btnKaydet = new Button { Name = "btnKaydet", Text = "Planı kaydet", TabIndex = 0 };
        private readonly Button btnVazgec = new Button { Name = "btnVazgec", Text = "Vazgeç", TabIndex = 1, DialogResult = DialogResult.Cancel };

        public TaksitPlaniForm(int policeId)
        {
            police = islemler.PoliceDurumu(policeId);
            DateTime ilkVade = police.Baslangic > DateTime.Today ? police.Baslangic : DateTime.Today;
            police.PlanHesapla(1, ilkVade);   // plan yapılamayacak poliçede pencere açılmaz, nedeni söylenir

            Text = "Taksit planı";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;

            for (int i = 1; i <= police.EnCokYeniTaksit; i++) cmbSayi.Items.Add(i == 1 ? "1 (tek ödeme)" : i + " taksit");
            int mevcut = police.BekleyenPlanSayisi;
            cmbSayi.SelectedIndex = Math.Min(mevcut > 0 ? mevcut : 3, police.EnCokYeniTaksit) - 1;
            dtpIlkVade.MinDate = police.Baslangic;
            dtpIlkVade.MaxDate = ilkVade.AddYears(1);
            dtpIlkVade.Value = ilkVade;

            dgvPlan.Columns.Add("Taksit", "Taksit");
            dgvPlan.Columns.Add("Vade", "Vade");
            dgvPlan.Columns.Add("Tutar", "Tutar (TL)");
            foreach (DataGridViewColumn c in dgvPlan.Columns) c.SortMode = DataGridViewColumnSortMode.NotSortable;

            Controls.AddRange(new Control[] { cmbSayi, dtpIlkVade, dgvPlan, btnKaydet, btnVazgec });
            AcceptButton = btnKaydet;
            CancelButton = btnVazgec;
            Tema.Uygula(this);
            KartDuzeni();

            cmbSayi.SelectedIndexChanged += (s, e) => OnIzle();
            dtpIlkVade.ValueChanged += (s, e) => OnIzle();
            btnKaydet.Click += btnKaydet_Click;
            Load += (s, e) => { dgvPlan.ClearSelection(); izleyici = DegisiklikIzleyici.Baslat(this); };
            OnIzle();
        }

        private void KartDuzeni()
        {
            SuspendLayout();
            PencereBasligi baslik = new PencereBasligi();
            AltCubuk altCubuk = new AltCubuk();
            Panel icerik = PencereDuzeni.IcerikAlani();
            const int pencereGenisligi = 500, satirBoyu = 30, gorunenSatir = 6;
            int genislik = pencereGenisligi - 2 * PencereDuzeni.Kenar;

            Label lblKalan = Yazi(police.Kalan + (police.OdenmisSayisi > 0 ? "  (ödenen: " + police.Odenen + ")" : ""));
            KartPanel kartPlan = new KartPanel { Text = "Plan", TabIndex = 0 };
            PencereDuzeni.KartDoldur(kartPlan, genislik, Yazi("Kalan borç"), lblKalan, Yazi("Taksit sayısı *"), cmbSayi, Yazi("İlk vade *"), dtpIlkVade);
            lblKalan.ForeColor = Tema.Metin;
            lblKalan.Font = Tema.KalinYazi;
            PencereDuzeni.AraliklariAc(kartPlan, PencereDuzeni.HataPayi);

            KartPanel kartOnizleme = new KartPanel { Text = "Ön izleme", TabIndex = 1 };
            int y = PencereDuzeni.KartDoldur(kartOnizleme, genislik);
            dgvPlan.RowTemplate.Height = satirBoyu;
            dgvPlan.ColumnHeadersHeight = 32;
            dgvPlan.DefaultCellStyle.SelectionBackColor = dgvPlan.DefaultCellStyle.BackColor;   // yalnız gösterim, seçim yok
            kartOnizleme.Controls.Add(dgvPlan);
            dgvPlan.SetBounds(PencereDuzeni.IcBosluk, y, genislik - 2 * PencereDuzeni.IcBosluk, 32 + gorunenSatir * satirBoyu + 2);
            kartOnizleme.Height = dgvPlan.Bottom + PencereDuzeni.IcBosluk;
            Tema.SutunHizala(dgvPlan, DataGridViewContentAlignment.MiddleRight, "Tutar");

            kartPlan.Location = new Point(PencereDuzeni.Kenar, PencereDuzeni.UstBosluk);
            kartOnizleme.Location = new Point(PencereDuzeni.Kenar, kartPlan.Bottom + PencereDuzeni.KartAraligi);
            icerik.Controls.Add(kartPlan);
            icerik.Controls.Add(kartOnizleme);
            altCubuk.SagaEkle(btnKaydet, btnVazgec);

            PencereDuzeni.Kur(this, pencereGenisligi, kartOnizleme.Bottom, baslik, icerik, altCubuk);
            baslik.Ayarla("Taksit planı", police.PoliceNo + " · " + police.Musteri, null);
            ResumeLayout(true);
        }

        private static Label Yazi(string metin) { return new Label { Text = metin, Font = Tema.Yazi, BackColor = Tema.Yuzey, UseMnemonic = false }; }

        private int Sayi { get { return cmbSayi.SelectedIndex + 1; } }

        /// <summary>Kaydedilecek planın aynısını gösterir (aynı hesap kullanılır).</summary>
        private void OnIzle()
        {
            KutuCercevesi.HatalariTemizle(this);
            dgvPlan.Rows.Clear();
            try
            {
                foreach (Odeme o in police.PlanHesapla(Sayi, dtpIlkVade.Value))
                    dgvPlan.Rows.Add(o.TaksitNo + ". taksit", o.VadeTarihi.Value.ToString("dd.MM.yyyy"), o.Tutar.Tutar.ToString("N2", ListeBicimi.Tr));
                dgvPlan.ClearSelection();
            }
            catch (Exception ex)
            {
                PencereDuzeni.HatayiGoster(this, "Plan hesaplanamadı", ex, AlanBul);
            }
        }

        private Control AlanBul(string parametre)
        {
            return parametre == "taksitSayisi" ? cmbSayi : parametre == "ilkVade" ? (Control)dtpIlkVade : null;
        }

        private void btnKaydet_Click(object sender, EventArgs e)
        {
            int eski = police.BekleyenPlanSayisi;
            if (eski > 0 && !Mesaj.Onay(this, "Taksit planı değişsin mi?", police.PoliceNo + " · " + police.Musteri
                    + "\nÖdenmemiş " + eski + " taksitin yerini yeni plan alacak. Ödenmiş taksitler değişmez.", "Planı değiştir"))
                return;
            try
            {
                islemler.PlanOlustur(police.PoliceId, Sayi, dtpIlkVade.Value.Date);
                if (izleyici != null) izleyici.Temizle();
                Mesaj.Bilgi(this, police.PoliceNo + " için " + Sayi + " taksitlik plan kaydedildi.");
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                PencereDuzeni.HatayiGoster(this, "Taksit planı kaydedilemedi", ex, AlanBul);
            }
        }
    }
}
