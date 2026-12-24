using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Çok şekillilik gösterimi: tüm poliçeler tek bir List&lt;Police&gt; içinde tutulur,
    /// döngüde aynı metotlar çağrılır; her nesne kendi türünün kuralıyla cevap verir.
    /// </summary>
    public partial class PrimListesiForm : Form
    {
        private readonly PoliceIslemleri islemler = new PoliceIslemleri();
        /// <summary>Okunan bütün poliçeler ve filtreden geçip tabloda gösterilenler (tablo satırlarıyla aynı sırada).</summary>
        private List<Police> policeler = new List<Police>();
        private readonly List<Police> gosterilenler = new List<Police>();
        private readonly SatirSecimi secim;
        private bool yuklendi;
        /// <summary>Veritabanından okunamayan (bozuk) poliçe sayısı; liste yine de açılır.</summary>
        private int okunamayan;
        /// <summary>Tabloya bağlı veri; hasar tutarı değişince yalnızca ilgili sütun güncellenir.</summary>
        private DataTable primTablosu;
        /// <summary>Özet satırının işaretli öneki olmadan hâli.</summary>
        private string ozetMetni = "";

        public PrimListesiForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            UstCubuguDuzenle();
            secim = SatirSecimi.Ekle(dgvPrimler);
            secim.SecimDegisti += OzetiYaz;
            DisariAktarma.ButonEkle(pnlAlt, "Prim_Listesi", () => new[] { new AktarilacakTablo("Prim listesi", dgvPrimler) });
            ListeYardimcisi.GecikmeliArama(txtAra, Goster);
            ListeYardimcisi.Kisayollar(this, dgvPrimler, txtAra, Yenile, null, null);
        }

        /// <summary>Özet satırını yazar; işaretli satır varsa başına "n işaretli · " eklenir.</summary>
        private void OzetiYaz()
        {
            lblOzet.Text = ListeBicimi.IsaretliOneki(secim) + ozetMetni;
        }

        /// <summary>
        /// Kutuları yuvarlak çerçeveli yapar ve satırı çerçeveye göre dizer: panel, çerçevenin üstünde ve altında
        /// 10 px kalacak boyda olur; arama, onay kutusu ve hasar tutarı panelin dikey ortasında, gruplar arasında 20 px durur.
        /// Tema.Uygula'dan sonra çağrılır (yazı tipi değişince ölçüler büyür; yerleşim gerçek ölçülerle yapılır).
        /// </summary>
        private void UstCubuguDuzenle()
        {
            const int grupBoslugu = 20;
            KutuCercevesi.Yerlestir(txtAra);
            KutuCercevesi.Yerlestir(txtHasarTutari);
            pnlUst.Height = KutuCercevesi.Yukseklik + 2 * 10;
            int orta = pnlUst.Height / 2;
            int x = SatirDiz(lblAra.Left, orta, lblAra, txtAra) + grupBoslugu;
            x = SatirDiz(x, orta, chkYalnizAktif) + grupBoslugu;
            SatirDiz(x, orta, lblHasarTutari, txtHasarTutari);
        }

        /// <summary>
        /// Kutudaki örnek hasar tutarını okur. Kutu boşsa, sayı değilse ya da sıfır/eksiyse tutar girilmemiş sayılır
        /// (false döner); bu durumda "Hasar karşılanır mı?" sütununda "–" gösterilir.
        /// </summary>
        private bool HasarTutariGirildi(out decimal tutar)
        {
            string yazi = txtHasarTutari.Text.Trim();
            return decimal.TryParse(yazi, NumberStyles.Number, CultureInfo.CurrentCulture, out tutar) && tutar > 0;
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

        // ---------------- Listeleme ----------------

        private void PrimListesiForm_Load(object sender, EventArgs e)
        {
            Yenile();
        }

        /// <summary>Poliçeleri veritabanından yeniden okur; arama ve filtre bu liste üzerinde çalışır.</summary>
        private void Yenile()
        {
            try
            {
                policeler = islemler.TumunuGetir();
                okunamayan = islemler.Hatalar.Count;
                yuklendi = true;
                Goster();
            }
            catch (Exception ex)
            {
                ozetMetni = ListeBicimi.Yuklenemedi(dgvPrimler, "Poliçeler", ex);
                lblOzet.ForeColor = Tema.Hata;
                OzetiYaz();
            }
        }

        /// <summary>Poliçe "Yalnız aktif poliçeler" kutusuna ve arama metnine (poliçe no, müşteri, tür, bilgi) uyuyor mu?</summary>
        private bool FiltreyeUyar(Police p, string arama)
        {
            if (chkYalnizAktif.Checked && p.GosterilenDurum != "Aktif") return false;
            if (arama == "") return true;
            foreach (string alan in new[] { p.PoliceNo, p.MusteriAdi, p.Tur, p.BilgiYaz() })
                if (alan != null && ListeBicimi.Tr.CompareInfo.IndexOf(alan, arama, CompareOptions.IgnoreCase) >= 0) return true;
            return false;
        }

        private void Goster()
        {
            if (!yuklendi) return;
            decimal hasarTutari;
            bool tutarVar = HasarTutariGirildi(out hasarTutari);

            DataTable tablo = new DataTable();
            tablo.Columns.Add("PoliceId", typeof(int));
            tablo.Columns.Add("Sinif");   // gizli: tür hücresinin ipucunda gösterilir
            tablo.Columns.Add("Poliçe No");
            tablo.Columns.Add("Tür");
            tablo.Columns.Add("Müşteri");
            tablo.Columns.Add("Durum");
            tablo.Columns.Add("Hesaplanan Prim", typeof(decimal));
            tablo.Columns.Add("Kayıtlı Prim", typeof(decimal));
            tablo.Columns.Add("Hasar Karşılanır mı?");
            tablo.Columns.Add("Bilgi");

            Dictionary<string, Prim> turToplamlari = new Dictionary<string, Prim>();
            Prim genelToplam = Prim.Sifir;
            Prim hasar = tutarVar ? new Prim(hasarTutari) : Prim.Sifir;
            string arama = txtAra.Text.Trim();
            int hesaplanamayan = 0;
            gosterilenler.Clear();

            foreach (Police p in policeler)
            {
                if (!FiltreyeUyar(p, arama)) continue;

                // Aynı satırlar her nesne için çalışır; hangi PrimHesapla / HasarKarsilanirMi / BilgiYaz
                // metodunun çalışacağına nesnenin gerçek türü karar verir (override).
                Prim prim;
                try { prim = p.PrimHesapla(); }
                catch (ArgumentException) { hesaplanamayan++; continue; }   // ör. tarifede karşılığı olmayan bilgi; diğerleri yine listelenir

                gosterilenler.Add(p);
                tablo.Rows.Add(p.PoliceId, p.GetType().Name, p.PoliceNo, p.Tur, p.MusteriAdi, p.GosterilenDurum,
                    prim.Tutar, p.KayitliPrim, KarsilanirYazisi(p, tutarVar, hasar), p.BilgiYaz());

                Prim eski;
                if (!turToplamlari.TryGetValue(p.Tur, out eski))
                    eski = Prim.Sifir;
                turToplamlari[p.Tur] = eski + prim;      // Prim + operatörü
                genelToplam = genelToplam + prim;
            }

            bool filtreVar = arama != "" || chkYalnizAktif.Checked;
            ListeYardimcisi.BosDurum(dgvPrimler, policeler.Count == 0 ? "Henüz poliçe yok" : "Poliçe bulunamadı",
                policeler.Count > 0 && filtreVar ? "Aramayı temizleyin ya da \"Yalnız aktif poliçeler\" işaretini kaldırın." : "Eklenen poliçeler burada görünür.");
            primTablosu = tablo;
            ListeYardimcisi.Bagla(dgvPrimler, tablo, "PoliceId");
            SutunlariBicimle();

            List<string> parcalar = new List<string> { gosterilenler.Count + " poliçe" };
            foreach (KeyValuePair<string, Prim> t in turToplamlari)
                parcalar.Add(t.Key + ": " + ListeBicimi.ParaYaz(t.Value.Tutar));
            parcalar.Add("Toplam: " + ListeBicimi.ParaYaz(genelToplam.Tutar));
            int sorunlu = okunamayan + hesaplanamayan;
            if (sorunlu > 0) parcalar.Add(sorunlu + " poliçenin bilgisi eksik, gösterilemedi");
            ozetMetni = string.Join(" · ", parcalar);
            lblOzet.ForeColor = sorunlu > 0 ? Tema.Uyari : Tema.Metin;
            OzetiYaz();
        }

        /// <summary>Örnek hasar bu poliçede karşılanır mı: "Evet" / "Hayır"; tutar girilmediyse "–".</summary>
        private static string KarsilanirYazisi(Police p, bool tutarVar, Prim hasar)
        {
            if (!tutarVar) return "–";
            return p.HasarKarsilanirMi(hasar) ? "Evet" : "Hayır";
        }

        /// <summary>1366 px ekranda yatay kaydırma çıkmayan genişlikler; "Bilgi" kalan yeri doldurur.</summary>
        private void SutunlariBicimle()
        {
            DataGridView g = dgvPrimler;
            ListeBicimi.Gizle(g, "PoliceId", "Sinif");
            ListeBicimi.Basliklar(g);
            ListeBicimi.Sabit(g, "Poliçe No", 104);
            ListeBicimi.Sabit(g, "Tür", 60);
            ListeBicimi.Sabit(g, "Müşteri", 110);
            ListeBicimi.Sabit(g, "Durum", 130);
            ListeBicimi.Sabit(g, "Hesaplanan Prim", 116);
            ListeBicimi.Sabit(g, "Kayıtlı Prim", 96);
            ListeBicimi.Sabit(g, "Hasar Karşılanır mı?", 104);
            ListeBicimi.Esnek(g, "Bilgi", 160, 100);
            ListeBicimi.Para(g, "Hesaplanan Prim", "Kayıtlı Prim");
        }

        private void chkYalnizAktif_CheckedChanged(object sender, EventArgs e)
        {
            Goster();
        }

        /// <summary>
        /// Hasar tutarı değişince tablo yeniden kurulmaz; mevcut tablodaki "Hasar Karşılanır mı?" hücreleri yerinde
        /// güncellenir. Satırlar gosterilenler ile aynı sırada (sıralama DataView'da yapılır, DataTable sırası değişmez).
        /// </summary>
        private void txtHasarTutari_TextChanged(object sender, EventArgs e)
        {
            if (primTablosu == null) return;

            decimal hasarTutari;
            bool tutarVar = HasarTutariGirildi(out hasarTutari);
            Prim hasar = tutarVar ? new Prim(hasarTutari) : Prim.Sifir;
            for (int i = 0; i < gosterilenler.Count; i++)
                primTablosu.Rows[i]["Hasar Karşılanır mı?"] = KarsilanirYazisi(gosterilenler[i], tutarVar, hasar);
        }

        /// <summary>Kutuya yalnızca rakam, binlik/ondalık ayırıcı ve silme tuşu yazılabilir.</summary>
        private void txtHasarTutari_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar) || char.IsDigit(e.KeyChar) || e.KeyChar == '.' || e.KeyChar == ',') return;
            e.Handled = true;
        }

        /// <summary>Kutudan çıkınca geçerli tutar binlik ayırıcılı yazılır (40000 → 40.000); geçersizse olduğu gibi kalır.</summary>
        private void txtHasarTutari_Leave(object sender, EventArgs e)
        {
            decimal tutar;
            if (!HasarTutariGirildi(out tutar)) return;
            string bicimli = tutar.ToString("#,##0.##");
            if (txtHasarTutari.Text != bicimli) txtHasarTutari.Text = bicimli;
        }

        private void dgvPrimler_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || dgvPrimler.Columns[e.ColumnIndex].Name != "Hasar Karşılanır mı?" || e.Value == null) return;
            string d = e.Value.ToString();
            ListeBicimi.Renk(e, d == "Evet" ? Tema.Basari : d == "Hayır" ? Tema.Hata : Tema.IkincilMetin);   // "–": tutar girilmedi
        }

        /// <summary>Tür hücresinin ipucu, satırdaki nesnenin gerçek sınıfını gösterir (çok şekillilik: KaskoPolice, TrafikPolice…).</summary>
        private void dgvPrimler_CellToolTipTextNeeded(object sender, DataGridViewCellToolTipTextNeededEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || dgvPrimler.Columns[e.ColumnIndex].Name != "Tür") return;
            e.ToolTipText = "Nesnenin sınıfı: " + dgvPrimler.Rows[e.RowIndex].Cells["Sinif"].Value;
        }

        private void btnKapat_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
