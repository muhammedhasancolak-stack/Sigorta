using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Hasar bildirimi (yeni kayıt) ve hasar uzmanının onay/red ekranı.
    /// Yeni kayıtta yalnızca "Hasar bildirimi" bölümü, kayıtlı hasarda fotoğraf ve karar bölümleri açıktır.
    /// </summary>
    public partial class HasarDetayForm : Form
    {
        private readonly HasarIslemleri islemler = new HasarIslemleri();
        private readonly PoliceIslemleri policeIslemleri = new PoliceIslemleri();

        private int hasarId;          // 0 ise yeni bildirim
        private Hasar hasar;          // kayıtlı hasar
        private Button btnPdf;        // hasar dosyasını PDF olarak kaydeder
        private Police seciliPolice;  // yeni bildirimde seçilen poliçe

        // Kart düzeni (onaylı maket): üst başlık, kaydırılabilir kart alanı, alt buton çubuğu
        private PencereBasligi baslik;
        private AltCubuk altCubuk;
        private Panel icerik;

        /// <summary>Yeni hasar bildirimi.</summary>
        public HasarDetayForm()
        {
            InitializeComponent();
            // KartPanel tema dışı başlar; içindeki kutular da boyansın diye işaret kaldırılır.
            foreach (KartPanel k in new[] { grpBildirim, grpFotograf, grpKarar }) k.Tag = null;
            Tema.Uygula(this);
            KartDuzeni();
            btnPdf = BelgePdf.ButonEkle(btnKapat, () => DisariAktarma.DosyaKaydet("PDF dosyası (*.pdf)|*.pdf",
                "Hasar_" + hasarId, yol => BelgePdf.HasarDosyasi(yol, islemler.Getir(hasarId),
                    new MusteriIslemleri().Getir(hasar.Police.MusteriId), islemler.BelgeBilgisi(hasarId),
                    islemler.FotografBaytlari(hasarId), islemler.Fotograflar(hasarId).Rows.Count)));
            btnPdf.Visible = false;   // kayıtlı hasar açılınca görünür
            altCubuk.SolaEkle(btnPdf);                       // makette PDF butonu alt çubuğun solunda
            altCubuk.Sol.Controls.SetChildIndex(btnPdf, 0);  // durum yazısından önce
        }

        /// <summary>
        /// Kart düzeni: solda "Hasar bildirimi", sağda "Fotoğraflar", altta tam genişlikte "Hasar uzmanı kararı".
        /// Alt çubukta solda PDF + durum yazısı, sağda Kapat + Hasarı bildir. Kontroller (adları, olayları)
        /// tasarımcıdakilerle aynıdır; yalnızca yerleri değişir.
        /// </summary>
        private void KartDuzeni()
        {
            SuspendLayout();
            baslik = new PencereBasligi();
            altCubuk = new AltCubuk();
            icerik = PencereDuzeni.IcerikAlani();

            const int genislik = 920;
            int ic = PencereDuzeni.IcBosluk;
            int sutun = (genislik - 2 * PencereDuzeni.Kenar - PencereDuzeni.KartAraligi) / 2;
            int tam = 2 * sutun + PencereDuzeni.KartAraligi;

            // Hasar bildirimi: bilgi yazıları iki satıra sarılabilsin
            lblPoliceBilgi.Height = 34;
            lblKapsam.Height = 36;
            txtAciklama.Height = 36;   // yuvarlak çerçeveyle pencere 1366x768 ekrana sığsın
            lblYz.Height = 18;
            PencereDuzeni.KartDoldur(grpBildirim, sutun, lblPolice, cmbPolice, null, lblPoliceBilgi, lblTarih, dtpTarih,
                lblTalep, nudTalep, lblAciklama, txtAciklama, null, lblKapsam);

            // Fotoğraflar: üstte liste, altta önizleme ve sağında butonlar
            int y = PencereDuzeni.KartDoldur(grpFotograf, sutun);
            foreach (Control c in grpFotograf.Controls) c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            // Liste ve önizleme yuvarlak çerçeveli (KutuEkle): çerçeve kutudan KutuPayX/KutuPayY kadar taşar,
            // bu yüzden kutular o kadar içeri alınır; çerçevelerin dış ölçüsü eski kutu ölçüsüyle aynı kalır.
            int px = KartPanel.KutuPayX, py = KartPanel.KutuPayY;
            lstFotograflar.IntegralHeight = false;
            lstFotograflar.SetBounds(ic + px, y + py, sutun - 2 * ic - 2 * px, 92 - 2 * py);
            grpFotograf.KutuEkle(lstFotograflar);
            y = lstFotograflar.Bottom + py + 10;   // çerçevenin altından 10 px boşluk
            picOnizleme.BackColor = Tema.SatirZemini;
            picOnizleme.BorderStyle = BorderStyle.None;   // köşeli kenarlık yerine kartın yuvarlak çerçevesi
            picOnizleme.SetBounds(ic + px, y + py, 210 - 2 * px, 136 - 2 * py);
            grpFotograf.KutuEkle(picOnizleme);
            int bx = ic + 210 + 12, bg = sutun - ic - bx;   // önizleme çerçevesinin sağından 12 px
            btnFotoEkle.SetBounds(bx, y, bg, PencereDuzeni.ButonYuksekligi);   // çerçevenin üst kenarıyla hizalı
            btnTelefonFoto.SetBounds(bx, btnFotoEkle.Bottom + 8, bg, PencereDuzeni.ButonYuksekligi);
            lblFotoBilgi.ForeColor = Tema.IkincilMetin;
            lblFotoBilgi.SetBounds(bx, btnTelefonFoto.Bottom + 8, bg, 40);
            int ustBoy = Math.Max(grpBildirim.Height, picOnizleme.Bottom + py + ic);
            grpBildirim.Height = ustBoy;   // yan yana iki kart aynı boyda
            grpFotograf.Height = ustBoy;

            // Hasar uzmanı kararı: YZ ön analizi, onaylanan tutar (yanında Onayla / Reddet), karar notu
            PencereDuzeni.KartDoldur(grpKarar, tam, null, lblYz, lblOnaylanan, nudOnaylanan, lblNot, txtNot);
            nudOnaylanan.Width = 180;
            int orta = nudOnaylanan.Top + nudOnaylanan.Height / 2;
            btnReddet.Anchor = btnOnayla.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            int bh = KartPanel.KutuYuksekligi;   // butonlar tutar kutusunun çerçevesiyle aynı boyda
            btnReddet.SetBounds(tam - ic - 120, orta - bh / 2, 120, bh);
            btnOnayla.SetBounds(btnReddet.Left - 10 - 120, btnReddet.Top, 120, bh);
            int kayma = btnReddet.Bottom + PencereDuzeni.KutuAraligi - (txtNot.Top - KartPanel.KutuPayY);   // not çerçevesi butonlara değmesin
            if (kayma > 0)
            {
                txtNot.Top += kayma;
                lblNot.Top += kayma;
                grpKarar.Height += kayma;
            }

            int x = PencereDuzeni.Kenar, ust = PencereDuzeni.UstBosluk;
            grpBildirim.Location = new Point(x, ust);
            grpFotograf.Location = new Point(grpBildirim.Right + PencereDuzeni.KartAraligi, ust);
            grpKarar.Location = new Point(x, grpBildirim.Bottom + PencereDuzeni.KartAraligi);
            icerik.Controls.Add(grpBildirim);
            icerik.Controls.Add(grpFotograf);
            icerik.Controls.Add(grpKarar);

            altCubuk.SagaEkle(btnBildir, btnKapat);   // "Hasarı bildir" en sağda; kayıtlı hasarda gizlenir, Kapat sağa kayar
            altCubuk.SolaEkle(lblDurumBilgi);

            PencereDuzeni.Kur(this, genislik, grpKarar.Bottom, baslik, icerik, altCubuk);
            baslik.Ayarla("Hasar bildir", "", null);
            ResumeLayout(true);
        }

        /// <summary>Kayıtlı hasarı inceleme / karar verme (aşırı yüklenmiş kurucu).</summary>
        public HasarDetayForm(int hasarId)
            : this()
        {
            this.hasarId = hasarId;
        }

        private void HasarDetayForm_Load(object sender, EventArgs e)
        {
            try
            {
                if (hasarId == 0) YeniBildirimHazirla();
                else HasariYukle();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hasar bilgileri yüklenemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
            }
        }

        // ---------------- Yeni bildirim ----------------

        private void YeniBildirimHazirla()
        {
            Text = "Yeni Hasar Bildirimi";
            DataTable policeler = islemler.AktifPoliceler();
            cmbPolice.DisplayMember = "Gosterim";
            cmbPolice.ValueMember = "PoliceId";
            cmbPolice.DataSource = policeler;
            dtpTarih.MaxDate = DateTime.Today;
            dtpTarih.Value = DateTime.Today;

            grpFotograf.Enabled = false;
            grpKarar.Enabled = false;
            lblYz.Text = "Fotoğraf ve karar bölümleri hasar bildirildikten sonra açılır.";
            lblDurumBilgi.Text = "Durum: yeni bildirim";

            if (policeler.Rows.Count == 0)
            {
                btnBildir.Enabled = false;
                lblKapsam.Text = "Hasar açılabilecek aktif poliçe yok.";
            }
            PoliceSecildi(null, EventArgs.Empty);
            baslik.Ayarla("Hasar bildir", "Poliçeyi seçip hasar bilgilerini girin.", null);
        }

        private void PoliceSecildi(object sender, EventArgs e)
        {
            if (hasarId != 0) return;
            seciliPolice = null;
            if (cmbPolice.SelectedValue is int)
                seciliPolice = policeIslemleri.Getir((int)cmbPolice.SelectedValue);

            lblPoliceBilgi.Text = seciliPolice == null ? "" :
                "Teminat: " + seciliPolice.Teminat + "   |   Süre: " + seciliPolice.BaslangicTarihi.ToString("dd.MM.yyyy")
                + " - " + seciliPolice.BitisTarihi.ToString("dd.MM.yyyy");
            KapsamGoster(null, EventArgs.Empty);
        }

        /// <summary>Talep tutarını teminatla Prim operatörleri ve çok şekilli HasarKarsilanirMi ile karşılaştırır.</summary>
        private void KapsamGoster(object sender, EventArgs e)
        {
            Police p = hasar != null ? hasar.Police : seciliPolice;
            if (p == null || nudTalep.Value <= 0)
            {
                lblKapsam.Text = "";
                return;
            }

            Prim talep = new Prim(nudTalep.Value);
            if (talep > p.Teminat)
            {
                lblKapsam.ForeColor = Tema.Hata;
                lblKapsam.Text = "Talep teminatı aşıyor (" + (talep - p.Teminat) + " fazla).";
            }
            else if (!p.HasarKarsilanirMi(talep))
            {
                lblKapsam.ForeColor = Tema.Uyari;
                lblKapsam.Text = p.Tur + " poliçe kurallarına göre karşılanmıyor (ör. muafiyet altında).";
            }
            else
            {
                lblKapsam.ForeColor = Tema.Basari;
                lblKapsam.Text = "Teminat içinde, " + p.Tur + " poliçe kurallarına göre karşılanır.";
            }
        }

        private void btnBildir_Click(object sender, EventArgs e)
        {
            try
            {
                Hasar yeni = new Hasar(seciliPolice, dtpTarih.Value, new Prim(nudTalep.Value), txtAciklama.Text);

                if (yeni.TeminatiAsiyor &&
                    MessageBox.Show("Talep edilen tutar poliçe teminatını aşıyor. Yine de bildirilsin mi?", "Teminat uyarısı",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;

                hasarId = islemler.Ekle(yeni);
                MessageBox.Show("Hasar #" + hasarId + " bildirildi. Şimdi fotoğraf ekleyebilirsiniz.", "Bildirildi",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                HasariYukle();
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(IlkSatir(ex.Message), "Eksik / hatalı bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kayıt sırasında hata:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ---------------- Kayıtlı hasar ----------------

        private void HasariYukle()
        {
            hasar = islemler.Getir(hasarId);
            if (hasar == null) throw new InvalidOperationException("Hasar #" + hasarId + " bulunamadı.");

            Text = "Hasar #" + hasarId + " – " + hasar.Police.PoliceNo;
            btnPdf.Visible = true;

            // Bildirim bölümü salt okunur
            cmbPolice.DataSource = null;
            cmbPolice.Items.Clear();
            cmbPolice.Items.Add(hasar.Police.PoliceNo + " - " + hasar.Police.MusteriAdi + " (" + hasar.Police.Tur + ")");
            cmbPolice.SelectedIndex = 0;
            lblPoliceBilgi.Text = "Teminat: " + hasar.Police.Teminat + "   |   Poliçe durumu: " + hasar.Police.Durum;
            dtpTarih.MinDate = DateTimePicker.MinimumDateTime;
            dtpTarih.MaxDate = DateTimePicker.MaximumDateTime;
            dtpTarih.Value = hasar.HasarTarihi;
            nudTalep.Value = hasar.TalepTutari.Tutar;
            txtAciklama.Text = hasar.Aciklama;
            foreach (Control c in grpBildirim.Controls)
                if (!(c is Label)) c.Enabled = false;
            btnBildir.Visible = false;
            KapsamGoster(null, EventArgs.Empty);

            grpFotograf.Enabled = true;
            FotograflariYukle();
            YzGoster();

            bool beklemede = hasar.Durum == Hasar.Beklemede;
            bool uzman = Oturum.Aktif == null || Oturum.Yetkili(KullaniciRolu.HasarUzmani);
            grpKarar.Enabled = beklemede && uzman;
            btnOnayla.Visible = btnReddet.Visible = grpKarar.Enabled;   // pasif buton tıklanabilir sanılmasın

            Prim oneri = hasar.TalepTutari > hasar.Police.Teminat ? hasar.Police.Teminat : hasar.TalepTutari;
            nudOnaylanan.Value = hasar.OnaylananTutar != null ? hasar.OnaylananTutar.Tutar : oneri.Tutar;
            txtNot.Text = hasar.KararNotu ?? "";

            lblDurumBilgi.Text = "Durum: " + Hasar.DurumAdi(hasar.Durum)
                + (beklemede && !uzman ? "  (karar hasar uzmanına aittir)" : "");
            lblDurumBilgi.ForeColor = hasar.Durum == Hasar.Onaylandi ? Tema.Basari
                                    : hasar.Durum == Hasar.Reddedildi ? Tema.Hata : Tema.Uyari;

            baslik.Ayarla("Hasar detayı", PoliceDetayForm.AltBaslikYazisi("Hasar #" + hasarId, hasar.Police.PoliceNo,
                hasar.Police.Tur, hasar.Police.MusteriAdi), hasar.Durum);
        }

        private void YzGoster()
        {
            DataRow yz = islemler.YzAnalizi(hasarId);
            if (yz == null || yz["YzSiddet"] == DBNull.Value)
            {
                lblYz.Text = "Yapay zeka ön analizi: henüz yapılmadı (fotoğraf analizi sonraki sürümde).";
                return;
            }
            lblYz.Text = "Yapay zeka ön analizi: " + yz["YzHasarTuru"] + "  |  Şiddet: " + yz["YzSiddet"]
                       + "  |  Tahmini tutar: " + new Prim(Convert.ToDecimal(yz["YzTahminiTutar"]));
        }

        /// <summary>Fotoğraf listesini yeniler ve ilk (ya da istenirse son eklenen) fotoğrafı seçer.</summary>
        private void FotograflariYukle(bool sonuncuyuSec = false)
        {
            DataTable t = islemler.Fotograflar(hasarId);
            lstFotograflar.Items.Clear();
            foreach (DataRow r in t.Rows)
                lstFotograflar.Items.Add(new FotografOgesi(Convert.ToInt32(r["FotografId"]), r["DosyaYolu"].ToString(),
                    r["Kaynak"].ToString(), Convert.ToDateTime(r["YuklemeTarihi"]), Convert.ToBoolean(r["VeriVar"])));

            if (lstFotograflar.Items.Count > 0) lstFotograflar.SelectedIndex = sonuncuyuSec ? lstFotograflar.Items.Count - 1 : 0;
            else OnizlemeGoster(null);
        }

        private void lstFotograflar_SelectedIndexChanged(object sender, EventArgs e)
        {
            OnizlemeGoster(lstFotograflar.SelectedItem as FotografOgesi);
        }

        /// <summary>Önizleme kutusu boyutunda, ortasında gri bilgi yazısı olan resim.</summary>
        private Bitmap BilgiResmi(string metin)
        {
            Bitmap b = new Bitmap(Math.Max(1, picOnizleme.ClientSize.Width), Math.Max(1, picOnizleme.ClientSize.Height));
            using (Graphics g = Graphics.FromImage(b))
            using (StringFormat ortala = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (SolidBrush firca = new SolidBrush(Tema.IkincilMetin))
            {
                g.Clear(picOnizleme.BackColor);
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                g.DrawString(metin, Font, firca, new RectangleF(0, 0, b.Width, b.Height), ortala);
            }
            return b;
        }

        private void OnizlemeGoster(FotografOgesi oge)
        {
            if (picOnizleme.Image != null)
            {
                picOnizleme.Image.Dispose();
                picOnizleme.Image = null;
            }
            if (oge == null) return;

            // Telefondan gelen fotoğraf veritabanında, masaüstünden eklenen dosya olarak durur.
            byte[] veri = oge.VeriVar ? islemler.FotografVerisi(oge.FotografId) : null;
            if (veri == null)
            {
                string tamYol = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, oge.DosyaYolu);
                if (!File.Exists(tamYol))   // örnek verideki dosyalar diskte yok
                {
                    picOnizleme.Image = BilgiResmi("Fotoğraf dosyası\nbu bilgisayarda bulunamadı");
                    return;
                }
                veri = File.ReadAllBytes(tamYol);   // dosyayı kilitlememek için belleğe alınır
            }

            try
            {
                using (MemoryStream ms = new MemoryStream(veri))
                using (Image gecici = Image.FromStream(ms))
                    picOnizleme.Image = new Bitmap(gecici);
            }
            catch (ArgumentException)
            {
                // Windows'un açamadığı biçim (ör. HEIC): önizleme gösterilmez
            }
        }

        /// <summary>QR kod gösterilir; telefondan çekilen fotoğraflar bu hasara eklenir.</summary>
        private void btnTelefonFoto_Click(object sender, EventArgs e)
        {
            int gelen = QrForm.FotografIcin(this, hasarId);
            FotograflariYukle(gelen > 0);
        }

        private void btnFotoEkle_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Hasar fotoğrafı seç";
                dlg.Filter = "Fotoğraflar|*.jpg;*.jpeg;*.png;*.bmp";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    islemler.FotografEkle(hasarId, dlg.FileName, "Masaustu");
                    FotograflariYukle(true);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Fotoğraf eklenemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // ---------------- Karar ----------------

        private void btnOnayla_Click(object sender, EventArgs e)
        {
            KararVer(() => hasar.Onayla(new Prim(nudOnaylanan.Value), txtNot.Text), "onaylandı");
        }

        private void btnReddet_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Hasar reddedilsin mi?", "Red onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                    != DialogResult.Yes)
                return;
            KararVer(() => hasar.Reddet(txtNot.Text), "reddedildi");
        }

        /// <summary>Kararı nesneye uygular (doğrulama Hasar sınıfında), sonra veritabanına yazar.</summary>
        private void KararVer(Action karar, string sonuc)
        {
            try
            {
                karar();
                islemler.KararKaydet(hasar);
                MessageBox.Show("Hasar #" + hasarId + " " + sonuc + ".", "Karar kaydedildi",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(IlkSatir(ex.Message), "Karar verilemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Karar verilemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            HasariYukle();   // her durumda veritabanındaki güncel hali göster
        }

        private void btnKapat_Click(object sender, EventArgs e)
        {
            Close();
        }

        private static string IlkSatir(string mesaj)
        {
            return mesaj.Split('\r', '\n')[0];
        }

        /// <summary>Fotoğraf listesinde görünen öğe.</summary>
        private class FotografOgesi
        {
            public int FotografId { get; private set; }
            public string DosyaYolu { get; private set; }
            public bool VeriVar { get; private set; }
            private readonly string kaynak;
            private readonly DateTime tarih;

            public FotografOgesi(int fotografId, string dosyaYolu, string kaynak, DateTime tarih, bool veriVar)
            {
                FotografId = fotografId;
                DosyaYolu = dosyaYolu;
                this.kaynak = kaynak;
                this.tarih = tarih;
                VeriVar = veriVar;
            }

            public override string ToString()
            {
                return tarih.ToString("dd.MM.yyyy HH:mm") + "  [" + (kaynak == "Masaustu" ? "Masaüstü" : kaynak) + "]  "
                       + Path.GetFileName(DosyaYolu);
            }
        }
    }
}
