using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Ödemeler: taksitler, gecikmeler ve tahsilat. Poliçeler sayfasıyla aynı düzendedir.</summary>
    public class OdemeListeForm : Form
    {
        private readonly OdemeIslemleri islemler = new OdemeIslemleri();
        private readonly SatirSecimi secim;
        private string kayitYazisi = "";
        private bool yuklendi;

        private readonly Panel pnlKartlar = new Panel { Name = "pnlKartlar", Dock = DockStyle.Top, Height = 98 };
        private readonly Panel pnlUst = new Panel { Name = "pnlUst", Dock = DockStyle.Top, Height = 54, TabIndex = 0 };
        private readonly Panel pnlAlt = new Panel { Name = "pnlAlt", Dock = DockStyle.Bottom, Height = 50, TabIndex = 2 };
        private readonly Label lblDurum = new Label { Text = "Durum:", AutoSize = true, TabIndex = 0 };
        private readonly ComboBox cmbDurum = new ComboBox { Name = "cmbDurum", DropDownStyle = ComboBoxStyle.DropDownList, Width = 130, TabIndex = 1 };
        private readonly Label lblAra = new Label { Text = "Ara (poliçe no / müşteri / TC / plaka):", AutoSize = true, TabIndex = 2 };
        private readonly TextBox txtAra = new TextBox { Name = "txtAra", Width = 240, TabIndex = 3 };
        private readonly Label lblKayitSayisi = new Label { Name = "lblKayitSayisi", AutoSize = true, Location = new Point(12, 17) };
        private readonly Button btnPlan = new Button
        {
            Name = "btnTaksitPlani", Text = "Taksit planı", Size = new Size(130, 32), Location = new Point(730, 9),
            Anchor = AnchorStyles.Top | AnchorStyles.Right, TabIndex = 1
        };
        private readonly Button btnOdemeAl = new Button
        {
            Name = "btnOdemeAl", Text = "Ödeme al", Size = new Size(120, 32), Location = new Point(868, 9),
            Anchor = AnchorStyles.Top | AnchorStyles.Right, TabIndex = 2
        };
        private readonly DataGridView dgvOdemeler = new DataGridView
        {
            Name = "dgvOdemeler", Dock = DockStyle.Fill, ReadOnly = true, MultiSelect = false, RowHeadersVisible = false,
            AllowUserToAddRows = false, AllowUserToDeleteRows = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None, TabIndex = 1
        };
        private readonly SayiKarti kartGeciken, kartBekleyen, kartTahsil;

        public OdemeListeForm()
        {
            Text = "Ödemeler";
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1000, 560);
            StartPosition = FormStartPosition.CenterParent;

            pnlUst.Controls.AddRange(new Control[] { lblDurum, cmbDurum, lblAra, txtAra });
            pnlAlt.Width = ClientSize.Width;   // sağa yaslı düğmelerden önce: çapa boşluğu gerçek genişlikle hesaplansın
            pnlAlt.Controls.AddRange(new Control[] { lblKayitSayisi, btnPlan, btnOdemeAl });
            // Sondan başa yerleşir: alt çubuk, kartlar, süzgeç, kalan yer tablo
            Controls.AddRange(new Control[] { dgvOdemeler, pnlUst, pnlKartlar, pnlAlt });
            cmbDurum.Items.AddRange(new object[] { "Tümü", Odeme.Gecikmis, Odeme.Bekliyor, Odeme.Odendi, OdemeIslemleri.Plansiz });
            cmbDurum.SelectedIndex = 0;

            Tema.Uygula(this);
            Tema.ButonBoya(btnOdemeAl, Tema.ButonTuru.Birincil);
            Tema.ButonaIkonKoy(btnOdemeAl, Tema.Ikon.Kart);
            Tema.ButonaIkonKoy(btnPlan, Tema.Ikon.Takvim);
            SuzgeciDiz();

            pnlKartlar.BackColor = Tema.SayfaZemini;
            kartGeciken = new SayiKarti("Geciken", Tema.Hata);
            kartBekleyen = new SayiKarti("Bekleyen", Tema.Uyari);
            kartTahsil = new SayiKarti("Bu ay tahsil edilen", Tema.Basari);
            pnlKartlar.Controls.AddRange(new Control[] { kartGeciken, kartBekleyen, kartTahsil });
            pnlKartlar.Resize += (s, e) => KartlariDiz();
            KartlariDiz();

            DisariAktarma.ButonEkle(pnlAlt, "Odemeler", () => new[] { new AktarilacakTablo("Ödemeler", dgvOdemeler) });
            secim = SatirSecimi.Ekle(dgvOdemeler);
            secim.SecimDegisti += KayitSayisiniGoster;

            bool acente = Oturum.Yetkili(KullaniciRolu.Acente);
            btnPlan.Visible = btnOdemeAl.Visible = acente;

            cmbDurum.SelectedIndexChanged += (s, e) => Listele();
            btnPlan.Click += (s, e) => PlanAc();
            btnOdemeAl.Click += (s, e) => OdemeAc();
            dgvOdemeler.CellFormatting += Hucre_Bicimle;
            dgvOdemeler.CellPainting += DurumRozetiCiz;
            dgvOdemeler.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0 && !secim.SecimSutunu(e.ColumnIndex)) SatiriAc(); };
            dgvOdemeler.SelectionChanged += (s, e) => DugmeleriAyarla();
            ListeYardimcisi.GecikmeliArama(txtAra, Listele);
            ListeYardimcisi.Kisayollar(this, dgvOdemeler, txtAra, Listele, SatiriAc, null);
            Load += (s, e) => { yuklendi = true; Listele(); };
            DugmeleriAyarla();
        }

        // ---------------- Yerleşim ----------------

        /// <summary>Etiket ve çerçeveli kutuları aynı orta çizgiye dizer (Poliçeler sayfasıyla aynı boşluklar).</summary>
        private void SuzgeciDiz()
        {
            KutuCercevesi.Yerlestir(cmbDurum);
            KutuCercevesi.Yerlestir(txtAra);
            int x = 12;
            foreach (Control c in new Control[] { lblDurum, cmbDurum, lblAra, txtAra })
            {
                bool kutu = !(c is Label);
                if (!kutu) c.Size = c.PreferredSize;
                int pay = kutu ? KutuCercevesi.PayX : 0;
                c.Location = new Point(x + pay, (pnlUst.Height - c.Height) / 2);
                x = c.Right + pay + (kutu ? 16 : 8);
            }
        }

        private void KartlariDiz()
        {
            const int aralik = 12;
            int gen = Math.Max(150, (pnlKartlar.ClientSize.Width - 2 * aralik) / 3), x = 0;
            foreach (Control k in new Control[] { kartGeciken, kartBekleyen, kartTahsil })
            {
                k.SetBounds(x, 0, gen, pnlKartlar.Height - aralik);
                x += gen + aralik;
            }
        }

        /// <summary>Üstteki küçük sayı kartı: başlık, tutar ve kayıt sayısı.</summary>
        private sealed class SayiKarti : KartPanel
        {
            private static readonly Font TutarYazisi = new Font("Segoe UI Semibold", 15F);
            private readonly string baslik;
            private readonly Color renk;
            private string tutar = "–", adet = "";

            public SayiKarti(string baslik, Color renk)
            {
                this.baslik = baslik;
                this.renk = renk;
                AccessibleRole = AccessibleRole.StaticText;
                AccessibleName = baslik;
            }

            public void Ayarla(string tutar, string adet)
            {
                this.tutar = tutar;
                this.adet = adet;
                AccessibleName = baslik + ": " + tutar + ", " + adet;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                const TextFormatFlags sol = TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
                int ic = Width - 36;
                int adetGen = Math.Min(ic / 2, TextRenderer.MeasureText(adet, Tema.Yazi).Width);
                TextRenderer.DrawText(e.Graphics, baslik, Tema.KalinYazi, new Rectangle(18, 12, ic - adetGen, 20), Tema.IkincilMetin, sol);
                TextRenderer.DrawText(e.Graphics, adet, Tema.Yazi, new Rectangle(Width - 18 - adetGen, 12, adetGen, 20), Tema.IkincilMetin,
                    sol | TextFormatFlags.Right);
                TextRenderer.DrawText(e.Graphics, tutar, TutarYazisi, new Rectangle(18, 38, ic, 34), renk, sol);
            }
        }

        // ---------------- Listeleme ----------------

        private void Listele()
        {
            if (!yuklendi) return;
            try
            {
                string durum = cmbDurum.SelectedIndex <= 0 ? "" : cmbDurum.SelectedItem.ToString();
                DataTable t = islemler.Listele(durum, txtAra.Text);
                OdemeOzeti ozet = islemler.Ozet();

                bool suzgec = durum != "" || txtAra.Text.Trim() != "";
                ListeYardimcisi.BosDurum(dgvOdemeler, suzgec ? "Taksit bulunamadı" : "Henüz ödeme yok",
                    suzgec ? "Aramayı ya da filtreyi temizleyin." : "Poliçe eklendiğinde borcu burada görünür.");
                ListeYardimcisi.Bagla(dgvOdemeler, t, "TaksitId");
                SutunlariBicimle();

                kartGeciken.Ayarla(ozet.Geciken.ToString(), ozet.GecikenAdet + " taksit");
                kartBekleyen.Ayarla(ozet.Bekleyen.ToString(), ozet.BekleyenAdet + " kayıt");
                kartTahsil.Ayarla(ozet.BuAyTahsilEdilen.ToString(), ozet.BuAyAdet + " ödeme");

                decimal borc = 0m;
                foreach (DataRow r in t.Rows)
                    if ((string)r["Durum"] != Odeme.Odendi) borc += (decimal)r["Tutar"];
                kayitYazisi = t.Rows.Count + " kayıt" + (borc > 0 ? " · ödenmemiş " + ListeBicimi.ParaYaz(borc) : "");
                lblKayitSayisi.ForeColor = Tema.Metin;
            }
            catch (Exception ex)
            {
                kayitYazisi = ListeBicimi.Yuklenemedi(dgvOdemeler, "Ödemeler", ex);
                lblKayitSayisi.ForeColor = Tema.Hata;
            }
            KayitSayisiniGoster();
            DugmeleriAyarla();
        }

        private void SutunlariBicimle()
        {
            DataGridView g = dgvOdemeler;
            ListeBicimi.Gizle(g, "TaksitId", "PoliceKimlik", "TaksitNo", "Kalan", "Ödeme Tarihi", "Ödeme Türü");
            ListeBicimi.Basliklar(g);
            ListeBicimi.Sabit(g, "Poliçe No", 120);
            ListeBicimi.Esnek(g, "Müşteri", 140, 100);
            ListeBicimi.Sabit(g, "Taksit", 84);
            ListeBicimi.Sabit(g, "Vade", 96);
            ListeBicimi.Sabit(g, "Tutar", 110);
            ListeBicimi.Sabit(g, "Ödenen", 110);
            ListeBicimi.Sabit(g, "Durum", 130);
            ListeBicimi.Sabit(g, "Gecikme", 96);
            ListeBicimi.Tarih(g, "Vade");
            ListeBicimi.Para(g, "Tutar", "Ödenen");
            Tema.SutunHizala(g, DataGridViewContentAlignment.MiddleRight, "Gecikme");
        }

        private void Hucre_Bicimle(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || dgvOdemeler.Columns[e.ColumnIndex].Name != "Gecikme" || !(e.Value is int)) return;
            e.Value = e.Value + " gün";
            e.FormattingApplied = true;
            ListeBicimi.Renk(e, Tema.Hata);
        }

        /// <summary>Durum rozeti; Tema'nın rozeti bu durum adlarını tanımadığı için aynı görünüm burada çizilir.</summary>
        private void DurumRozetiCiz(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.Handled || e.RowIndex < 0 || e.ColumnIndex < 0 || dgvOdemeler.Columns[e.ColumnIndex].Name != "Durum") return;
            string yazi = Convert.ToString(e.FormattedValue);
            Color renk, zemin;
            switch (yazi)
            {
                case Odeme.Odendi: renk = Tema.Basari; zemin = Tema.BasariZemini; break;
                case Odeme.Gecikmis: renk = Tema.Hata; zemin = Tema.HataZemini; break;
                case Odeme.Bekliyor: renk = Tema.Uyari; zemin = Tema.UyariZemini; break;
                default: return;
            }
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

        private void KayitSayisiniGoster() { lblKayitSayisi.Text = ListeBicimi.IsaretliOneki(secim) + kayitYazisi; }

        // ---------------- Seçili taksit ----------------

        private static bool OdendiMi(DataGridViewRow r) { return Convert.ToString(r.Cells["Durum"].Value) == Odeme.Odendi; }
        private static int PoliceId(DataGridViewRow r) { return Convert.ToInt32(r.Cells["PoliceKimlik"].Value); }

        private void DugmeleriAyarla()
        {
            DataGridViewRow r = ListeBicimi.SeciliSatir(dgvOdemeler);
            btnOdemeAl.Enabled = r != null && !OdendiMi(r);
            btnPlan.Enabled = r != null && Convert.ToDecimal(r.Cells["Kalan"].Value) > 0;
        }

        /// <summary>Çift tıklama ve Enter: ödenmemiş taksitte ödeme penceresi, ödenmişte ödeme bilgisi.</summary>
        private void SatiriAc()
        {
            DataGridViewRow r = ListeBicimi.SeciliSatir(dgvOdemeler);
            if (r == null) return;
            if (!OdendiMi(r)) { OdemeAc(); return; }
            Mesaj.Bilgi(this, r.Cells["Poliçe No"].Value + ": " + ListeBicimi.ParaYaz(Convert.ToDecimal(r.Cells["Ödenen"].Value)) + ", "
                + Convert.ToDateTime(r.Cells["Ödeme Tarihi"].Value).ToString("dd.MM.yyyy") + " tarihinde ödendi (" + r.Cells["Ödeme Türü"].Value + ").");
        }

        private void OdemeAc()
        {
            DataGridViewRow r = ListeBicimi.SeciliSatir(dgvOdemeler);
            if (r == null || !btnOdemeAl.Visible || !btnOdemeAl.Enabled) return;
            FormAc("Ödeme alınamadı", () => new OdemeAlForm(PoliceId(r), Convert.ToInt32(r.Cells["TaksitNo"].Value)));
        }

        private void PlanAc()
        {
            DataGridViewRow r = ListeBicimi.SeciliSatir(dgvOdemeler);
            if (r != null) FormAc("Taksit planı açılamadı", () => new TaksitPlaniForm(PoliceId(r)));
        }

        private void FormAc(string hataBasligi, Func<Form> olustur)
        {
            ListeBicimi.Calistir(this, hataBasligi, () =>
            {
                using (Form frm = olustur())
                    if (frm.ShowDialog(this) == DialogResult.OK) Listele();
            });
        }
    }
}
