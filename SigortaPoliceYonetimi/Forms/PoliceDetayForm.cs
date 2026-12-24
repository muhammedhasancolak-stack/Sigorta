using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Poliçe oluşturma / düzenleme / yenileme formu.
    /// Seçilen türe göre KaskoPolice, TrafikPolice veya KonutPolice nesnesi üretilir;
    /// prim, nesnenin gerçek türüne göre çok şekilli PrimHesapla() ile hesaplanır.
    /// İptal edilmiş, süresi dolmuş poliçe ve yetkisiz kullanıcı için pencere salt okunurdur.
    /// </summary>
    public partial class PoliceDetayForm : Form
    {
        /// <summary>Numara kaydederken verilir; o ana kadar nesnede bu yazı durur.</summary>
        private const string GeciciNo = "(yeni)";

        private readonly PoliceIslemleri policeIslemleri = new PoliceIslemleri();
        private readonly MusteriIslemleri musteriIslemleri = new MusteriIslemleri();
        private readonly int policeId;        // 0 ise yeni poliçe
        private int yenilenenId;              // yenilemede eski poliçe; değilse 0
        private Police kayitli;               // düzenlenen poliçenin veritabanındaki hâli
        private bool yukleniyor;              // alanları kod doldururken true
        private bool saltOkunur;              // düğmeler gizli, alanlar kilitli
        private bool bitisElle;               // bitişi kullanıcı değiştirdiyse başlangıçla birlikte kaymaz
        private DegisiklikIzleyici izleyici;
        private readonly AramaliSecim musteriSecimi;

        // Kart düzeni (onaylı maket): üst başlık, kaydırılabilir kart alanı, alt buton çubuğu
        private PencereBasligi baslik;
        private AltCubuk altCubuk;
        private Panel icerik;
        private KartPanel kartPrim;      // prim hesabı kartı (tam genişlik)
        private int icerikAlti;          // en alttaki kartın alt kenarı (pencere boyu buna göre)

        public PoliceDetayForm()
        {
            InitializeComponent();
            // KartPanel tema dışı başlar; içindeki kutular da boyansın diye işaret kaldırılır.
            foreach (KartPanel k in new[] { grpGenel, grpKasko, grpTrafik, grpKonut }) k.Tag = null;
            musteriSecimi = new AramaliSecim(cmbMusteri, "Seçin… (ad ya da TC yazın)");
            Tema.Uygula(this);
            // Türler SigortaTurleri tablosundan, seçenekler PrimTarifeleri'nden gelir (kodda sabit liste yok).
            foreach (DataRow r in new TarifeIslemleri().SigortaTurleri().Rows)
                cmbTur.Items.Add(r["TurKodu"].ToString());
            cmbAracTuru.Items.AddRange(Tarife.Secenekler("Trafik", "Tavan.").ToArray());
            cmbIl.Items.AddRange(Tarife.Secenekler("Trafik", "Il.").ToArray());
            cmbYapiTarzi.Items.AddRange(Tarife.Secenekler("Konut", "BirimBedel.").ToArray());
            nudModelYili.Maximum = DateTime.Today.Year + 1;
            nudYapimYili.Maximum = DateTime.Today.Year;
            nudYapimYili.Value = DateTime.Today.Year - 10;
            Text = "Yeni poliçe";
            KartDuzeni();
        }

        public PoliceDetayForm(int policeId) : this()
        {
            this.policeId = policeId;
            Text = "Poliçe düzenle";
            // Kayıtlı poliçenin belgesi; veritabanındaki son kayıtlı hâli kullanılır (kaydedilmemiş değişiklikler değil).
            Button pdf = BelgePdf.ButonEkle(btnKaydet, () => DisariAktarma.DosyaKaydet("PDF dosyası (*.pdf)|*.pdf",
                "Police_" + txtPoliceNo.Text, yol =>
                {
                    Police p = policeIslemleri.Getir(policeId);
                    BelgePdf.PoliceBelgesi(yol, p, p == null ? null : musteriIslemleri.Getir(p.MusteriId));
                }));
            altCubuk.SolaEkle(pdf);   // makette PDF butonu alt çubuğun solunda
        }

        /// <summary>Yenileme: eski poliçenin bilgileriyle dolu YENİ poliçe penceresi (başlangıç = eski bitiş, süre 1 yıl).</summary>
        public static PoliceDetayForm Yenileme(int eskiPoliceId)
        {
            return new PoliceDetayForm { yenilenenId = eskiPoliceId, Text = "Poliçe yenile" };
        }

        /// <summary>
        /// Kart düzeni: solda "Genel bilgiler", sağda seçilen türün kartı (kasko/trafik/konut), altta tam genişlikte
        /// prim kartı. Kontroller (adları, olayları) tasarımcıdakilerle aynıdır; yalnızca yerleri değişir.
        /// </summary>
        private void KartDuzeni()
        {
            SuspendLayout();
            baslik = new PencereBasligi();
            altCubuk = new AltCubuk();
            icerik = PencereDuzeni.IcerikAlani();

            const int genislik = 920;
            int sutun = (genislik - 2 * PencereDuzeni.Kenar - PencereDuzeni.KartAraligi) / 2;

            txtKonutAdres.Height = 36;   // en uzun kart bu; pencere 1366x768 ekrana kaydırmasız sığsın
            PencereDuzeni.KartDoldur(grpGenel, sutun, lblTur, cmbTur, lblPoliceNo, txtPoliceNo, lblMusteri, cmbMusteri,
                lblBaslangic, dtpBaslangic, lblBitis, dtpBitis, lblTeminat, nudTeminat);
            PencereDuzeni.KartDoldur(grpKasko, sutun, lblKaskoPlaka, txtKaskoPlaka, lblMarkaModel, txtMarkaModel,
                lblModelYili, nudModelYili, lblAracDegeri, nudAracDegeri, lblHasarsizlik, nudHasarsizlik, null, lblKaskoNot);
            PencereDuzeni.KartDoldur(grpTrafik, sutun, lblTrafikPlaka, txtTrafikPlaka, lblAracTuru, cmbAracTuru,
                lblIl, cmbIl, lblBasamak, nudBasamak, null, lblTrafikNot);
            PencereDuzeni.KartDoldur(grpKonut, sutun, lblKonutAdres, txtKonutAdres, lblMetrekare, nudMetrekare,
                lblDeprem, nudDeprem, lblYapimYili, nudYapimYili, lblYapiTarzi, cmbYapiTarzi, null, lblKonutNot);

            foreach (KartPanel k in new[] { grpGenel, grpKasko, grpTrafik, grpKonut }) PencereDuzeni.AraliklariAc(k, PencereDuzeni.HataPayi);

            // Prim kartı: [Primi hesapla]  Hesaplanan prim  …   / altında hesap açıklaması (salt okunur)
            int ic = PencereDuzeni.IcBosluk;
            kartPrim = new KartPanel { Font = Tema.Yazi, Width = 2 * sutun + PencereDuzeni.KartAraligi, TabIndex = 20 };
            kartPrim.Controls.Add(btnHesapla);
            kartPrim.Controls.Add(lblPrimBaslik);
            kartPrim.Controls.Add(lblPrim);
            kartPrim.Controls.Add(txtBilgi);
            foreach (Control c in kartPrim.Controls) c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btnHesapla.SetBounds(ic, ic, 150, PencereDuzeni.ButonYuksekligi);
            PencereDuzeni.IkincilYap(btnHesapla, "btnPrimiHesapla", Tema.Ikon.Hesap);   // makette ikincil buton
            lblPrimBaslik.ForeColor = Tema.IkincilMetin;
            lblPrim.ForeColor = Tema.KoyuAna;
            PrimYaz("Hesaplanan prim", "-");
            // Açıklama kutusunun yuvarlak çerçevesini kart çizer; çerçeve kutudan KutuPayX/KutuPayY kadar taşar.
            kartPrim.KutuEkle(txtBilgi);
            txtBilgi.TabStop = false;
            int bilgiY = btnHesapla.Bottom + 10;   // çerçevenin üst kenarı
            txtBilgi.SetBounds(ic + KartPanel.KutuPayX, bilgiY + KartPanel.KutuPayY,
                kartPrim.Width - 2 * ic - 2 * KartPanel.KutuPayX, 33);
            kartPrim.Height = txtBilgi.Bottom + KartPanel.KutuPayY + ic;

            icerik.Controls.Add(grpGenel);
            icerik.Controls.Add(kartPrim);
            altCubuk.SagaEkle(btnKaydet, btnVazgec);   // Kaydet en sağda

            // Pencere boyu en uzun tür kartına göre: tür değişince pencere boyu oynamaz.
            int enUzun = Math.Max(grpGenel.Height, Math.Max(grpKasko.Height, Math.Max(grpTrafik.Height, grpKonut.Height)));
            icerikAlti = PencereDuzeni.UstBosluk + enUzun + PencereDuzeni.KartAraligi + kartPrim.Height;
            PencereDuzeni.Kur(this, genislik, icerikAlti, baslik, icerik, altCubuk);
            KartlariYerlestir();   // tür kartları yalnızca seçilince içerik alanına girer
            BasligiGuncelle();
            ResumeLayout(true);

            // İçerik alanında olmayan (gizli) tür kartları formla birlikte temizlenmez; elle bırakılır.
            Disposed += (s, e) =>
            {
                foreach (KartPanel k in new[] { grpKasko, grpTrafik, grpKonut })
                    if (k.Parent == null) k.Dispose();
            };
        }

        /// <summary>
        /// Kartları dizer. Görünmeyen tür kartları içerik alanından çıkarılır (aynı yerde üst üste duran gizli
        /// kartlar olmasın); seçilen türün kartı sağ sütuna, prim kartı iki sütunun altına konur.
        /// </summary>
        private void KartlariYerlestir()
        {
            if (icerik == null) return;
            KartPanel aktif = TurKarti();
            foreach (KartPanel k in new[] { grpKasko, grpTrafik, grpKonut })
                if (k != aktif && k.Parent != null) k.Parent.Controls.Remove(k);

            int x = PencereDuzeni.Kenar + icerik.AutoScrollPosition.X;
            int y = PencereDuzeni.UstBosluk + icerik.AutoScrollPosition.Y;
            grpGenel.Location = new Point(x, y);
            int enAlt = grpGenel.Bottom;
            if (aktif != null)
            {
                if (aktif.Parent != icerik) icerik.Controls.Add(aktif);
                aktif.Location = new Point(grpGenel.Right + PencereDuzeni.KartAraligi, y);
                enAlt = Math.Max(enAlt, aktif.Bottom);
            }
            kartPrim.Location = new Point(x, enAlt + PencereDuzeni.KartAraligi);
        }

        /// <summary>Seçilen türün bilgi kartı; tür seçili değilse null.</summary>
        private KartPanel TurKarti()
        {
            string tur = cmbTur.SelectedItem as string;
            return tur == "Kasko" ? grpKasko : tur == "Trafik" ? grpTrafik : tur == "Konut" ? grpKonut : null;
        }

        /// <summary>Üst başlık: yeni kayıtta rozet yok; kayıtlı poliçede no · tür · müşteri ve durum rozeti.</summary>
        private void BasligiGuncelle()
        {
            if (baslik == null) return;
            if (kayitli != null)
                baslik.Ayarla(SaltOkunurNedeni() == null ? "Poliçe düzenle" : "Poliçe",
                    AltBaslikYazisi(kayitli.PoliceNo, kayitli.Tur, kayitli.MusteriAdi), kayitli.GosterilenDurum);
            else if (yenilenenId == 0)
                baslik.Ayarla("Yeni poliçe", "Yıldızlı (*) alanlar zorunludur.", null);
        }

        /// <summary>Boş olmayan parçaları " · " ile birleştirir.</summary>
        internal static string AltBaslikYazisi(params string[] parcalar)
        {
            List<string> dolu = new List<string>();
            foreach (string p in parcalar)
                if (!string.IsNullOrWhiteSpace(p)) dolu.Add(p.Trim());
            return string.Join(" · ", dolu);
        }

        private void PoliceDetayForm_Load(object sender, EventArgs e)
        {
            yukleniyor = true;
            try
            {
                musteriSecimi.TcAra = tc => Kimlikler(musteriIslemleri.Listele(tc), "MusteriId");
                musteriSecimi.Doldur(musteriIslemleri.SecimListesi(), "MusteriId");

                if (policeId == 0)
                {
                    dtpBaslangic.Value = DateTime.Today;
                    dtpBitis.Value = DateTime.Today.AddYears(1);
                    if (cmbAracTuru.Items.Count > 0) cmbAracTuru.SelectedIndex = 0;
                    cmbIl.SelectedItem = TrafikPolice.VarsayilanIl;
                    cmbYapiTarzi.SelectedItem = KonutPolice.VarsayilanYapiTarzi;
                    if (yenilenenId == 0) cmbTur.SelectedIndex = 0;   // TurDegisti olayı örnek poliçe numarasını yazar
                    else YenilemeyiDoldur();
                }
                else
                {
                    kayitli = policeIslemleri.Getir(policeId);
                    Doldur(kayitli);
                    bitisElle = dtpBitis.Value.Date != dtpBaslangic.Value.Date.AddYears(1);
                    KayitliPrimiGoster();
                    BasligiGuncelle();
                }
                HasarsizlikYaz();

                string neden = SaltOkunurNedeni();
                if (neden != null) SaltOkunurYap(neden);
                izleyici = DegisiklikIzleyici.Baslat(this);
            }
            catch (Exception ex)
            {
                Mesaj.Hata(this, "Poliçe açılamadı", PencereDuzeni.HataMetni(ex));
                Close();
            }
            finally
            {
                yukleniyor = false;
            }
        }

        /// <summary>Tablodaki kayıt numaraları (TC ile arama sonucu).</summary>
        internal static ICollection<int> Kimlikler(DataTable t, string sutun)
        {
            HashSet<int> s = new HashSet<int>();
            foreach (DataRow r in t.Rows) s.Add(Convert.ToInt32(r[sutun]));
            return s;
        }

        /// <summary>Pencere salt okunur açılacaksa nedeni, değilse null.</summary>
        private string SaltOkunurNedeni()
        {
            if (Oturum.Aktif != null && !Oturum.Yetkili(KullaniciRolu.Acente))
                return "Yalnızca görüntüleme: poliçeleri acente ve yönetici değiştirebilir.";
            if (kayitli == null) return null;
            if (kayitli.GosterilenDurum == "Iptal") return "İptal edilen poliçe değiştirilemez.";
            if (kayitli.GosterilenDurum == "SuresiDoldu")
                return "Süresi dolan poliçe değiştirilemez. Poliçe listesinden yenileyebilirsiniz.";
            return null;
        }

        /// <summary>Tüm alanları kilitler, Kaydet'i gizler ve nedenini başlığın altına yazar.</summary>
        private void SaltOkunurYap(string neden)
        {
            saltOkunur = true;
            foreach (KartPanel k in new[] { grpGenel, grpKasko, grpTrafik, grpKonut })
            {
                PencereDuzeni.Kilitle(k);
                PencereDuzeni.AraliklariAc(k, -PencereDuzeni.HataPayi);   // hata açıklamasına yer gerekmez
            }
            KartlariYerlestir();
            icerikAlti = kartPrim.Bottom;
            btnKaydet.Visible = false;
            btnHesapla.Visible = false;
            btnVazgec.Text = "Kapat";
            AcceptButton = btnVazgec;
            PrimYaz(lblPrimBaslik.Text, lblPrim.Text);   // gizlenen düğmenin yeri boş kalmasın
            baslik.NedenYaz(neden);
            PencereDuzeni.BoyuAyarla(this, icerikAlti, baslik, altCubuk);
            ActiveControl = btnVazgec;
        }

        /// <summary>Eski poliçenin bilgilerini yeni poliçeye taşır; başlangıç eski bitiş, o geçmişse bugündür.</summary>
        private void YenilemeyiDoldur()
        {
            Police eski = policeIslemleri.Getir(yenilenenId);
            Doldur(eski);
            NumaraOrnegiYaz(eski.Tur);
            DateTime bas = eski.BitisTarihi < DateTime.Today ? DateTime.Today : eski.BitisTarihi;
            dtpBaslangic.Value = bas;
            dtpBitis.Value = bas.AddYears(1);
            bitisElle = false;
            baslik.Ayarla("Yenileme: " + eski.PoliceNo, AltBaslikYazisi(eski.Tur, eski.MusteriAdi,
                "bilgileri kontrol edip kaydedin"), null);
            try { PrimiGoster(NesneOlustur(new HashSet<string>())); }
            catch (ArgumentException) { /* eksik bilgi varsa kullanıcı tamamlayıp hesaplatır */ }
        }

        /// <summary>Poliçenin bilgilerini, gerçek türüne göre ekrana yazar.</summary>
        private void Doldur(Police p)
        {
            if (p == null) throw new InvalidOperationException("Poliçe bulunamadı. Listeyi yenileyin.");

            cmbTur.SelectedItem = p.Tur;
            KutuCercevesi.Kilitle(cmbTur, true);   // kayıtlı ya da yenilenen poliçenin türü değiştirilemez
            txtPoliceNo.Text = p.PoliceNo;
            musteriSecimi.Sec(p.MusteriId);
            dtpBaslangic.Value = p.BaslangicTarihi;
            dtpBitis.Value = p.BitisTarihi;
            nudTeminat.Value = p.TeminatTutari;

            KaskoPolice kasko = p as KaskoPolice;
            TrafikPolice trafik = p as TrafikPolice;
            KonutPolice konut = p as KonutPolice;

            if (kasko != null)
            {
                txtKaskoPlaka.Text = kasko.Plaka;
                txtMarkaModel.Text = kasko.MarkaModel;
                nudModelYili.Value = kasko.ModelYili;
                nudAracDegeri.Value = kasko.AracDegeri;
                nudHasarsizlik.Value = kasko.HasarsizlikYili;
            }
            else if (trafik != null)
            {
                txtTrafikPlaka.Text = trafik.Plaka;
                cmbAracTuru.SelectedItem = trafik.AracTuru;
                cmbIl.SelectedItem = trafik.Il;
                nudBasamak.Value = trafik.Basamak;
            }
            else if (konut != null)
            {
                txtKonutAdres.Text = konut.KonutAdresi;
                nudMetrekare.Value = konut.Metrekare;
                nudDeprem.Value = konut.DepremBolgesi;
                nudYapimYili.Value = Math.Max(nudYapimYili.Minimum, Math.Min(nudYapimYili.Maximum, konut.YapimYili));
                cmbYapiTarzi.SelectedItem = konut.YapiTarzi;
            }
        }

        private void cmbTur_SelectedIndexChanged(object sender, EventArgs e)
        {
            string tur = cmbTur.SelectedItem as string;
            KutuCercevesi.HatalariTemizle(this);   // önceki türün kartındaki işaretler kalmasın
            grpKasko.Visible = tur == "Kasko";
            grpTrafik.Visible = tur == "Trafik";
            grpKonut.Visible = tur == "Konut";

            // Kaskoda teminat araç değeri, konutta DASK sigorta bedelidir; yalnızca trafikte girilir.
            KutuCercevesi.Kilitle(nudTeminat, tur != "Trafik");
            if (tur == "Trafik" && policeId == 0) nudTeminat.Value = TrafikPolice.VarsayilanTeminat;

            PrimYaz("Hesaplanan prim", "-");
            txtBilgi.Clear();
            if (policeId == 0 && tur != null) NumaraOrnegiYaz(tur);
            KartlariYerlestir();                   // tür kartlarının boyu farklı: prim kartı ona göre kayar
        }

        /// <summary>Numara kaydederken verilir (iki acente aynı numarayı almasın); burada yalnız örneği görünür.</summary>
        private void NumaraOrnegiYaz(string tur)
        {
            try { txtPoliceNo.Text = "Kaydedince verilecek (ör. " + policeIslemleri.YeniPoliceNo(tur) + ")"; }
            catch (Exception) { txtPoliceNo.Text = "Kaydedince verilecek"; }
        }

        /// <summary>Başlangıç değişince bitiş 1 yıl sonrasına kayar; kullanıcı bitişi kendisi değiştirdiyse dokunulmaz.</summary>
        private void dtpBaslangic_ValueChanged(object sender, EventArgs e)
        {
            if (yukleniyor || bitisElle) return;
            yukleniyor = true;
            try { dtpBitis.Value = dtpBaslangic.Value.Date.AddYears(1); }
            finally { yukleniyor = false; }
        }

        private void dtpBitis_ValueChanged(object sender, EventArgs e)
        {
            if (!yukleniyor) bitisElle = true;
        }

        private void nudHasarsizlik_ValueChanged(object sender, EventArgs e)
        {
            HasarsizlikYaz();
        }

        /// <summary>Hasarsızlık indirimini tarifeden okuyup yazar ("3 yıl hasarsız: %50 indirim").</summary>
        private void HasarsizlikYaz()
        {
            int yil = (int)nudHasarsizlik.Value;
            if (yil == 0)
            {
                lblKaskoNot.Text = "Hasarsızlık indirimi yok";
                return;
            }
            string kod = "Hasarsizlik." + Math.Min(yil, KaskoPolice.EnFazlaHasarsizlikKademesi);
            lblKaskoNot.Text = Tarife.Var("Kasko", kod)
                ? yil + " yıl hasarsız: %" + (Tarife.Deger("Kasko", kod) * 100m).ToString("0.##") + " indirim"
                : yil + " yıl için tarifede indirim tanımlı değil";
        }

        /// <summary>
        /// Formdaki bilgilerden seçilen türde poliçe nesnesi üretir.
        /// Değişkenin tipi taban sınıf (Police), nesnenin kendisi alt sınıftır.
        /// Geçersiz veri, ilgili sınıfın kurucusunda ArgumentException fırlatır.
        /// </summary>
        /// <param name="atla">Hatası zaten bulunan alanlar; yerlerine geçerli bir örnek konur ki sonraki hatalar da bulunsun.</param>
        private Police NesneOlustur(HashSet<string> atla)
        {
            string tur = cmbTur.SelectedItem as string;
            if (tur == null) throw new ArgumentException("Poliçe türünü seçin.", "tur");
            if (musteriSecimi.SeciliId == null && !atla.Contains("MusteriId"))
                throw new ArgumentException("Listeden bir müşteri seçin.", "MusteriId");

            string no = kayitli != null ? kayitli.PoliceNo : GeciciNo;
            int musteriId = musteriSecimi.SeciliId ?? 1;
            DateTime bas = dtpBaslangic.Value.Date;
            DateTime bit = atla.Contains("bitis") ? bas.AddYears(1) : dtpBitis.Value.Date;
            const string ornekPlaka = "34 ABC 123";

            Police p;
            switch (tur)
            {
                case "Kasko":
                    p = new KaskoPolice(no, musteriId, bas, bit,
                        atla.Contains("plaka") ? ornekPlaka : txtKaskoPlaka.Text,
                        atla.Contains("markaModel") ? "-" : txtMarkaModel.Text, (int)nudModelYili.Value,
                        atla.Contains("aracDegeri") ? 1m : nudAracDegeri.Value, (int)nudHasarsizlik.Value);
                    break;
                case "Trafik":
                    p = new TrafikPolice(no, musteriId, bas, bit,
                        atla.Contains("plaka") ? ornekPlaka : txtTrafikPlaka.Text,
                        cmbAracTuru.SelectedItem as string, nudTeminat.Value,
                        cmbIl.SelectedItem as string, (int)nudBasamak.Value);
                    break;
                case "Konut":
                    p = new KonutPolice(no, musteriId, bas, bit,
                        atla.Contains("konutAdresi") ? "-" : txtKonutAdres.Text,
                        (int)nudMetrekare.Value, (int)nudDeprem.Value, DateTime.Today.Year - (int)nudYapimYili.Value,
                        cmbYapiTarzi.SelectedItem as string);
                    break;
                default:
                    throw new ArgumentException(tur + " poliçesi bu sürümde düzenlenemiyor.", "tur");
            }

            p.PoliceId = policeId;
            p.MusteriAdi = musteriSecimi.SeciliAd;
            if (kayitli != null)
            {
                p.Durum = kayitli.Durum;             // durum bu pencereden değişmez
                p.KayitliPrim = kayitli.KayitliPrim;
            }
            return p;
        }

        /// <summary>Sınıflardaki doğrulamanın parametre adı → formdaki kutu.</summary>
        private Control AlanBul(string parametre)
        {
            bool kasko = cmbTur.SelectedItem as string == "Kasko";
            switch (parametre)
            {
                case "tur": return cmbTur;
                case "MusteriId": return cmbMusteri;
                case "baslangic": return dtpBaslangic;
                case "bitis": return dtpBitis;
                case "TeminatTutari": case "teminatTutari": return nudTeminat;
                case "plaka": case "Plaka": return kasko ? txtKaskoPlaka : txtTrafikPlaka;
                case "markaModel": return txtMarkaModel;
                case "modelYili": return nudModelYili;
                case "aracDegeri": return nudAracDegeri;
                case "hasarsizlikYili": return nudHasarsizlik;
                case "aracTuru": return cmbAracTuru;
                case "il": return cmbIl;
                case "basamak": return nudBasamak;
                case "konutAdresi": return txtKonutAdres;
                case "metrekare": return nudMetrekare;
                case "depremBolgesi": return nudDeprem;
                case "binaYasi": case "yapimYili": return nudYapimYili;
                case "yapiTarzi": return cmbYapiTarzi;
                default: return null;
            }
        }

        /// <summary>Formu denetler: tüm hatalı alanları bir kerede işaretler. Hata varsa null döner.</summary>
        private Police Denetle()
        {
            KutuCercevesi.HatalariTemizle(this);
            Police p = null;
            List<KeyValuePair<string, string>> hatalar = PencereDuzeni.HatalariTopla(atla => p = NesneOlustur(atla));
            if (hatalar.Count == 0) return p;
            PencereDuzeni.HatalariGoster(this, hatalar, AlanBul);
            return null;
        }

        /// <summary>Prim kartındaki etiketi ve tutarı yazar, yan yana dizer.</summary>
        private void PrimYaz(string etiket, string tutar)
        {
            int ic = PencereDuzeni.IcBosluk;
            lblPrimBaslik.Text = etiket;
            lblPrim.Text = tutar;
            lblPrimBaslik.Location = new Point(saltOkunur ? ic : btnHesapla.Right + 16,
                ic + (PencereDuzeni.ButonYuksekligi - lblPrimBaslik.PreferredHeight) / 2);
            lblPrim.Location = new Point(lblPrimBaslik.Left + lblPrimBaslik.PreferredWidth + 10,
                ic + (PencereDuzeni.ButonYuksekligi - lblPrim.PreferredHeight) / 2);
        }

        /// <summary>Veritabanındaki prim ve teminat; güncel tarifeyle yeniden hesaplanmaz.</summary>
        private void KayitliPrimiGoster()
        {
            PrimYaz("Kayıtlı prim", new Prim(kayitli.KayitliPrim).ToString());
            txtBilgi.Text = kayitli.BilgiYaz();
            if (!(kayitli is TrafikPolice)) nudTeminat.Value = kayitli.TeminatTutari;
        }

        /// <summary>
        /// Çok şekillilik: hangi alt sınıf olursa olsun aynı çağrı, farklı hesap. Kayıtlı poliçede prime etki eden
        /// bilgi değişmediyse kayıtlı prim gösterilir.
        /// </summary>
        private void PrimiGoster(Police p)
        {
            bool ayni = kayitli != null && p.PrimBilgisiAyniMi(kayitli);
            if (ayni) p.KayitliDegerleriKoru(kayitli);   // konutta teminat da düzenlendiği günkü değerinde kalır
            PrimYaz(ayni ? "Kayıtlı prim" : kayitli == null ? "Hesaplanan prim" : "Yeni prim", KaydedilecekPrim(p).ToString());
            string bilgi = p.BilgiYaz();
            txtBilgi.Text = bilgi.StartsWith(GeciciNo) ? bilgi.Substring(GeciciNo.Length).Trim() : bilgi;
            if (!(p is TrafikPolice)) nudTeminat.Value = p.TeminatTutari;   // hesaplanan teminatı göster
        }

        /// <summary>Kaydedilince yazılacak prim (kural PoliceIslemleri'nde).</summary>
        private Prim KaydedilecekPrim(Police p)
        {
            return new Prim(policeIslemleri.KaydedilecekPrim(p));
        }

        private bool PrimAyniMi(Police p)
        {
            return KaydedilecekPrim(p) == new Prim(kayitli.KayitliPrim);
        }

        private void btnHesapla_Click(object sender, EventArgs e)
        {
            try
            {
                Police p = Denetle();
                if (p == null) PrimYaz("Hesaplanan prim", "-");
                else PrimiGoster(p);
            }
            catch (Exception ex)
            {
                PencereDuzeni.HatayiGoster(this, "Prim hesaplanamadı", ex, AlanBul);
            }
        }

        private void btnKaydet_Click(object sender, EventArgs e)
        {
            try
            {
                Police p = Denetle();
                if (p == null) return;
                if (!DegisikligiOnayla(p)) return;
                Prim prim = KaydedilecekPrim(p);

                if (policeId == 0) policeIslemleri.Ekle(p);
                else policeIslemleri.Guncelle(p);

                if (izleyici != null) izleyici.Temizle();
                Mesaj.Bilgi(this, p.PoliceNo + " kaydedildi. Prim: " + prim);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                PencereDuzeni.HatayiGoster(this, "Poliçe kaydedilemedi", ex, AlanBul);
            }
        }

        /// <summary>Tarih uyarısı ya da prim değişikliği varsa tek pencerede sorar; sorulacak bir şey yoksa true.</summary>
        private bool DegisikligiOnayla(Police p)
        {
            List<string> satirlar = new List<string>();
            bool tarihDegisti = kayitli == null || kayitli.BaslangicTarihi != p.BaslangicTarihi || kayitli.BitisTarihi != p.BitisTarihi;
            if (tarihDegisti) satirlar.AddRange(p.TarihUyarilari());
            if (kayitli != null && !PrimAyniMi(p))
                satirlar.Add("Prim " + new Prim(kayitli.KayitliPrim) + " → " + KaydedilecekPrim(p) + " olacak.");
            return satirlar.Count == 0 ||
                Mesaj.Onay(this, "Kaydetmeden önce kontrol edin", string.Join("\n", satirlar), "Kaydet");
        }

        private void btnVazgec_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }

    // ======================================================================================================
    //  Ekle/düzenle pencerelerinin ortak "kart düzeni" (onaylı maket: ZPencere). Poliçe, müşteri ve hasar
    //  pencereleri kullanır: üstte başlık + alt başlık + durum rozeti, ortada kaydırılabilir alanda beyaz
    //  kartlar, altta beyaz buton çubuğu (solda PDF, sağda Vazgeç/Kapat + birincil buton).
    // ======================================================================================================

    /// <summary>Kart düzeninin ölçüleri ve yardımcı metotları.</summary>
    internal static class PencereDuzeni
    {
        /// <summary>Pencere kenarı ile kartlar arasındaki boşluk.</summary>
        public const int Kenar = 22;
        /// <summary>Kartların üst ve alt boşluğu (içerik alanında).</summary>
        public const int UstBosluk = 16;
        public const int KartAraligi = 14;
        /// <summary>Kartın iç kenar boşluğu.</summary>
        public const int IcBosluk = 18;
        /// <summary>Etiket sütununun en küçük genişliği (makette 120 px).</summary>
        public const int EtiketGenisligi = 120;
        public const int SatirAraligi = 10;
        /// <summary>Yuvarlak çerçeveli iki giriş kutusunun çerçeveleri arasındaki boşluk.</summary>
        public const int KutuAraligi = 6;
        public const int ButonYuksekligi = 36;

        private static readonly Font KartBaslikYazisi = new Font("Segoe UI Semibold", 10.5F);

        /// <summary>Ortadaki kaydırılabilir kart alanı (zemin sayfa rengi; kart köşeleri bu renkle temizlenir).</summary>
        public static Panel IcerikAlani()
        {
            return new Panel
            {
                Dock = DockStyle.Fill, AutoScroll = true, BackColor = Tema.SayfaZemini, TabIndex = 0, Font = Tema.Yazi,
                AutoScrollMargin = new Size(0, UstBosluk)   // kaydırınca son kartın altında da boşluk kalsın
            };
        }

        /// <summary>1366x768 ekranda sığan en büyük içerik yüksekliği: 768 - 48 (görev çubuğu) - 29 (pencere başlığı ve kenarı) = 691, 5 px pay.</summary>
        public const int EnFazlaYukseklik = 686;

        private static int Boy(int icerikAlti, PencereBasligi ust, AltCubuk alt)
        {
            return Math.Min(ust.Alan.Height + alt.Alan.Height + icerikAlti + UstBosluk, EnFazlaYukseklik);
        }

        /// <summary>Kartlar gizlenip açılınca ya da başlık uzayınca pencere boyunu yeniler; pencere dikey ortasını korur.</summary>
        public static void BoyuAyarla(Form form, int icerikAlti, PencereBasligi ust, AltCubuk alt)
        {
            int fark = Boy(icerikAlti, ust, alt) - form.ClientSize.Height;
            if (fark == 0) return;
            form.ClientSize = new Size(form.ClientSize.Width, form.ClientSize.Height + fark);
            Rectangle ekran = Screen.FromControl(form).WorkingArea;
            form.Top = Math.Max(ekran.Top, Math.Min(form.Top - fark / 2, ekran.Bottom - form.Height));
        }

        /// <summary>Hata açıklaması kutunun altına sığsın diye satır aralarına eklenen boşluk.</summary>
        public const int HataPayi = 12;

        /// <summary>
        /// Karttaki her giriş kutusunun altına <paramref name="ek"/> piksel boşluk ekler (eksi değer geri alır).
        /// Düzenlenebilen kartlarda hata açıklaması kutunun altında görünür; kart da o kadar uzar.
        /// </summary>
        public static void AraliklariAc(KartPanel kart, int ek)
        {
            List<int> altlar = new List<int>();
            foreach (Control c in kart.Controls)
                if (KutuCercevesi.Kayitli(c)) altlar.Add(c.Top + c.Height / 2);
            altlar.Sort();
            Dictionary<Control, int> yeni = new Dictionary<Control, int>();
            foreach (Control c in kart.Controls)
            {
                // Kutunun ve yanındaki etiketin üstünde kalan kutu sayısı kadar kayar
                int ust = 0;
                foreach (int orta in altlar)
                    if (orta < c.Top - 2) ust++;
                yeni[c] = c.Top + ust * ek;
            }
            foreach (KeyValuePair<Control, int> k in yeni) k.Key.Top = k.Value;
            // Son kutunun altında bilgi yazısı yoksa kartın kendi alt boşluğu açıklamaya yeter
            int enAlt = 0;
            foreach (Control c in kart.Controls)
                enAlt = Math.Max(enAlt, KutuCercevesi.Kayitli(c)
                    ? Math.Max(c.Bottom + KutuCercevesi.PayY, c.Top + c.Height / 2 + KutuCercevesi.Yukseklik / 2) : c.Bottom);
            kart.Height = enAlt + IcBosluk;
        }

        /// <summary>Kaptaki bütün giriş kutularını salt okunur yapar.</summary>
        public static void Kilitle(Control kap)
        {
            foreach (Control c in kap.Controls)
                if (c is TextBox || c is ComboBox || c is NumericUpDown || c is DateTimePicker)
                    KutuCercevesi.Kilitle(c, true);
        }

        /// <summary>
        /// Nesneyi kurmayı dener ve bütün doğrulama hatalarını (parametre adı, mesaj) toplar. Sınıflar ilk hatada
        /// durduğu için bulunan alan "atla" kümesine eklenip yeniden denenir; kurallar formda tekrar yazılmaz.
        /// </summary>
        public static List<KeyValuePair<string, string>> HatalariTopla(Action<HashSet<string>> dene)
        {
            HashSet<string> atla = new HashSet<string>();
            List<KeyValuePair<string, string>> hatalar = new List<KeyValuePair<string, string>>();
            while (true)
            {
                try
                {
                    dene(atla);
                    return hatalar;
                }
                catch (ArgumentException ex)
                {
                    string ad = ex.ParamName ?? "";
                    if (atla.Contains(ad)) return hatalar;   // yerine örnek konamayan alan: arama burada biter
                    hatalar.Add(new KeyValuePair<string, string>(ad, HataMetni(ex)));
                    if (!atla.Add(ad) || ad.Length == 0) return hatalar;
                }
            }
        }

        /// <summary>Hataları ilgili kutularda gösterir; kutusu bulunamayanlar uyarı penceresinde yazılır.</summary>
        public static void HatalariGoster(Form form, List<KeyValuePair<string, string>> hatalar, Func<string, Control> alanBul)
        {
            List<string> alansiz = new List<string>();
            foreach (KeyValuePair<string, string> h in hatalar)   // art arda işaretlemede odak ilk hatalı kutuda kalır
            {
                Control alan = alanBul(h.Key);
                if (alan != null) KutuCercevesi.HataGoster(alan, h.Value);
                else alansiz.Add(h.Value);
            }
            if (alansiz.Count > 0) Mesaj.Uyari(form, "Bilgileri kontrol edin", string.Join("\n", alansiz));
        }

        /// <summary>Kayıt sırasında çıkan hata: alanı belliyse kutuda, iş kuralıysa uyarı, değilse hata penceresinde.</summary>
        public static void HatayiGoster(Form form, string baslik, Exception ex, Func<string, Control> alanBul)
        {
            ArgumentException arg = ex as ArgumentException;
            Control alan = arg == null || arg.ParamName == null ? null : alanBul(arg.ParamName);
            if (alan != null) KutuCercevesi.HataGoster(alan, HataMetni(ex));
            else if (arg != null || ex is InvalidOperationException || ex is UnauthorizedAccessException)
                Mesaj.Uyari(form, baslik, HataMetni(ex));
            else Mesaj.Hata(form, baslik, HataMetni(ex));
        }

        /// <summary>Kullanıcıya gösterilecek hata metni (.NET'in eklediği "Parametre adı" satırı atılır).</summary>
        public static string HataMetni(Exception ex)
        {
            if (ex is System.Data.SqlClient.SqlException)
                return "Veritabanına ulaşılamadı ya da işlem tamamlanamadı. Bağlantıyı kontrol edip yeniden deneyin.\n\nAyrıntı: " + ex.Message;
            return ex is ArgumentException ? ex.Message.Split('\r', '\n')[0] : ex.Message;
        }

        /// <summary>
        /// Başlığı, içerik alanını ve alt çubuğu forma yerleştirir; formdaki eski kontroller önceden kartlara
        /// taşınmış olmalıdır. Pencere boyu kartlara göre hesaplanır (en çok <see cref="EnFazlaYukseklik"/>; uzarsa
        /// içerik kayar). Doldurulan (Fill) alan en önde olmalı ki üst ve alt şeritlerden sonra kalan yeri alsın.
        /// </summary>
        /// <param name="icerikAlti">Kaydırılmamış hâlde en alttaki kartın alt kenarı.</param>
        public static void Kur(Form form, int genislik, int icerikAlti, PencereBasligi ust, Panel icerik, AltCubuk alt)
        {
            form.ClientSize = new Size(genislik, Boy(icerikAlti, ust, alt));
            form.Controls.Add(ust.Alan);
            form.Controls.Add(alt.Alan);
            form.Controls.Add(icerik);
            icerik.BringToFront();
        }

        /// <summary>
        /// Kartın başlığını (kartın Text'i) yazar, satırları alt alta dizer ve kartın boyunu ayarlar.
        /// <paramref name="ciftler"/> sırayla etiket + giriş kontrolüdür; etiketi null olan satır, giriş sütunu
        /// hizasında tam genişlikte bilgi yazısıdır. Giriş kontrolleri (etiket olmayanlar) karta
        /// <see cref="KartPanel.KutuEkle"/> ile kaydedilir: yuvarlak çerçeve giriş sütununu kaplar, kutu çerçevenin
        /// içinde <see cref="KartPanel.KutuPayX"/>/<see cref="KartPanel.KutuPayY"/> kadar içeride durur.
        /// Tema.Uygula'dan sonra çağrılmalıdır (tema yazı kutusunun köşeli kenarlığını geri koyar).
        /// Dönen değer, son satırdan sonraki boş satırın üst kenarıdır (elle eklenecek satırlar için); oraya
        /// çerçeveli kutu konacaksa kutunun üstü buna <see cref="KartPanel.KutuPayY"/> eklenerek verilmelidir.
        /// </summary>
        public static int KartDoldur(KartPanel kart, int genislik, params Control[] ciftler)
        {
            kart.Font = Tema.Yazi;   // kart henüz forma bağlı değilken de ölçüler doğru yazıyla alınsın
            kart.Width = genislik;   // önce genişlik: çocuklar sonra yerleşir, çapa kayması olmaz

            Size baslikBoyu = TextRenderer.MeasureText(kart.Text, KartBaslikYazisi);
            Label baslik = new Label
            {
                Text = kart.Text, AutoSize = false, Font = KartBaslikYazisi, ForeColor = Tema.KoyuAna, BackColor = Tema.Yuzey,
                Bounds = new Rectangle(IcBosluk, IcBosluk - 2, genislik - 2 * IcBosluk, baslikBoyu.Height)
            };
            kart.Controls.Add(baslik);

            // Etiket sütunu: en az 120 px, daha uzun etiket varsa ona göre genişler (yazı kesilmesin).
            int etiketGen = EtiketGenisligi;
            for (int i = 0; i < ciftler.Length; i += 2)
                if (ciftler[i] != null)
                    etiketGen = Math.Max(etiketGen, TextRenderer.MeasureText(ciftler[i].Text, ciftler[i].Font).Width + 4);

            int girisX = IcBosluk + etiketGen + 10;
            int girisGen = genislik - girisX - IcBosluk;
            int y = baslik.Bottom + 10;

            for (int i = 0; i + 1 < ciftler.Length; i += 2)
            {
                Control etiket = ciftler[i];
                Control giris = ciftler[i + 1];
                if (giris.Parent != kart) kart.Controls.Add(giris);
                giris.Anchor = AnchorStyles.Top | AnchorStyles.Left;

                if (giris is Label)
                {
                    // Bilgi yazısı: sarılarak tam genişlikte, boyu yazıya göre (tasarımdaki boydan kısa değil)
                    Label l = (Label)giris;
                    l.AutoSize = false;
                    l.ForeColor = Tema.IkincilMetin;   // renkli bilgi yazılarının rengini kod sonradan verir
                    int boy = TextRenderer.MeasureText(l.Text, l.Font, new Size(girisGen, 0), TextFormatFlags.WordBreak).Height;
                    l.SetBounds(girisX, y, girisGen, Math.Max(Math.Max(boy, 18), l.Height));
                }
                else
                {
                    // Yuvarlak çerçeveyi kart çizer. Önce kaydedilir: kenarlık kalkınca tek satırlı yazı ve sayı
                    // kutuları kısalır, boy ancak bundan sonra doğru okunur. Çerçeve eski giriş sütununu kaplar,
                    // kutu çerçevenin içinde KutuPayX/KutuPayY kadar içeride durur.
                    kart.KutuEkle(giris);
                    giris.SetBounds(girisX + KartPanel.KutuPayX, y + KartPanel.KutuPayY,
                        girisGen - 2 * KartPanel.KutuPayX, giris.Height);
                        // Tek satırlı kutu, sabit yükseklikteki çerçevenin dikey ortasına
                        if (giris.Height + 2 * KartPanel.KutuPayY < KartPanel.KutuYuksekligi)
                            giris.Top = y + (KartPanel.KutuYuksekligi - giris.Height) / 2;
                }

                bool cerceveli = !(giris is Label);
                int satirBoyu = cerceveli ? Math.Max(giris.Height + 2 * KartPanel.KutuPayY, KartPanel.KutuYuksekligi) : Math.Max(giris.Height, 20);

                if (etiket != null)
                {
                    if (etiket.Parent != kart) kart.Controls.Add(etiket);
                    Label le = etiket as Label;
                    if (le != null) { le.AutoSize = false; le.AutoEllipsis = true; le.ForeColor = Tema.IkincilMetin; }
                    etiket.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                    int eb = 18;
                    // Çok satırlı kutuda etiket ilk satır hizasında, tek satırlıda çerçeveye göre dikey ortada
                    TextBox tb = giris as TextBox;
                    bool cokSatir = (tb != null && tb.Multiline) || giris is ListBox;
                    int ey = cokSatir ? y + KartPanel.KutuPayY - 1 : y + (satirBoyu - eb) / 2;
                    etiket.SetBounds(IcBosluk, ey, etiketGen, eb);
                }

                y += satirBoyu + (cerceveli ? KutuAraligi : SatirAraligi);
            }

            // Son satırın ardındaki aralık düşülür; çerçevenin alt payı satır boyunun içindedir.
            int sonAralik = ciftler.Length >= 2 && !(ciftler[ciftler.Length - 1] is Label) ? KutuAraligi : SatirAraligi;
            kart.Height = y - sonAralik + IcBosluk;
            return y;
        }

        /// <summary>Durum kodunu ekranda görünen yazıya ve rozet renklerine çevirir (Aktif yeşil, Beklemede turuncu, İptal kırmızı…).</summary>
        public static void DurumRenkleri(string durum, out string yazi, out Color renk, out Color zemin)
        {
            switch (durum)
            {
                case "Aktif":
                    yazi = "Aktif"; renk = Tema.Basari; zemin = Tema.BasariZemini; break;
                case "Onaylandi":
                    yazi = "Onaylandı"; renk = Tema.Basari; zemin = Tema.BasariZemini; break;
                case "Beklemede":
                    yazi = "Beklemede"; renk = Tema.Uyari; zemin = Tema.UyariZemini; break;
                case "Iptal":
                    yazi = "İptal"; renk = Tema.Hata; zemin = Tema.HataZemini; break;
                case "Reddedildi":
                    yazi = "Reddedildi"; renk = Tema.Hata; zemin = Tema.HataZemini; break;
                case "SuresiDoldu":
                    yazi = "Süresi doldu"; renk = Tema.Hata; zemin = Tema.HataZemini; break;
                default:
                    yazi = durum ?? ""; renk = Tema.IkincilMetin; zemin = Tema.SatirZemini; break;
            }
        }

        /// <summary>Butonu ikincil (beyaz, gri çerçeve) görünüme çevirir; tema stili buton adından seçtiği için ad değişir.</summary>
        public static void IkincilYap(Button b, string yeniAd, char ikon)
        {
            b.Name = yeniAd;
            Tema.ButonBoya(b);
            Tema.ButonaIkonKoy(b, ikon);
        }
    }

    /// <summary>Pencerenin üst başlık şeridi: büyük başlık, gri alt başlık, sağda durum rozeti (yeni kayıtta yok).</summary>
    internal sealed class PencereBasligi
    {
        private const int BaslikBoyu = 70;
        public readonly Panel Alan;
        private readonly Label lblBaslik, lblAltBaslik;
        private Label lblNeden;   // salt okunur pencerede neden satırı
        private readonly Rozet rozet;
        private bool rozetVar;

        public PencereBasligi()
        {
            Alan = new Panel { Dock = DockStyle.Top, Height = BaslikBoyu, Font = Tema.Yazi, BackColor = Tema.SayfaZemini, TabIndex = 2 };
            lblBaslik = new Label
            {
                AutoSize = false, AutoEllipsis = true, Font = Tema.Baslik, ForeColor = Tema.Metin,
                BackColor = Tema.SayfaZemini, Location = new Point(PencereDuzeni.Kenar, 14), Size = new Size(300, 28)
            };
            lblAltBaslik = new Label
            {
                AutoSize = false, AutoEllipsis = true, ForeColor = Tema.IkincilMetin,
                BackColor = Tema.SayfaZemini, Location = new Point(PencereDuzeni.Kenar, 44), Size = new Size(300, 18)
            };
            rozet = new Rozet("-", Tema.SatirZemini, Tema.IkincilMetin) { Visible = false };
            Alan.Controls.Add(lblBaslik);
            Alan.Controls.Add(lblAltBaslik);
            Alan.Controls.Add(rozet);
            Alan.Resize += (s, e) => Yerlestir();
        }

        /// <summary>Başlığı yazar; <paramref name="durum"/> null ise rozet gizlenir (yeni kayıt).</summary>
        public void Ayarla(string baslik, string altBaslik, string durum)
        {
            lblBaslik.Text = baslik;
            lblAltBaslik.Text = altBaslik ?? "";
            rozetVar = durum != null;
            if (rozetVar)
            {
                string yazi; Color renk, zemin;
                PencereDuzeni.DurumRenkleri(durum, out yazi, out renk, out zemin);
                rozet.Ayarla(yazi, zemin, renk);
            }
            rozet.Visible = rozetVar;
            Yerlestir();
        }

        /// <summary>Başlığın altına tek satırlık açıklama şeridi ekler (pencere neden salt okunur); başlık alanı uzar.</summary>
        public void NedenYaz(string metin)
        {
            if (lblNeden == null)
            {
                lblNeden = new Label
                {
                    AutoSize = false, AutoEllipsis = true, ForeColor = Tema.Uyari, BackColor = Tema.UyariZemini,
                    TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 10, 0),
                    Bounds = new Rectangle(PencereDuzeni.Kenar, BaslikBoyu, 300, 28)
                };
                Alan.Controls.Add(lblNeden);
                Alan.Height = BaslikBoyu + 28;
            }
            lblNeden.Text = metin;
            Yerlestir();
        }

        /// <summary>Rozet sağa yaslanır; yazılar rozete kadar uzanır (uzunsa "…" ile kısalır, üst üste binmez).</summary>
        private void Yerlestir()
        {
            int sag = Alan.ClientSize.Width - PencereDuzeni.Kenar;
            if (lblNeden != null) lblNeden.Width = Math.Max(50, sag - PencereDuzeni.Kenar);
            if (rozetVar)
            {
                rozet.Location = new Point(sag - rozet.Width, (BaslikBoyu - rozet.Height) / 2);
                sag = rozet.Left - 12;
            }
            int gen = Math.Max(50, sag - PencereDuzeni.Kenar);
            lblBaslik.Width = gen;
            lblAltBaslik.Width = gen;
        }
    }

    /// <summary>
    /// Pencerenin alt buton çubuğu: beyaz zemin, üstte ince çizgi. Sağdaki akış sağdan sola dizer (ilk eklenen en
    /// sağda), soldaki akış soldan sağa. Gizli (Visible = false) kontroller yer kaplamaz, üst üste binme olmaz.
    /// </summary>
    internal sealed class AltCubuk
    {
        public readonly Panel Alan;
        public readonly FlowLayoutPanel Sol, Sag;

        public AltCubuk()
        {
            Alan = new Panel { Dock = DockStyle.Bottom, Height = 65, Font = Tema.Yazi, BackColor = Tema.Yuzey, Padding = new Padding(0, 1, 0, 0), TabIndex = 1 };
            Alan.Paint += (s, e) =>
            {
                using (Pen p = new Pen(Tema.Kenarlik)) e.Graphics.DrawLine(p, 0, 0, Alan.Width, 0);
            };
            Sag = new FlowLayoutPanel
            {
                Dock = DockStyle.Right, FlowDirection = FlowDirection.RightToLeft, WrapContents = false,
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Tema.Yuzey,
                Padding = new Padding(0, 13, PencereDuzeni.Kenar, 0), TabIndex = 1
            };
            Sol = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false,
                BackColor = Tema.Yuzey, Padding = new Padding(PencereDuzeni.Kenar, 13, 0, 0), TabIndex = 0
            };
            Alan.Controls.Add(Sag);
            Alan.Controls.Add(Sol);
            Sol.BringToFront();
        }

        /// <summary>Butonları sağa ekler; ilk verilen en sağda durur (birincil buton önce verilir).</summary>
        public void SagaEkle(params Button[] butonlar)
        {
            foreach (Button b in butonlar)
            {
                Hazirla(b, 110);
                b.Margin = new Padding(10, 0, 0, 0);
                // WinForms, düğme başka bir alana taşınınca formun Enter/Esc düğmesi bağını siler; taşımadan sonra geri verilir
                Form form = b.FindForm();
                bool enter = form != null && form.AcceptButton == b, esc = form != null && form.CancelButton == b;
                Sag.Controls.Add(b);
                if (enter) form.AcceptButton = b;
                if (esc) form.CancelButton = b;
            }
        }

        /// <summary>Kontrolü sola ekler (PDF butonu, durum yazısı).</summary>
        public void SolaEkle(Control c)
        {
            if (c is Button)
            {
                Hazirla((Button)c, c.Width);
                c.Margin = new Padding(0, 0, 12, 0);
            }
            else
            {
                Label l = c as Label;
                if (l != null) { l.AutoSize = true; l.BackColor = Tema.Yuzey; }
                int boy = l != null ? l.PreferredHeight : c.Height;
                c.Margin = new Padding(0, Math.Max(0, (PencereDuzeni.ButonYuksekligi - boy) / 2), 12, 0);
            }
            Sol.Controls.Add(c);
        }

        private static void Hazirla(Button b, int enAzGenislik)
        {
            b.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            int gen = Math.Max(enAzGenislik, TextRenderer.MeasureText(b.Text, b.Font).Width + (b.Image != null ? 16 + 6 : 0) + 32);
            b.Size = new Size(gen, PencereDuzeni.ButonYuksekligi);
        }
    }

    /// <summary>Aranabilir açılır listenin bir satırı.</summary>
    internal sealed class SecimOgesi
    {
        public readonly int Id;
        public readonly string Yazi;      // listede görünen (TC maskeli)
        public readonly string Aranan;    // Türkçe harfleri sadeleştirilmiş yazı

        public SecimOgesi(int id, string yazi)
        {
            Id = id;
            Yazi = yazi;
            Aranan = AramaliSecim.Sade(yazi);
        }

        public override string ToString() { return Yazi; }
    }

    /// <summary>
    /// Açılır listeyi "Seçin…" ile boş başlayan, yazdıkça süzülen seçim kutusuna çevirir. Her sözcük yazının herhangi
    /// bir yerinde aranır; TC'nin tamamı yazılırsa o kişi bulunur. Yazı değişince seçim kalkar: listeden seçilmeden
    /// <see cref="SeciliId"/> null kalır.
    /// </summary>
    internal sealed class AramaliSecim
    {
        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr pencere, int mesaj, IntPtr w, string l);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr ust, IntPtr sonraki, string sinif, string baslik);

        private readonly ComboBox kutu;
        private readonly string ipucu;
        private List<SecimOgesi> tumu = new List<SecimOgesi>();
        private bool mesgul;      // liste kodla değişirken olaylar yok sayılır
        private int? sonBildirilen;

        /// <summary>TC'nin tamamı yazılınca uyan kayıt numaralarını veritabanından getirir (listede TC maskeli durur).</summary>
        public Func<string, ICollection<int>> TcAra;
        private string sonTc;
        private ICollection<int> sonTcSonucu;

        /// <summary>Seçilen kayıt değişince (seçim kalkınca da) çalışır.</summary>
        public event EventHandler Degisti;

        public AramaliSecim(ComboBox kutu, string ipucu)
        {
            this.kutu = kutu;
            this.ipucu = ipucu;
            kutu.DropDownStyle = ComboBoxStyle.DropDown;
            kutu.AutoCompleteMode = AutoCompleteMode.None;
            kutu.MaxDropDownItems = 12;
            kutu.TextUpdate += (s, e) => Suz();
            kutu.SelectedIndexChanged += (s, e) => { if (!mesgul) Bildir(); };
            kutu.DropDownClosed += (s, e) => { if (kutu.IsHandleCreated) kutu.BeginInvoke(new Action(TumListeyeDon)); };
            kutu.KeyDown += TusBasildi;
            kutu.Leave += (s, e) => TcIleSec();
            kutu.HandleCreated += (s, e) => IpucuYaz();
            if (kutu.IsHandleCreated) IpucuYaz();
        }

        /// <summary>Boş kutudaki soluk "Seçin…" yazısı; odak kutudayken de görünür (wParam = 1).</summary>
        private void IpucuYaz()
        {
            IntPtr yaziAlani = FindWindowEx(kutu.Handle, IntPtr.Zero, "Edit", null);
            if (yaziAlani != IntPtr.Zero) SendMessage(yaziAlani, EM_SETCUEBANNER, new IntPtr(1), ipucu);
        }

        public int? SeciliId
        {
            get { SecimOgesi o = kutu.SelectedItem as SecimOgesi; return o == null ? (int?)null : o.Id; }
        }

        /// <summary>Seçilen satırın adı (parantezdeki TC olmadan).</summary>
        public string SeciliAd
        {
            get
            {
                SecimOgesi o = kutu.SelectedItem as SecimOgesi;
                if (o == null) return "";
                int parantez = o.Yazi.LastIndexOf(" (", StringComparison.Ordinal);
                return parantez > 0 ? o.Yazi.Substring(0, parantez) : o.Yazi;
            }
        }

        public int Adet { get { return tumu.Count; } }

        /// <summary>Listeyi doldurur ("Gosterim" sütunu görünür) ve seçimi boşaltır.</summary>
        public void Doldur(DataTable t, string kimlikSutunu)
        {
            tumu = new List<SecimOgesi>();
            foreach (DataRow r in t.Rows)
            {
                string yazi = r["Gosterim"].ToString();
                tumu.Add(new SecimOgesi(Convert.ToInt32(r[kimlikSutunu]), yazi));
            }
            Yaz(tumu, null);
            Bildir();
        }

        /// <summary>Kaydı kodla seçer; listede yoksa seçim boş kalır.</summary>
        public void Sec(int id)
        {
            Yaz(tumu, tumu.Find(o => o.Id == id));
            Bildir();
        }

        /// <summary>Kutuda yalnız verilen kaydı gösterir (kayıtlı hasarın poliçesi gibi değişmeyecek seçim).</summary>
        public void TekKayit(int id, string yazi)
        {
            tumu = new List<SecimOgesi> { new SecimOgesi(id, yazi) };
            Sec(id);
        }

        /// <summary>Yazıyı aramaya uygun yapar: küçük harf, ı→i, ş→s, ğ→g, ç→c, ö→o, ü→u.</summary>
        internal static string Sade(string s)
        {
            char[] h = (s ?? "").ToLower(new CultureInfo("tr-TR")).ToCharArray();
            const string kaynak = "ışğçöüâîû", hedef = "isgcouaiu";
            for (int i = 0; i < h.Length; i++)
            {
                int k = kaynak.IndexOf(h[i]);
                if (k >= 0) h[i] = hedef[k];
            }
            return new string(h);
        }

        /// <summary>Yazılana uyan kayıtlar: her sözcük yazının içinde geçmelidir.</summary>
        internal static List<SecimOgesi> Bul(List<SecimOgesi> liste, string aranan)
        {
            string a = (aranan ?? "").Trim();
            string[] sozcukler = Sade(a).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return liste.FindAll(o => Array.TrueForAll(sozcukler, s => o.Aranan.Contains(s)));
        }

        /// <summary>11 haneli sayı TC'dir: birebir aranır. Diğer yazılar listenin içinde aranır.</summary>
        private List<SecimOgesi> Uyanlar(string aranan)
        {
            string a = (aranan ?? "").Trim();
            if (TcAra == null || !Regex.IsMatch(a, @"^\d{11}$")) return Bul(tumu, a);
            if (sonTc != a)
            {
                try { sonTcSonucu = TcAra(a); }
                catch (Exception ex)
                {
                    Mesaj.Hata(kutu.FindForm(), "TC ile arama yapılamadı", PencereDuzeni.HataMetni(ex));
                    return new List<SecimOgesi>();
                }
                sonTc = a;
            }
            return tumu.FindAll(o => sonTcSonucu.Contains(o.Id));
        }

        private void Suz()
        {
            if (mesgul) return;
            string yazi = kutu.Text;
            int imlec = kutu.SelectionStart;
            List<SecimOgesi> uyan = Uyanlar(yazi);
            mesgul = true;
            try
            {
                if (!Ayni(uyan))
                {
                    if (kutu.DroppedDown) kutu.DroppedDown = false;   // açık listenin boyu öğe sayısına göre yenilensin
                    kutu.BeginUpdate();
                    kutu.Items.Clear();
                    kutu.Items.AddRange(uyan.ToArray());
                    BoyAyarla(uyan.Count);
                    kutu.EndUpdate();
                }
                if (uyan.Count > 0 && !kutu.DroppedDown)
                {
                    kutu.DroppedDown = true;
                    Cursor.Current = Cursors.Default;   // liste açılınca Windows imleci gizliyor
                }
                if (kutu.SelectedIndex >= 0) kutu.SelectedIndex = -1;
                if (kutu.Text != yazi) kutu.Text = yazi;
                kutu.Select(imlec, 0);
            }
            finally { mesgul = false; }
            Bildir();
        }

        /// <summary>Açılan liste en çok 9 satır; satır boyu temadaki gibi 28 px.</summary>
        private void BoyAyarla(int adet)
        {
            kutu.DropDownHeight = Math.Max(1, Math.Min(adet, 9)) * 28 + 2;
        }

        private bool Ayni(List<SecimOgesi> l)
        {
            if (l.Count != kutu.Items.Count) return false;
            for (int i = 0; i < l.Count; i++)
                if (!ReferenceEquals(l[i], kutu.Items[i])) return false;
            return true;
        }

        private void Yaz(List<SecimOgesi> liste, SecimOgesi secilecek)
        {
            mesgul = true;
            try
            {
                kutu.BeginUpdate();
                kutu.Items.Clear();
                kutu.Items.AddRange(liste.ToArray());
                BoyAyarla(liste.Count);
                kutu.EndUpdate();
                kutu.SelectedItem = secilecek;
                if (secilecek == null) kutu.Text = "";
            }
            finally { mesgul = false; }
        }

        /// <summary>Seçimden sonra süzülmüş liste tamamına döner; ok ile açılınca bütün kayıtlar görünür.</summary>
        private void TumListeyeDon()
        {
            SecimOgesi secili = kutu.SelectedItem as SecimOgesi;
            if (kutu.IsDisposed || kutu.DroppedDown || secili == null || kutu.Items.Count == tumu.Count) return;
            Yaz(tumu, secili);
        }

        private void TusBasildi(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter || !kutu.DroppedDown || kutu.SelectedIndex >= 0 || kutu.Items.Count != 1) return;
            kutu.SelectedIndex = 0;   // tek sonuç kaldıysa Enter onu seçer
            kutu.DroppedDown = false;
            e.Handled = e.SuppressKeyPress = true;
        }

        /// <summary>TC'nin tamamı yazılıp kutudan çıkıldıysa kişi bellidir, seçilir.</summary>
        private void TcIleSec()
        {
            string a = kutu.Text.Trim();
            if (SeciliId != null || TcAra == null || !Regex.IsMatch(a, @"^\d{11}$")) return;
            List<SecimOgesi> uyan = Uyanlar(a);
            if (uyan.Count == 1) Sec(uyan[0].Id);
        }

        private void Bildir()
        {
            int? id = SeciliId;
            if (id == sonBildirilen) return;
            sonBildirilen = id;
            if (Degisti != null) Degisti(this, EventArgs.Empty);
        }
    }
}
