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
    /// <summary>
    /// Hasar bildirimi (yeni kayıt) ve hasar uzmanının onay/red ekranı.
    /// Yeni kayıtta karar kartı gizli ve pencere kısadır; kayıtlı hasarda fotoğraf ve karar kartları görünür.
    /// </summary>
    public partial class HasarDetayForm : Form
    {
        private readonly HasarIslemleri islemler = new HasarIslemleri();
        private readonly PoliceIslemleri policeIslemleri = new PoliceIslemleri();

        private int hasarId;          // 0 ise yeni bildirim
        private Hasar hasar;          // kayıtlı hasar
        private Button btnPdf;        // hasar dosyasını PDF olarak kaydeder
        private Police seciliPolice;  // yeni bildirimde seçilen poliçe
        private decimal kalanTeminat;  // poliçenin teminatından önceki onaylar düşülünce kalan
        private bool kayitYapildi;     // bildirim ya da karar kaydedildiyse kapanışta DialogResult = OK
        private DegisiklikIzleyici izleyici;
        private readonly AramaliSecim policeSecimi;
        private int fotografBoyu;      // fotoğraf kartının içeriğine yeten boyu
        private bool araliklarAcik;
        private Label lblFotoBos;      // yeni bildirimde fotoğraf kartının tek yazısı
        private Label lblKararBilgi;   // karar kartında kalan teminat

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
            policeSecimi = new AramaliSecim(cmbPolice, "Seçin… (poliçe no, ad ya da TC yazın)");
            policeSecimi.Degisti += PoliceSecildi;
            Tema.Uygula(this);
            KartDuzeni();
            btnPdf = BelgePdf.ButonEkle(btnKapat, () => DisariAktarma.DosyaKaydet("PDF dosyası (*.pdf)|*.pdf",
                "Hasar_" + hasarId, yol => BelgePdf.HasarDosyasi(yol, islemler.Getir(hasarId),
                    new MusteriIslemleri().Getir(hasar.Police.MusteriId), islemler.BelgeBilgisi(hasarId),
                    islemler.FotografBaytlari(hasarId), islemler.Fotograflar(hasarId).Rows.Count)));
            btnPdf.Visible = false;   // kayıtlı hasar açılınca görünür
            altCubuk.SolaEkle(btnPdf);                       // makette PDF butonu alt çubuğun solunda
        }

        /// <summary>
        /// Kart düzeni: solda "Hasar bildirimi", sağda "Fotoğraflar", altta tam genişlikte "Hasar uzmanı kararı".
        /// Alt çubukta solda PDF, sağda Vazgeç ya da Kapat + Hasarı bildir. Kontroller (adları, olayları)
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
            lblKapsam.Height = 32;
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
            lblFotoBos = new Label
            {
                Text = "Bildirimden sonra eklenir", TextAlign = ContentAlignment.MiddleCenter, ForeColor = Tema.IkincilMetin,
                BackColor = Tema.Yuzey, Bounds = new Rectangle(ic, 60, sutun - 2 * ic, 120), Visible = false
            };
            grpFotograf.Controls.Add(lblFotoBos);
            int ustBoy = Math.Max(grpBildirim.Height, picOnizleme.Bottom + py + ic);
            fotografBoyu = picOnizleme.Bottom + py + ic;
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

            int bilgiX = nudOnaylanan.Right + KartPanel.KutuPayX + 14;
            lblKararBilgi = new Label
            {
                AutoSize = false, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Tema.IkincilMetin,
                BackColor = Tema.Yuzey, Bounds = new Rectangle(bilgiX, btnOnayla.Top, btnOnayla.Left - 10 - bilgiX, bh)
            };
            grpKarar.Controls.Add(lblKararBilgi);

            int x = PencereDuzeni.Kenar, ust = PencereDuzeni.UstBosluk;
            grpBildirim.Location = new Point(x, ust);
            grpFotograf.Location = new Point(grpBildirim.Right + PencereDuzeni.KartAraligi, ust);
            grpKarar.Location = new Point(x, grpBildirim.Bottom + PencereDuzeni.KartAraligi);
            icerik.Controls.Add(grpBildirim);
            icerik.Controls.Add(grpFotograf);
            icerik.Controls.Add(grpKarar);

            altCubuk.SagaEkle(btnBildir, btnKapat);   // "Hasarı bildir" en sağda; kayıtlı hasarda gizlenir, Kapat sağa kayar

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
                izleyici = DegisiklikIzleyici.Baslat(this);
            }
            catch (Exception ex)
            {
                Mesaj.Hata(this, "Hasar açılamadı", PencereDuzeni.HataMetni(ex));
                Close();
            }
        }

        /// <summary>
        /// Pencerenin iki hâli: yeni bildirimde karar kartı gizli, fotoğraf kartında tek satır açıklama; kayıtlı hasarda
        /// fotoğraflar açık, karar kartı isteğe bağlı. Pencere boyu görünen kartlara göre ayarlanır.
        /// </summary>
        private void GorunumAyarla(bool kayitliHasar, bool kararKarti)
        {
            if (araliklarAcik == kayitliHasar)   // yeni bildirimde hata açıklamalarına yer açılır, kayıtlı hasarda geri alınır
            {
                araliklarAcik = !kayitliHasar;
                PencereDuzeni.AraliklariAc(grpBildirim, araliklarAcik ? PencereDuzeni.HataPayi : -PencereDuzeni.HataPayi);
                grpBildirim.Height = grpFotograf.Height = Math.Max(grpBildirim.Height, fotografBoyu);
                grpKarar.Top = grpBildirim.Bottom + PencereDuzeni.KartAraligi;
            }
            grpKarar.Visible = kararKarti;
            foreach (Control c in new Control[] { lstFotograflar, picOnizleme, btnFotoEkle, btnTelefonFoto, lblFotoBilgi })
                c.Visible = kayitliHasar;
            lblFotoBos.Visible = !kayitliHasar;
            btnBildir.Visible = !kayitliHasar;
            btnPdf.Visible = kayitliHasar;
            btnKapat.Text = kayitliHasar ? "Kapat" : "Vazgeç";
            AcceptButton = kayitliHasar ? btnKapat : btnBildir;
            icerik.AutoScrollPosition = Point.Empty;
            PencereDuzeni.BoyuAyarla(this, kararKarti ? grpKarar.Bottom : grpBildirim.Bottom, baslik, altCubuk);
        }

        // ---------------- Yeni bildirim ----------------

        private void YeniBildirimHazirla()
        {
            Text = "Yeni hasar bildirimi";
            baslik.Ayarla("Hasar bildir", "Poliçeyi seçip hasar bilgilerini girin. Yıldızlı (*) alanlar zorunludur.", null);
            policeSecimi.TcAra = tc => PoliceDetayForm.Kimlikler(policeIslemleri.Listele("", tc), "PoliceId");
            policeSecimi.Doldur(islemler.AktifPoliceler(), "PoliceId");
            dtpTarih.MaxDate = DateTime.Today;
            dtpTarih.Value = DateTime.Today;
            GorunumAyarla(false, false);

            bool yetkili = Oturum.Aktif == null || Oturum.Yetkili(KullaniciRolu.Acente);
            if (!yetkili || policeSecimi.Adet == 0)
            {
                PencereDuzeni.Kilitle(grpBildirim);
                btnBildir.Visible = false;
                btnKapat.Text = "Kapat";
                AcceptButton = btnKapat;
                baslik.NedenYaz(yetkili ? "Hasar bildirilebilecek poliçe yok. Önce poliçe oluşturun."
                                        : "Hasar bildirimini acente ve yönetici yapabilir.");
                PencereDuzeni.BoyuAyarla(this, grpBildirim.Bottom, baslik, altCubuk);
            }
            else ActiveControl = cmbPolice;
        }

        private void PoliceSecildi(object sender, EventArgs e)
        {
            if (hasarId != 0) return;
            seciliPolice = null;
            lblPoliceBilgi.Text = "";
            try
            {
                if (policeSecimi.SeciliId != null)
                {
                    Police p = policeIslemleri.Getir(policeSecimi.SeciliId.Value);
                    if (p != null)
                    {
                        kalanTeminat = KalanTeminatOku(p, 0);
                        lblPoliceBilgi.Text = TeminatYazisi(p) + "\nSüre: " + p.BaslangicTarihi.ToString("dd.MM.yyyy")
                            + " - " + p.BitisTarihi.ToString("dd.MM.yyyy");
                        seciliPolice = p;
                    }
                }
            }
            catch (Exception ex)
            {
                Mesaj.Hata(this, "Poliçe bilgisi alınamadı", PencereDuzeni.HataMetni(ex));
            }
            KapsamGoster(null, EventArgs.Empty);
        }

        /// <summary>Kalan teminat; hiç onay yoksa teminatın kendisi.</summary>
        private decimal KalanTeminatOku(Police p, int haricHasarId)
        {
            return Math.Max(0m, Math.Min(p.TeminatTutari, islemler.KalanTeminat(p.PoliceId, haricHasarId)));
        }

        private string TeminatYazisi(Police p)
        {
            return kalanTeminat < p.TeminatTutari ? "Kalan teminat: " + new Prim(kalanTeminat) : "Teminat: " + p.Teminat;
        }

        /// <summary>Talebi kalan teminatla (Prim operatörleri) ve poliçe türünün kuralıyla (çok şekilli) karşılaştırır.</summary>
        private void KapsamGoster(object sender, EventArgs e)
        {
            Police p = hasar != null ? hasar.Police : seciliPolice;
            if (p == null || nudTalep.Value <= 0)
            {
                lblKapsam.Text = "";
                return;
            }

            Prim talep = new Prim(nudTalep.Value), kalan = new Prim(kalanTeminat);
            string neden = p.KapsamDisiNedeni(talep, dtpTarih.Value.Date);
            if (neden != null)
            {
                lblKapsam.ForeColor = Tema.Uyari;
                lblKapsam.Text = "Kapsam dışı görünüyor: " + neden + ".";
            }
            else if (talep > kalan)
            {
                lblKapsam.ForeColor = Tema.Hata;
                lblKapsam.Text = "Talep, kalan teminatı " + (talep - kalan) + " aşıyor.";
            }
            else
            {
                lblKapsam.ForeColor = Tema.Basari;
                lblKapsam.Text = "Talep poliçe teminatının içinde.";
            }
        }

        /// <summary>Formdaki bilgilerden hasar nesnesi kurar; doğrulama Hasar sınıfının kurucusundadır.</summary>
        /// <param name="atla">Hatası bulunan alanlar; yerlerine geçerli bir örnek konur ki sonraki hatalar da bulunsun.</param>
        private Hasar NesneOlustur(HashSet<string> atla)
        {
            if (seciliPolice == null)
            {
                // Poliçe yokken yalnız poliçeden bağımsız alanlar denetlenebilir
                if (!atla.Contains("police")) throw new ArgumentException("Listeden bir poliçe seçin.", "police");
                if (nudTalep.Value <= 0 && !atla.Contains("talepTutari"))
                    throw new ArgumentException("Talep tutarını girin.", "talepTutari");
                if (string.IsNullOrWhiteSpace(txtAciklama.Text) && !atla.Contains("aciklama"))
                    throw new ArgumentException("Hasarın nasıl olduğunu yazın.", "aciklama");
                return null;
            }
            DateTime tarih = atla.Contains("hasarTarihi")
                ? (seciliPolice.BitisTarihi < DateTime.Today ? seciliPolice.BitisTarihi : DateTime.Today) : dtpTarih.Value.Date;
            return new Hasar(seciliPolice, tarih, new Prim(atla.Contains("talepTutari") ? 1m : nudTalep.Value),
                atla.Contains("aciklama") ? "örnek açıklama" : txtAciklama.Text);
        }

        private Control AlanBul(string parametre)
        {
            switch (parametre)
            {
                case "police": return cmbPolice;
                case "hasarTarihi": return dtpTarih;
                case "talepTutari": return nudTalep;
                case "aciklama": return txtAciklama;
                case "tutar": return nudOnaylanan;
                case "not": case "neden": return txtNot;
                default: return null;
            }
        }

        private void btnBildir_Click(object sender, EventArgs e)
        {
            try
            {
                KutuCercevesi.HatalariTemizle(this);
                Hasar yeni = null;
                List<KeyValuePair<string, string>> hatalar = PencereDuzeni.HatalariTopla(atla => yeni = NesneOlustur(atla));
                if (hatalar.Count > 0)
                {
                    PencereDuzeni.HatalariGoster(this, hatalar, AlanBul);
                    return;
                }

                string uyari = yeni.KapsamDisiNedeni != null ? "Bu hasar kapsam dışı görünüyor: " + yeni.KapsamDisiNedeni + "."
                    : yeni.TalepTutari.Tutar > kalanTeminat ? "Talep, kalan teminatı (" + new Prim(kalanTeminat) + ") aşıyor." : null;
                if (uyari != null && !Mesaj.Onay(this, "Yine de bildirilsin mi?", uyari, "Hasarı bildir")) return;

                hasarId = islemler.Ekle(yeni);
                kayitYapildi = true;
                if (izleyici != null) izleyici.Temizle();
            }
            catch (Exception ex)
            {
                PencereDuzeni.HatayiGoster(this, "Hasar bildirilemedi", ex, AlanBul);
                return;
            }
            YenidenYukle();
            Mesaj.Bilgi(this, "Hasar #" + hasarId + " bildirildi. Şimdi fotoğraf ekleyebilirsiniz.");
        }

        /// <summary>Kayıttan sonra pencereyi veritabanındaki güncel hâliyle doldurur; okunamazsa pencere kapanır (kayıt yapılmıştır).</summary>
        private void YenidenYukle()
        {
            try
            {
                HasariYukle();
                if (izleyici != null) izleyici.Temizle();
            }
            catch (Exception ex)
            {
                Mesaj.Hata(this, "Kayıt yapıldı ama pencere yenilenemedi", PencereDuzeni.HataMetni(ex));
                Close();
            }
        }

        // ---------------- Kayıtlı hasar ----------------

        private void HasariYukle()
        {
            hasar = islemler.Getir(hasarId);
            if (hasar == null) throw new InvalidOperationException("Hasar #" + hasarId + " bulunamadı. Listeyi yenileyin.");
            Police p = hasar.Police;
            kalanTeminat = KalanTeminatOku(p, hasarId);
            Text = "Hasar #" + hasarId + " – " + p.PoliceNo;

            bool beklemede = hasar.Durum == Hasar.Beklemede;
            bool uzman = Oturum.Aktif == null || Oturum.Yetkili(KullaniciRolu.HasarUzmani);
            bool kararVerilebilir = beklemede && uzman;

            // Bildirim bölümü salt okunur
            policeSecimi.TekKayit(p.PoliceId, p.PoliceNo + " - " + p.MusteriAdi + " (" + p.Tur + ")");
            string policeDurumu; Color renk, zemin;
            PencereDuzeni.DurumRenkleri(p.GosterilenDurum, out policeDurumu, out renk, out zemin);
            lblPoliceBilgi.Text = TeminatYazisi(p) + "\nPoliçe durumu: " + policeDurumu;
            dtpTarih.MinDate = DateTimePicker.MinimumDateTime;
            dtpTarih.MaxDate = DateTimePicker.MaximumDateTime;
            dtpTarih.Value = hasar.HasarTarihi;
            nudTalep.Value = hasar.TalepTutari.Tutar;
            txtAciklama.Text = hasar.Aciklama;
            PencereDuzeni.Kilitle(grpBildirim);
            KapsamGoster(null, EventArgs.Empty);

            // Karar bekleyen hasarda kararı veremeyecek kişiye boş karar kartı gösterilmez
            GorunumAyarla(true, kararVerilebilir || !beklemede);
            baslik.Ayarla("Hasar detayı", PoliceDetayForm.AltBaslikYazisi("Hasar #" + hasarId, p.PoliceNo, p.Tur, p.MusteriAdi,
                beklemede && !uzman ? "kararı hasar uzmanı verir" : null), hasar.Durum);

            btnFotoEkle.Visible = btnTelefonFoto.Visible = beklemede;
            lblFotoBilgi.Text = beklemede ? "Telefonla QR okutup fotoğraf çekin." : "Karara bağlanan hasara fotoğraf eklenemez.";
            lblFotoBilgi.Top = beklemede ? btnTelefonFoto.Bottom + 8 : btnFotoEkle.Top;
            FotograflariYukle();
            YzGoster();

            nudOnaylanan.Value = hasar.OnaylananTutar != null ? hasar.OnaylananTutar.Tutar : Math.Min(hasar.TalepTutari.Tutar, kalanTeminat);
            txtNot.Text = hasar.KararNotu ?? "";
            KutuCercevesi.Kilitle(nudOnaylanan, !kararVerilebilir);
            KutuCercevesi.Kilitle(txtNot, !kararVerilebilir);
            btnOnayla.Visible = btnReddet.Visible = kararVerilebilir;
            lblKararBilgi.Text = "Kalan teminat: " + new Prim(kalanTeminat);
            lblNot.Text = hasar.KapsamDisiNedeni != null && kararVerilebilir ? "Karar notu *" : "Karar notu / red nedeni";
            if (kararVerilebilir) AcceptButton = btnOnayla;   // Enter birincil düğmedir; Onayla yine de son kez sorar
            ActiveControl = kararVerilebilir ? (Control)nudOnaylanan : btnKapat;
        }

        private void YzGoster()
        {
            DataRow yz = islemler.YzAnalizi(hasarId);
            if (yz == null || yz["YzSiddet"] == DBNull.Value)
            {
                lblYz.Text = "Yapay zeka ön analizi: henüz yapılmadı.";
                return;
            }
            lblYz.Text = "Yapay zeka ön analizi: " + yz["YzHasarTuru"] + "  |  Şiddet: " + yz["YzSiddet"]
                       + (yz["YzTahminiTutar"] == DBNull.Value ? "" : "  |  Tahmini tutar: " + new Prim(Convert.ToDecimal(yz["YzTahminiTutar"])));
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
            if (oge == null)
            {
                picOnizleme.Image = BilgiResmi("Henüz fotoğraf yok");
                return;
            }

            try
            {
                // Fotoğraf veritabanındadır; eski masaüstü kayıtları Fotograflar klasöründe dosya olarak durur.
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
                using (MemoryStream ms = new MemoryStream(veri))
                using (Image gecici = Image.FromStream(ms))
                    picOnizleme.Image = new Bitmap(gecici);
            }
            catch (ArgumentException)
            {
                picOnizleme.Image = BilgiResmi("Bu fotoğraf biçimi\nönizlenemiyor");   // Windows'un açamadığı biçim (ör. HEIC)
            }
            catch (Exception)
            {
                picOnizleme.Image = BilgiResmi("Fotoğraf okunamadı");
            }
        }

        /// <summary>QR kod gösterilir; telefondan çekilen fotoğraflar bu hasara eklenir.</summary>
        private void btnTelefonFoto_Click(object sender, EventArgs e)
        {
            try
            {
                int gelen = QrForm.FotografIcin(this, hasarId);
                if (gelen > 0) kayitYapildi = true;
                FotograflariYukle(gelen > 0);
            }
            catch (Exception ex)
            {
                PencereDuzeni.HatayiGoster(this, "Telefondan fotoğraf alınamadı", ex, a => null);
            }
        }

        private void btnFotoEkle_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Hasar fotoğrafı seç";
                dlg.Filter = "Fotoğraflar|*.jpg;*.jpeg;*.png";
                dlg.RestoreDirectory = true;   // çalışma klasörü USB sürücüde kalırsa sürücü "kullanımda" görünür
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    islemler.FotografEkle(hasarId, dlg.FileName, "Masaustu");
                    kayitYapildi = true;
                    FotograflariYukle(true);
                    Mesaj.Bilgi(this, "Fotoğraf eklendi.");
                }
                catch (Exception ex)
                {
                    PencereDuzeni.HatayiGoster(this, "Fotoğraf eklenemedi", ex, a => null);
                }
            }
        }

        // ---------------- Karar ----------------

        private void btnOnayla_Click(object sender, EventArgs e)
        {
            Prim tutar = new Prim(nudOnaylanan.Value);
            KararVer(h =>
            {
                h.Onayla(tutar, txtNot.Text);
                if (tutar.Tutar > kalanTeminat)
                    throw new ArgumentException("Onaylanan tutar kalan teminatı (" + new Prim(kalanTeminat) + ") aşamaz.", "tutar");
            }, h => Mesaj.Onay(this, "Hasarı onayla", tutar + " onaylansın mı?"
                + (h.KapsamDisiNedeni != null ? "\n\nDikkat, kapsam dışı görünüyor: " + h.KapsamDisiNedeni + "." : ""), "Onayla"), "onaylandı");
        }

        private void btnReddet_Click(object sender, EventArgs e)
        {
            KararVer(h => h.Reddet(txtNot.Text),
                h => Mesaj.Onay(this, "Hasarı reddet", "Hasar #" + hasarId + " reddedilsin mi? Bu karar geri alınamaz.", "Reddet", true), "reddedildi");
        }

        /// <summary>
        /// Kararı veritabanından yeni okunan nesnede dener (doğrulama Hasar sınıfında), son kez sorar, kaydeder.
        /// Hata olursa ya da vazgeçilirse ekrandaki tutar ve not olduğu gibi kalır; düzeltip yeniden denenebilir.
        /// </summary>
        private void KararVer(Action<Hasar> karar, Func<Hasar, bool> sor, string sonuc)
        {
            try
            {
                KutuCercevesi.HatalariTemizle(this);
                Hasar guncel = islemler.Getir(hasarId);
                if (guncel == null) throw new InvalidOperationException("Hasar #" + hasarId + " bulunamadı. Listeyi yenileyin.");
                kalanTeminat = KalanTeminatOku(guncel.Police, hasarId);   // bu arada başka hasar onaylanmış olabilir
                lblKararBilgi.Text = "Kalan teminat: " + new Prim(kalanTeminat);
                karar(guncel);
                if (!sor(guncel)) return;
                islemler.KararKaydet(guncel);
                kayitYapildi = true;
                if (izleyici != null) izleyici.Temizle();
            }
            catch (Exception ex)
            {
                PencereDuzeni.HatayiGoster(this, "Karar kaydedilemedi", ex, AlanBul);
                return;
            }
            YenidenYukle();
            Mesaj.Bilgi(this, "Hasar #" + hasarId + " " + sonuc + ".");
        }

        private void btnKapat_Click(object sender, EventArgs e)
        {
            Close();
        }

        /// <summary>Bildirim, karar ya da fotoğraf kaydedildiyse sonuç OK döner; açan liste kendini yeniler.</summary>
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (kayitYapildi) DialogResult = DialogResult.OK;
            base.OnFormClosed(e);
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
