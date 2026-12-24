using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Poliçeleri DataGridView'de listeler; türe, bitiş tarihine ve arama metnine göre filtreler.</summary>
    public partial class PoliceListeForm : Form
    {
        /// <summary>Bitişine en çok bu kadar gün kalan (ya da süresi dolmuş) poliçe yenilenebilir.</summary>
        public const int YenilemeGunu = 30;

        private readonly PoliceIslemleri islemler = new PoliceIslemleri();
        private readonly SatirSecimi secim;
        private string kayitYazisi = "";   // "11 poliçe" ya da hata mesajı; işaretli sayısı başına eklenir
        private bool yuklendi;             // sayfa açılmadan filtre olayları sorgu çalıştırmasın
        private bool iptalGizli;           // Özet'teki "30 gün içinde bitecek" kartından açıldı: karttaki sayı gibi iptaller görünmez

        // Özet ekranındaki kart ya da satır, bu sayfayı hazır filtreyle açabilir (bir sonraki açılışta bir kez kullanılır).
        private static bool acilistaYaklasanlar;
        private static string acilistaArama;

        /// <summary>Sayfa bir sonraki açılışında yalnız 30 gün içinde bitecek poliçeleri gösterir.</summary>
        public static void YaklasanlarlaAc() { acilistaYaklasanlar = true; acilistaArama = null; }

        /// <summary>Sayfa bir sonraki açılışında arama kutusu dolu gelir (ör. poliçe numarası).</summary>
        public static void AramaylaAc(string arama) { acilistaArama = arama; acilistaYaklasanlar = false; }

        public PoliceListeForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            Tema.ButonaIkonKoy(btnPoliceYenile, Tema.Ikon.Yenile);
            foreach (Control kutu in new Control[] { cmbTur, txtAra, dtpBas, dtpSon })
                KutuCercevesi.Yerlestir(kutu);
            FiltreleriDiz();
            DisariAktarma.ButonEkle(pnlAlt, "Policeler", () => new[] { new AktarilacakTablo("Poliçeler", dgvPoliceler) });
            secim = SatirSecimi.Ekle(dgvPoliceler);
            secim.SecimDegisti += KayitSayisiniGoster;
            cmbTur.Items.Add("Tümü");   // türler sayfa açılırken tablodan gelir
            cmbTur.SelectedIndex = 0;

            // Hasar uzmanı poliçeleri yalnızca görüntüler.
            bool acente = Oturum.Yetkili(KullaniciRolu.Acente);
            btnYeni.Visible = btnDuzenle.Visible = btnSil.Visible = btnIptal.Visible = btnPoliceYenile.Visible = acente;

            // Tarih filtresi varsayılan olarak bu yıl; kutu işaretlenince uygulanır.
            dtpBas.Value = new DateTime(DateTime.Today.Year, 1, 1);
            dtpSon.Value = new DateTime(DateTime.Today.Year, 12, 31);
            dtpBas.Enabled = dtpSon.Enabled = false;

            ListeYardimcisi.GecikmeliArama(txtAra, Listele);
            ListeYardimcisi.Kisayollar(this, dgvPoliceler, txtAra, Listele, PoliceyiAc, acente ? (Action)PoliceyiSil : null);
            dgvPoliceler.SelectionChanged += (s, e) => DugmeleriAyarla();
            DugmeleriAyarla();
        }

        /// <summary>
        /// Filtre çubuğunu yuvarlak çerçevelere göre dizer: etiket ile kutusu arasında 8 px, çerçeve ile sonraki öğe
        /// arasında 16 px boşluk. 1. satır sağdaki butonlarla aynı orta çizgide, 2. satır (tarih aralığı) onun altında;
        /// etiketler çerçevenin dikey ortasına hizalanır, panel çerçeveler kırpılmayacak kadar uzatılır.
        /// Ölçüler tema yazı tipi uygulandıktan sonraki gerçek boyutlardan hesaplanır.
        /// </summary>
        private void FiltreleriDiz()
        {
            const int bosluk = 8, grupBoslugu = 16, satirBoslugu = 10, kenar = 10;
            int yarim = KutuCercevesi.Yukseklik / 2;
            int orta1 = Math.Max(btnYeni.Top + btnYeni.Height / 2, kenar + yarim);
            int x = Yerles(lblTur, 12, orta1, false) + bosluk;
            x = Yerles(cmbTur, x, orta1, true) + grupBoslugu;
            x = Yerles(lblAra, x, orta1, false) + bosluk;
            Yerles(txtAra, x, orta1, true);

            int orta2 = orta1 + 2 * yarim + satirBoslugu;
            x = Yerles(chkTarih, 12, orta2, false) + bosluk;
            x = Yerles(dtpBas, x, orta2, true) + bosluk;
            x = Yerles(lblTire, x, orta2, false) + bosluk;
            Yerles(dtpSon, x, orta2, true);
            pnlUst.Height = orta2 + yarim + kenar;
        }

        /// <summary>
        /// Öğeyi verilen sol kenardan başlatıp dikey ortaya koyar; çerçeveli kutuda sol kenar çerçevenin kenarıdır
        /// (kutu <see cref="KutuCercevesi.PayX"/> içeride). Öğenin (ya da çerçevesinin) sağ kenarını döndürür.
        /// </summary>
        private static int Yerles(Control c, int sol, int orta, bool cerceveli)
        {
            if (c.AutoSize && (c is Label || c is CheckBox)) c.Size = c.PreferredSize;   // yazı kutusunun AutoSize'ı yalnız boyunu ayarlar; genişliği korunmalı
            int pay = cerceveli ? KutuCercevesi.PayX : 0;
            c.Location = new Point(sol + pay, orta - c.Height / 2);
            return c.Right + pay;
        }

        // ---------------- Listeleme ----------------

        private void PoliceListeForm_Load(object sender, EventArgs e)
        {
            if (acilistaYaklasanlar)
            {
                dtpBas.Value = DateTime.Today;
                dtpSon.Value = DateTime.Today.AddDays(YenilemeGunu);
                chkTarih.Checked = true;
                iptalGizli = true;
            }
            if (acilistaArama != null) txtAra.Text = acilistaArama;
            acilistaYaklasanlar = false;
            acilistaArama = null;

            yuklendi = true;
            Listele();
        }

        /// <summary>Tür kutusunu bir kez SigortaTurleri tablosundan doldurur (veritabanı yoksa sonraki yenilemede dener).</summary>
        private void TurleriDoldur()
        {
            if (cmbTur.Items.Count > 1) return;
            foreach (DataRow r in new TarifeIslemleri().SigortaTurleri().Rows)
                cmbTur.Items.Add(r["TurKodu"].ToString());
        }

        private void Listele()
        {
            if (!yuklendi) return;
            dtpBas.Enabled = dtpSon.Enabled = chkTarih.Checked;
            try
            {
                TurleriDoldur();
                string tur = cmbTur.SelectedIndex <= 0 ? "" : cmbTur.SelectedItem.ToString();
                DataTable t = chkTarih.Checked
                    ? islemler.Listele(tur, txtAra.Text, dtpBas.Value, dtpSon.Value)
                    : islemler.Listele(tur, txtAra.Text);
                if (iptalGizli)
                    foreach (DataRow r in t.Select("Durum = 'Iptal'")) t.Rows.Remove(r);

                bool filtreVar = tur != "" || txtAra.Text.Trim() != "" || chkTarih.Checked;
                ListeYardimcisi.BosDurum(dgvPoliceler, filtreVar ? "Poliçe bulunamadı" : "Henüz poliçe yok",
                    filtreVar ? "Aramayı ya da filtreyi temizleyin." : "Eklenen poliçeler burada görünür.");
                ListeYardimcisi.Bagla(dgvPoliceler, t, "PoliceId");
                SutunlariBicimle();
                kayitYazisi = t.Rows.Count + " poliçe" + (iptalGizli ? " (iptaller hariç)" : "");
                lblKayitSayisi.ForeColor = Tema.Metin;
            }
            catch (ArgumentException ex)
            {
                kayitYazisi = ListeBicimi.IlkSatir(ex.Message);   // ör. ters tarih aralığı: listeyi bozmadan uyar
                lblKayitSayisi.ForeColor = Tema.Hata;
            }
            catch (Exception ex)
            {
                kayitYazisi = ListeBicimi.Yuklenemedi(dgvPoliceler, "Poliçeler", ex);
                lblKayitSayisi.ForeColor = Tema.Hata;
            }
            KayitSayisiniGoster();
            DugmeleriAyarla();
        }

        /// <summary>1366 px ekranda yatay kaydırma çıkmayan genişlikler; "Sigorta konusu" kalan yeri doldurur.</summary>
        private void SutunlariBicimle()
        {
            DataGridView g = dgvPoliceler;
            ListeBicimi.Gizle(g, "PoliceId", "TC Kimlik No");   // arama tam TC ile çalışır, listede gösterilmez
            ListeBicimi.Basliklar(g);
            ListeBicimi.Sabit(g, "Poliçe No", 104);
            ListeBicimi.Sabit(g, "Tür", 60);
            ListeBicimi.Sabit(g, "Müşteri", 110);
            ListeBicimi.Esnek(g, "Sigorta Konusu", 160, 100);
            ListeBicimi.Sabit(g, "Başlangıç", 90);
            ListeBicimi.Sabit(g, "Bitiş", 84);
            ListeBicimi.Sabit(g, "Kalan Gün", 90);
            ListeBicimi.Sabit(g, "Prim", 95);
            ListeBicimi.Sabit(g, "Teminat", 95);
            ListeBicimi.Sabit(g, "Durum", 130);
            ListeBicimi.Tarih(g, "Başlangıç", "Bitiş");
            ListeBicimi.Para(g, "Prim", "Teminat");
            Tema.SutunHizala(g, DataGridViewContentAlignment.MiddleRight, "Kalan Gün");
        }

        private void dgvPoliceler_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || dgvPoliceler.Columns[e.ColumnIndex].Name != "Kalan Gün") return;
            ListeBicimi.KalanGun(e, IptalMi(dgvPoliceler.Rows[e.RowIndex]));
        }

        /// <summary>Alt çubuktaki sayı: işaretli satır varsa başına "n işaretli · " eklenir.</summary>
        private void KayitSayisiniGoster()
        {
            lblKayitSayisi.Text = ListeBicimi.IsaretliOneki(secim) + kayitYazisi;
        }

        private void Filtre_Changed(object sender, EventArgs e)
        {
            iptalGizli = false;   // kullanıcı filtreyi kendisi değiştirdi: normal liste
            Listele();
        }

        // ---------------- Seçili poliçe ----------------

        private static int PoliceId(DataGridViewRow r) { return Convert.ToInt32(r.Cells["PoliceId"].Value); }
        private static string DurumKodu(DataGridViewRow r) { return Convert.ToString(r.Cells["Durum"].Value); }
        private static bool IptalMi(DataGridViewRow r) { return DurumKodu(r) == "Iptal" || DurumKodu(r) == "İptal"; }
        private static int Kalan(DataGridViewRow r) { return Convert.ToInt32(r.Cells["Kalan Gün"].Value); }

        /// <summary>Onay pencerelerinde kaydı tanıtan yazı: "KSK-2026-0001 · Ahmet Yılmaz".</summary>
        private static string Tanit(DataGridViewRow r) { return r.Cells["Poliçe No"].Value + " · " + r.Cells["Müşteri"].Value; }

        /// <summary>Düğmeler seçili satıra uygulanır; seçim yoksa pasiftir. İşaret kutuları yalnız dışa aktarma içindir.</summary>
        private void DugmeleriAyarla()
        {
            DataGridViewRow r = ListeBicimi.SeciliSatir(dgvPoliceler);
            btnDuzenle.Enabled = btnSil.Enabled = btnIptal.Enabled = r != null;
            btnPoliceYenile.Enabled = r != null && !IptalMi(r) && Kalan(r) <= YenilemeGunu;
        }

        private void PoliceyiAc()
        {
            DataGridViewRow r = ListeBicimi.SeciliSatir(dgvPoliceler);
            if (r != null) FormAc("Poliçe açılamadı", () => new PoliceDetayForm(PoliceId(r)));   // uzmanda form salt okunur açılır
        }

        /// <summary>Poliçe penceresini açar; kaydedilirse listeyi yeniler.</summary>
        private void FormAc(string hataBasligi, Func<Form> olustur)
        {
            ListeBicimi.Calistir(this, hataBasligi, () =>
            {
                using (Form frm = olustur())
                    if (frm.ShowDialog(this) == DialogResult.OK) Listele();
            });
        }

        private void btnYeni_Click(object sender, EventArgs e)
        {
            FormAc("Yeni poliçe açılamadı", () => new PoliceDetayForm());
        }

        private void btnDuzenle_Click(object sender, EventArgs e)
        {
            PoliceyiAc();
        }

        /// <summary>Süresi dolmuş ya da dolmak üzere olan poliçeyi, bilgileri dolu yeni poliçe formunda açar.</summary>
        private void btnPoliceYenile_Click(object sender, EventArgs e)
        {
            DataGridViewRow r = ListeBicimi.SeciliSatir(dgvPoliceler);
            if (r != null) FormAc("Poliçe yenilenemedi", () => PoliceDetayForm.Yenileme(PoliceId(r)));
        }

        /// <summary>Seçili poliçeyi neden sorarak iptal eder. İşlem IDisposable LogYazici ile loglanır.</summary>
        private void btnIptal_Click(object sender, EventArgs e)
        {
            DataGridViewRow r = ListeBicimi.SeciliSatir(dgvPoliceler);
            if (r == null) return;

            int id = PoliceId(r);
            string policeNo = r.Cells["Poliçe No"].Value.ToString();
            if (IptalMi(r) || DurumKodu(r) != "Aktif" || Kalan(r) < 0)
            {
                Mesaj.Uyari(this, "Poliçe iptal edilemez", policeNo + (IptalMi(r)
                    ? " zaten iptal edilmiş."
                    : " numaralı poliçenin süresi dolmuş; yalnız süresi devam eden poliçeler iptal edilebilir."));
                return;
            }

            string neden = Mesaj.Girdi(this, "Poliçeyi iptal et",
                Tanit(r) + "\nİptal edilen poliçe geri açılamaz. İptal nedenini yazın:", "Poliçeyi iptal et", "",
                NedenDenetle, true);
            if (neden == null) return;   // vazgeçildi

            if (ListeBicimi.Calistir(this, "Poliçe iptal edilemedi", () => islemler.IptalEt(id, neden)))
            {
                Listele();
                Mesaj.Bilgi(this, policeNo + " iptal edildi.");
            }
        }

        /// <summary>İptal nedeni zorunludur; log sütununa sığacak uzunlukta olmalıdır.</summary>
        private static string NedenDenetle(string neden)
        {
            if (string.IsNullOrWhiteSpace(neden)) return "İptal nedenini yazın.";
            return neden.Trim().Length > 400 ? "İptal nedeni en çok 400 karakter olabilir." : null;
        }

        private void btnSil_Click(object sender, EventArgs e)
        {
            PoliceyiSil();
        }

        private void PoliceyiSil()
        {
            DataGridViewRow r = ListeBicimi.SeciliSatir(dgvPoliceler);
            if (r == null) return;

            int id = PoliceId(r);
            string policeNo = r.Cells["Poliçe No"].Value.ToString();
            if (!Mesaj.Onay(this, "Poliçe silinsin mi?", Tanit(r) + "\nBu poliçe kalıcı olarak silinecek.", "Poliçeyi sil", true))
                return;

            if (ListeBicimi.Calistir(this, "Poliçe silinemedi", () => islemler.Sil(id)))
            {
                secim.Kaldir(id);
                Listele();
                Mesaj.Bilgi(this, policeNo + " silindi.");
            }
        }

        private void dgvPoliceler_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (secim.SecimSutunu(e.ColumnIndex)) return;   // işaret kutusu sütunu poliçeyi açmaz
            if (e.RowIndex >= 0) PoliceyiAc();
        }

        private void btnKapat_Click(object sender, EventArgs e)
        {
            Close();
        }
    }

    /// <summary>
    /// Liste sayfalarının ortak biçimleri: sütun genişliği, para, tarih, kalan gün, başlık yazısı ve hata gösterimi.
    /// Sütunlar her bağlamada yeniden oluşabildiği için bağlamadan sonra çağrılır; tabloda olmayan sütun atlanır.
    /// </summary>
    internal static class ListeBicimi
    {
        public static readonly CultureInfo Tr = new CultureInfo("tr-TR");

        public static void Gizle(DataGridView g, params string[] sutunlar)
        {
            foreach (string ad in sutunlar)
                if (g.Columns.Contains(ad)) g.Columns[ad].Visible = false;
        }

        /// <summary>Sütunu sabit genişlikte tutar.</summary>
        public static void Sabit(DataGridView g, string ad, int genislik)
        {
            if (!g.Columns.Contains(ad)) return;
            g.Columns[ad].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            g.Columns[ad].Width = genislik;
        }

        /// <summary>Sütun kalan yeri ağırlığı oranında doldurur; sığmayan yazı "…" ile kısalır, tamamı ipucunda görünür.</summary>
        public static void Esnek(DataGridView g, string ad, int enAz, int agirlik)
        {
            if (!g.Columns.Contains(ad)) return;
            g.Columns[ad].MinimumWidth = enAz;
            g.Columns[ad].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            g.Columns[ad].FillWeight = agirlik;
        }

        /// <summary>Para sütunları iki ondalıklı ve başlıklarıyla birlikte sağa hizalıdır.</summary>
        public static void Para(DataGridView g, params string[] sutunlar)
        {
            foreach (string ad in sutunlar)
                if (g.Columns.Contains(ad)) g.Columns[ad].DefaultCellStyle.Format = "N2";
            Tema.SutunHizala(g, DataGridViewContentAlignment.MiddleRight, sutunlar);
        }

        public static void Tarih(DataGridView g, params string[] sutunlar)
        {
            foreach (string ad in sutunlar)
                if (g.Columns.Contains(ad)) g.Columns[ad].DefaultCellStyle.Format = "dd.MM.yyyy";
        }

        /// <summary>Başlıklarda yalnız ilk harf büyük olur ("Sigorta Konusu" → "Sigorta konusu"); "TC" korunur.</summary>
        public static void Basliklar(DataGridView g)
        {
            foreach (DataGridViewColumn c in g.Columns)
            {
                if (c.Name == SatirSecimi.SutunAdi) continue;
                string[] kelimeler = c.Name.Split(' ');
                for (int i = 1; i < kelimeler.Length; i++) kelimeler[i] = kelimeler[i].ToLower(Tr);
                c.HeaderText = string.Join(" ", kelimeler);
            }
        }

        /// <summary>
        /// Kalan günü "54 gün" / "113 gün geçti" olarak yazar; 7 gün ve altı kırmızı, 15 gün ve altı turuncudur.
        /// Hücrenin değeri sayı kaldığı için sıralama doğru çalışır.
        /// </summary>
        public static void KalanGun(DataGridViewCellFormattingEventArgs e, bool onemsiz = false)
        {
            if (e.Value == null || e.Value == DBNull.Value) return;
            int gun = Convert.ToInt32(e.Value);
            e.Value = gun < 0 ? -gun + " gün geçti" : gun + " gün";
            e.FormattingApplied = true;
            if (onemsiz) Renk(e, Tema.IkincilMetin);   // iptal poliçede kalan gün uyarı değildir
            else if (gun <= 7) Renk(e, Tema.Hata);
            else if (gun <= 15) Renk(e, Tema.Uyari);
        }

        /// <summary>Yazı rengini satır seçiliyken de korur.</summary>
        public static void Renk(DataGridViewCellFormattingEventArgs e, Color renk)
        {
            e.CellStyle.ForeColor = renk;
            e.CellStyle.SelectionForeColor = renk;
        }

        /// <summary>Para yazısı: "21.000,00 TL".</summary>
        public static string ParaYaz(decimal tutar) { return tutar.ToString("N2", Tr) + " TL"; }

        /// <summary>
        /// İşlemlerin uygulanacağı (vurgulu) satır; yoksa null. SelectionChanged sırasında CurrentRow henüz eski satırdır,
        /// bu yüzden seçili satıra bakılır (listelerde tek satır seçilir).
        /// </summary>
        public static DataGridViewRow SeciliSatir(DataGridView g)
        {
            return g.SelectedRows.Count == 0 ? null : g.SelectedRows[0];
        }

        /// <summary>İşaretli kayıt varsa "n işaretli · "; arama yüzünden ekranda olmayanlar "(1 gizli)" diye belirtilir.</summary>
        public static string IsaretliOneki(SatirSecimi secim)
        {
            int n = secim == null ? 0 : secim.SeciliSayisi;
            if (n == 0) return "";
            int gizli = n - secim.GorunenSeciliSayisi;
            return n + " işaretli" + (gizli > 0 ? " (" + gizli + " gizli)" : "") + " · ";
        }

        /// <summary>ArgumentException mesajının sonuna eklenen "Parametre adı" satırını atar.</summary>
        public static string IlkSatir(string mesaj) { return mesaj.Split('\r', '\n')[0]; }

        /// <summary>
        /// Liste okunamadığında alt çubukta gösterilecek yazıyı verir; boş tabloda da aynı bilgi görünür.
        /// Pencere açılmaz: arama sırasında art arda hata kutusu çıkmaz.
        /// </summary>
        public static string Yuklenemedi(DataGridView g, string neler, Exception ex)
        {
            if (ex != null) LogYazici.HataYaz(ex);
            ListeYardimcisi.BosDurum(g, neler + " yüklenemedi", "Veritabanı bağlantısını denetleyip F5 ile yeniden deneyin.");
            return neler + " yüklenemedi. Veritabanı bağlantısını denetleyip F5 ile yeniden deneyin.";
        }

        /// <summary>
        /// Bir işlemi çalıştırır; yetki ve kural hatalarını uyarı, beklenmeyenleri hata penceresiyle gösterir.
        /// İşlem tamamlandıysa true döner.
        /// </summary>
        public static bool Calistir(IWin32Window sahip, string hataBasligi, Action islem)
        {
            try
            {
                islem();
                return true;
            }
            catch (UnauthorizedAccessException ex) { Mesaj.Uyari(sahip, "Yetkiniz yok", ex.Message); }
            catch (ArgumentException ex) { Mesaj.Uyari(sahip, hataBasligi, IlkSatir(ex.Message)); }
            catch (InvalidOperationException ex) { Mesaj.Uyari(sahip, hataBasligi, ex.Message); }
            catch (Exception ex)
            {
                LogYazici.HataYaz(ex);
                Mesaj.Hata(sahip, hataBasligi, "İşlem tamamlanamadı. Veritabanı bağlantısını denetleyip yeniden deneyin.");
            }
            return false;
        }
    }
}
