using System;
using System.Collections.Generic;
using System.Data;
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
        private List<Police> policeler = new List<Police>();
        private readonly SatirSecimi secim;
        /// <summary>Tabloya bağlı veri; hasar tutarı değişince yalnızca ilgili sütun güncellenir (işaretler korunur).</summary>
        private DataTable primTablosu;
        /// <summary>Özet satırının seçim öneki olmadan hâli.</summary>
        private string ozetMetni = "";

        public PrimListesiForm()
        {
            InitializeComponent();
            Tema.Uygula(this);
            UstCubuguDuzenle();
            secim = SatirSecimi.Ekle(dgvPrimler);
            secim.SecimDegisti += OzetiYaz;
            DisariAktarma.ButonEkle(pnlAlt, "Prim_Listesi", () => new[] { new AktarilacakTablo("Prim listesi", dgvPrimler) });
        }

        /// <summary>Özet satırını yazar; işaretli satır varsa başına "n seçili  ·  " eklenir.</summary>
        private void OzetiYaz()
        {
            int n = secim.SeciliSayisi;
            lblOzet.Text = (n > 0 ? n + " seçili  ·  " : "") + ozetMetni;
        }

        /// <summary>
        /// Hasar tutarı kutusunu yuvarlak çerçeveli yapar ve satırı çerçeveye göre dizer: panel, çerçevenin üstünde ve
        /// altında 10 px kalacak boyda olur; etiket ve kutu panelin dikey ortasında durur.
        /// Tema.Uygula'dan sonra çağrılır (yazı tipi değişince ölçüler büyür; yerleşim gerçek ölçülerle yapılır).
        /// </summary>
        private void UstCubuguDuzenle()
        {
            KutuCercevesi.Yerlestir(txtHasarTutari);
            pnlUst.Height = KutuCercevesi.Yukseklik + 2 * 10;
            int orta = pnlUst.Height / 2;
            SatirDiz(lblHasarTutari.Left, orta, lblHasarTutari, txtHasarTutari);
        }

        /// <summary>
        /// Kutudaki örnek hasar tutarını okur. Kutu boşsa, sayı değilse ya da sıfır/eksiyse tutar girilmemiş sayılır
        /// (false döner); bu durumda "Hasar karşılanır mı?" sütununda "–" gösterilir.
        /// </summary>
        private bool HasarTutariGirildi(out decimal tutar)
        {
            string yazi = txtHasarTutari.Text.Trim();
            return decimal.TryParse(yazi, System.Globalization.NumberStyles.Number,
                       System.Globalization.CultureInfo.CurrentCulture, out tutar) && tutar > 0;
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

        private void PrimListesiForm_Load(object sender, EventArgs e)
        {
            try
            {
                policeler = islemler.TumunuGetir();
                Goster();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Poliçeler yüklenemedi:\n" + ex.Message, "Veritabanı hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Goster()
        {
            decimal hasarTutari;
            bool tutarVar = HasarTutariGirildi(out hasarTutari);

            DataTable tablo = new DataTable();
            tablo.Columns.Add("Poliçe No");
            tablo.Columns.Add("Tür (nesne sınıfı)");
            tablo.Columns.Add("Müşteri");
            tablo.Columns.Add("Hesaplanan Prim", typeof(decimal));
            tablo.Columns.Add("Kayıtlı Prim", typeof(decimal));
            tablo.Columns.Add("Hasar Karşılanır mı?");
            tablo.Columns.Add("Bilgi");

            Dictionary<string, Prim> turToplamlari = new Dictionary<string, Prim>();
            Prim genelToplam = Prim.Sifir;
            Prim hasar = tutarVar ? new Prim(hasarTutari) : Prim.Sifir;

            foreach (Police p in policeler)
            {
                // Aynı satırlar her nesne için çalışır; hangi PrimHesapla / HasarKarsilanirMi / BilgiYaz
                // metodunun çalışacağına nesnenin gerçek türü karar verir (override).
                Prim prim = p.PrimHesapla();
                string karsilanir = "–";   // tutar girilene kadar sonuç gösterilmez
                if (tutarVar)
                    karsilanir = p.HasarKarsilanirMi(hasar) ? "Evet" : "Hayır";

                tablo.Rows.Add(p.PoliceNo, p.Tur + " (" + p.GetType().Name + ")", p.MusteriAdi,
                    prim.Tutar, p.KayitliPrim, karsilanir, p.BilgiYaz());

                Prim eski;
                if (!turToplamlari.TryGetValue(p.Tur, out eski))
                    eski = Prim.Sifir;
                turToplamlari[p.Tur] = eski + prim;      // Prim + operatörü
                genelToplam = genelToplam + prim;
            }

            primTablosu = tablo;
            dgvPrimler.DataSource = tablo;
            dgvPrimler.Columns["Hesaplanan Prim"].DefaultCellStyle.Format = "N2";
            dgvPrimler.Columns["Kayıtlı Prim"].DefaultCellStyle.Format = "N2";
            // Tutarlar başlıklarıyla birlikte sağa (bağlamadan sonra; sütunlar yeni oluştu).
            Tema.SutunHizala(dgvPrimler, DataGridViewContentAlignment.MiddleRight, "Hesaplanan Prim", "Kayıtlı Prim");

            List<string> parcalar = new List<string>();
            foreach (KeyValuePair<string, Prim> t in turToplamlari)
                parcalar.Add(t.Key + ": " + t.Value);
            ozetMetni = policeler.Count + " poliçe  |  " + string.Join("  |  ", parcalar)
                      + "  |  Toplam: " + genelToplam;
            OzetiYaz();
        }

        /// <summary>
        /// Hasar tutarı değişince tablo yeniden kurulmaz (yeni satır nesneleri işaretleri düşürürdü);
        /// mevcut tablodaki "Hasar Karşılanır mı?" hücreleri yerinde güncellenir. Satırlar policeler ile aynı sırada
        /// (sıralama DataView'da yapılır, DataTable sırası değişmez).
        /// </summary>
        private void txtHasarTutari_TextChanged(object sender, EventArgs e)
        {
            if (policeler.Count == 0) return;
            if (primTablosu == null || primTablosu.Rows.Count != policeler.Count) { Goster(); return; }

            decimal hasarTutari;
            bool tutarVar = HasarTutariGirildi(out hasarTutari);
            Prim hasar = tutarVar ? new Prim(hasarTutari) : Prim.Sifir;
            for (int i = 0; i < policeler.Count; i++)
            {
                string karsilanir = "–";
                if (tutarVar)
                    karsilanir = policeler[i].HasarKarsilanirMi(hasar) ? "Evet" : "Hayır";
                primTablosu.Rows[i]["Hasar Karşılanır mı?"] = karsilanir;
            }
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
            if (dgvPrimler.Columns[e.ColumnIndex].Name != "Hasar Karşılanır mı?" || e.Value == null) return;
            string d = e.Value.ToString();
            if (d == "Evet") e.CellStyle.ForeColor = System.Drawing.Color.DarkGreen;
            else if (d == "Hayır") e.CellStyle.ForeColor = System.Drawing.Color.Firebrick;
            else e.CellStyle.ForeColor = Tema.IkincilMetin;   // "–": tutar girilmedi
        }

        private void btnKapat_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
