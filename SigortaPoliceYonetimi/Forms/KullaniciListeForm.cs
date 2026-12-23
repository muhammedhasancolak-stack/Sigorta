using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Yönetici: kullanıcılar listesi. Hesaplar silinmez, kapatılır. Poliçeler sayfasıyla aynı düzendedir.</summary>
    public class KullaniciListeForm : Form
    {
        private static readonly string[] SuzgecRolleri = { "", "Acente", "HasarUzmani", "Yonetici", "Musteri" };

        private readonly KullaniciYonetimi islemler = new KullaniciYonetimi();
        private readonly SatirSecimi secim;
        private string kayitYazisi = "";
        private bool yuklendi;

        private readonly Panel pnlUst = new Panel { Name = "pnlUst", Dock = DockStyle.Top, Height = 54, TabIndex = 0 };
        private readonly Panel pnlAlt = new Panel { Name = "pnlAlt", Dock = DockStyle.Bottom, Height = 50, TabIndex = 2 };
        private readonly Label lblRol = new Label { Text = "Rol:", AutoSize = true, TabIndex = 0 };
        private readonly ComboBox cmbRol = new ComboBox { Name = "cmbRol", DropDownStyle = ComboBoxStyle.DropDownList, Width = 140, TabIndex = 1 };
        private readonly Label lblAra = new Label { Text = "Ara (ad / kullanıcı adı / e-posta):", AutoSize = true, TabIndex = 2 };
        private readonly TextBox txtAra = new TextBox { Name = "txtAra", Width = 260, TabIndex = 3 };
        private readonly Label lblKayitSayisi = new Label { Name = "lblKayitSayisi", AutoSize = true, Location = new Point(12, 17) };
        private readonly Button btnSifre = AltButon("btnSifreSifirla", "Şifre sıfırla", 330, 126, 1);
        private readonly Button btnKilit = AltButon("btnKilidiAc", "Kilidi aç", 464, 108, 2);
        private readonly Button btnAktif = AltButon("btnHesapDurumu", "Hesabı kapat", 580, 132, 3);
        private readonly Button btnDuzenle = AltButon("btnDuzenle", "Düzenle", 720, 104, 4);
        private readonly Button btnYeni = AltButon("btnYeniKullanici", "Yeni kullanıcı", 832, 140, 5);
        private readonly DataGridView dgvKullanicilar = new DataGridView
        {
            Name = "dgvKullanicilar", Dock = DockStyle.Fill, ReadOnly = true, MultiSelect = false, RowHeadersVisible = false,
            AllowUserToAddRows = false, AllowUserToDeleteRows = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None, TabIndex = 1
        };

        public KullaniciListeForm()
        {
            Text = "Kullanıcılar";
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1000, 560);
            StartPosition = FormStartPosition.CenterParent;

            pnlUst.Controls.AddRange(new Control[] { lblRol, cmbRol, lblAra, txtAra });
            pnlAlt.Width = ClientSize.Width;   // sağa yaslı düğmelerden önce: çapa boşluğu gerçek genişlikle hesaplansın
            pnlAlt.Controls.AddRange(new Control[] { lblKayitSayisi, btnSifre, btnKilit, btnAktif, btnDuzenle, btnYeni });
            Controls.AddRange(new Control[] { dgvKullanicilar, pnlUst, pnlAlt });
            foreach (string r in SuzgecRolleri) cmbRol.Items.Add(r == "" ? "Tümü" : KullaniciYonetimi.RolAdi(r));
            cmbRol.SelectedIndex = 0;

            Tema.Uygula(this);
            Tema.ButonBoya(btnYeni, Tema.ButonTuru.Birincil);
            Tema.ButonaIkonKoy(btnYeni, Tema.Ikon.Ekle);
            Tema.ButonaIkonKoy(btnDuzenle, Tema.Ikon.Duzenle);
            Tema.ButonaIkonKoy(btnKilit, Tema.Ikon.Kilit);
            Tema.ButonaIkonKoy(btnSifre, Tema.Ikon.Yenile);
            SuzgeciDiz();

            DisariAktarma.ButonEkle(pnlAlt, "Kullanicilar", () => new[] { new AktarilacakTablo("Kullanıcılar", dgvKullanicilar) });
            secim = SatirSecimi.Ekle(dgvKullanicilar);
            secim.SecimDegisti += KayitSayisiniGoster;

            cmbRol.SelectedIndexChanged += (s, e) => Listele();
            btnYeni.Click += (s, e) => DetayAc(0);
            btnDuzenle.Click += (s, e) => Duzenle();
            btnAktif.Click += (s, e) => AktifDegistir();
            btnKilit.Click += (s, e) => KilidiAc();
            btnSifre.Click += (s, e) => SifreSifirla();
            dgvKullanicilar.CellPainting += DurumRozetiCiz;
            dgvKullanicilar.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0 && !secim.SecimSutunu(e.ColumnIndex)) Duzenle(); };
            dgvKullanicilar.SelectionChanged += (s, e) => DugmeleriAyarla();
            ListeYardimcisi.GecikmeliArama(txtAra, Listele);
            ListeYardimcisi.Kisayollar(this, dgvKullanicilar, txtAra, Listele, Duzenle, null);
            Load += (s, e) => { yuklendi = true; Listele(); };
            DugmeleriAyarla();
        }

        private static Button AltButon(string ad, string yazi, int x, int genislik, int sekme)
        {
            return new Button
            {
                Name = ad, Text = yazi, Bounds = new Rectangle(x, 9, genislik, 32),
                Anchor = AnchorStyles.Top | AnchorStyles.Right, TabIndex = sekme
            };
        }

        /// <summary>Etiket ve çerçeveli kutuları aynı orta çizgiye dizer (Poliçeler sayfasıyla aynı boşluklar).</summary>
        private void SuzgeciDiz()
        {
            KutuCercevesi.Yerlestir(cmbRol);
            KutuCercevesi.Yerlestir(txtAra);
            int x = 12;
            foreach (Control c in new Control[] { lblRol, cmbRol, lblAra, txtAra })
            {
                bool kutu = !(c is Label);
                if (!kutu) c.Size = c.PreferredSize;
                int pay = kutu ? KutuCercevesi.PayX : 0;
                c.Location = new Point(x + pay, (pnlUst.Height - c.Height) / 2);
                x = c.Right + pay + (kutu ? 16 : 8);
            }
        }

        // ---------------- Listeleme ----------------

        private void Listele()
        {
            if (!yuklendi) return;
            try
            {
                string rol = SuzgecRolleri[Math.Max(0, cmbRol.SelectedIndex)];
                DataTable t = islemler.Listele(txtAra.Text, rol);
                ListeYardimcisi.BosDurum(dgvKullanicilar, "Kullanıcı bulunamadı", "Aramayı ya da filtreyi temizleyin.");
                ListeYardimcisi.Bagla(dgvKullanicilar, t, "KullaniciId");
                SutunlariBicimle();
                kayitYazisi = t.Rows.Count + " kullanıcı";
                lblKayitSayisi.ForeColor = Tema.Metin;
            }
            catch (Exception ex)
            {
                kayitYazisi = ListeBicimi.Yuklenemedi(dgvKullanicilar, "Kullanıcılar", ex);
                lblKayitSayisi.ForeColor = Tema.Hata;
            }
            KayitSayisiniGoster();
            DugmeleriAyarla();
        }

        private void SutunlariBicimle()
        {
            DataGridView g = dgvKullanicilar;
            ListeBicimi.Gizle(g, "KullaniciId", "Aktif", "KilitVar");
            ListeBicimi.Basliklar(g);
            ListeBicimi.Esnek(g, "Ad Soyad", 140, 100);
            ListeBicimi.Sabit(g, "Kullanıcı Adı", 140);
            ListeBicimi.Esnek(g, "E-posta", 160, 120);
            ListeBicimi.Sabit(g, "Rol", 116);
            ListeBicimi.Sabit(g, "Durum", 126);
            ListeBicimi.Sabit(g, "Son Giriş", 136);
            if (g.Columns.Contains("Son Giriş")) g.Columns["Son Giriş"].DefaultCellStyle.Format = "dd.MM.yyyy HH:mm";
        }

        /// <summary>Durum rozeti; Tema'nın rozeti bu durum adlarını tanımadığı için aynı görünüm burada çizilir.</summary>
        private void DurumRozetiCiz(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.Handled || e.RowIndex < 0 || e.ColumnIndex < 0 || dgvKullanicilar.Columns[e.ColumnIndex].Name != "Durum") return;
            string yazi = Convert.ToString(e.FormattedValue);
            Color renk, zemin;
            switch (yazi)
            {
                case KullaniciYonetimi.Etkin: renk = Tema.Basari; zemin = Tema.BasariZemini; break;
                case KullaniciYonetimi.Kilitli: renk = Tema.Hata; zemin = Tema.HataZemini; break;
                case KullaniciYonetimi.SilmeIstegi: renk = Tema.Uyari; zemin = Tema.UyariZemini; break;
                case KullaniciYonetimi.Kapali: renk = Tema.IkincilMetin; zemin = Tema.SatirZemini; break;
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

        // ---------------- Seçili kullanıcı ----------------

        private static int Kimlik(DataGridViewRow r) { return Convert.ToInt32(r.Cells["KullaniciId"].Value); }
        private static bool AktifMi(DataGridViewRow r) { return Convert.ToBoolean(r.Cells["Aktif"].Value); }
        private static string Ad(DataGridViewRow r) { return r.Cells["Ad Soyad"].Value + " (" + r.Cells["Kullanıcı Adı"].Value + ")"; }

        private void DugmeleriAyarla()
        {
            DataGridViewRow r = ListeBicimi.SeciliSatir(dgvKullanicilar);
            btnDuzenle.Enabled = btnAktif.Enabled = btnSifre.Enabled = r != null;
            btnKilit.Enabled = r != null && Convert.ToBoolean(r.Cells["KilitVar"].Value);
            btnAktif.Text = r == null || AktifMi(r) ? "Hesabı kapat" : "Hesabı aç";
        }

        private void Duzenle()
        {
            DataGridViewRow r = ListeBicimi.SeciliSatir(dgvKullanicilar);
            if (r != null) DetayAc(Kimlik(r));
        }

        private void DetayAc(int id)
        {
            ListeBicimi.Calistir(this, "Kullanıcı açılamadı", () =>
            {
                using (KullaniciDetayForm f = new KullaniciDetayForm(id))
                    if (f.ShowDialog(this) == DialogResult.OK) Listele();
            });
        }

        /// <summary>İşi yapar, başarılıysa kısa bildirim gösterir; liste her durumda yenilenir.</summary>
        private void Uygula(string hataBasligi, string sonuc, Action islem)
        {
            if (ListeBicimi.Calistir(this, hataBasligi, islem)) Mesaj.Bilgi(this, sonuc);
            Listele();
        }

        private void AktifDegistir()
        {
            DataGridViewRow r = ListeBicimi.SeciliSatir(dgvKullanicilar);
            if (r == null) return;
            int id = Kimlik(r);
            string ad = Ad(r);
            bool kapat = AktifMi(r);
            if (kapat && id == Oturum.KullaniciId) { Mesaj.Uyari(this, "Hesap kapatılamadı", "Kendi hesabınızı kapatamazsınız."); return; }
            if (kapat && !Mesaj.Onay(this, "Hesap kapatılsın mı?", ad + " bir daha giriş yapamaz. Kayıtları silinmez; hesabı istediğiniz zaman "
                    + "yeniden açabilirsiniz.", "Hesabı kapat", true)) return;
            Uygula(kapat ? "Hesap kapatılamadı" : "Hesap açılamadı", ad + (kapat ? " hesabı kapatıldı." : " hesabı açıldı."),
                () => islemler.AktifAyarla(id, !kapat));
        }

        private void KilidiAc()
        {
            DataGridViewRow r = ListeBicimi.SeciliSatir(dgvKullanicilar);
            if (r == null || !btnKilit.Enabled) return;
            int id = Kimlik(r);
            Uygula("Kilit açılamadı", Ad(r) + " yeniden giriş yapabilir.", () => islemler.KilidiAc(id));
        }

        private void SifreSifirla()
        {
            DataGridViewRow r = ListeBicimi.SeciliSatir(dgvKullanicilar);
            if (r == null) return;
            int id = Kimlik(r);
            string ad = Ad(r);
            if (id == Oturum.KullaniciId) { Mesaj.Uyari(this, "Şifre sıfırla", "Kendi şifrenizi Hesap ayarları sayfasından değiştirin."); return; }
            string yeni = Mesaj.Girdi(this, "Şifre sıfırla", ad + " için yeni şifreyi yazın ve kişiye siz iletin. En az 8 karakter; harf ve rakam içermeli.",
                "Şifreyi sıfırla", "", HesapIslemleri.SifreKurali);
            if (yeni != null) Uygula("Şifre sıfırlanamadı", ad + " için yeni şifre kaydedildi.", () => islemler.SifreSifirla(id, yeni));
        }
    }
}
