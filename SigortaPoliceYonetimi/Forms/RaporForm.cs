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
        /// <summary>Özet yazılarının işaretli öneki olmadan hâli.</summary>
        private string musteriOzetMetni = "", bitisOzetMetni = "";

        public RaporForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            UstCubuklariDuzenle();
            secimMusteri = SatirSecimi.Ekle(dgvMusteriler);
            secimBitis = SatirSecimi.Ekle(dgvBitis);
            SatirSecimi.Ekle(dgvHasarOrani);   // hasar sekmesinde sayı gösteren özet yok
            ToplamSatiriniHazirla();
            secimMusteri.SecimDegisti += () => lblMusteriOzet.Text = ListeBicimi.IsaretliOneki(secimMusteri) + musteriOzetMetni;
            secimBitis.SecimDegisti += () => lblBitisOzet.Text = ListeBicimi.IsaretliOneki(secimBitis) + bitisOzetMetni;
            lblHasarAciklama.ForeColor = Tema.IkincilMetin;
            DisariAktarma.ButonEkle(pnlAlt, () => new[] { "Musteri_Primleri", "Bitisi_Yaklasan_Policeler", "Hasar_Orani" }[Math.Max(0, Math.Min(2, tabRaporlar.SelectedIndex))], AktifRapor);
            ListeYardimcisi.GecikmeliArama(txtMusteriAra, () => { if (yuklendi) MusteriRaporu(); });
            ListeYardimcisi.Kisayollar(this, dgvMusteriler, txtMusteriAra, TumunuYenile, null, null);
            ListeYardimcisi.Kisayollar(this, dgvBitis, null, TumunuYenile, null, null);
            ListeYardimcisi.Kisayollar(this, dgvHasarOrani, null, TumunuYenile, null, null);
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
            {
                List<AktarilacakTablo> hasar = new List<AktarilacakTablo> { new AktarilacakTablo("Hasar oranı", dgvHasarOrani) };
                if (SatirSecimi.Bul(dgvHasarOrani).GorunenSeciliSayisi == 0)   // yalnız işaretli türler aktarılırken genel toplam yanıltır
                    hasar.Add(new AktarilacakTablo("Genel toplam", dgvToplam));
                return hasar;
            }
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

        /// <summary>Üç raporu da okur. İlki okunamazsa (veritabanı yok) diğerleri denenmez; hata bir kez, sayfada yazılır.</summary>
        private void TumunuYenile()
        {
            if (!MusteriRaporu())
            {
                bitisOzetMetni = ListeBicimi.Yuklenemedi(dgvBitis, "Poliçeler", null);
                OzetYaz(lblBitisOzet, secimBitis, bitisOzetMetni, true);
                ListeBicimi.Yuklenemedi(dgvHasarOrani, "Hasar oranı", null);
                return;
            }
            BitisRaporu();
            HasarOraniRaporu();
        }

        // ---------------- Müşteri bazlı prim ----------------

        private bool MusteriRaporu()
        {
            try
            {
                DataTable t = raporlar.MusteriPrimRaporu(txtMusteriAra.Text);
                ListeYardimcisi.BosDurum(dgvMusteriler, "Müşteri bulunamadı",
                    txtMusteriAra.Text.Trim() != "" ? "Aramayı temizleyin." : "Poliçesi olan müşteriler burada görünür.");
                yuklendi = false;   // bağlama sırasındaki seçim olayı poliçeleri ayrıca sorgulamasın; aşağıda bir kez okunur
                try { ListeYardimcisi.Bagla(dgvMusteriler, t, "MusteriId"); }
                finally { yuklendi = true; }
                ListeBicimi.Gizle(dgvMusteriler, "MusteriId");
                ListeBicimi.Basliklar(dgvMusteriler);
                ListeBicimi.Para(dgvMusteriler, "Toplam Prim", "Ödenen", "Kalan");
                SayisalSutunlariHizala(dgvMusteriler);
                ListeBicimi.Esnek(dgvMusteriler, "Müşteri", 110, 130);
                ListeBicimi.Esnek(dgvMusteriler, "Poliçe", 60, 60);
                ListeBicimi.Esnek(dgvMusteriler, "Aktif", 60, 60);

                Prim toplam = Prim.Sifir, kalan = Prim.Sifir;
                foreach (DataRow r in t.Rows)
                {
                    toplam = toplam + new Prim(Convert.ToDecimal(r["Toplam Prim"]));
                    kalan = kalan + new Prim(Convert.ToDecimal(r["Kalan"]));
                }
                musteriOzetMetni = t.Rows.Count + " müşteri · Toplam prim: " + ListeBicimi.ParaYaz(toplam.Tutar)
                                 + " · Tahsil edilecek: " + ListeBicimi.ParaYaz(kalan.Tutar);
                OzetYaz(lblMusteriOzet, secimMusteri, musteriOzetMetni, false);
                SeciliMusteriPoliceleri();
                return true;
            }
            catch (Exception ex)
            {
                musteriOzetMetni = ListeBicimi.Yuklenemedi(dgvMusteriler, "Müşteriler", ex);
                OzetYaz(lblMusteriOzet, secimMusteri, musteriOzetMetni, true);
                return false;
            }
        }

        /// <summary>Sekmenin sağ üstündeki özet yazısı; hata kırmızı görünür.</summary>
        private static void OzetYaz(Label ozet, SatirSecimi secim, string metin, bool hata)
        {
            ozet.ForeColor = hata ? Tema.Hata : Tema.Metin;
            ozet.Text = ListeBicimi.IsaretliOneki(secim) + metin;
        }

        private void SeciliMusteriPoliceleri()
        {
            DataGridViewRow satir = dgvMusteriler.CurrentRow;
            if (satir == null)
            {
                dgvMusteriPoliceleri.DataSource = null;
                lblMusteriDetay.Text = "  Müşteri seçilmedi";
                ListeYardimcisi.BosDurum(dgvMusteriPoliceleri, "Müşteri seçilmedi", "Poliçelerini görmek için yukarıdan bir müşteri seçin.");
                return;
            }

            try
            {
                ListeYardimcisi.BosDurum(dgvMusteriPoliceleri, "Poliçe yok", "Bu müşterinin kayıtlı poliçesi yok.");
                DataGridView g = dgvMusteriPoliceleri;
                ListeYardimcisi.Bagla(g, raporlar.MusteriPoliceleri(Convert.ToInt32(satir.Cells["MusteriId"].Value)), "PoliceId");
                ListeBicimi.Gizle(g, "PoliceId");
                ListeBicimi.Basliklar(g);
                ListeBicimi.Tarih(g, "Başlangıç", "Bitiş");
                ListeBicimi.Para(g, "Prim", "Ödenen");
                SayisalSutunlariHizala(g);
                lblMusteriDetay.Text = "  " + satir.Cells["Müşteri"].Value + " – poliçeleri";
            }
            catch (Exception ex)
            {
                dgvMusteriPoliceleri.DataSource = null;   // önceki müşterinin poliçeleri kalmasın
                lblMusteriDetay.Text = "  " + ListeBicimi.Yuklenemedi(dgvMusteriPoliceleri, "Poliçeler", ex);
            }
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
                ListeYardimcisi.BosDurum(dgvBitis, "Bitişi yaklaşan poliçe yok", "Daha uzun bir süre için gün sayısını artırın.");
                ListeYardimcisi.Bagla(dgvBitis, t, "PoliceId");
                ListeBicimi.Gizle(dgvBitis, "PoliceId");
                ListeBicimi.Basliklar(dgvBitis);
                ListeBicimi.Tarih(dgvBitis, "Bitiş");
                ListeBicimi.Para(dgvBitis, "Prim");
                SayisalSutunlariHizala(dgvBitis);
                ListeBicimi.Sabit(dgvBitis, "Poliçe No", 104);
                ListeBicimi.Sabit(dgvBitis, "Tür", 70);
                ListeBicimi.Esnek(dgvBitis, "Müşteri", 110, 60);
                ListeBicimi.Sabit(dgvBitis, "Telefon", 110);
                ListeBicimi.Esnek(dgvBitis, "Sigorta Konusu", 160, 120);
                ListeBicimi.Sabit(dgvBitis, "Bitiş", 90);
                ListeBicimi.Sabit(dgvBitis, "Kalan Gün", 110);
                ListeBicimi.Sabit(dgvBitis, "Prim", 100);
                bitisOzetMetni = t.Rows.Count + " poliçe";
                OzetYaz(lblBitisOzet, secimBitis, bitisOzetMetni, false);
            }
            catch (Exception ex)
            {
                bitisOzetMetni = ListeBicimi.Yuklenemedi(dgvBitis, "Poliçeler", ex);
                OzetYaz(lblBitisOzet, secimBitis, bitisOzetMetni, true);
            }
        }

        private void BitisFiltre_Changed(object sender, EventArgs e)
        {
            if (yuklendi) BitisRaporu();
        }

        private void dgvBitis_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex >= 0 && dgvBitis.Columns[e.ColumnIndex].Name == "Kalan Gün") ListeBicimi.KalanGun(e);
        }

        // ---------------- Hasar oranı ----------------

        /// <summary>
        /// Genel toplam, rapor tablosunun dışında, hemen altındaki tek satırlık tabloda durur: tablo sıralanınca yerinde
        /// kalır ve işaret kutusu almaz. Sütunları üstteki tabloyla aynı genişliktedir; dışa aktarmaya ayrı tablo olarak girer.
        /// </summary>
        private void ToplamSatiriniHazirla()
        {
            tabHasar.BackColor = Tema.Yuzey;
            dgvHasarOrani.AllowUserToResizeColumns = false;
            dgvToplam.AllowUserToResizeColumns = false;
            dgvToplam.TabStop = false;
            dgvToplam.DefaultCellStyle.Font = Tema.KalinYazi;
            dgvToplam.DefaultCellStyle.BackColor = dgvToplam.DefaultCellStyle.SelectionBackColor = Tema.SatirZemini;
            dgvToplam.AlternatingRowsDefaultCellStyle.BackColor = Tema.SatirZemini;
            // Üstteki işaret kutusu sütununun yeri boş kalır (dışa aktarma bu adı atlar)
            dgvToplam.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = SatirSecimi.SutunAdi, HeaderText = "", Width = 42, MinimumWidth = 42, AutoSizeMode = DataGridViewAutoSizeColumnMode.None
            });
            dgvToplam.DataBindingComplete += (s, e) => { dgvToplam.Columns[SatirSecimi.SutunAdi].DisplayIndex = 0; dgvToplam.ClearSelection(); };
            tabHasar.Resize += (s, e) => HasarTablosunuBoyutla();
        }

        /// <summary>Rapor tablosu satırları kadar yüksektir (toplam hemen altında dursun); yer yetmezse kendi içinde kayar.</summary>
        private void HasarTablosunuBoyutla()
        {
            dgvToplam.Height = dgvToplam.RowTemplate.Height + 1;
            int satirlar = dgvHasarOrani.Rows.Count == 0 ? 120 : dgvHasarOrani.Rows.Count * dgvHasarOrani.RowTemplate.Height;
            int bosYer = tabHasar.ClientSize.Height - pnlHasarUst.Height - lblHasarOzet.Height - dgvToplam.Height;
            dgvHasarOrani.Height = Math.Max(dgvHasarOrani.ColumnHeadersHeight + dgvHasarOrani.RowTemplate.Height,
                Math.Min(dgvHasarOrani.ColumnHeadersHeight + satirlar + 1, bosYer));
        }

        private void HasarOraniRaporu()
        {
            try
            {
                DataTable turler = raporlar.HasarOraniRaporu();   // son satır genel toplamdır
                DataTable toplam = turler.Clone();
                toplam.ImportRow(turler.Rows[turler.Rows.Count - 1]);
                turler.Rows.RemoveAt(turler.Rows.Count - 1);
                toplam.Rows[0]["Tür"] = "Toplam";

                ListeYardimcisi.BosDurum(dgvHasarOrani, "Henüz veri yok", "Poliçe eklendiğinde hasar oranı burada görünür.");
                ListeYardimcisi.Bagla(dgvHasarOrani, turler, "Tür");
                dgvToplam.DataSource = toplam;
                foreach (DataGridView g in new[] { dgvHasarOrani, dgvToplam })
                {
                    ListeBicimi.Basliklar(g);
                    ListeBicimi.Para(g, "Toplam Prim", "Talep Tutarı", "Ödenen Hasar");
                    g.Columns["Hasar Oranı (%)"].DefaultCellStyle.Format = "N1";
                    SayisalSutunlariHizala(g);
                }
                HasarTablosunuBoyutla();

                string oran = Convert.ToDecimal(toplam.Rows[0]["Hasar Oranı (%)"]).ToString("N1", ListeBicimi.Tr);
                lblHasarOzet.ForeColor = Tema.Metin;
                lblHasarOzet.Text = "Genel hasar oranı: %" + oran + " (100 TL primin " + oran + " TL'si hasar olarak ödendi)";
            }
            catch (Exception ex)
            {
                lblHasarOzet.ForeColor = Tema.Hata;
                lblHasarOzet.Text = ListeBicimi.Yuklenemedi(dgvHasarOrani, "Hasar oranı", ex);
            }
        }

        /// <summary>Hasar oranı %100'ü aşarsa kırmızı (zarar), %70'i aşarsa turuncu, altındaysa yeşil.</summary>
        private void dgvHasarOrani_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            DataGridView g = (DataGridView)sender;
            if (e.RowIndex < 0 || g.Columns[e.ColumnIndex].Name != "Hasar Oranı (%)" || e.Value == null || e.Value == DBNull.Value) return;
            decimal oran = Convert.ToDecimal(e.Value);
            ListeBicimi.Renk(e, oran > 100 ? Tema.Hata : oran > 70 ? Tema.Uyari : Tema.Basari);
        }

        // ---------------- Ortak ----------------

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
