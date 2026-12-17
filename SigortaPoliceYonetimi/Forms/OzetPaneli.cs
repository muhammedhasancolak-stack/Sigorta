using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Ana pencerede açılışta görünen özet ekranı: karşılama, 4 sayı kartı, hızlı işlemler,
    /// bitişi yaklaşan poliçeler ve bekleyen hasarlar. Kontroller kodla oluşturulur.
    /// </summary>
    public class OzetPaneli : UserControl
    {
        /// <summary>Kullanıcı bir listeye geçmek istediğinde ana pencereye haber verir (ör. "Hasarlar").</summary>
        public event Action<string> SayfaIstendi;

        private readonly Label lblMerhaba = new Label();
        private readonly Label lblTarih = new Label();
        private readonly SayiKarti kartPolice, kartHasar, kartPrim, kartYaklasan;
        private readonly DataGridView dgvYaklasan = new DataGridView();
        private readonly DataGridView dgvHasar = new DataGridView();
        private static readonly CultureInfo Tr = new CultureInfo("tr-TR");

        public OzetPaneli()
        {
            Dock = DockStyle.Fill;
            BackColor = Tema.SayfaZemini;
            Font = Tema.Yazi;
            Padding = new Padding(26, 0, 26, 18);
            DoubleBuffered = true;

            // Satırlar: karşılama, kartlar, hızlı işlemler, listeler
            TableLayoutPanel duzen = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Tag = Tema.TemaDisi };
            duzen.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            duzen.RowStyles.Add(new RowStyle(SizeType.Absolute, 118));
            duzen.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            duzen.BackColor = Tema.SayfaZemini;
            Controls.Add(duzen);

            // 1) Karşılama
            Panel ust = new Panel { Dock = DockStyle.Fill, BackColor = Tema.SayfaZemini };
            lblMerhaba.Font = new Font("Segoe UI Semibold", 17F);
            lblMerhaba.ForeColor = Tema.KoyuAna;
            lblMerhaba.AutoSize = true;
            lblMerhaba.Location = new Point(0, 0);
            lblTarih.ForeColor = Tema.IkincilMetin;
            lblTarih.Font = new Font("Segoe UI", 10F);
            lblTarih.AutoSize = true;
            lblTarih.Location = new Point(2, 36);
            ust.Controls.Add(lblMerhaba);
            ust.Controls.Add(lblTarih);
            duzen.Controls.Add(ust, 0, 0);

            // 2) Sayı kartları
            TableLayoutPanel kartlar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Tema.SayfaZemini };
            for (int i = 0; i < 4; i++) kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            kartPolice = new SayiKarti(Tema.Ikon.Belge, "Aktif poliçe", Tema.Ana);
            kartHasar = new SayiKarti(Tema.Ikon.Uyari, "Bekleyen hasar", Tema.Uyari);
            kartPrim = new SayiKarti(Tema.Ikon.Hesap, "Aktif poliçe primi", Tema.Basari);
            kartYaklasan = new SayiKarti(Tema.Ikon.Takvim, "30 gün içinde bitecek", Tema.Hata);
            kartHasar.Click += (s, e) => SayfaIste("Hasarlar");
            kartPolice.Click += (s, e) => SayfaIste("Poliçeler");
            kartHasar.Cursor = kartPolice.Cursor = Cursors.Hand;
            foreach (SayiKarti k in new[] { kartPolice, kartHasar, kartPrim, kartYaklasan }) kartlar.Controls.Add(k);
            duzen.Controls.Add(kartlar, 0, 1);

            // 3) Hızlı işlemler (rol bazlı)
            FlowLayoutPanel hizli = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Tema.SayfaZemini, Padding = new Padding(0, 14, 0, 0) };
            bool acente = Oturum.Aktif == null || Oturum.Yetkili(KullaniciRolu.Acente);
            if (acente)
            {
                hizli.Controls.Add(HizliButon("btnYeni", "Yeni poliçe", 150, (s, e) => Ac(new PoliceDetayForm())));
                hizli.Controls.Add(HizliButon("btnMusteri", "Yeni müşteri", 150, (s, e) => Ac(new MusteriDetayForm())));
                hizli.Controls.Add(HizliButon("btnHasarBildir", "Hasar bildir", 150, (s, e) => Ac(new HasarDetayForm())));
                hizli.Controls.Add(HizliButon("btnTelefon", "Telefonla bildir (QR)", 200, (s, e) => { QrForm.HasarBildirimIcin(FindForm()); Yenile(); }));
            }
            else
            {
                hizli.Controls.Add(HizliButon("btnIncele", "Bekleyen hasarları incele", 220, (s, e) => SayfaIste("Hasarlar")));
            }
            duzen.Controls.Add(hizli, 0, 2);

            // 4) İki liste yan yana
            TableLayoutPanel listeler = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Tema.SayfaZemini };
            listeler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            listeler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            listeler.Controls.Add(ListeKutusu("Bitişi yaklaşan poliçeler (30 gün)", dgvYaklasan), 0, 0);
            listeler.Controls.Add(ListeKutusu("Bekleyen hasarlar", dgvHasar), 1, 0);
            dgvHasar.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) HasarAc(e.RowIndex); };
            duzen.Controls.Add(listeler, 0, 3);

            Tema.TabloBoya(dgvYaklasan);
            Tema.TabloBoya(dgvHasar);
            foreach (Control b in hizli.Controls) Tema.ButonBoya((Button)b);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Yenile();
        }

        /// <summary>Kartları ve listeleri veritabanından yeniden okur.</summary>
        public void Yenile()
        {
            DateTime bugun = DateTime.Today;
            lblMerhaba.Text = Oturum.Aktif == null ? "Hoş geldiniz" : "Hoş geldiniz, " + Oturum.Aktif.AdSoyad;
            lblTarih.Text = bugun.ToString("d MMMM yyyy, dddd", Tr) + (Oturum.Aktif == null ? "" : "  ·  " + Oturum.Aktif.RolAdi);

            try
            {
                RaporIslemleri rapor = new RaporIslemleri();
                DataRow o = rapor.Ozet();
                kartPolice.Deger = Convert.ToInt32(o["AktifPolice"]).ToString();
                kartHasar.Deger = Convert.ToInt32(o["BekleyenHasar"]).ToString();
                kartPrim.Deger = Convert.ToDecimal(o["ToplamPrim"]).ToString("N0", Tr) + " ₺";
                kartYaklasan.Deger = Convert.ToInt32(o["YaklasanPolice"]).ToString();

                DataTable yaklasan = rapor.BitisiYaklasanlar(30, false);
                foreach (string sutun in new[] { "Telefon", "Sigorta Konusu" })
                    if (yaklasan.Columns.Contains(sutun)) yaklasan.Columns.Remove(sutun);
                dgvYaklasan.DataSource = yaklasan;

                DataTable hasarlar = new HasarIslemleri().Listele(Hasar.Beklemede, "");
                dgvHasar.DataSource = hasarlar;
                foreach (DataGridViewColumn c in dgvHasar.Columns)
                    c.Visible = c.Name == "Poliçe No" || c.Name == "Müşteri" || c.Name == "Talep" || c.Name == "Kaynak";

                foreach (DataGridView g in new[] { dgvYaklasan, dgvHasar })
                    foreach (DataGridViewColumn c in g.Columns)
                    {
                        if (c.ValueType == typeof(decimal))
                        {
                            c.DefaultCellStyle.Format = "N2";
                            c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                        }
                        else if (c.ValueType == typeof(DateTime)) c.DefaultCellStyle.Format = "dd.MM.yyyy";
                    }
            }
            catch (Exception ex)
            {
                kartPolice.Deger = kartHasar.Deger = kartPrim.Deger = kartYaklasan.Deger = "–";
                lblTarih.Text = "Özet yüklenemedi: " + ex.Message;
            }
        }

        private void SayfaIste(string sayfa)
        {
            if (SayfaIstendi != null) SayfaIstendi(sayfa);
        }

        /// <summary>Ekle formunu ayrı pencerede açar (hocanın şartı), kapanınca özeti yeniler.</summary>
        private void Ac(Form frm)
        {
            using (frm) frm.ShowDialog(FindForm());
            Yenile();
        }

        private void HasarAc(int satir)
        {
            object id = dgvHasar.Rows[satir].Cells["HasarId"].Value;
            if (id == null) return;
            Ac(new HasarDetayForm(Convert.ToInt32(id)));
        }

        private Button HizliButon(string ad, string yazi, int genislik, EventHandler tiklaninca)
        {
            Button b = new Button { Name = ad, Text = yazi, Size = new Size(genislik, 38), Margin = new Padding(0, 0, 10, 0) };
            b.Click += tiklaninca;
            return b;
        }

        /// <summary>Başlıklı, kenarlıklı liste kutusu.</summary>
        private Control ListeKutusu(string baslik, DataGridView g)
        {
            Panel kutu = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Yuzey, Margin = new Padding(0, 8, 12, 0), Padding = new Padding(1) };
            kutu.Paint += (s, e) =>
            {
                using (Pen p = new Pen(Tema.Kenarlik)) e.Graphics.DrawRectangle(p, 0, 0, kutu.Width - 1, kutu.Height - 1);
            };
            Label lbl = new Label
            {
                Text = baslik, Dock = DockStyle.Top, Height = 38, Padding = new Padding(12, 0, 0, 0),
                TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI Semibold", 10.5F), ForeColor = Tema.KoyuAna
            };
            g.Dock = DockStyle.Fill;
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.MultiSelect = false;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            kutu.Controls.Add(g);
            kutu.Controls.Add(lbl);
            return kutu;
        }

        /// <summary>İkonlu, yuvarlak köşeli sayı kartı.</summary>
        private class SayiKarti : Control
        {
            private readonly char ikon;
            private readonly string baslik;
            private readonly Color vurgu;
            private string deger = "…";

            public SayiKarti(char ikon, string baslik, Color vurgu)
            {
                this.ikon = ikon;
                this.baslik = baslik;
                this.vurgu = vurgu;
                Dock = DockStyle.Fill;
                Margin = new Padding(0, 4, 12, 4);
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
                BackColor = Color.Transparent;
            }

            public string Deger
            {
                get { return deger; }
                set { deger = value; Invalidate(); }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
                using (GraphicsPath yol = Tema.YuvarlakDikdortgen(r, 10))
                using (SolidBrush zemin = new SolidBrush(Tema.Yuzey))
                using (Pen kenar = new Pen(Tema.Kenarlik))
                {
                    g.FillPath(zemin, yol);
                    g.DrawPath(kenar, yol);
                }

                // ikon dairesi
                Rectangle daire = new Rectangle(16, 16, 36, 36);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(Tema.Koyu ? 60 : 28, vurgu))) g.FillEllipse(b, daire);
                using (Bitmap ik = Tema.IkonResmi(ikon, vurgu, 20)) g.DrawImage(ik, daire.X + 8, daire.Y + 8);

                TextRenderer.DrawText(g, baslik, Tema.Yazi, new Point(62, 18), Tema.IkincilMetin);
                using (Font f = new Font("Segoe UI Semibold", 18F))
                    TextRenderer.DrawText(g, deger, f, new Point(58, 38), Tema.Metin);
            }
        }
    }
}
