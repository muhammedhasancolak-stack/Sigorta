using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Ana pencerede açılışta görünen özet ekranı (0.9 maketi): karşılama ve hızlı işlemler, 4 ikonlu sayı kartı,
    /// solda alt alta "bitişi yaklaşan poliçeler" ve "bekleyen hasarlar", sağda poliçe dağılımı halka grafiği.
    /// Kartlar içerikleri kadar uzar; veri artarsa aşağı doğru büyür, sayfa kaydırılır. Kontroller kodla oluşturulur.
    /// </summary>
    public class OzetPaneli : UserControl
    {
        /// <summary>Kullanıcı bir listeye geçmek istediğinde ana pencereye haber verir (ör. "Hasarlar").</summary>
        public event Action<string> SayfaIstendi;

        private static readonly CultureInfo Tr = new CultureInfo("tr-TR");
        private static readonly Color[] GrafikRenkleri =
            { ColorTranslator.FromHtml("#0E7C5A"), ColorTranslator.FromHtml("#43B794"), ColorTranslator.FromHtml("#E2A93B"),
              ColorTranslator.FromHtml("#6C9BD2"), ColorTranslator.FromHtml("#B07CC6") };

        // Sayfa her açıldığında yeniden oluşturulmasın diye bir kez oluşturulan yazı tipleri
        private static readonly Font MerhabaYazisi = new Font("Segoe UI Semibold", 17F);
        private static readonly Font TarihYazisi = new Font("Segoe UI", 10F);
        private static readonly Font KartBaslikYazisi = new Font("Segoe UI Semibold", 11F);

        private readonly Label lblMerhaba = new Label();
        private readonly Label lblTarih = new Label();
        private readonly FlowLayoutPanel hizli = new FlowLayoutPanel();
        private readonly SayiKarti kartPolice, kartHasar, kartPrim, kartYaklasan;
        private readonly KartPanel kutuYaklasan, kutuHasar, kutuGrafik;
        private readonly DataGridView dgvYaklasan = new DataGridView();
        private readonly DataGridView dgvHasar = new DataGridView();
        private readonly Chart grafik = new Chart();
        private readonly Panel efsane = new Panel();

        public OzetPaneli()
        {
            Dock = DockStyle.Fill;
            BackColor = Tema.SayfaZemini;
            Font = Tema.Yazi;
            DoubleBuffered = true;
            AutoScroll = true;

            // Karşılama
            lblMerhaba.Font = MerhabaYazisi;
            lblMerhaba.ForeColor = Tema.Metin;
            lblMerhaba.AutoSize = true;
            lblTarih.ForeColor = Tema.IkincilMetin;
            lblTarih.Font = TarihYazisi;
            lblTarih.AutoSize = true;
            Controls.Add(lblMerhaba);
            Controls.Add(lblTarih);

            // Hızlı işlemler (rol bazlı), sağa yaslı
            hizli.FlowDirection = FlowDirection.RightToLeft;
            hizli.WrapContents = false;
            hizli.AutoSize = true;
            // GrowAndShrink şart: varsayılan GrowOnly, panelin 100 px'lik ilk yüksekliğini korur ve
            // butonların altındaki boş (opak) alan sayı kartlarının üstünü kapatır.
            hizli.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            hizli.Padding = Padding.Empty;
            hizli.Margin = Padding.Empty;
            hizli.BackColor = Tema.SayfaZemini;
            bool acente = Oturum.Yetkili(KullaniciRolu.Acente);
            if (acente)
            {
                hizli.Controls.Add(HizliButon("btnYeni", "Yeni poliçe", 140, (s, e) => Ac(() => new PoliceDetayForm())));
                hizli.Controls.Add(HizliButon("btnMusteri", "Yeni müşteri", 140, (s, e) => Ac(() => new MusteriDetayForm())));
                hizli.Controls.Add(HizliButon("btnHasarBildir", "Hasar bildir", 140, (s, e) => Ac(() => new HasarDetayForm())));
                hizli.Controls.Add(HizliButon("btnTelefon", "Telefonla bildir (QR)", 190, (s, e) => TelefonlaBildir()));
            }
            else
            {
                hizli.Controls.Add(HizliButon("btnIncele", "Bekleyen hasarları incele", 220, (s, e) => SayfaIste("Hasarlar")));
            }
            Controls.Add(hizli);

            // Sayı kartları
            kartPolice = new SayiKarti(Tema.Ikon.Belge, "Aktif poliçe", Tema.Ana, Tema.BasariZemini);
            kartHasar = new SayiKarti(Tema.Ikon.Uyari, "Bekleyen hasar", Tema.Uyari, Tema.UyariZemini);
            kartPrim = new SayiKarti(Tema.Ikon.Hesap, "Aktif poliçe primi", Tema.Ana, Tema.BasariZemini);
            kartYaklasan = new SayiKarti(Tema.Ikon.Takvim, "30 gün içinde bitecek", Tema.Hata, Tema.HataZemini);
            kartPolice.Click += (s, e) => SayfaIste("Poliçeler");
            kartHasar.Click += (s, e) => SayfaIste("Hasarlar");
            kartPrim.Click += (s, e) => SayfaIste("Prim listesi");
            kartYaklasan.Click += (s, e) => { PoliceListeForm.YaklasanlarlaAc(); SayfaIste("Poliçeler"); };
            foreach (SayiKarti k in new[] { kartPolice, kartHasar, kartPrim, kartYaklasan }) Controls.Add(k);

            // Listeler ve grafik
            kutuYaklasan = ListeKutusu("Bitişi yaklaşan poliçeler (30 gün)", dgvYaklasan);
            kutuHasar = ListeKutusu("Bekleyen hasarlar", dgvHasar);
            SatirAcilir(dgvYaklasan, YaklasanAc);
            SatirAcilir(dgvHasar, HasarAc);
            dgvYaklasan.CellFormatting += (s, e) =>
            {
                if (e.RowIndex >= 0 && dgvYaklasan.Columns[e.ColumnIndex].Name == "Kalan Gün") ListeBicimi.KalanGun(e);
            };
            kutuGrafik = GrafikKutusu();
            Controls.Add(kutuYaklasan);
            Controls.Add(kutuHasar);
            Controls.Add(kutuGrafik);

            Tema.TabloBoya(dgvYaklasan);
            Tema.TabloBoya(dgvHasar);
            foreach (Control b in hizli.Controls) Tema.ButonBoya((Button)b);
            Resize += (s, e) => Yerlestir();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Yenile();
        }

        // ---------------- Yerleşim ----------------

        /// <summary>
        /// Elle yerleşim: üstte karşılama + butonlar, altında 4 kart, en altta solda iki liste (alt alta) ve
        /// sağda 300 px grafik kartı. Kartların yüksekliği içerikleri kadardır.
        /// </summary>
        private void Yerlestir()
        {
            const int kenar = 28, aralik = 16;
            int sx = AutoScrollPosition.X, sy = AutoScrollPosition.Y;
            int genislik = Math.Max(ClientSize.Width - 2 * kenar, 900);

            lblMerhaba.Location = new Point(kenar + sx, 22 + sy);
            lblTarih.Location = new Point(kenar + 2 + sx, 58 + sy);
            hizli.Location = new Point(kenar + genislik - hizli.Width + sx, 34 + sy);
            // Dar pencerede/uzun isimde butonlar karşılama yazısına binerse butonları tarihin altına indir
            if (hizli.Left < Math.Max(lblMerhaba.Right, lblTarih.Right) + aralik)
                hizli.Location = new Point(kenar + genislik - hizli.Width + sx, lblTarih.Bottom + 10);

            // Kartlar, üst bölümün (karşılama + butonlar) gerçek altından başlar; Bottom değerleri kaydırmayı
            // zaten içerdiği için sy çıkarılır. En az 98 px (maketteki yerleşim).
            int y = Math.Max(98, Math.Max(hizli.Bottom, lblTarih.Bottom) - sy + aralik);
            int kartGen = (genislik - 3 * aralik) / 4;
            SayiKarti[] kartlar = { kartPolice, kartHasar, kartPrim, kartYaklasan };
            for (int i = 0; i < 4; i++)
                kartlar[i].SetBounds(kenar + i * (kartGen + aralik) + sx, y + sy, kartGen, 96);

            y += 96 + 28;   // kartlarla alt bölüm arasında biraz daha boşluk
            const int grafikGen = 300;
            int solGen = genislik - grafikGen - aralik;
            kutuYaklasan.SetBounds(kenar + sx, y + sy, solGen, ListeYuksekligi(dgvYaklasan));
            kutuHasar.SetBounds(kenar + sx, kutuYaklasan.Bottom - sy + aralik + sy, solGen, ListeYuksekligi(dgvHasar));
            kutuGrafik.SetBounds(kenar + solGen + aralik + sx, y + sy, grafikGen, GrafikYuksekligi());
            AutoScrollMinSize = new Size(0, Math.Max(kutuHasar.Bottom, kutuGrafik.Bottom) - sy + 24);
            KaydirmaDuzeni.YatayiTemizle(this, genislik + 2 * kenar);
        }

        /// <summary>Başlık (52) + tablo başlığı (40) + satırlar (44'er; boşken açıklama için 96) + alt boşluk.</summary>
        private static int ListeYuksekligi(DataGridView g)
        {
            return 52 + 40 + (g.Rows.Count == 0 ? 96 : g.Rows.Count * 44) + 14;
        }

        private int GrafikYuksekligi()
        {
            return 52 + 160 + efsane.Controls.Count / 3 * 34 + 20;
        }

        // ---------------- Veri ----------------

        /// <summary>Kartları, listeleri ve grafiği veritabanından yeniden okur.</summary>
        public void Yenile()
        {
            lblMerhaba.Text = Oturum.Aktif == null ? "Hoş geldiniz" : "Hoş geldiniz, " + Oturum.Aktif.AdSoyad;
            lblTarih.Text = DateTime.Today.ToString("d MMMM yyyy, dddd", Tr);
            lblTarih.ForeColor = Tema.IkincilMetin;

            try
            {
                RaporIslemleri rapor = new RaporIslemleri();
                DataRow o = rapor.Ozet();
                int aktif = Convert.ToInt32(o["AktifPolice"]), bekleyen = Convert.ToInt32(o["BekleyenHasar"]);
                int telefon = Convert.ToInt32(o["TelefonHasar"]), yaklasan = Convert.ToInt32(o["YaklasanPolice"]);
                kartPolice.Ayarla(aktif.ToString(), Convert.ToInt32(o["ToplamPolice"]) + " poliçeden", Tema.Ana);
                kartHasar.Ayarla(bekleyen.ToString(), bekleyen == 0 ? "Bekleyen yok" : "Telefondan gelen: " + telefon, Tema.Uyari);
                kartPrim.Ayarla(ListeBicimi.ParaYaz(Convert.ToDecimal(o["ToplamPrim"])), aktif + " aktif poliçe", Tema.Ana);
                kartYaklasan.Ayarla(yaklasan.ToString(), yaklasan == 0 ? "Yaklaşan yok" : "Yenileme gerekli", Tema.Hata);

                DataTable bitecek = rapor.BitisiYaklasanlar(30, false);
                ListeYardimcisi.BosDurum(dgvYaklasan, "Bitişi yaklaşan poliçe yok", "30 gün içinde bitecek poliçeler burada görünür.");
                ListeYardimcisi.Bagla(dgvYaklasan, bitecek, "PoliceId");
                ListeBicimi.Gizle(dgvYaklasan, "PoliceId", "Telefon", "Sigorta Konusu", "Tür");
                ListeBicimi.Basliklar(dgvYaklasan);
                ListeBicimi.Tarih(dgvYaklasan, "Bitiş");
                ListeBicimi.Para(dgvYaklasan, "Prim");
                Tema.SutunHizala(dgvYaklasan, DataGridViewContentAlignment.MiddleRight, "Kalan Gün");

                ListeYardimcisi.BosDurum(dgvHasar, "Bekleyen hasar yok", "Karar bekleyen hasar bildirimleri burada görünür.");
                ListeYardimcisi.Bagla(dgvHasar, new HasarIslemleri().Listele(Hasar.Beklemede, ""), "HasarId");
                foreach (DataGridViewColumn c in dgvHasar.Columns)
                    c.Visible = c.Name == "Poliçe No" || c.Name == "Müşteri" || c.Name == "Talep" || c.Name == "Kaynak";
                ListeBicimi.Basliklar(dgvHasar);
                ListeBicimi.Para(dgvHasar, "Talep");
                dgvYaklasan.ClearSelection();   // özet listelerinde açılışta seçili satır olmaz
                dgvHasar.ClearSelection();

                GrafigiDoldur(rapor.TurDagilimi());
            }
            catch (Exception ex)
            {
                foreach (SayiKarti k in new[] { kartPolice, kartHasar, kartPrim, kartYaklasan }) k.Ayarla("–", "", Tema.IkincilMetin);
                lblTarih.Text = ListeBicimi.Yuklenemedi(dgvYaklasan, "Özet", ex);
                lblTarih.ForeColor = Tema.Hata;
                ListeBicimi.Yuklenemedi(dgvHasar, "Hasarlar", null);
            }
            Yerlestir();
        }

        /// <summary>Halka grafik ve altındaki efsane: tür, renk noktası, adet. İmleçle dilimin üstüne gelince etiket çıkar.</summary>
        private void GrafigiDoldur(DataTable dagilim)
        {
            Series s = grafik.Series[0];
            s.Points.Clear();
            while (efsane.Controls.Count > 0) efsane.Controls[0].Dispose();   // Clear() eski yazıları bellekte bırakır
            int toplam = 0;
            foreach (DataRow r in dagilim.Rows) toplam += Convert.ToInt32(r["Adet"]);

            int i = 0;
            foreach (DataRow r in dagilim.Rows)
            {
                string tur = r["Tur"].ToString();
                int adet = Convert.ToInt32(r["Adet"]);
                Color renk = GrafikRenkleri[i % GrafikRenkleri.Length];
                int p = s.Points.AddXY(tur, adet);
                s.Points[p].Color = renk;
                s.Points[p].ToolTip = tur + ": " + adet + " poliçe (%" + (toplam == 0 ? 0 : adet * 100 / toplam) + ")";

                int ey = i * 34;
                Label nokta = new Label { Text = "●", ForeColor = renk, BackColor = Tema.Yuzey, AutoSize = true, Location = new Point(0, ey + 6) };
                Label ad = new Label { Text = tur, BackColor = Tema.Yuzey, ForeColor = Tema.Metin, AutoSize = false,
                    Location = new Point(18, ey), Size = new Size(170, 30), TextAlign = ContentAlignment.MiddleLeft };
                Label sayi = new Label { Text = adet.ToString(), BackColor = Tema.Yuzey, ForeColor = Tema.Metin, Font = Tema.KalinYazi,
                    AutoSize = false, Location = new Point(190, ey), Size = new Size(66, 30), TextAlign = ContentAlignment.MiddleRight };
                efsane.Controls.Add(nokta);
                efsane.Controls.Add(ad);
                efsane.Controls.Add(sayi);
                i++;
            }
            efsane.Height = i * 34;
        }

        // ---------------- Parçalar ----------------

        /// <summary>Sayfa değişince bu panel kapatılır; tıklama olayı bitsin diye istek hemen ardından iletilir.</summary>
        private void SayfaIste(string sayfa)
        {
            BeginInvoke(new Action(() => { if (SayfaIstendi != null) SayfaIstendi(sayfa); }));
        }

        /// <summary>Ekle formunu ayrı pencerede açar (hocanın şartı), kapanınca özeti yeniler.</summary>
        private void Ac(Func<Form> olustur)
        {
            ListeBicimi.Calistir(FindForm(), "Pencere açılamadı", () =>
            {
                using (Form frm = olustur()) frm.ShowDialog(FindForm());
                Yenile();
            });
        }

        private void TelefonlaBildir()
        {
            ListeBicimi.Calistir(FindForm(), "Telefonla bildirim açılamadı", () => { QrForm.HasarBildirimIcin(FindForm()); Yenile(); });
        }

        /// <summary>Bitişi yaklaşan poliçeyi Poliçeler sayfasında gösterir; yenileme oradan yapılır.</summary>
        private void YaklasanAc(DataGridViewRow satir)
        {
            PoliceListeForm.AramaylaAc(satir.Cells["Poliçe No"].Value.ToString());
            SayfaIste("Poliçeler");
        }

        private void HasarAc(DataGridViewRow satir)
        {
            int id = Convert.ToInt32(satir.Cells["HasarId"].Value);
            Ac(() => new HasarDetayForm(id));
        }

        /// <summary>Satır çift tıklamayla ya da Enter ile açılır; F5 özeti yeniler.</summary>
        private void SatirAcilir(DataGridView g, Action<DataGridViewRow> ac)
        {
            g.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) ac(g.Rows[e.RowIndex]); };
            ListeYardimcisi.Kisayollar(this, g, null, Yenile, () =>
            {
                DataGridViewRow r = ListeBicimi.SeciliSatir(g);
                if (r != null) ac(r);
            }, null);
        }

        private static Button HizliButon(string ad, string yazi, int genislik, EventHandler tiklaninca)
        {
            Button b = new Button { Name = ad, Text = yazi, Size = new Size(genislik, 38), Margin = new Padding(10, 0, 0, 0) };
            b.Click += tiklaninca;
            return b;
        }

        /// <summary>Başlıklı, yuvarlak köşeli liste kartı; tablo kartın içinde kenar boşluklu durur.</summary>
        private static KartPanel ListeKutusu(string baslik, DataGridView g)
        {
            KartPanel kutu = new KartPanel { Padding = new Padding(16, 52, 16, 14) };
            kutu.Controls.Add(new Label
            {
                Text = baslik, Location = new Point(18, 16), AutoSize = true,
                Font = KartBaslikYazisi, ForeColor = Tema.Metin, BackColor = Tema.Yuzey
            });
            g.Dock = DockStyle.Fill;
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.MultiSelect = false;
            g.ScrollBars = ScrollBars.None;   // kart içeriği kadar uzar, kaydırma sayfada
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.DataBindingComplete += (s, e) => g.ClearSelection();   // açılışta seçili satır olmasın
            kutu.Controls.Add(g);
            return kutu;
        }

        /// <summary>Poliçe dağılımı kartı: .NET'in kendi Chart kontrolüyle halka grafik + altında efsane.</summary>
        private KartPanel GrafikKutusu()
        {
            KartPanel kutu = new KartPanel();
            kutu.Controls.Add(new Label
            {
                Text = "Poliçe dağılımı", Location = new Point(18, 16), AutoSize = true,
                Font = KartBaslikYazisi, ForeColor = Tema.Metin, BackColor = Tema.Yuzey
            });

            ChartArea alan = new ChartArea("alan") { BackColor = Tema.Yuzey };
            alan.Position = new ElementPosition(0, 0, 100, 100);
            alan.InnerPlotPosition = new ElementPosition(5, 5, 90, 90);
            grafik.ChartAreas.Add(alan);
            Series s = new Series("Dagilim") { ChartType = SeriesChartType.Doughnut, ChartArea = "alan" };
            s["DoughnutRadius"] = "40";
            s["PieStartAngle"] = "270";
            s["PieLabelStyle"] = "Disabled";   // dilim yazısı yok; etiket imleçle üzerine gelince (ToolTip)
            s.BorderColor = Tema.Yuzey;
            s.BorderWidth = 2;
            grafik.Series.Add(s);
            grafik.BackColor = Tema.Yuzey;
            grafik.Location = new Point(60, 52);
            grafik.Size = new Size(180, 160);
            kutu.Controls.Add(grafik);

            efsane.BackColor = Tema.Yuzey;
            efsane.Location = new Point(20, 216);
            efsane.Width = 260;
            kutu.Controls.Add(efsane);
            return kutu;
        }

        /// <summary>
        /// İkon kutulu sayı kartı: başlık, büyük sayı ve altında renkli kısa açıklama. Düğme gibi davranır:
        /// tıklanır, Tab ile odaklanır, Enter ya da boşluk tuşuyla açılır.
        /// </summary>
        private class SayiKarti : KartPanel
        {
            private readonly char ikon;
            private readonly string baslik;
            private readonly Color vurgu, ikonZemin;
            private readonly Font sayiFont = new Font("Segoe UI Semibold", 20F);
            private readonly Font kucukFont = new Font("Segoe UI", 8.5F);
            private string deger = "…", alt = "";
            private Color altRenk;

            public SayiKarti(char ikon, string baslik, Color vurgu, Color ikonZemin)
            {
                this.ikon = ikon;
                this.baslik = baslik;
                this.vurgu = vurgu;
                this.ikonZemin = ikonZemin;
                altRenk = vurgu;
                SetStyle(ControlStyles.Selectable, true);
                TabStop = true;
                Cursor = Cursors.Hand;
                AccessibleRole = AccessibleRole.PushButton;
                AccessibleName = baslik;
            }

            protected override bool IsInputKey(Keys tus)
            {
                return tus == Keys.Enter || tus == Keys.Space || base.IsInputKey(tus);
            }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                if (e.KeyCode != Keys.Enter && e.KeyCode != Keys.Space) return;
                e.Handled = true;
                OnClick(EventArgs.Empty);
            }

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Cerceve = Tema.Ana; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Cerceve = Color.Empty; Invalidate(); }
            protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
            protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

            public void Ayarla(string deger, string alt, Color altRenk)
            {
                this.deger = deger;
                this.alt = alt;
                this.altRenk = altRenk;
                AccessibleName = baslik + ": " + deger + (alt == "" ? "" : ", " + alt);
                Invalidate();
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) { sayiFont.Dispose(); kucukFont.Dispose(); }
                base.Dispose(disposing);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);   // yuvarlak köşeli beyaz kart
                Graphics g = e.Graphics;
                Rectangle kutu = new Rectangle(20, (Height - 46) / 2, 46, 46);
                using (var yol = Tema.YuvarlakYol(kutu, 12f))
                using (SolidBrush b = new SolidBrush(ikonZemin)) g.FillPath(b, yol);
                using (Bitmap ik = Tema.IkonResmi(ikon, vurgu, 22)) g.DrawImage(ik, kutu.X + 12, kutu.Y + 12);

                int x = 80;
                TextRenderer.DrawText(g, baslik, Tema.Yazi, new Point(x, 16), Tema.IkincilMetin);
                DegeriCiz(g, x - 3);
                TextRenderer.DrawText(g, alt, kucukFont, new Point(x, 70), altRenk);

                if (Focused && ShowFocusCues)   // yalnız klavyeyle gezinirken
                {
                    using (var yol = Tema.YuvarlakYol(new RectangleF(2.5f, 2.5f, Width - 6f, Height - 6f), 12f))
                    using (Pen p = new Pen(Tema.Ana, 2f)) g.DrawPath(p, yol);
                }
            }

            /// <summary>Uzun tutar (ör. "171.250,00 TL") karta sığana kadar yazı küçültülür; alt çizgisi yerinde kalır.</summary>
            private void DegeriCiz(Graphics g, int x)
            {
                int yer = Width - x - 10;
                int tamBoy = TextRenderer.MeasureText(g, deger, sayiFont).Height;
                for (float punto = sayiFont.Size; ; punto -= 1f)
                    using (Font f = new Font(sayiFont.FontFamily, punto))
                    {
                        Size boy = TextRenderer.MeasureText(g, deger, f);
                        if (boy.Width > yer && punto > 10f) continue;
                        TextRenderer.DrawText(g, deger, f, new Point(x, 33 + (tamBoy - boy.Height) / 2), Tema.Metin);
                        return;
                    }
            }
        }
    }
}
