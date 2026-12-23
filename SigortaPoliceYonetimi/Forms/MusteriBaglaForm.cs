using System;
using System.Drawing;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Hesabı müşteri kaydına bağlama (TC + poliçe no). Başarılı olunca DialogResult.OK döner.</summary>
    public class MusteriBaglaForm : Form
    {
        private readonly TextBox txtTc = new TextBox { Name = "txtTc", MaxLength = 11, TabIndex = 0 };
        private readonly TextBox txtPoliceNo = new TextBox { Name = "txtPoliceNo", MaxLength = 20, CharacterCasing = CharacterCasing.Upper, TabIndex = 1 };
        private readonly Button btnBagla = new Button { Name = "btnBagla", Text = "Poliçelerimi bağla", TabIndex = 0 };
        private readonly Button btnVazgec = new Button { Name = "btnVazgec", Text = "Vazgeç", TabIndex = 1, DialogResult = DialogResult.Cancel };

        public MusteriBaglaForm()
        {
            Text = "Poliçemi bağla";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;

            Controls.AddRange(new Control[] { txtTc, txtPoliceNo, btnBagla, btnVazgec });
            AcceptButton = btnBagla;
            CancelButton = btnVazgec;
            Tema.Uygula(this);
            Tema.ButonBoya(btnBagla, Tema.ButonTuru.Birincil);
            Tema.ButonaIkonKoy(btnBagla, Tema.Ikon.Onayla);
            KartDuzeni();

            txtTc.KeyPress += (s, e) => e.Handled = !char.IsControl(e.KeyChar) && (e.KeyChar < '0' || e.KeyChar > '9');
            btnBagla.Click += btnBagla_Click;
        }

        private void KartDuzeni()
        {
            SuspendLayout();
            PencereBasligi baslik = new PencereBasligi();
            AltCubuk altCubuk = new AltCubuk();
            Panel icerik = PencereDuzeni.IcerikAlani();
            const int pencereGenisligi = 500;

            KartPanel kart = new KartPanel { Text = "Kimlik ve poliçe" };
            Label lblNot = Yazi("Belgenizin üstünde yazar (ör. KSK-2026-0001). Bir poliçe yeterlidir, diğerleri de gelir.");
            lblNot.Height = 38;   // iki satır, kesilmeden
            PencereDuzeni.KartDoldur(kart, pencereGenisligi - 2 * PencereDuzeni.Kenar, Yazi("TC kimlik no *"), txtTc, Yazi("Poliçe no *"), txtPoliceNo,
                null, lblNot);
            PencereDuzeni.AraliklariAc(kart, PencereDuzeni.HataPayi);
            kart.Location = new Point(PencereDuzeni.Kenar, PencereDuzeni.UstBosluk);
            icerik.Controls.Add(kart);
            altCubuk.SagaEkle(btnBagla, btnVazgec);

            PencereDuzeni.Kur(this, pencereGenisligi, kart.Bottom, baslik, icerik, altCubuk);
            baslik.Ayarla("Poliçelerinizi bağlayın", "Bilgiler acentenizdeki kayıtla karşılaştırılır.", null);
            ResumeLayout(true);
        }

        private static Label Yazi(string metin) { return new Label { Text = metin, Font = Tema.Yazi, BackColor = Tema.Yuzey, UseMnemonic = false }; }

        private Control AlanBul(string parametre)
        {
            return parametre == "tc" ? txtTc : parametre == "policeNo" ? txtPoliceNo : null;
        }

        private void btnBagla_Click(object sender, EventArgs e)
        {
            KutuCercevesi.HatalariTemizle(this);
            try
            {
                new MusteriPanelIslemleri().Bagla(txtTc.Text, txtPoliceNo.Text);
                Mesaj.Bilgi(this, "Poliçeleriniz hesabınıza bağlandı.");
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                PencereDuzeni.HatayiGoster(this, "Poliçe bağlanamadı", ex, AlanBul);
            }
        }
    }
}
