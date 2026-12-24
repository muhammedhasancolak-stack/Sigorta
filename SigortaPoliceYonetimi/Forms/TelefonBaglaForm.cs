using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// "Telefonumu bağla" (kart düzeni): üst kartta bağlı telefon, alt kartta bilgisayarla Bluetooth üzerinden
    /// eşleşmiş cihazlar. QR ile girişte bağlı telefonun yakında olduğu kontrol edilir.
    /// Bluetooth ve veritabanı işleri arka planda yapılır. Kontroller kodla oluşturulur.
    /// </summary>
    public class TelefonBaglaForm : Form
    {
        private readonly KullaniciIslemleri kullanicilar = new KullaniciIslemleri();
        private readonly BluetoothYakinlik bluetooth = new BluetoothYakinlik();
        private readonly int kullaniciId = Oturum.Aktif.KullaniciId;   // pencere açıkken oturum değişse de aynı hesap

        private readonly KartPanel kartBagli = new KartPanel { Text = "Bağlı telefon", Name = "kartBagli", TabIndex = 0 };
        private readonly KartPanel kartCihazlar = new KartPanel { Text = "Eşleşmiş cihazlar", Name = "kartCihazlar", TabIndex = 1 };
        private readonly Label lblDurum = new Label { Name = "lblDurum", Font = Tema.KalinYazi, AutoEllipsis = true };
        private readonly ListBox lstCihazlar = new ListBox { Name = "lstCihazlar", IntegralHeight = false };
        private readonly Label lblListeMesaji = new Label { Name = "lblListeMesaji", TextAlign = ContentAlignment.MiddleCenter };
        private readonly Button btnBagla = new Button { Name = "btnOnayla", Text = "Telefonu bağla", Width = 160 };   // ad: dolu yeşil düğme
        private readonly Button btnDene = new Button { Name = "btnDene", Text = "Yakınlığı dene", Size = new Size(140, PencereDuzeni.ButonYuksekligi) };
        private readonly Button btnKaldir = new Button { Name = "btnSil", Text = "Bağlantıyı kaldır", Size = new Size(160, PencereDuzeni.ButonYuksekligi) };
        private readonly Button btnYenile = new Button { Name = "btnYenile", Text = "Listeyi yenile", Width = 140 };
        private readonly Button btnKapat = new Button { Name = "btnKapat", Text = "Kapat", Width = 110, DialogResult = DialogResult.Cancel };

        private string bagliAdres;
        private bool mesgul, kapandi;   // arka plan işi sürüyor / pencere kapandı

        public TelefonBaglaForm()
        {
            Text = "Telefonumu bağla";
            Name = "TelefonBaglaForm";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            CancelButton = btnKapat;

            btnBagla.Click += btnBagla_Click;
            btnDene.Click += btnDene_Click;
            btnKaldir.Click += btnKaldir_Click;
            btnYenile.Click += async (s, e) => await Yenile();
            lstCihazlar.SelectedIndexChanged += (s, e) => DugmeleriAyarla();
            lstCihazlar.DoubleClick += (s, e) => { if (btnBagla.Enabled) btnBagla.PerformClick(); };

            kartBagli.Tag = kartCihazlar.Tag = null;   // KartPanel tema dışı başlar; içindekiler de boyansın
            kartBagli.Controls.AddRange(new Control[] { lblDurum, btnDene, btnKaldir });
            kartCihazlar.Controls.AddRange(new Control[] { lblListeMesaji, lstCihazlar });
            Controls.AddRange(new Control[] { kartBagli, kartCihazlar, btnBagla, btnYenile, btnKapat });
            Tema.Uygula(this);
            KartDuzeni();

            Load += async (s, e) => await Yenile();
            FormClosed += (s, e) => kapandi = true;
        }

        private void KartDuzeni()
        {
            const int genislik = 560;
            int kartGen = genislik - 2 * PencereDuzeni.Kenar, ic = PencereDuzeni.IcBosluk, gen = kartGen - 2 * ic;

            SuspendLayout();
            PencereBasligi baslik = new PencereBasligi();
            AltCubuk altCubuk = new AltCubuk();
            Panel icerik = PencereDuzeni.IcerikAlani();
            baslik.Ayarla("Telefonumu bağla", "Telefonla girişte telefonunuzun yanınızda olduğu Bluetooth ile kontrol edilir.", null);

            // Kart 1: durum yazısı ve bağlı telefonun işlemleri
            int y = PencereDuzeni.KartDoldur(kartBagli, kartGen);
            lblDurum.SetBounds(ic, y, gen, 20);
            btnDene.Location = new Point(ic, lblDurum.Bottom + 12);
            btnKaldir.Location = new Point(btnDene.Right + 10, btnDene.Top);
            kartBagli.Height = btnDene.Bottom + ic;
            kartBagli.Location = new Point(PencereDuzeni.Kenar, PencereDuzeni.UstBosluk);

            // Kart 2: açıklama ve cihaz listesi (liste boşsa aynı yerde nedeni yazar)
            y = PencereDuzeni.KartDoldur(kartCihazlar, kartGen);
            Label aciklama = new Label
            {
                Text = "Telefonunuz listede yoksa önce Windows Ayarlar > Bluetooth ve cihazlar bölümünden bu bilgisayarla eşleştirin.",
                ForeColor = Tema.IkincilMetin, BackColor = Tema.Yuzey, Bounds = new Rectangle(ic, y, gen, 36)
            };
            kartCihazlar.Controls.Add(aciklama);
            kartCihazlar.KutuEkle(lstCihazlar);
            lstCihazlar.SetBounds(ic + KartPanel.KutuPayX, aciklama.Bottom + 8 + KartPanel.KutuPayY, gen - 2 * KartPanel.KutuPayX, 150);
            lstCihazlar.DrawMode = DrawMode.OwnerDrawFixed;   // seçili satır Windows mavisi değil, tema rengi
            lstCihazlar.ItemHeight = 30;
            lstCihazlar.DrawItem += CihazCiz;
            lblListeMesaji.Bounds = lstCihazlar.Bounds;
            lblListeMesaji.ForeColor = Tema.IkincilMetin;
            lblListeMesaji.BackColor = Tema.Yuzey;
            lblListeMesaji.BringToFront();
            kartCihazlar.Height = lstCihazlar.Bottom + KartPanel.KutuPayY + ic;
            kartCihazlar.Location = new Point(PencereDuzeni.Kenar, kartBagli.Bottom + PencereDuzeni.KartAraligi);

            Controls.Remove(kartBagli);
            Controls.Remove(kartCihazlar);
            icerik.Controls.Add(kartBagli);
            icerik.Controls.Add(kartCihazlar);
            altCubuk.SagaEkle(btnBagla, btnKapat);
            altCubuk.SolaEkle(btnYenile);
            PencereDuzeni.Kur(this, genislik, kartCihazlar.Bottom, baslik, icerik, altCubuk);
            ResumeLayout(true);
        }

        private void CihazCiz(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool secili = (e.State & DrawItemState.Selected) != 0;
            using (SolidBrush b = new SolidBrush(secili ? Tema.AcikVurgu : Tema.Yuzey)) e.Graphics.FillRectangle(b, e.Bounds);
            EslesmisCihaz c = (EslesmisCihaz)lstCihazlar.Items[e.Index];
            TextRenderer.DrawText(e.Graphics, c.Ad + (c.Adres == bagliAdres ? "  (bağlı)" : ""), secili ? Tema.KalinYazi : Tema.Yazi,
                Rectangle.Inflate(e.Bounds, -8, 0), secili ? Tema.KoyuAna : Tema.Metin,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }

        private void DugmeleriAyarla()
        {
            btnBagla.Enabled = !mesgul && lstCihazlar.SelectedItem != null;
            btnDene.Enabled = btnKaldir.Enabled = !mesgul && bagliAdres != null;
            btnYenile.Enabled = !mesgul;
        }

        private void Mesgul(bool deger)
        {
            mesgul = deger;
            UseWaitCursor = deger;
            DugmeleriAyarla();
        }

        /// <summary>Listenin yerinde açıklama gösterir (Bluetooth kapalı, cihaz yok…); null verilirse liste görünür.</summary>
        private void ListeMesaji(string mesaj)
        {
            lblListeMesaji.Text = mesaj ?? "";
            lblListeMesaji.Visible = mesaj != null;
        }

        /// <summary>Bağlı telefonu ve eşleşmiş cihaz listesini arka planda okuyup gösterir.</summary>
        private async Task Yenile()
        {
            if (mesgul) return;
            Mesgul(true);
            lstCihazlar.Items.Clear();
            ListeMesaji("Cihazlar okunuyor…");
            try
            {
                string ad = null;
                bagliAdres = await Task.Run(() => kullanicilar.BagliTelefon(kullaniciId, out ad));
                if (kapandi) return;
                lblDurum.Text = bagliAdres == null ? "Bağlı telefon yok: telefonla girişte Bluetooth kontrolü yapılmıyor." : ad ?? bagliAdres;
                lblDurum.ForeColor = bagliAdres == null ? Tema.Uyari : Tema.Basari;

                List<EslesmisCihaz> cihazlar = await Task.Run(() =>
                    BluetoothYakinlik.BluetoothAcikMi() ? bluetooth.EslesmisCihazlar() : null);
                if (kapandi) return;
                if (cihazlar == null)
                {
                    ListeMesaji("Bu bilgisayarda Bluetooth kapalı ya da yok.\nAçtıktan sonra \"Listeyi yenile\"yi kullanın.");
                    return;
                }
                lstCihazlar.Items.AddRange(cihazlar.Cast<object>().ToArray());
                lstCihazlar.SelectedItem = cihazlar.FirstOrDefault(c => c.Adres == bagliAdres);   // bağlı telefon seçili gelsin
                ListeMesaji(cihazlar.Count == 0 ? "Eşleşmiş cihaz yok." : null);
            }
            catch (Exception ex)
            {
                LogYazici.HataYaz(ex);
                if (!kapandi) ListeMesaji("Bilgiler okunamadı. \"Listeyi yenile\" ile tekrar deneyin.");
            }
            finally
            {
                if (!kapandi) Mesgul(false);
            }
        }

        private async void btnBagla_Click(object sender, EventArgs e)
        {
            EslesmisCihaz c = lstCihazlar.SelectedItem as EslesmisCihaz;
            if (c == null) return;
            if (await Kaydet(() => kullanicilar.TelefonBagla(kullaniciId, c.Adres, c.Ad), "Telefon bağlanamadı"))
                Mesaj.Bilgi(this, c.Ad + " bağlandı. Telefonla girişte bu telefonun yanınızda olması gerekecek.");
        }

        private async void btnKaldir_Click(object sender, EventArgs e)
        {
            if (!Mesaj.Onay(this, "Bağlantıyı kaldır", "Bağlı telefon kaldırılsın mı? Telefonla girişte Bluetooth kontrolü yapılmayacak.",
                    "Bağlantıyı kaldır", true)) return;
            if (await Kaydet(() => kullanicilar.TelefonKaldir(kullaniciId), "Bağlantı kaldırılamadı"))
                Mesaj.Bilgi(this, "Telefon bağlantısı kaldırıldı.");
        }

        /// <summary>Değişikliği arka planda kaydeder ve ekranı yeniler. Başarılıysa ve pencere hâlâ açıksa true.</summary>
        private async Task<bool> Kaydet(Action islem, string hataBasligi)
        {
            Mesgul(true);
            try
            {
                await Task.Run(islem);
            }
            catch (Exception ex)
            {
                LogYazici.HataYaz(ex);
                if (!kapandi)
                {
                    Mesgul(false);
                    Mesaj.Hata(this, hataBasligi, "Değişiklik kaydedilemedi. Biraz bekleyip tekrar deneyin.");
                }
                return false;
            }
            if (kapandi) return false;
            Mesgul(false);
            await Yenile();
            return !kapandi;
        }

        private async void btnDene_Click(object sender, EventArgs e)
        {
            string eskiYazi = lblDurum.Text;
            Color eskiRenk = lblDurum.ForeColor;
            Mesgul(true);
            lblDurum.Text = "Telefonunuz aranıyor… (en çok " + GirisForm.BluetoothBeklemeSaniye + " sn)";
            lblDurum.ForeColor = Tema.IkincilMetin;
            bool acik = false, yakinda = false;
            try
            {
                acik = await Task.Run(() => BluetoothYakinlik.BluetoothAcikMi());
                if (acik) yakinda = await bluetooth.YakindaMiAsync(bagliAdres, TimeSpan.FromSeconds(GirisForm.BluetoothBeklemeSaniye));
            }
            catch (Exception ex) { LogYazici.HataYaz(ex); }   // bulunamadı sayılır
            if (kapandi) return;   // arama sürerken pencere kapatıldı
            lblDurum.Text = eskiYazi;
            lblDurum.ForeColor = eskiRenk;
            Mesgul(false);

            if (yakinda) Mesaj.Bilgi(this, "Telefonunuz yakında. Telefonla giriş yapabilirsiniz.");
            else Mesaj.Uyari(this, "Yakınlık kontrolü", acik
                ? "Telefon bulunamadı. Telefonun Bluetooth'u açık ve yakında mı?"
                : "Bu bilgisayarın Bluetooth'u kapalı. Açıp tekrar deneyin.");
        }
    }
}
