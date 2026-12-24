using System;
using System.Data;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Prim tarifeleri (piyasa değerleri): yönetici her ay değişen tavan primleri, oranları ve
    /// birim bedelleri buradan günceller. Kod değişmeden yeni primler bu değerlerle hesaplanır.
    /// </summary>
    public partial class TarifeForm : Form
    {
        private readonly TarifeIslemleri islemler = new TarifeIslemleri();
        private bool yuklendi;
        private readonly SatirSecimi secim;
        /// <summary>Kayıt sayısı yazısının işaretli öneki olmadan hâli.</summary>
        private string kayitMetni = "";

        public TarifeForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            UstCubuguDuzenle();
            secim = SatirSecimi.Ekle(dgvTarifeler);
            secim.SecimDegisti += KayitYaz;
            DisariAktarma.ButonEkle(pnlAlt, "Tarifeler", () => new[] { new AktarilacakTablo("Prim tarifeleri", dgvTarifeler) });
            lblBilgi.ForeColor = Tema.IkincilMetin;
            cmbTur.Items.Add("Tümü");   // türler sayfa açılırken tablodan gelir
            cmbTur.SelectedIndex = 0;

            ListeYardimcisi.Kisayollar(this, dgvTarifeler, null, Listele, DegeriGuncelle, null);
            dgvTarifeler.SelectionChanged += (s, e) => DugmeleriAyarla();
            DugmeleriAyarla();
        }

        /// <summary>
        /// Tür kutusunu yuvarlak çerçeveli yapar ve üst çubuğu çerçeveye göre dizer: "Tür:" etiketi, kutu ve bilgi
        /// yazısı aynı orta çizgide, aralarında 8 px boşluk; sağdaki buton da aynı çizgide. Panel üstte ve altta en az
        /// 10 px boşluk kalacak kadar yüksek tutulur. Tema.Uygula'dan sonra çağrılır.
        /// </summary>
        private void UstCubuguDuzenle()
        {
            KutuCercevesi.Yerlestir(cmbTur);
            pnlUst.Height = Math.Max(pnlUst.Height, KutuCercevesi.Yukseklik + 2 * 10);
            int orta = pnlUst.Height / 2;
            SatirDiz(lblTur.Left, orta, lblTur, cmbTur, lblBilgi);
            btnGuncelle.Top = orta - btnGuncelle.Height / 2;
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

        private void TarifeForm_Load(object sender, EventArgs e)
        {
            yuklendi = true;
            Listele();
        }

        /// <summary>Tür kutusunu bir kez SigortaTurleri tablosundan doldurur (veritabanı yoksa sonraki yenilemede dener).</summary>
        private void TurleriDoldur()
        {
            if (cmbTur.Items.Count > 1) return;
            foreach (DataRow r in islemler.SigortaTurleri().Rows)
                cmbTur.Items.Add(r["TurKodu"].ToString());
        }

        private void Listele()
        {
            if (!yuklendi) return;
            try
            {
                TurleriDoldur();
                string tur = cmbTur.SelectedIndex <= 0 ? "" : cmbTur.SelectedItem.ToString();
                DataTable t = islemler.Listele(tur);
                ListeYardimcisi.BosDurum(dgvTarifeler, "Tarife değeri bulunamadı",
                    tur == "" ? "Bu tabloda kayıt yok." : "Tür filtresini \"Tümü\" yapın.");
                ListeYardimcisi.Bagla(dgvTarifeler, t, "TarifeId");
                SutunlariBicimle();
                kayitMetni = t.Rows.Count + " değer";
                lblKayit.ForeColor = Tema.Metin;
            }
            catch (Exception ex)
            {
                kayitMetni = ListeBicimi.Yuklenemedi(dgvTarifeler, "Tarifeler", ex);
                lblKayit.ForeColor = Tema.Hata;
            }
            KayitYaz();
            DugmeleriAyarla();
        }

        /// <summary>Anlaşılır açıklama başta durur; tarife kodu gri yazıyla ikinci sütundadır.</summary>
        private void SutunlariBicimle()
        {
            DataGridView g = dgvTarifeler;
            ListeBicimi.Gizle(g, "TarifeId");
            ListeBicimi.Basliklar(g);
            g.Columns["Parametre"].HeaderText = "Kod";
            g.Columns["Güncelleme"].HeaderText = "Güncellendi";

            int sira = 1;   // 0: işaret kutusu
            foreach (string ad in new[] { "Açıklama", "Parametre", "Tür", "Değer", "Kaynak", "Güncelleme" })
                g.Columns[ad].DisplayIndex = sira++;

            ListeBicimi.Esnek(g, "Açıklama", 240, 150);
            ListeBicimi.Sabit(g, "Parametre", 170);
            ListeBicimi.Sabit(g, "Tür", 70);
            ListeBicimi.Sabit(g, "Değer", 100);
            ListeBicimi.Esnek(g, "Kaynak", 160, 70);
            ListeBicimi.Sabit(g, "Güncelleme", 100);
            ListeBicimi.Tarih(g, "Güncelleme");
            g.Columns["Değer"].DefaultCellStyle.Format = "#,##0.######";
            Tema.SutunHizala(g, DataGridViewContentAlignment.MiddleRight, "Değer");
        }

        /// <summary>Tarife kodu ikinci planda kalsın diye gri yazılır.</summary>
        private void dgvTarifeler_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex >= 0 && dgvTarifeler.Columns[e.ColumnIndex].Name == "Parametre") ListeBicimi.Renk(e, Tema.IkincilMetin);
        }

        /// <summary>Kayıt sayısını yazar; işaretli satır varsa başına "n işaretli · " eklenir.</summary>
        private void KayitYaz()
        {
            lblKayit.Text = ListeBicimi.IsaretliOneki(secim) + kayitMetni;
        }

        private void cmbTur_SelectedIndexChanged(object sender, EventArgs e)
        {
            Listele();
        }

        /// <summary>Düğme seçili satıra uygulanır; seçim yoksa pasiftir.</summary>
        private void DugmeleriAyarla()
        {
            btnGuncelle.Enabled = ListeBicimi.SeciliSatir(dgvTarifeler) != null;
        }

        private void btnGuncelle_Click(object sender, EventArgs e)
        {
            DegeriGuncelle();
        }

        /// <summary>Seçili tarife değerini sorar, aralığını denetler ve "eski → yeni" onayından sonra kaydeder.</summary>
        private void DegeriGuncelle()
        {
            DataGridViewRow satir = ListeBicimi.SeciliSatir(dgvTarifeler);
            if (satir == null) return;

            int id = Convert.ToInt32(satir.Cells["TarifeId"].Value);
            decimal eski = Convert.ToDecimal(satir.Cells["Değer"].Value);
            string tur = satir.Cells["Tür"].Value.ToString(), parametre = satir.Cells["Parametre"].Value.ToString();
            string aciklama = Convert.ToString(satir.Cells["Açıklama"].Value);
            string ad = tur + " · " + (aciklama == "" ? parametre : aciklama);

            string girdi = Mesaj.Girdi(this, "Tarife değerini güncelle",
                ad + "\n" + TarifeIslemleri.AralikAciklamasi(tur, parametre) + "\nYeni değer:", "Devam et",
                eski.ToString("0.######", ListeBicimi.Tr), yazi => DegerHatasi(tur, parametre, yazi));
            if (girdi == null) return;   // vazgeçildi

            ListeBicimi.Calistir(this, "Tarife güncellenemedi", () =>
            {
                decimal yeni = TarifeIslemleri.DegerOku(tur, parametre, girdi);
                if (yeni == eski)
                {
                    Mesaj.Bilgi(this, "Değer aynı; değişiklik yapılmadı.");
                    return;
                }
                if (!Mesaj.Onay(this, "Tarife değeri değişsin mi?",
                        ad + "\n" + DegerYaz(eski) + " → " + DegerYaz(yeni)
                        + "\n\nYeni poliçeler bu değerle hesaplanır; kayıtlı poliçelerin primi değişmez.", "Değeri güncelle"))
                    return;

                islemler.Guncelle(id, yeni);
                Listele();
                Mesaj.Bilgi(this, "Tarife güncellendi: " + DegerYaz(eski) + " → " + DegerYaz(yeni));
            });
        }

        private static string DegerYaz(decimal deger) { return deger.ToString("#,##0.######", ListeBicimi.Tr); }

        /// <summary>Yazılan değer sayı değilse ya da bu parametrenin aralığı dışındaysa açıklama, uygunsa null döner.</summary>
        private static string DegerHatasi(string tur, string parametre, string yazi)
        {
            try
            {
                TarifeIslemleri.DegerOku(tur, parametre, yazi);
                return null;
            }
            catch (ArgumentException ex) { return ListeBicimi.IlkSatir(ex.Message); }
        }

        private void dgvTarifeler_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            // İşaret kutusuna hızlı iki tıklama güncelleme penceresini açmasın.
            if (e.RowIndex >= 0 && !secim.SecimSutunu(e.ColumnIndex)) DegeriGuncelle();
        }

        private void btnKapat_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
