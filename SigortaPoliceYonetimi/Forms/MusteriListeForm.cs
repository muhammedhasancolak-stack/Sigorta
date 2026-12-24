using System;
using System.Data;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Müşterileri DataGridView'de listeler; arama, ekleme, düzenleme ve silme.</summary>
    public partial class MusteriListeForm : Form
    {
        private readonly MusteriIslemleri islemler = new MusteriIslemleri();
        private readonly SatirSecimi secim;
        private string kayitYazisi = "";   // "8 müşteri" ya da hata mesajı; işaretli sayısı başına eklenir
        private bool yuklendi;             // sayfa açılmadan arama sorgu çalıştırmasın

        public MusteriListeForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            KutuCercevesi.Yerlestir(txtAra);
            FiltreleriDiz();
            DisariAktarma.ButonEkle(pnlAlt, "Musteriler", () => new[] { new AktarilacakTablo("Müşteriler", dgvMusteriler) });
            secim = SatirSecimi.Ekle(dgvMusteriler);
            secim.SecimDegisti += KayitSayisiniGoster;

            // Müşteri kayıtlarını acente (ve yönetici) değiştirir.
            bool acente = Oturum.Yetkili(KullaniciRolu.Acente);
            btnYeni.Visible = btnDuzenle.Visible = btnSil.Visible = acente;

            ListeYardimcisi.GecikmeliArama(txtAra, Listele);
            ListeYardimcisi.Kisayollar(this, dgvMusteriler, txtAra, Listele,
                acente ? (Action)MusteriyiAc : null, acente ? (Action)MusteriyiSil : null);
            dgvMusteriler.SelectionChanged += (s, e) => DugmeleriAyarla();
            DugmeleriAyarla();
        }

        /// <summary>
        /// Arama çubuğunu yuvarlak çerçeveye göre dizer: etiket ile kutu arasında 8 px; ikisi sağdaki butonlarla aynı
        /// orta çizgide. Panel çerçeve kırpılmayacak kadar uzatılır. Ölçüler tema yazı tipinden sonraki gerçek boyutlardır.
        /// </summary>
        private void FiltreleriDiz()
        {
            const int bosluk = 8, kenar = 10;
            int yarim = KutuCercevesi.Yukseklik / 2;
            int orta = Math.Max(btnYeni.Top + btnYeni.Height / 2, kenar + yarim);
            if (lblAra.AutoSize) lblAra.Size = lblAra.PreferredSize;
            lblAra.Location = new System.Drawing.Point(12, orta - lblAra.Height / 2);
            txtAra.Location = new System.Drawing.Point(lblAra.Right + bosluk + KutuCercevesi.PayX, orta - txtAra.Height / 2);
            pnlUst.Height = orta + yarim + kenar;
        }

        // ---------------- Listeleme ----------------

        private void MusteriListeForm_Load(object sender, EventArgs e)
        {
            yuklendi = true;
            Listele();
        }

        private void Listele()
        {
            if (!yuklendi) return;
            try
            {
                DataTable t = islemler.Listele(txtAra.Text);
                bool aramaVar = txtAra.Text.Trim() != "";
                ListeYardimcisi.BosDurum(dgvMusteriler, aramaVar ? "Müşteri bulunamadı" : "Henüz müşteri yok",
                    aramaVar ? "Farklı bir ad ya da TC'nin tamamını deneyin veya aramayı temizleyin." : "İlk kaydı \"Yeni müşteri\" ile ekleyin.");
                ListeYardimcisi.Bagla(dgvMusteriler, t, "MusteriId");
                SutunlariBicimle();
                kayitYazisi = t.Rows.Count + " müşteri";
                lblKayitSayisi.ForeColor = Tema.Metin;
            }
            catch (Exception ex)
            {
                kayitYazisi = ListeBicimi.Yuklenemedi(dgvMusteriler, "Müşteriler", ex);
                lblKayitSayisi.ForeColor = Tema.Hata;
            }
            KayitSayisiniGoster();
            DugmeleriAyarla();
        }

        private void SutunlariBicimle()
        {
            DataGridView g = dgvMusteriler;
            ListeBicimi.Gizle(g, "MusteriId");
            ListeBicimi.Basliklar(g);
            ListeBicimi.Esnek(g, "Ad", 70, 70);
            ListeBicimi.Esnek(g, "Soyad", 70, 70);
            ListeBicimi.Esnek(g, "TC Kimlik No", 96, 80);
            ListeBicimi.Esnek(g, "Telefon", 96, 80);
            ListeBicimi.Esnek(g, "E-posta", 120, 130);
            ListeBicimi.Esnek(g, "Adres", 150, 220);
        }

        /// <summary>Alt çubuktaki sayı: işaretli satır varsa başına "n işaretli · " eklenir.</summary>
        private void KayitSayisiniGoster()
        {
            lblKayitSayisi.Text = ListeBicimi.IsaretliOneki(secim) + kayitYazisi;
        }

        // ---------------- Seçili müşteri ----------------

        /// <summary>Düğmeler seçili satıra uygulanır; seçim yoksa pasiftir. İşaret kutuları yalnız dışa aktarma içindir.</summary>
        private void DugmeleriAyarla()
        {
            btnDuzenle.Enabled = btnSil.Enabled = ListeBicimi.SeciliSatir(dgvMusteriler) != null;
        }

        private static int MusteriId(DataGridViewRow r) { return Convert.ToInt32(r.Cells["MusteriId"].Value); }

        private void MusteriyiAc()
        {
            DataGridViewRow r = ListeBicimi.SeciliSatir(dgvMusteriler);
            if (r != null) FormAc("Müşteri açılamadı", () => new MusteriDetayForm(MusteriId(r)));
        }

        /// <summary>Müşteri penceresini açar; kaydedilirse listeyi yeniler.</summary>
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
            FormAc("Yeni müşteri açılamadı", () => new MusteriDetayForm());
        }

        private void btnDuzenle_Click(object sender, EventArgs e)
        {
            MusteriyiAc();
        }

        private void dgvMusteriler_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (secim.SecimSutunu(e.ColumnIndex)) return;   // işaret kutusu sütunu müşteriyi açmaz
            if (e.RowIndex >= 0 && Oturum.Yetkili(KullaniciRolu.Acente)) MusteriyiAc();
        }

        private void btnSil_Click(object sender, EventArgs e)
        {
            MusteriyiSil();
        }

        private void MusteriyiSil()
        {
            DataGridViewRow r = ListeBicimi.SeciliSatir(dgvMusteriler);
            if (r == null) return;

            int id = MusteriId(r);
            string adSoyad = r.Cells["Ad"].Value + " " + r.Cells["Soyad"].Value;
            if (!Mesaj.Onay(this, "Müşteri silinsin mi?", adSoyad + " adlı müşterinin kaydı kalıcı olarak silinecek.", "Müşteriyi sil", true))
                return;

            if (ListeBicimi.Calistir(this, "Müşteri silinemedi", () => islemler.Sil(id)))
            {
                secim.Kaldir(id);
                Listele();
                Mesaj.Bilgi(this, adSoyad + " silindi.");
            }
        }

        private void btnKapat_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
