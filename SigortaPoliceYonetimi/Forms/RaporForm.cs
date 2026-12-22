using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Raporlar: müşteri bazlı poliçe ve prim, bitişi yaklaşan poliçeler, hasar oranı.
    /// Her rapor ayrı sekmede DataGridView ile gösterilir.
    /// </summary>
    public partial class RaporForm : Form
    {
        private readonly RaporIslemleri raporlar = new RaporIslemleri();
        private bool yuklendi;
        // Seçerek dışa aktarma: her sekmenin ana tablosunda onay kutusu. Müşterinin poliçeleri (ayrıntı) tablosunda
        // yok; o her zaman tamamını aktarır.
        private readonly SatirSecimi secimMusteri, secimBitis;
        /// <summary>Özet yazılarının seçim öneki olmadan hâli.</summary>
        private string musteriOzetMetni = "", bitisOzetMetni = "";

        public RaporForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            UstCubuklariDuzenle();
            secimMusteri = SatirSecimi.Ekle(dgvMusteriler);
            secimBitis = SatirSecimi.Ekle(dgvBitis);
            SatirSecimi.Ekle(dgvHasarOrani);   // hasar sekmesinde sayı gösteren özet yok
            secimMusteri.SecimDegisti += () => lblMusteriOzet.Text = SecimOneki(secimMusteri) + musteriOzetMetni;
            secimBitis.SecimDegisti += () => lblBitisOzet.Text = SecimOneki(secimBitis) + bitisOzetMetni;
            lblHasarAciklama.ForeColor = Tema.IkincilMetin;
            DisariAktarma.ButonEkle(pnlAlt, "Rapor", AktifRapor);
            // Tablo ekrana çizildikten sonra seçili ilk müşterinin poliçelerini göster.
            Shown += (s, e) => SeciliMusteriPoliceleri();
        }

        /// <summary>
        /// Sekmelerin üst çubuklarındaki kutuları (müşteri arama, gün sayısı) yuvarlak çerçeveli yapar ve çubukları
        /// çerçeveye göre dizer: etiketler, kutular ve onay kutusu aynı orta çizgide, aralarında 8 px boşluk.
        /// Sağdaki özet yazıları satırın bittiği yerden panelin sağ kenarına kadar uzanır (sola + sağa yapışık);
        /// böylece dar pencerede kutunun çerçevesinin üstüne kaymazlar. Tema.Uygula'dan sonra çağrılır.
        /// </summary>
        private void UstCubuklariDuzenle()
        {
            KutuCercevesi.Yerlestir(txtMusteriAra);
            KutuCercevesi.Yerlestir(nudGun);

            int orta = CubukYuksekligi(pnlMusteriUst);
            int sag = SatirDiz(lblMusteriAra.Left, orta, lblMusteriAra, txtMusteriAra);
            OzetiUzat(lblMusteriOzet, dgvMusteriler, sag, orta);

            orta = CubukYuksekligi(pnlBitisUst);
            sag = SatirDiz(lblGun1.Left, orta, lblGun1, nudGun, lblGun2, chkDolmus);
            OzetiUzat(lblBitisOzet, dgvBitis, sag, orta);

            // Hasar sekmesinde kutu yok; sekmeler arasında geçerken çubuk boyu aynı kalsın diye yalnızca hizalanır.
            orta = CubukYuksekligi(pnlHasarUst);
            SatirDiz(lblHasarAciklama.Left, orta, lblHasarAciklama);
        }

        /// <summary>Paneli çerçevenin üstünde ve altında en az 10 px kalacak kadar yükseltir; dikey ortayı döndürür.</summary>
        private static int CubukYuksekligi(Panel panel)
        {
            panel.Height = Math.Max(panel.Height, KutuCercevesi.Yukseklik + 2 * 10);
            return panel.Height / 2;
        }

        /// <summary>
        /// Sağa dayalı özet yazısını satırın sonundan (12 px boşlukla) panelin sağ kenarına kadar uzatır. Sağ boşluk,
        /// alttaki tablonun hücre dolgusuyla aynıdır; böylece özetin sağ kenarı en sağ sütundaki sayılarla aynı
        /// çizgide biter. Yükseklik yazı tipinin gerçek boyundan alınır ve satırın dikey ortasına oturtulur.
        /// </summary>
        private static void OzetiUzat(Label ozet, DataGridView tablo, int solSinir, int orta)
        {
            int sagBosluk = tablo.DefaultCellStyle.Padding.Right;
            int sol = solSinir + 12;
            int yukseklik = ozet.PreferredHeight;
            ozet.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            ozet.SetBounds(sol, orta - yukseklik / 2, Math.Max(0, ozet.Parent.ClientSize.Width - sagBosluk - sol), yukseklik);
        }

        /// <summary>
        /// Öğeleri soldan sağa aynı orta çizgide, aralarında 8 px boşlukla dizer. Yuvarlak çerçeveli kutularda
        /// çerçeve payı (<see cref="KutuCercevesi.PayX"/>) hesaba katılır. Son öğenin (çerçevesinin) sağ kenarını döndürür.
        /// </summary>
        private static int SatirDiz(int x, int orta, params Control[] ogeler)
        {
            foreach (Control c in ogeler)
            {
                if (c.AutoSize && (c is Label || c is CheckBox)) c.Size = c.PreferredSize;
                int pay = KutuCercevesi.Kayitli(c) ? KutuCercevesi.PayX : 0;
                c.Location = new System.Drawing.Point(x + pay, orta - c.Height / 2);
                x = c.Right + pay + 8;
            }
            return x - 8;
        }

        /// <summary>Açık sekmedeki rapor tablo(lar)ı; müşteri raporunda seçili müşterinin poliçeleri de eklenir.</summary>
        private IList<AktarilacakTablo> AktifRapor()
        {
            if (tabRaporlar.SelectedTab == tabBitis)
                return new[] { new AktarilacakTablo("Bitişi yaklaşan poliçeler", dgvBitis) };
            if (tabRaporlar.SelectedTab == tabHasar)
                return new[] { new AktarilacakTablo("Hasar oranı", dgvHasarOrani) };
            return new[]
            {
                new AktarilacakTablo("Müşteri bazlı prim", dgvMusteriler),
                new AktarilacakTablo(dgvMusteriPoliceleri.Rows.Count > 0 ? lblMusteriDetay.Text.Trim() : "Seçili müşterinin poliçeleri", dgvMusteriPoliceleri)
            };
        }

        private void RaporForm_Load(object sender, EventArgs e)
        {
            yuklendi = true;
            TumunuYenile();
        }

        private void TumunuYenile()
        {
            MusteriRaporu();
            BitisRaporu();
            HasarOraniRaporu();
        }

        // ---------------- Müşteri bazlı prim ----------------

        private void MusteriRaporu()
        {
            try
            {
                DataTable t = raporlar.MusteriPrimRaporu(txtMusteriAra.Text);
                yuklendi = false;   // bağlama sırasındaki seçim olayı poliçeleri ayrıca sorgulamasın; aşağıda bir kez okunur
                try { dgvMusteriler.DataSource = t; }
                finally { yuklendi = true; }
                dgvMusteriler.Columns["MusteriId"].Visible = false;
                ParaSutunlari(dgvMusteriler, "Toplam Prim", "Ödenen", "Kalan");

                Prim toplam = Prim.Sifir, kalan = Prim.Sifir;
                foreach (DataRow r in t.Rows)
                {
                    toplam = toplam + new Prim(Convert.ToDecimal(r["Toplam Prim"]));
                    kalan = kalan + new Prim(Convert.ToDecimal(r["Kalan"]));
                }
                musteriOzetMetni = t.Rows.Count + " müşteri  |  Toplam prim: " + toplam + "  |  Tahsil edilecek: " + kalan;
                lblMusteriOzet.Text = SecimOneki(secimMusteri) + musteriOzetMetni;
                SeciliMusteriPoliceleri();
            }
            catch (Exception ex)
            {
                Hata(ex);
            }
        }

        private void SeciliMusteriPoliceleri()
        {
            if (dgvMusteriler.CurrentRow == null)
            {
                dgvMusteriPoliceleri.DataSource = null;
                lblMusteriDetay.Text = "  Müşteri seçilmedi";
                return;
            }

            int id = Convert.ToInt32(dgvMusteriler.CurrentRow.Cells["MusteriId"].Value);
            dgvMusteriPoliceleri.DataSource = raporlar.MusteriPoliceleri(id);
            ParaSutunlari(dgvMusteriPoliceleri, "Prim", "Ödenen");
            lblMusteriDetay.Text = "  " + dgvMusteriler.CurrentRow.Cells["Müşteri"].Value + " – poliçeleri";
        }

        private void txtMusteriAra_TextChanged(object sender, EventArgs e)
        {
            if (yuklendi) MusteriRaporu();
        }

        private void dgvMusteriler_SelectionChanged(object sender, EventArgs e)
        {
            if (yuklendi) SeciliMusteriPoliceleri();
        }

        // ---------------- Bitişi yaklaşan ----------------

        private void BitisRaporu()
        {
            try
            {
                DataTable t = raporlar.BitisiYaklasanlar((int)nudGun.Value, chkDolmus.Checked);
                dgvBitis.DataSource = t;
                ParaSutunlari(dgvBitis, "Prim");
                bitisOzetMetni = t.Rows.Count + " poliçe";
                lblBitisOzet.Text = SecimOneki(secimBitis) + bitisOzetMetni;
            }
            catch (Exception ex)
            {
                Hata(ex);
            }
        }

        private void BitisFiltre_Changed(object sender, EventArgs e)
        {
            if (yuklendi) BitisRaporu();
        }

        /// <summary>Kalan güne göre renk: geçmiş gri, 7 gün kırmızı, 15 gün turuncu.</summary>
        private void dgvBitis_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || dgvBitis.Columns[e.ColumnIndex].Name != "Kalan Gün" || e.Value == null) return;
            int kalan = Convert.ToInt32(e.Value);
            if (kalan < 0)
            {
                e.Value = "Süresi doldu (" + (-kalan) + " gün önce)";
                e.FormattingApplied = true;
                e.CellStyle.ForeColor = Tema.IkincilMetin;
            }
            else
            {
                e.CellStyle.ForeColor = kalan <= 7 ? Tema.Hata : kalan <= 15 ? Tema.Uyari : Tema.Metin;
                e.CellStyle.Font = Tema.KalinYazi;   // her hücrede yeni yazı tipi oluşturulmaz (PERFORMANS.md #3)
            }
        }

        // ---------------- Hasar oranı ----------------

        private void HasarOraniRaporu()
        {
            try
            {
                DataTable t = raporlar.HasarOraniRaporu();
                dgvHasarOrani.DataSource = t;
                ParaSutunlari(dgvHasarOrani, "Toplam Prim", "Talep Tutarı", "Ödenen Hasar");
                dgvHasarOrani.Columns["Hasar Oranı (%)"].DefaultCellStyle.Format = "N1";
                Tema.SutunHizala(dgvHasarOrani, DataGridViewContentAlignment.MiddleRight, "Hasar Oranı (%)");

                DataRow toplam = t.Rows[t.Rows.Count - 1];
                lblHasarOzet.Text = "Genel hasar oranı: %" + Convert.ToDecimal(toplam["Hasar Oranı (%)"]).ToString("N1")
                    + "   (100 TL primin " + Convert.ToDecimal(toplam["Hasar Oranı (%)"]).ToString("N1") + " TL'si hasar olarak ödendi)";
            }
            catch (Exception ex)
            {
                Hata(ex);
            }
        }

        /// <summary>TOPLAM satırı kalın; oranı %100'ü aşan tür kırmızı (zarar).</summary>
        private void dgvHasarOrani_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            DataGridViewRow satir = dgvHasarOrani.Rows[e.RowIndex];
            if (satir.Cells["Tür"].Value != null && satir.Cells["Tür"].Value.ToString() == "TOPLAM")
                e.CellStyle.Font = Tema.KalinYazi;   // her hücrede yeni yazı tipi oluşturulmaz (PERFORMANS.md #3)

            if (dgvHasarOrani.Columns[e.ColumnIndex].Name == "Hasar Oranı (%)" && e.Value != null && e.Value != DBNull.Value)
            {
                decimal oran = Convert.ToDecimal(e.Value);
                e.CellStyle.ForeColor = oran > 100 ? Tema.Hata : oran > 70 ? Tema.Uyari : Tema.Basari;
            }
        }

        // ---------------- Ortak ----------------

        /// <summary>
        /// Para sütunlarını iki ondalıkla biçimler; ardından tablodaki bütün sayısal sütunları (para, adet, oran,
        /// kalan gün) başlıklarıyla birlikte sağa hizalar. Her bağlamadan sonra çağrılır (sütunlar yeniden oluşur).
        /// </summary>
        private static void ParaSutunlari(DataGridView g, params string[] sutunlar)
        {
            foreach (string s in sutunlar)
                g.Columns[s].DefaultCellStyle.Format = "N2";
            SayisalSutunlariHizala(g);
        }

        /// <summary>Değer türü sayı olan görünür sütunlarda başlık ve hücreleri sağa hizalar (Tema.SutunHizala).</summary>
        private static void SayisalSutunlariHizala(DataGridView g)
        {
            List<string> sayisal = new List<string>();
            foreach (DataGridViewColumn c in g.Columns)
            {
                Type t = c.ValueType;
                if (!c.Visible || t == null || c.Name == SatirSecimi.SutunAdi) continue;
                if (t == typeof(int) || t == typeof(long) || t == typeof(short) || t == typeof(decimal)
                    || t == typeof(double) || t == typeof(float))
                    sayisal.Add(c.Name);
            }
            Tema.SutunHizala(g, DataGridViewContentAlignment.MiddleRight, sayisal.ToArray());
        }

        /// <summary>İşaretli satır varsa "n seçili  ·  ", yoksa boş yazı (özet yazılarının başına eklenir).</summary>
        private static string SecimOneki(SatirSecimi secim)
        {
            int n = secim == null ? 0 : secim.SeciliSayisi;
            return n > 0 ? n + " seçili  ·  " : "";
        }

        private static void Hata(Exception ex)
        {
            MessageBox.Show("Rapor hazırlanamadı:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void btnYenile_Click(object sender, EventArgs e)
        {
            TumunuYenile();
        }

        private void btnKapat_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
