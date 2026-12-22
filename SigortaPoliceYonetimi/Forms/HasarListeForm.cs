using System;
using System.Data;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Hasar kayıtlarını listeler; duruma göre filtre, arama, yeni bildirim ve inceleme/karar.</summary>
    public partial class HasarListeForm : Form
    {
        private readonly HasarIslemleri islemler = new HasarIslemleri();
        private bool yuklendi;
        private readonly SatirSecimi secim;
        private string ozetYazisi = "";   // "6 hasar | 2 beklemede | ..."; seçim sayısı başına eklenir

        public HasarListeForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            KutuCercevesi.Yerlestir(cmbDurum);
            KutuCercevesi.Yerlestir(txtAra);
            FiltreleriDiz();
            DisariAktarma.ButonEkle(pnlAlt, "Hasarlar", () => new[] { new AktarilacakTablo("Hasarlar", dgvHasarlar) });
            secim = SatirSecimi.Ekle(dgvHasarlar);
            // Tablo DisplayedCells ile boyutlandığı için seçim sütunu sabit 42 px kalsın.
            dgvHasarlar.Columns[SatirSecimi.SutunAdi].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            dgvHasarlar.Columns[SatirSecimi.SutunAdi].Width = 42;
            secim.SecimDegisti += OzetiGoster;
            cmbDurum.Items.AddRange(new object[] { "Tümü", "Beklemede", "Onaylandı", "Reddedildi" });
            cmbDurum.SelectedIndex = 0;

            // Hasar bildirimini acente (ve yönetici) açar; hasar uzmanı yalnızca inceler.
            btnYeni.Visible = Oturum.Aktif == null || Oturum.Yetkili(KullaniciRolu.Acente);
        }

        /// <summary>
        /// Filtre çubuğunu yuvarlak çerçevelere göre dizer: etiket ile kutusu arasında 8 px, çerçeve ile sonraki etiket
        /// arasında 16 px; hepsi sağdaki butonlarla aynı orta çizgide. Panel çerçeveler kırpılmayacak kadar uzatılır.
        /// Ölçüler tema yazı tipi uygulandıktan sonraki gerçek boyutlardan hesaplanır.
        /// </summary>
        private void FiltreleriDiz()
        {
            const int bosluk = 8, grupBoslugu = 16, kenar = 10;
            int yarim = KutuCercevesi.Yukseklik / 2;
            int orta = Math.Max(btnIncele.Top + btnIncele.Height / 2, kenar + yarim);
            int x = Yerles(lblDurum, 12, orta, false) + bosluk;
            x = Yerles(cmbDurum, x, orta, true) + grupBoslugu;
            x = Yerles(lblAra, x, orta, false) + bosluk;
            Yerles(txtAra, x, orta, true);
            pnlUst.Height = orta + yarim + kenar;

            // Dar alanda önce arama kutusu daralır (asgariye kadar); AnaForm.GerekliGenislik bu asgariyi hesaba katar.
            aramaEnGenis = txtAra.Width;
            txtAra.MinimumSize = new System.Drawing.Size(AramaEnDar, 0);
            // Üstteki butonlar sağdan sola dizilir; rolüne göre gizlenen buton (Hasar Bildir) boşluk bırakmaz.
            DisariAktarma.SagaYasliDiz(pnlUst, btnIncele, pnlUst.ClientSize.Width - btnIncele.Right);
            pnlUst.Layout += (s, e) => AramaKutusunuBoyutla();
        }

        private const int AramaEnDar = 140, AramaButonBoslugu = 16;
        private int aramaEnGenis;
        private bool aramaBoyutlaniyor;

        /// <summary>
        /// Arama kutusunu, sağdaki görünür butonlara en az <see cref="AramaButonBoslugu"/> px kalacak şekilde
        /// <see cref="AramaEnDar"/> ile tasarımcıdaki genişlik arasında boyutlar.
        /// Panelin Layout olayında, <see cref="DisariAktarma.SagaYasliDiz"/> butonları dizdikten sonra çalışır.
        /// </summary>
        private void AramaKutusunuBoyutla()
        {
            if (aramaBoyutlaniyor || aramaEnGenis == 0) return;
            aramaBoyutlaniyor = true;
            try
            {
                int enSol = int.MaxValue;
                foreach (Control c in pnlUst.Controls)
                {
                    if (!(c is Button) || !c.Visible || (c.Anchor & AnchorStyles.Right) == 0) continue;
                    enSol = Math.Min(enSol, c.Left);
                }
                if (enSol == int.MaxValue) return;
                int gen = enSol - AramaButonBoslugu - KutuCercevesi.PayX - txtAra.Left;
                gen = Math.Max(AramaEnDar, Math.Min(aramaEnGenis, gen));
                if (txtAra.Width != gen) txtAra.Width = gen;
            }
            finally { aramaBoyutlaniyor = false; }
        }

        /// <summary>
        /// Öğeyi verilen sol kenardan başlatıp dikey ortaya koyar; çerçeveli kutuda sol kenar çerçevenin kenarıdır
        /// (kutu <see cref="KutuCercevesi.PayX"/> içeride). Öğenin (ya da çerçevesinin) sağ kenarını döndürür.
        /// </summary>
        private static int Yerles(Control c, int sol, int orta, bool cerceveli)
        {
            if (c.AutoSize && (c is Label || c is CheckBox)) c.Size = c.PreferredSize;   // yazı kutusunun AutoSize'ı yalnız boyunu ayarlar; genişliği korunmalı
            int pay = cerceveli ? KutuCercevesi.PayX : 0;
            c.Location = new System.Drawing.Point(sol + pay, orta - c.Height / 2);
            return c.Right + pay;
        }

        private void HasarListeForm_Load(object sender, EventArgs e)
        {
            yuklendi = true;
            Listele();
        }

        private static readonly string[] DurumDegerleri = { "", Hasar.Beklemede, Hasar.Onaylandi, Hasar.Reddedildi };

        private void Listele()
        {
            try
            {
                string durum = DurumDegerleri[Math.Max(0, cmbDurum.SelectedIndex)];
                DataTable t = islemler.Listele(durum, txtAra.Text);
                dgvHasarlar.DataSource = t;
                dgvHasarlar.Columns["HasarId"].Visible = false;
                dgvHasarlar.Columns["Talep"].DefaultCellStyle.Format = "N2";
                dgvHasarlar.Columns["Onaylanan"].DefaultCellStyle.Format = "N2";
                // Yalnız tarih (DATE sütunu "00:00:00" ile geliyordu); seçim sütununun 42 px'ine yer açar, 1366'da yatay kaydırma çıkmasın.
                dgvHasarlar.Columns["Hasar Tarihi"].DefaultCellStyle.Format = "dd.MM.yyyy";
                // Para sütunları başlıklarıyla birlikte sağa;
                Tema.SutunHizala(dgvHasarlar, DataGridViewContentAlignment.MiddleRight, "Talep", "Onaylanan");
                // Fotoğraf sayısı (1, 2, 3) başlığıyla birlikte ortalı; bağlamadan sonra (sütunlar yeni oluştu).
                Tema.SutunHizala(dgvHasarlar, DataGridViewContentAlignment.MiddleCenter, "Fotoğraf");
                dgvHasarlar.Columns["Açıklama"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

                // Toplamlar Prim değer sınıfının + operatörüyle hesaplanır.
                Prim talepToplam = Prim.Sifir, onayToplam = Prim.Sifir;
                int bekleyen = 0;
                foreach (DataRow r in t.Rows)
                {
                    talepToplam = talepToplam + new Prim(Convert.ToDecimal(r["Talep"]));
                    if (r["Onaylanan"] != DBNull.Value)
                        onayToplam = onayToplam + new Prim(Convert.ToDecimal(r["Onaylanan"]));
                    if (r["Durum"].ToString() == "Beklemede") bekleyen++;
                }
                ozetYazisi = t.Rows.Count + " hasar  |  " + bekleyen + " beklemede  |  Talep: " + talepToplam
                           + "  |  Onaylanan: " + onayToplam;
                OzetiGoster();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hasarlar yüklenemedi:\n" + ex.Message, "Veritabanı hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>Alt çubuktaki özet: işaretli satır varsa başına "n seçili  ·  " eklenir.</summary>
        private void OzetiGoster()
        {
            int n = secim.SeciliSayisi;
            lblOzet.Text = (n > 0 ? n + " seçili  ·  " : "") + ozetYazisi;
        }

        private void Filtre_Changed(object sender, EventArgs e)
        {
            if (yuklendi) Listele();
        }

        private void btnYeni_Click(object sender, EventArgs e)
        {
            using (HasarDetayForm frm = new HasarDetayForm())
            {
                frm.ShowDialog(this);
                Listele();
            }
        }

        /// <summary>Müşterinin telefondan hasar bildireceği sayfanın QR kodu; kapanınca liste yenilenir.</summary>
        private void btnTelefon_Click(object sender, EventArgs e)
        {
            QrForm.HasarBildirimIcin(this);
            Listele();
        }

        private void btnIncele_Click(object sender, EventArgs e)
        {
            if (dgvHasarlar.CurrentRow == null)
            {
                MessageBox.Show("Lütfen bir hasar kaydı seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int id = Convert.ToInt32(dgvHasarlar.CurrentRow.Cells["HasarId"].Value);
            using (HasarDetayForm frm = new HasarDetayForm(id))
            {
                frm.ShowDialog(this);
                Listele();
            }
        }

        private void dgvHasarlar_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (secim.SecimSutunu(e.ColumnIndex)) return;   // onay kutusu sütunu inceleme açmaz
            if (e.RowIndex >= 0) btnIncele_Click(sender, e);
        }

        /// <summary>Durum sütununu renklendirir: onay yeşil, red kırmızı, bekleyen turuncu.</summary>
        private void dgvHasarlar_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dgvHasarlar.Columns[e.ColumnIndex].Name != "Durum" || e.Value == null) return;
            string d = e.Value.ToString();
            e.CellStyle.ForeColor = d == "Onaylandı" ? Tema.Basari : d == "Reddedildi" ? Tema.Hata : Tema.Uyari;
            e.CellStyle.Font = Tema.KalinYazi;   // her hücrede yeni yazı tipi oluşturulmaz (PERFORMANS.md #3)
        }

        private void btnKapat_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
