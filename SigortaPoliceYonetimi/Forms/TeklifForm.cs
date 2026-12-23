using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Prim teklifi hesaplama (kaydedilmez). Türe göre KaskoPolice, TrafikPolice ya da KonutPolice nesnesi kurulur;
    /// prim, nesnenin gerçek türüne göre çok şekilli PrimHesapla() ile bulunur.
    /// </summary>
    public class TeklifForm : Form
    {
        // Prime etkisi olmayan ama kurucuların istediği bilgiler; nesne hiçbir yere yazılmaz
        private const string GeciciNo = "(teklif)", GeciciPlaka = "34 ABC 123", GeciciAdres = "-";
        private const int GeciciMusteri = 1;
        private static readonly Font PrimYazisi = new Font("Segoe UI Semibold", 18F);

        private readonly ComboBox cmbTur = Liste("cmbTur", "Kasko", "Trafik", "Konut");
        private readonly TextBox txtMarkaModel = new TextBox { Name = "txtMarkaModel", MaxLength = 60 };
        private readonly NumericUpDown nudModelYili = Sayi("nudModelYili", 1980, DateTime.Today.Year + 1, DateTime.Today.Year - 3);
        private readonly NumericUpDown nudAracDegeri = Sayi("nudAracDegeri", 0, 100000000, 0);
        private readonly NumericUpDown nudHasarsizlik = Sayi("nudHasarsizlik", 0, 30, 0);
        private readonly ComboBox cmbAracTuru = Liste("cmbAracTuru", Tarife.Secenekler("Trafik", "Tavan.").ToArray());
        private readonly ComboBox cmbIl = Liste("cmbIl", Tarife.Secenekler("Trafik", "Il.").ToArray());
        private readonly NumericUpDown nudBasamak = Sayi("nudBasamak", 0, 8, TrafikPolice.BaslangicBasamagi);
        private readonly NumericUpDown nudMetrekare = Sayi("nudMetrekare", 10, 10000, 100);
        private readonly ComboBox cmbYapiTarzi = Liste("cmbYapiTarzi", Tarife.Secenekler("Konut", "BirimBedel.").ToArray());
        private readonly NumericUpDown nudDeprem = Sayi("nudDeprem", 1, 7, 3);
        private readonly NumericUpDown nudYapimYili = Sayi("nudYapimYili", DateTime.Today.Year - 200, DateTime.Today.Year, DateTime.Today.Year - 10);
        private readonly Button btnHesapla = new Button { Name = "btnHesapla", Text = "Primi hesapla", Width = 150, TabIndex = 0 };
        private readonly Button btnKapat = new Button { Name = "btnKapat", Text = "Kapat", TabIndex = 1, DialogResult = DialogResult.Cancel };

        private readonly KartPanel kartTur = new KartPanel { Text = "Sigorta türü", TabIndex = 0 };
        private readonly KartPanel kartSonuc = new KartPanel { TabIndex = 2 };
        private readonly Dictionary<string, KartPanel> bilgiKartlari = new Dictionary<string, KartPanel>();
        private readonly Label lblPrim = Yazi("");
        private readonly Label lblAyrinti = Yazi("");
        private Panel icerik;

        public TeklifForm() : this(null) { }

        /// <summary>Türü seçili açar (ana sayfadaki tür kartları).</summary>
        public TeklifForm(string tur)
        {
            Text = "Teklif al";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            nudAracDegeri.ThousandsSeparator = true;
            nudAracDegeri.Increment = 10000;
            cmbIl.SelectedItem = TrafikPolice.VarsayilanIl;
            cmbYapiTarzi.SelectedItem = KonutPolice.VarsayilanYapiTarzi;

            Control[] girisler = { txtMarkaModel, nudModelYili, nudAracDegeri, nudHasarsizlik, cmbAracTuru, cmbIl, nudBasamak,
                nudMetrekare, cmbYapiTarzi, nudDeprem, nudYapimYili };
            Controls.AddRange(new Control[] { cmbTur, btnHesapla, btnKapat });
            Controls.AddRange(girisler);   // temadan önce: koyu modda da doğru boyansınlar
            AcceptButton = btnHesapla;
            CancelButton = btnKapat;
            Tema.Uygula(this);
            KartDuzeni();

            cmbTur.SelectedIndexChanged += (s, e) => TuruGoster();
            foreach (Control c in girisler)   // eski sonuç yeni bilgilerin primi sanılmasın
            {
                if (c is ComboBox) ((ComboBox)c).SelectedIndexChanged += (s, e) => SonucuTemizle();
                else c.TextChanged += (s, e) => SonucuTemizle();
                if (c is NumericUpDown) ((NumericUpDown)c).ValueChanged += (s, e) => SonucuTemizle();
            }
            btnHesapla.Click += (s, e) => Hesapla();
            cmbTur.SelectedItem = tur != null && cmbTur.Items.Contains(tur) ? tur : "Kasko";
        }

        // ---------------- Yerleşim ----------------

        private void KartDuzeni()
        {
            SuspendLayout();
            PencereBasligi baslik = new PencereBasligi();
            AltCubuk altCubuk = new AltCubuk();
            icerik = PencereDuzeni.IcerikAlani();
            const int pencereGenisligi = 560;
            int genislik = pencereGenisligi - 2 * PencereDuzeni.Kenar, ic = PencereDuzeni.IcBosluk;

            PencereDuzeni.KartDoldur(kartTur, genislik, Yazi("Tür *"), cmbTur);
            BilgiKarti("Kasko", "Araç bilgileri", genislik, Yazi("Marka / model *"), txtMarkaModel, Yazi("Model yılı *"), nudModelYili,
                Yazi("Araç değeri (TL) *"), nudAracDegeri, Yazi("Hasarsızlık (yıl)"), nudHasarsizlik);
            BilgiKarti("Trafik", "Araç bilgileri", genislik, Yazi("Araç türü *"), cmbAracTuru, Yazi("İl *"), cmbIl,
                Yazi("Basamak (0-8)"), nudBasamak, null, Yazi("İlk kez sigortalanan araç 4. basamaktan başlar."));
            BilgiKarti("Konut", "Konut bilgileri", genislik, Yazi("Brüt alan (m²) *"), nudMetrekare, Yazi("Yapı tarzı *"), cmbYapiTarzi,
                Yazi("Risk grubu (1 en riskli)"), nudDeprem, Yazi("Yapım yılı *"), nudYapimYili);

            kartSonuc.Font = Tema.Yazi;
            kartSonuc.Width = genislik;
            lblPrim.AutoSize = lblAyrinti.AutoSize = false;
            lblPrim.SetBounds(ic, 14, genislik - 2 * ic, 36);
            lblAyrinti.SetBounds(ic, 52, genislik - 2 * ic, 20);
            lblAyrinti.ForeColor = Tema.IkincilMetin;
            Label lblNot = Yazi("Bu bir ön tekliftir, poliçe değildir. Poliçe için acentenize başvurun.");
            lblNot.ForeColor = Tema.Uyari;
            lblNot.SetBounds(ic, 76, genislik - 2 * ic, 20);
            kartSonuc.Controls.AddRange(new Control[] { lblPrim, lblAyrinti, lblNot });
            kartSonuc.Height = 110;

            icerik.Controls.Add(kartTur);
            icerik.Controls.Add(kartSonuc);
            altCubuk.SagaEkle(btnHesapla, btnKapat);

            int enUzun = 0;   // tür değişince pencere boyu oynamasın
            foreach (KartPanel k in bilgiKartlari.Values) enUzun = Math.Max(enUzun, k.Height);
            PencereDuzeni.Kur(this, pencereGenisligi, PencereDuzeni.UstBosluk + kartTur.Height + enUzun + kartSonuc.Height + 2 * PencereDuzeni.KartAraligi,
                baslik, icerik, altCubuk);
            baslik.Ayarla("Teklif al", "Bilgileri girin, yıllık primi hemen görün. Hiçbir bilgi kaydedilmez.", null);
            ResumeLayout(true);

            // İçerik alanında olmayan tür kartları pencereyle birlikte temizlenmez; elle bırakılır
            Disposed += (s, e) => { foreach (KartPanel k in bilgiKartlari.Values) if (k.Parent == null) k.Dispose(); };
        }

        private void BilgiKarti(string tur, string baslik, int genislik, params Control[] ciftler)
        {
            KartPanel k = new KartPanel { Text = baslik, TabIndex = 1 };
            PencereDuzeni.KartDoldur(k, genislik, ciftler);
            PencereDuzeni.AraliklariAc(k, PencereDuzeni.HataPayi);
            int sira = 0;
            foreach (Control c in ciftler) if (c != null) c.TabIndex = sira++;
            bilgiKartlari.Add(tur, k);
        }

        /// <summary>Seçilen türün bilgi kartını koyar, diğerlerini çıkarır.</summary>
        private void TuruGoster()
        {
            string tur = cmbTur.SelectedItem as string;
            int x = PencereDuzeni.Kenar + icerik.AutoScrollPosition.X, y = PencereDuzeni.UstBosluk + icerik.AutoScrollPosition.Y;
            kartTur.Location = new Point(x, y);
            y = kartTur.Bottom + PencereDuzeni.KartAraligi;
            foreach (KeyValuePair<string, KartPanel> k in bilgiKartlari)
            {
                if (k.Key != tur) { icerik.Controls.Remove(k.Value); continue; }
                icerik.Controls.Add(k.Value);
                k.Value.Location = new Point(x, y);
                y = k.Value.Bottom + PencereDuzeni.KartAraligi;
            }
            kartSonuc.Location = new Point(x, y);
            SonucuTemizle();
        }

        private static Label Yazi(string metin) { return new Label { Text = metin, Font = Tema.Yazi, BackColor = Tema.Yuzey, UseMnemonic = false }; }

        private static NumericUpDown Sayi(string ad, int enAz, int enCok, int deger)
        {
            return new NumericUpDown { Name = ad, Minimum = enAz, Maximum = enCok, Value = deger };
        }

        private static ComboBox Liste(string ad, params string[] secenekler)
        {
            ComboBox c = new ComboBox { Name = ad, DropDownStyle = ComboBoxStyle.DropDownList };
            c.Items.AddRange(secenekler);
            return c;
        }

        // ---------------- Hesap ----------------

        private void SonucuTemizle()
        {
            lblPrim.Font = Tema.KalinYazi;
            lblPrim.ForeColor = Tema.IkincilMetin;
            lblPrim.Text = "Yıllık primi görmek için “Primi hesapla” düğmesine basın.";
            lblAyrinti.Text = "";
        }

        /// <summary>Seçilen türün nesnesi; doğrulama sınıfların kurucularındadır.</summary>
        private Police NesneOlustur(HashSet<string> atla)
        {
            DateTime bas = DateTime.Today, bit = bas.AddYears(1);
            switch (cmbTur.SelectedItem as string)
            {
                case "Kasko":
                    return new KaskoPolice(GeciciNo, GeciciMusteri, bas, bit, GeciciPlaka, atla.Contains("markaModel") ? "-" : txtMarkaModel.Text,
                        (int)nudModelYili.Value, atla.Contains("aracDegeri") ? 1m : nudAracDegeri.Value, (int)nudHasarsizlik.Value);
                case "Trafik":
                    if (cmbAracTuru.SelectedIndex < 0 && !atla.Contains("aracTuru")) throw new ArgumentException("Araç türünü seçin.", "aracTuru");
                    return new TrafikPolice(GeciciNo, GeciciMusteri, bas, bit, GeciciPlaka,
                        atla.Contains("aracTuru") ? (string)cmbAracTuru.Items[0] : cmbAracTuru.Text, TrafikPolice.VarsayilanTeminat,
                        cmbIl.SelectedItem as string, (int)nudBasamak.Value);
                default:
                    return new KonutPolice(GeciciNo, GeciciMusteri, bas, bit, GeciciAdres, (int)nudMetrekare.Value, (int)nudDeprem.Value,
                        DateTime.Today.Year - (int)nudYapimYili.Value, cmbYapiTarzi.SelectedItem as string);
            }
        }

        private Control AlanBul(string parametre)
        {
            switch (parametre)
            {
                case "markaModel": return txtMarkaModel;
                case "modelYili": return nudModelYili;
                case "aracDegeri": return nudAracDegeri;
                case "hasarsizlikYili": return nudHasarsizlik;
                case "aracTuru": return cmbAracTuru;
                case "il": return cmbIl;
                case "basamak": return nudBasamak;
                case "metrekare": return nudMetrekare;
                case "yapiTarzi": return cmbYapiTarzi;
                case "depremBolgesi": return nudDeprem;
                case "binaYasi": return nudYapimYili;
                default: return null;
            }
        }

        /// <summary>Aynı çağrı, türüne göre farklı hesap (çok şekillilik).</summary>
        private void Hesapla()
        {
            KutuCercevesi.HatalariTemizle(this);
            try
            {
                Police p = null;
                List<KeyValuePair<string, string>> hatalar = PencereDuzeni.HatalariTopla(atla => p = NesneOlustur(atla));
                if (hatalar.Count > 0)
                {
                    SonucuTemizle();
                    PencereDuzeni.HatalariGoster(this, hatalar, AlanBul);
                    return;
                }
                Prim prim = p.PrimHesapla();
                lblPrim.Font = PrimYazisi;
                lblPrim.ForeColor = Tema.KoyuAna;
                lblPrim.Text = prim.ToString();
                lblAyrinti.Text = "Yıllık " + p.Tur.ToLower(ListeBicimi.Tr) + " primi · Teminat: " + p.Teminat;
            }
            catch (Exception ex)
            {
                PencereDuzeni.HatayiGoster(this, "Prim hesaplanamadı", ex, AlanBul);
            }
        }
    }
}
