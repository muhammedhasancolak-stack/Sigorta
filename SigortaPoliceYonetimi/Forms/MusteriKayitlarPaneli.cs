using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Müşteri panelinde poliçe, hasar ve ödeme listeleri. Salt okunurdur; yalnız müşterinin kendi kayıtları görünür.</summary>
    public class MusteriKayitlarPaneli : UserControl
    {
        private const string Policeler = "Poliçelerim", Hasarlar = "Hasarlarım", Odemeler = "Ödemelerim";

        private readonly string sayfa;
        private readonly MusteriPanelIslemleri islemler = new MusteriPanelIslemleri();
        private bool bagli = true;

        private readonly Panel pnlUst = new Panel { Name = "pnlUst", Dock = DockStyle.Top, Height = 54, TabIndex = 0 };
        private readonly Panel pnlAlt = new Panel { Name = "pnlAlt", Dock = DockStyle.Bottom, Height = 50, TabIndex = 2 };
        private readonly Label lblAra = new Label { Text = "Ara:", AutoSize = true, TabIndex = 0 };
        private readonly TextBox txtAra = new TextBox { Name = "txtAra", Width = 260, TabIndex = 1 };
        private readonly Label lblBilgi = new Label { Name = "lblBilgi", AutoSize = true };
        private readonly Label lblKayitSayisi = new Label { Name = "lblKayitSayisi", AutoSize = true, Location = new Point(12, 17) };
        private readonly Button btnIslem = new Button { Name = "btnIslem", Size = new Size(150, 32), Visible = false, TabIndex = 1 };
        private readonly Button btnBagla = new Button { Name = "btnBagla", Text = "Poliçelerimi bağla", Size = new Size(170, 32), Visible = false, TabIndex = 0 };
        private readonly TextBox txtAyrinti = new TextBox
        {
            Name = "txtAyrinti", Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None,
            AccessibleName = "Seçilen hasarın açıklaması ve karar notu"
        };
        private readonly DataGridView tablo = new DataGridView
        {
            Name = "dgvKayitlar", Dock = DockStyle.Fill, ReadOnly = true, MultiSelect = false, RowHeadersVisible = false,
            AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None, TabIndex = 1
        };

        /// <param name="sayfa">Menü anahtarı: "Poliçelerim", "Hasarlarım" ya da "Ödemelerim".</param>
        public MusteriKayitlarPaneli(string sayfa)
        {
            this.sayfa = sayfa;
            Text = sayfa;
            Dock = DockStyle.Fill;
            Font = Tema.Yazi;
            BackColor = Tema.SayfaZemini;

            pnlUst.BackColor = pnlAlt.BackColor = Tema.Yuzey;
            foreach (Label l in new[] { lblAra, lblBilgi, lblKayitSayisi }) { l.BackColor = Tema.Yuzey; l.ForeColor = Tema.Metin; }
            lblBilgi.ForeColor = Tema.IkincilMetin;
            txtAra.BackColor = Tema.Yuzey;
            txtAra.ForeColor = Tema.Metin;
            pnlUst.Controls.AddRange(new Control[] { lblAra, txtAra, lblBilgi });
            pnlAlt.Controls.AddRange(new Control[] { lblKayitSayisi, btnIslem, btnBagla });
            // Hasarlarım: seçilen hasarın uzun yazıları tablonun altında tam okunur
            Panel pnlAyrinti = new Panel { Dock = DockStyle.Bottom, Height = 88, Padding = new Padding(14, 10, 8, 6), BackColor = Tema.SatirZemini, Visible = sayfa == Hasarlar, TabIndex = 3 };
            txtAyrinti.BackColor = Tema.SatirZemini;
            txtAyrinti.ForeColor = Tema.Metin;
            pnlAyrinti.Controls.Add(txtAyrinti);
            txtAyrinti.Resize += (s, e) => AyrintiKaydirmasi();
            Controls.AddRange(new Control[] { tablo, pnlUst, pnlAyrinti, pnlAlt });

            Tema.TabloBoya(tablo);
            Tema.ButonBoya(btnBagla, Tema.ButonTuru.Birincil);
            btnIslem.Text = sayfa == Hasarlar ? "Hasar bildir" : "PDF indir";
            Tema.ButonBoya(btnIslem, sayfa == Hasarlar ? Tema.ButonTuru.Birincil : Tema.ButonTuru.Ikincil);
            Tema.ButonaIkonKoy(btnIslem, sayfa == Hasarlar ? Tema.Ikon.Ekle : Tema.Ikon.Belge);
            lblBilgi.Text = sayfa == Odemeler ? "Ödeme için acentenize başvurun; buradan ödeme alınmaz."
                : sayfa == Policeler ? "Belgeyi indirmek için poliçeye çift tıklayın." : "Seçilen hasarın açıklaması ve karar notu tablonun altında yazar.";
            KutuCercevesi.Yerlestir(txtAra);
            UstuDiz();
            pnlAlt.Resize += (s, e) => AltiDiz();

            tablo.CellFormatting += Hucre_Bicimle;
            tablo.CellPainting += OdemeRozetiCiz;
            tablo.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) SatiriAc(); };
            tablo.SelectionChanged += (s, e) => DugmeleriAyarla();
            btnIslem.Click += (s, e) => { if (sayfa == Hasarlar) HasarBildir(); else PdfIndir(); };
            btnBagla.Click += (s, e) => Bagla();
            ListeYardimcisi.GecikmeliArama(txtAra, Listele);
            ListeYardimcisi.Kisayollar(this, tablo, txtAra, Listele, SatiriAc, null);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Listele();
        }

        // ---------------- Yerleşim ----------------

        private void UstuDiz()
        {
            lblAra.Location = new Point(12, (pnlUst.Height - lblAra.PreferredHeight) / 2);
            txtAra.Location = new Point(12 + lblAra.PreferredWidth + 8 + KutuCercevesi.PayX, (pnlUst.Height - txtAra.Height) / 2);
            lblBilgi.Location = new Point(txtAra.Right + KutuCercevesi.PayX + 16, (pnlUst.Height - lblBilgi.PreferredHeight) / 2);
        }

        /// <summary>Düğmeler sağa yaslı; aynı anda yalnız biri görünür.</summary>
        private void AltiDiz()
        {
            foreach (Button b in new[] { btnIslem, btnBagla }) b.Location = new Point(pnlAlt.ClientSize.Width - b.Width - 12, 9);
        }

        // ---------------- Listeleme ----------------

        private void Listele()
        {
            try
            {
                bagli = islemler.BagliMi();
                DataTable t = Suz(sayfa == Policeler ? islemler.Policelerim() : sayfa == Hasarlar ? islemler.Hasarlarim() : islemler.Odemelerim(), txtAra.Text);
                BosYaziyiAyarla();
                ListeYardimcisi.Bagla(tablo, t, sayfa == Policeler ? "PoliceId" : sayfa == Hasarlar ? "HasarId" : "Poliçe No");
                SutunlariBicimle();
                lblKayitSayisi.Text = t.Rows.Count + " kayıt" + BorcYazisi(t);
                lblKayitSayisi.ForeColor = Tema.Metin;
            }
            catch (Exception ex)
            {
                lblKayitSayisi.Text = ListeBicimi.Yuklenemedi(tablo, sayfa, ex);
                lblKayitSayisi.ForeColor = Tema.Hata;
            }
            DugmeleriAyarla();
        }

        private void BosYaziyiAyarla()
        {
            if (!bagli)
                ListeYardimcisi.BosDurum(tablo, "Poliçeleriniz henüz bağlı değil", "“Poliçelerimi bağla” ile TC kimlik ve poliçe numaranızı girin.");
            else if (txtAra.Text.Trim() != "")
                ListeYardimcisi.BosDurum(tablo, "Kayıt bulunamadı", "Aramayı temizleyip yeniden deneyin.");
            else if (sayfa == Hasarlar)
                ListeYardimcisi.BosDurum(tablo, "Hasar bildiriminiz yok", "Bir hasar olduğunda “Hasar bildir” ile bildirebilirsiniz.");
            else
                ListeYardimcisi.BosDurum(tablo, sayfa == Policeler ? "Poliçeniz yok" : "Ödemeniz yok", "Acenteniz poliçe düzenlediğinde burada görünür.");
        }

        /// <summary>Aranan yazı, satırın herhangi bir yazı sütununda geçiyorsa satır kalır (Türkçe büyük/küçük harf duyarsız).</summary>
        private static DataTable Suz(DataTable t, string aranan)
        {
            aranan = (aranan ?? "").Trim();
            if (aranan == "") return t;
            DataTable sonuc = t.Clone();
            foreach (DataRow r in t.Rows)
                foreach (DataColumn c in t.Columns)
                {
                    if (c.DataType != typeof(string)) continue;
                    if (ListeBicimi.Tr.CompareInfo.IndexOf(Tema.DurumAdi(r[c].ToString()), aranan, System.Globalization.CompareOptions.IgnoreCase) < 0) continue;
                    sonuc.ImportRow(r);
                    break;
                }
            return sonuc;
        }

        private string BorcYazisi(DataTable t)
        {
            if (sayfa != Odemeler) return "";
            decimal borc = 0m;
            foreach (DataRow r in t.Rows)
                if (r["Durum"].ToString() != Odeme.Odendi) borc += (decimal)r["Tutar"];
            return borc > 0 ? " · ödenmemiş " + ListeBicimi.ParaYaz(borc) : "";
        }

        /// <summary>Sabit sütunların toplamı 1366 pencerede kalan alana sığar; uzun yazılı sütunlar kalan yeri paylaşır.</summary>
        private void SutunlariBicimle()
        {
            DataGridView g = tablo;
            ListeBicimi.Basliklar(g);
            ListeBicimi.Sabit(g, "Poliçe No", 124);
            ListeBicimi.Sabit(g, "Tür", 74);
            ListeBicimi.Sabit(g, "Durum", 130);
            if (sayfa == Policeler)
            {
                ListeBicimi.Gizle(g, "PoliceId");
                ListeBicimi.Esnek(g, "Sigorta Konusu", 140, 100);
                ListeBicimi.Sabit(g, "Başlangıç", 96);
                ListeBicimi.Sabit(g, "Bitiş", 96);
                ListeBicimi.Sabit(g, "Kalan Gün", 118);
                ListeBicimi.Sabit(g, "Teminat", 116);
                ListeBicimi.Sabit(g, "Prim", 100);
                ListeBicimi.Tarih(g, "Başlangıç", "Bitiş");
                ListeBicimi.Para(g, "Teminat", "Prim");
                Tema.SutunHizala(g, DataGridViewContentAlignment.MiddleRight, "Kalan Gün");
            }
            else if (sayfa == Hasarlar)
            {
                ListeBicimi.Gizle(g, "HasarId", "Bildirim Tarihi");
                ListeBicimi.Sabit(g, "Hasar Tarihi", 104);
                ListeBicimi.Sabit(g, "Talep", 110);
                ListeBicimi.Sabit(g, "Onaylanan", 110);
                ListeBicimi.Esnek(g, "Karar Notu", 130, 100);
                ListeBicimi.Esnek(g, "Açıklama", 130, 100);
                ListeBicimi.Tarih(g, "Hasar Tarihi");
                ListeBicimi.Para(g, "Talep", "Onaylanan");
            }
            else
            {
                ListeBicimi.Esnek(g, "Poliçe No", 120, 100);
                ListeBicimi.Sabit(g, "Taksit", 84);
                ListeBicimi.Sabit(g, "Vade", 96);
                ListeBicimi.Sabit(g, "Tutar", 110);
                ListeBicimi.Sabit(g, "Ödenen", 110);
                ListeBicimi.Sabit(g, "Gecikme", 96);
                ListeBicimi.Sabit(g, "Ödeme Tarihi", 112);
                ListeBicimi.Sabit(g, "Ödeme Türü", 120);
                ListeBicimi.Tarih(g, "Vade", "Ödeme Tarihi");
                ListeBicimi.Para(g, "Tutar", "Ödenen");
                Tema.SutunHizala(g, DataGridViewContentAlignment.MiddleRight, "Gecikme");
            }
        }

        private void Hucre_Bicimle(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || !(e.Value is int)) return;
            string sutun = tablo.Columns[e.ColumnIndex].Name;
            if (sutun == "Kalan Gün")
                ListeBicimi.KalanGun(e, Convert.ToString(tablo.Rows[e.RowIndex].Cells["Durum"].Value) == "Iptal");
            else if (sutun == "Gecikme")
            {
                e.Value = e.Value + " gün";
                e.FormattingApplied = true;
                ListeBicimi.Renk(e, Tema.Hata);
            }
        }

        /// <summary>Ödeme durumunun rozeti (Ödemeler sayfasıyla aynı görünüm); poliçe ve hasar durumlarını Tema çizer.</summary>
        private void OdemeRozetiCiz(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (sayfa != Odemeler || e.Handled || e.RowIndex < 0 || e.ColumnIndex < 0 || tablo.Columns[e.ColumnIndex].Name != "Durum") return;
            string yazi = Convert.ToString(e.FormattedValue);
            Color renk = yazi == Odeme.Odendi ? Tema.Basari : yazi == Odeme.Gecikmis ? Tema.Hata : Tema.Uyari;
            Color zemin = yazi == Odeme.Odendi ? Tema.BasariZemini : yazi == Odeme.Gecikmis ? Tema.HataZemini : Tema.UyariZemini;
            e.PaintBackground(e.CellBounds, (e.State & DataGridViewElementStates.Selected) != 0);
            e.Paint(e.CellBounds, DataGridViewPaintParts.Border);
            Size boy = TextRenderer.MeasureText(e.Graphics, yazi, Tema.KalinYazi, Size.Empty, TextFormatFlags.NoPadding);
            int yuk = boy.Height + 8;
            Rectangle r = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + (e.CellBounds.Height - yuk) / 2, boy.Width + 22, yuk);
            GraphicsState onceki = e.Graphics.Save();
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath yol = Tema.YuvarlakYol(r, yuk / 2f))
            using (SolidBrush b = new SolidBrush(zemin))
            using (Pen p = new Pen(Tema.RozetKenari(zemin, renk)))
            {
                e.Graphics.FillPath(b, yol);
                e.Graphics.DrawPath(p, yol);
            }
            e.Graphics.Restore(onceki);
            TextRenderer.DrawText(e.Graphics, yazi, Tema.KalinYazi, r, renk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            e.Handled = true;
        }

        // ---------------- İşlemler ----------------

        private void DugmeleriAyarla()
        {
            btnBagla.Visible = !bagli;
            btnIslem.Visible = bagli && sayfa != Odemeler;
            DataGridViewRow r = ListeBicimi.SeciliSatir(tablo);
            btnIslem.Enabled = sayfa == Hasarlar || r != null;
            AltiDiz();
            if (sayfa != Hasarlar) return;
            txtAyrinti.Text = r == null || !tablo.Columns.Contains("Karar Notu") ? "" : HasarAyrintisi(r);
            AyrintiKaydirmasi();
        }

        /// <summary>Ayrıntı alanında kaydırma çubuğu yalnız yazı sığmayınca görünür.</summary>
        private void AyrintiKaydirmasi()
        {
            if (txtAyrinti.Height < 20) return;   // daha yerleşmedi; boyutu verilince yeniden bakılır
            int boy = TextRenderer.MeasureText(txtAyrinti.Text, txtAyrinti.Font, new Size(Math.Max(50, txtAyrinti.Width - 24), int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height;
            ScrollBars gerekli = boy > txtAyrinti.Height ? ScrollBars.Vertical : ScrollBars.None;
            if (txtAyrinti.ScrollBars != gerekli) txtAyrinti.ScrollBars = gerekli;
        }

        private static string HasarAyrintisi(DataGridViewRow r)
        {
            string not = Convert.ToString(r.Cells["Karar Notu"].Value);
            bool bekliyor = Convert.ToString(r.Cells["Durum"].Value) == Hasar.Beklemede;
            return "Açıklama: " + r.Cells["Açıklama"].Value + Environment.NewLine
                + (bekliyor ? "Bildiriminiz inceleniyor; karar verilince burada görünür." : "Karar notu: " + (not == "" ? "Not yazılmamış." : not));
        }

        /// <summary>Çift tıklama ve Enter: Poliçelerim'de seçili poliçenin belgesi. Diğer sayfalarda açılacak bir şey yoktur.</summary>
        private void SatiriAc()
        {
            if (sayfa == Policeler) PdfIndir();
        }

        private void PdfIndir()
        {
            DataGridViewRow r = ListeBicimi.SeciliSatir(tablo);
            if (r == null) return;
            ListeBicimi.Calistir(FindForm(), "Belge hazırlanamadı", () =>
            {
                // Sahiplik burada denetlenir: başkasının poliçesi nesne olarak hiç alınamaz
                Police p = islemler.PoliceBilgisi(Convert.ToInt32(r.Cells["PoliceId"].Value));
                Musteri m = islemler.Bilgilerim();
                DisariAktarma.DosyaKaydet("PDF dosyası (*.pdf)|*.pdf", "Police_" + p.PoliceNo, yol => BelgePdf.PoliceBelgesi(yol, p, m));
            });
        }

        private void HasarBildir()
        {
            ListeBicimi.Calistir(FindForm(), "Hasar bildirimi açılamadı", () =>
            {
                using (MusteriHasarForm f = new MusteriHasarForm())
                    if (f.ShowDialog(FindForm()) == DialogResult.OK) Listele();
            });
        }

        private void Bagla()
        {
            ListeBicimi.Calistir(FindForm(), "Poliçe bağlanamadı", () =>
            {
                using (MusteriBaglaForm f = new MusteriBaglaForm())
                    if (f.ShowDialog(FindForm()) == DialogResult.OK) Listele();
            });
        }
    }
}
