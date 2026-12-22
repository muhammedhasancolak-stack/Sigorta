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
        private string ozetYazisi = "";   // "6 hasar · 2 beklemede · …" ya da hata mesajı; işaretli sayısı başına eklenir

        public HasarListeForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            KutuCercevesi.Yerlestir(cmbDurum);
            KutuCercevesi.Yerlestir(txtAra);
            FiltreleriDiz();
            DisariAktarma.ButonEkle(pnlAlt, "Hasarlar", () => new[] { new AktarilacakTablo("Hasarlar", dgvHasarlar) });
            secim = SatirSecimi.Ekle(dgvHasarlar);
            secim.SecimDegisti += OzetiGoster;
            cmbDurum.Items.AddRange(new object[] { "Tümü", "Beklemede", "Onaylandı", "Reddedildi" });
            cmbDurum.SelectedIndex = 0;

            // Hasar bildirimini acente (ve yönetici) açar; hasar uzmanı yalnızca inceler.
            btnYeni.Visible = Oturum.Yetkili(KullaniciRolu.Acente);

            ListeYardimcisi.GecikmeliArama(txtAra, Listele);
            ListeYardimcisi.Kisayollar(this, dgvHasarlar, txtAra, Listele, HasariAc, null);
            dgvHasarlar.SelectionChanged += (s, e) => DugmeleriAyarla();
            DugmeleriAyarla();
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
            if (!yuklendi) return;
            try
            {
                string durum = DurumDegerleri[Math.Max(0, cmbDurum.SelectedIndex)];
                DataTable t = islemler.Listele(durum, txtAra.Text);
                bool filtreVar = durum != "" || txtAra.Text.Trim() != "";
                ListeYardimcisi.BosDurum(dgvHasarlar, filtreVar ? "Hasar bulunamadı" : "Henüz hasar bildirimi yok",
                    filtreVar ? "Aramayı ya da durum filtresini temizleyin." : "Bildirilen hasarlar burada görünür.");
                ListeYardimcisi.Bagla(dgvHasarlar, t, "HasarId");
                SutunlariBicimle();
                ozetYazisi = OzetYazisi(t);
                lblOzet.ForeColor = Tema.Metin;
            }
            catch (Exception ex)
            {
                ozetYazisi = ListeBicimi.Yuklenemedi(dgvHasarlar, "Hasarlar", ex);
                lblOzet.ForeColor = Tema.Hata;
            }
            OzetiGoster();
            DugmeleriAyarla();
        }

        /// <summary>Kayıt sayıları ve toplamlar; tutarlar Prim değer sınıfının + operatörüyle toplanır.</summary>
        private static string OzetYazisi(DataTable t)
        {
            Prim talepToplam = Prim.Sifir, onayToplam = Prim.Sifir;
            int bekleyen = 0;
            foreach (DataRow r in t.Rows)
            {
                talepToplam = talepToplam + new Prim(Convert.ToDecimal(r["Talep"]));
                if (r["Onaylanan"] != DBNull.Value)
                    onayToplam = onayToplam + new Prim(Convert.ToDecimal(r["Onaylanan"]));
                if (r["Durum"].ToString() == "Beklemede") bekleyen++;
            }
            return t.Rows.Count + " hasar · " + bekleyen + " beklemede · Talep: " + ListeBicimi.ParaYaz(talepToplam.Tutar)
                 + " · Onaylanan: " + ListeBicimi.ParaYaz(onayToplam.Tutar);
        }

        /// <summary>1366 px ekranda yatay kaydırma çıkmayan genişlikler; açıklama kalan yeri doldurur.</summary>
        private void SutunlariBicimle()
        {
            DataGridView g = dgvHasarlar;
            ListeBicimi.Gizle(g, "HasarId");
            ListeBicimi.Basliklar(g);
            ListeBicimi.Sabit(g, "Poliçe No", 104);
            ListeBicimi.Sabit(g, "Tür", 58);
            ListeBicimi.Sabit(g, "Müşteri", 106);
            ListeBicimi.Sabit(g, "Hasar Tarihi", 90);
            ListeBicimi.Sabit(g, "Talep", 88);
            ListeBicimi.Sabit(g, "Onaylanan", 92);
            ListeBicimi.Sabit(g, "Durum", 130);
            ListeBicimi.Sabit(g, "Uzman", 98);
            ListeBicimi.Sabit(g, "Fotoğraf", 72);
            ListeBicimi.Sabit(g, "Kaynak", 74);
            ListeBicimi.Esnek(g, "Açıklama", 100, 100);
            ListeBicimi.Tarih(g, "Hasar Tarihi");
            ListeBicimi.Para(g, "Talep", "Onaylanan");
            Tema.SutunHizala(g, DataGridViewContentAlignment.MiddleCenter, "Fotoğraf");
        }

        /// <summary>Alt çubuktaki özet: işaretli satır varsa başına "n işaretli · " eklenir.</summary>
        private void OzetiGoster()
        {
            lblOzet.Text = ListeBicimi.IsaretliOneki(secim) + ozetYazisi;
        }

        private void Filtre_Changed(object sender, EventArgs e)
        {
            Listele();
        }

        /// <summary>"İncele" seçili satıra uygulanır; seçim yoksa pasiftir.</summary>
        private void DugmeleriAyarla()
        {
            btnIncele.Enabled = ListeBicimi.SeciliSatir(dgvHasarlar) != null;
        }

        /// <summary>Hasar penceresini açar, kapanınca listeyi yeniler.</summary>
        private void FormAc(string hataBasligi, Func<Form> olustur)
        {
            ListeBicimi.Calistir(this, hataBasligi, () =>
            {
                using (Form frm = olustur()) frm.ShowDialog(this);
                Listele();
            });
        }

        private void btnYeni_Click(object sender, EventArgs e)
        {
            FormAc("Hasar bildirimi açılamadı", () => new HasarDetayForm());
        }

        /// <summary>Müşterinin telefondan hasar bildireceği sayfanın QR kodu; kapanınca liste yenilenir.</summary>
        private void btnTelefon_Click(object sender, EventArgs e)
        {
            ListeBicimi.Calistir(this, "Telefonla bildirim açılamadı", () => { QrForm.HasarBildirimIcin(this); Listele(); });
        }

        private void HasariAc()
        {
            DataGridViewRow r = ListeBicimi.SeciliSatir(dgvHasarlar);
            if (r == null) return;
            int id = Convert.ToInt32(r.Cells["HasarId"].Value);
            FormAc("Hasar kaydı açılamadı", () => new HasarDetayForm(id));
        }

        private void btnIncele_Click(object sender, EventArgs e)
        {
            HasariAc();
        }

        private void dgvHasarlar_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (secim.SecimSutunu(e.ColumnIndex)) return;   // işaret kutusu sütunu inceleme açmaz
            if (e.RowIndex >= 0) HasariAc();
        }

        private void btnKapat_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
