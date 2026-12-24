using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Müşterinin kendi poliçesine hasar bildirimi. Kaydedilince DialogResult.OK döner.</summary>
    public class MusteriHasarForm : Form
    {
        /// <summary>Açılır listedeki poliçe.</summary>
        private sealed class PoliceSecenegi
        {
            public int Id;
            public string Yazi;
            public DateTime Baslangic, Bitis;
            public override string ToString() { return Yazi; }
        }

        private readonly MusteriPanelIslemleri islemler = new MusteriPanelIslemleri();
        private readonly List<string> fotograflar = new List<string>();
        private DegisiklikIzleyici izleyici;

        private readonly ComboBox cmbPolice = new ComboBox { Name = "cmbPolice", DropDownStyle = ComboBoxStyle.DropDownList, TabIndex = 0 };
        private readonly DateTimePicker dtpTarih = new DateTimePicker { Name = "dtpTarih", Format = DateTimePickerFormat.Short, TabIndex = 1 };
        private readonly NumericUpDown nudTutar = new NumericUpDown
        {
            Name = "nudTutar", Maximum = 9999999999m, DecimalPlaces = 2, Increment = 500m, ThousandsSeparator = true, TabIndex = 2
        };
        private readonly TextBox txtAciklama = new TextBox { Name = "txtAciklama", Multiline = true, Height = 50, MaxLength = 500, ScrollBars = ScrollBars.Vertical, TabIndex = 3 };
        private readonly ListBox lstFoto = new ListBox { Name = "lstFoto", IntegralHeight = false, Height = 56, TabIndex = 0 };
        private readonly Button btnFotoEkle = new Button { Name = "btnFotoEkle", Text = "Fotoğraf ekle", Size = new Size(140, 32), TabIndex = 1 };
        private readonly Button btnFotoKaldir = new Button { Name = "btnFotoKaldir", Text = "Kaldır", Size = new Size(90, 32), Enabled = false, TabIndex = 2 };
        private readonly Button btnBildir = new Button { Name = "btnBildir", Text = "Hasarı bildir", TabIndex = 0 };
        private readonly Button btnVazgec = new Button { Name = "btnVazgec", Text = "Vazgeç", TabIndex = 1, DialogResult = DialogResult.Cancel };

        public MusteriHasarForm()
        {
            PoliceleriDoldur();
            Text = "Hasar bildir";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            dtpTarih.MaxDate = DateTime.Today;
            dtpTarih.Value = DateTime.Today;

            Controls.AddRange(new Control[] { cmbPolice, dtpTarih, nudTutar, txtAciklama, lstFoto, btnFotoEkle, btnFotoKaldir, btnBildir, btnVazgec });
            AcceptButton = btnBildir;
            CancelButton = btnVazgec;
            Tema.Uygula(this);
            KartDuzeni();

            btnFotoEkle.Click += btnFotoEkle_Click;
            btnFotoKaldir.Click += (s, e) => FotografKaldir();
            lstFoto.SelectedIndexChanged += (s, e) => btnFotoKaldir.Enabled = lstFoto.SelectedIndex >= 0;
            lstFoto.KeyDown += (s, e) => { if (e.KeyCode == Keys.Delete) FotografKaldir(); };
            btnBildir.Click += btnBildir_Click;
            Load += (s, e) => izleyici = DegisiklikIzleyici.Baslat(this);
        }

        /// <summary>Hasar bildirilebilecek poliçeler: iptal olmayan, başlamış ve biteli en çok 10 gün olmuş.</summary>
        private void PoliceleriDoldur()
        {
            foreach (DataRow r in islemler.Policelerim().Rows)
            {
                DateTime bas = Convert.ToDateTime(r["Başlangıç"]), bit = Convert.ToDateTime(r["Bitiş"]);
                if (r["Durum"].ToString() == "Iptal" || bas > DateTime.Today || bit.AddDays(Hasar.BildirimSuresiGun) < DateTime.Today) continue;
                cmbPolice.Items.Add(new PoliceSecenegi
                {
                    Id = Convert.ToInt32(r["PoliceId"]), Baslangic = bas, Bitis = bit,
                    Yazi = r["Poliçe No"] + " · " + r["Tür"] + " · " + r["Sigorta Konusu"]
                });
            }
            if (cmbPolice.Items.Count == 0)
                throw new InvalidOperationException("Hasar bildirebileceğiniz etkin bir poliçeniz yok. Sorunuz varsa acentenize başvurun.");
            if (cmbPolice.Items.Count == 1) cmbPolice.SelectedIndex = 0;
        }

        private void KartDuzeni()
        {
            SuspendLayout();
            PencereBasligi baslik = new PencereBasligi();
            AltCubuk altCubuk = new AltCubuk();
            Panel icerik = PencereDuzeni.IcerikAlani();
            const int pencereGenisligi = 600;
            int genislik = pencereGenisligi - 2 * PencereDuzeni.Kenar;

            KartPanel kartHasar = new KartPanel { Text = "Hasar bilgileri", TabIndex = 0 };
            Label lblSure = Yazi("Hasar tarihi poliçe süresi içinde olmalıdır.");
            PencereDuzeni.KartDoldur(kartHasar, genislik, Yazi("Poliçe *"), cmbPolice, null, lblSure, Yazi("Hasar tarihi *"), dtpTarih,
                Yazi("Talep tutarı (TL) *"), nudTutar, Yazi("Ne oldu? *"), txtAciklama);
            PencereDuzeni.AraliklariAc(kartHasar, PencereDuzeni.HataPayi);
            EventHandler sure = (s, e) =>
            {
                PoliceSecenegi p = cmbPolice.SelectedItem as PoliceSecenegi;
                if (p != null) lblSure.Text = "Poliçe süresi: " + p.Baslangic.ToString("dd.MM.yyyy") + " – " + p.Bitis.ToString("dd.MM.yyyy");
            };
            cmbPolice.SelectedIndexChanged += sure;
            sure(this, EventArgs.Empty);

            KartPanel kartFoto = new KartPanel { Text = "Fotoğraflar (isteğe bağlı)", TabIndex = 1 };
            int y = PencereDuzeni.KartDoldur(kartFoto, genislik, Yazi("En çok " + MusteriPanelIslemleri.EnCokFotograf + " adet"), lstFoto) + PencereDuzeni.HataPayi;
            int x = lstFoto.Left - KartPanel.KutuPayX;
            kartFoto.Controls.Add(btnFotoEkle);
            kartFoto.Controls.Add(btnFotoKaldir);
            btnFotoEkle.Location = new Point(x, y);
            btnFotoKaldir.Location = new Point(btnFotoEkle.Right + 10, y);
            kartFoto.Height = btnFotoEkle.Bottom + PencereDuzeni.IcBosluk;

            kartHasar.Location = new Point(PencereDuzeni.Kenar, PencereDuzeni.UstBosluk);
            kartFoto.Location = new Point(PencereDuzeni.Kenar, kartHasar.Bottom + PencereDuzeni.KartAraligi);
            icerik.Controls.Add(kartHasar);
            icerik.Controls.Add(kartFoto);
            altCubuk.SagaEkle(btnBildir, btnVazgec);

            PencereDuzeni.Kur(this, pencereGenisligi, kartFoto.Bottom, baslik, icerik, altCubuk);
            baslik.Ayarla("Hasar bildir", "Bildiriminizi hasar uzmanımız inceler; sonucu Hasarlarım sayfasında görürsünüz.", null);
            ResumeLayout(true);
        }

        private static Label Yazi(string metin) { return new Label { Text = metin, Font = Tema.Yazi, BackColor = Tema.Yuzey, UseMnemonic = false }; }

        private Control AlanBul(string parametre)
        {
            switch (parametre)
            {
                case "police": return cmbPolice;
                case "hasarTarihi": return dtpTarih;
                case "talepTutari": return nudTutar;
                case "aciklama": return txtAciklama;
                default: return null;   // fotoğraf hataları dosya adıyla uyarı penceresinde yazılır
            }
        }

        private void btnFotoEkle_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Hasar fotoğrafı seç";
                dlg.Filter = "Fotoğraflar|*.jpg;*.jpeg;*.png;*.webp";
                dlg.Multiselect = true;
                dlg.RestoreDirectory = true;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                List<string> sorunlar = new List<string>();
                foreach (string dosya in dlg.FileNames)
                {
                    if (fotograflar.Contains(dosya)) continue;
                    string hata = fotograflar.Count >= MusteriPanelIslemleri.EnCokFotograf
                        ? Path.GetFileName(dosya) + ": en çok " + MusteriPanelIslemleri.EnCokFotograf + " fotoğraf ekleyebilirsiniz."
                        : MusteriPanelIslemleri.FotografHatasi(dosya);
                    if (hata != null) { sorunlar.Add(hata); continue; }
                    fotograflar.Add(dosya);
                    lstFoto.Items.Add(Path.GetFileName(dosya));
                }
                if (sorunlar.Count > 0) Mesaj.Uyari(this, "Bazı fotoğraflar eklenmedi", string.Join("\n", sorunlar));
            }
        }

        private void FotografKaldir()
        {
            int i = lstFoto.SelectedIndex;
            if (i < 0) return;
            fotograflar.RemoveAt(i);
            lstFoto.Items.RemoveAt(i);
            btnFotoKaldir.Enabled = lstFoto.SelectedIndex >= 0;
        }

        private void btnBildir_Click(object sender, EventArgs e)
        {
            KutuCercevesi.HatalariTemizle(this);
            PoliceSecenegi secilen = cmbPolice.SelectedItem as PoliceSecenegi;
            // Eksiklerin hepsi birlikte gösterilir; odak ilk eksik kutuda kalır
            List<KeyValuePair<string, string>> eksik = new List<KeyValuePair<string, string>>();
            if (secilen == null) eksik.Add(new KeyValuePair<string, string>("police", "Poliçenizi seçin."));
            if (nudTutar.Value <= 0) eksik.Add(new KeyValuePair<string, string>("talepTutari", "Talep tutarını yazın."));
            if (txtAciklama.Text.Trim().Length < 10) eksik.Add(new KeyValuePair<string, string>("aciklama", "Ne olduğunu en az 10 karakterle anlatın."));
            if (eksik.Count > 0) { PencereDuzeni.HatalariGoster(this, eksik, AlanBul); return; }

            try
            {
                Cursor = Cursors.WaitCursor;
                int no = islemler.HasarBildir(secilen.Id, dtpTarih.Value.Date, nudTutar.Value, txtAciklama.Text, fotograflar);
                if (izleyici != null) izleyici.Temizle();
                Mesaj.Bilgi(this, "Hasar bildiriminiz alındı (no " + no + ").");
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                PencereDuzeni.HatayiGoster(this, "Hasar bildirilemedi", ex, AlanBul);
            }
            finally { Cursor = Cursors.Default; }
        }
    }
}
