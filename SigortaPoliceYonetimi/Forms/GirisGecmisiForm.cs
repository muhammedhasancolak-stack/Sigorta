using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Hesap ayarları: son girişler ve reddedilen denemeler.</summary>
    public class GirisGecmisiForm : Form
    {
        private const int Adet = 50;
        private readonly DataGridView dgvGecmis = new DataGridView
        {
            Name = "dgvGecmis", ReadOnly = true, MultiSelect = false, RowHeadersVisible = false, AllowUserToAddRows = false,
            AllowUserToDeleteRows = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None, TabIndex = 0
        };
        private readonly Button btnKapat = new Button { Name = "btnVazgec", Text = "Kapat", DialogResult = DialogResult.Cancel };

        public GirisGecmisiForm()
        {
            Text = "Giriş geçmişi";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Controls.AddRange(new Control[] { dgvGecmis, btnKapat });
            CancelButton = btnKapat;
            Tema.Uygula(this);

            PencereBasligi baslik = new PencereBasligi();
            AltCubuk altCubuk = new AltCubuk();
            Panel icerik = PencereDuzeni.IcerikAlani();
            const int genislik = 640;
            dgvGecmis.SetBounds(PencereDuzeni.Kenar, PencereDuzeni.UstBosluk, genislik - 2 * PencereDuzeni.Kenar, 380);
            icerik.Controls.Add(dgvGecmis);
            altCubuk.SagaEkle(btnKapat);
            PencereDuzeni.Kur(this, genislik, dgvGecmis.Bottom, baslik, icerik, altCubuk);
            baslik.Ayarla("Giriş geçmişi", "Son " + Adet + " kayıt. Tanımadığınız bir giriş görürseniz şifrenizi değiştirin.", null);

            dgvGecmis.CellFormatting += (s, e) =>
            {
                if (e.RowIndex >= 0 && dgvGecmis.Columns[e.ColumnIndex].Name == "Sonuç")
                    ListeBicimi.Renk(e, HesapIslemleri.Basarili.Equals(e.Value) ? Tema.Basari : Tema.Hata);
            };
            Load += (s, e) => Yukle();
        }

        private void Yukle()
        {
            try
            {
                DataTable t = new HesapIslemleri().GirisGecmisi(Oturum.KullaniciId ?? 0, Adet);
                ListeYardimcisi.BosDurum(dgvGecmis, "Kayıt yok", "Girişleriniz burada görünür.");
                dgvGecmis.DataSource = t;
                ListeBicimi.Sabit(dgvGecmis, "Tarih", 140);
                ListeBicimi.Sabit(dgvGecmis, "Yöntem", 140);
                ListeBicimi.Esnek(dgvGecmis, "Sonuç", 200, 100);
                dgvGecmis.Columns["Tarih"].DefaultCellStyle.Format = "dd.MM.yyyy HH:mm";
            }
            catch (Exception ex)
            {
                LogYazici.HataYaz(ex);
                ListeYardimcisi.BosDurum(dgvGecmis, "Giriş geçmişi yüklenemedi", "Pencereyi kapatıp yeniden deneyin.");
            }
        }
    }
}
