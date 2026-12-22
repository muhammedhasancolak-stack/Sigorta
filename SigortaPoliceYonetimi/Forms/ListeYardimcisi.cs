using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Liste sayfalarının ortak davranışları: konumu koruyan yenileme, gecikmeli arama, klavye kısayolları, boş durum.</summary>
    public static class ListeYardimcisi
    {
        // ---------------- Konumu koruyan bağlama ----------------

        /// <summary>
        /// Tabloyu yeniden bağlar; seçili kayıt, kaydırma konumu ve sıralama korunur.
        /// <paramref name="kimlikSutunu"/>: kaydı tanıyan sütun (ör. "PoliceId").
        /// </summary>
        public static void Bagla(DataGridView tablo, object kaynak, string kimlikSutunu)
        {
            string secili = tablo.CurrentRow == null ? null : Kimlik(tablo.CurrentRow, kimlikSutunu);
            string seciliSutun = tablo.CurrentCell == null ? null : tablo.CurrentCell.OwningColumn.Name;
            int ilk = tablo.FirstDisplayedScrollingRowIndex;
            string ilkGorunen = ilk < 0 || ilk >= tablo.Rows.Count ? null : Kimlik(tablo.Rows[ilk], kimlikSutunu);
            int yatay = tablo.HorizontalScrollingOffset;
            string siralanan = tablo.SortedColumn == null ? null : tablo.SortedColumn.Name;
            ListSortDirection yon = tablo.SortOrder == SortOrder.Descending ? ListSortDirection.Descending : ListSortDirection.Ascending;

            tablo.DataSource = kaynak;

            if (siralanan != null && tablo.Columns.Contains(siralanan) && tablo.Rows.Count > 0
                && tablo.Columns[siralanan].SortMode != DataGridViewColumnSortMode.NotSortable)
            {
                try { tablo.Sort(tablo.Columns[siralanan], yon); }
                catch (InvalidOperationException) { /* sıralanamayan kaynak: sıralama verildiği gibi kalır */ }
            }

            DataGridViewRow satir = SatirBul(tablo, kimlikSutunu, secili);
            DataGridViewColumn sutun = GorunenSutun(tablo, seciliSutun);
            if (satir != null && sutun != null) tablo.CurrentCell = satir.Cells[sutun.Index];

            DataGridViewRow ilkSatir = SatirBul(tablo, kimlikSutunu, ilkGorunen);
            if (ilkSatir == null || !tablo.IsHandleCreated) return;
            try
            {
                tablo.FirstDisplayedScrollingRowIndex = ilkSatir.Index;
                tablo.HorizontalScrollingOffset = yatay;
            }
            catch (InvalidOperationException) { /* tablo satır gösteremeyecek kadar küçük: kaydırılacak yer yok */ }
        }

        private static string Kimlik(DataGridViewRow satir, string sutun)
        {
            if (string.IsNullOrEmpty(sutun) || !satir.DataGridView.Columns.Contains(sutun)) return null;
            object v = satir.Cells[sutun].Value;
            return v == null || v == DBNull.Value ? null : Convert.ToString(v);
        }

        private static DataGridViewRow SatirBul(DataGridView tablo, string sutun, string kimlik)
        {
            if (kimlik == null) return null;
            foreach (DataGridViewRow r in tablo.Rows)
                if (!r.IsNewRow && r.Visible && Kimlik(r, sutun) == kimlik) return r;
            return null;
        }

        /// <summary>Verilen adlı görünür sütun; yoksa ilk görünür sütun (gizli hücre seçilemez).</summary>
        private static DataGridViewColumn GorunenSutun(DataGridView tablo, string ad)
        {
            if (ad != null && tablo.Columns.Contains(ad) && tablo.Columns[ad].Visible) return tablo.Columns[ad];
            return tablo.Columns.GetFirstColumn(DataGridViewElementStates.Visible);
        }

        // ---------------- Gecikmeli arama ----------------

        /// <summary>Yazma bittikten 300 ms sonra bir kez arar (her harfte sorgu çalışmaz). Enter beklemeden arar.</summary>
        public static void GecikmeliArama(TextBox kutu, Action ara)
        {
            Timer sayac = new Timer { Interval = 300 };
            Action calistir = () =>
            {
                sayac.Stop();
                if (!kutu.IsDisposed && !kutu.Disposing) ara();
            };
            sayac.Tick += (s, e) => calistir();
            kutu.TextChanged += (s, e) => { sayac.Stop(); sayac.Start(); };
            kutu.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.Handled = e.SuppressKeyPress = true;   // tek satırlı kutuda Enter bip sesi çıkarır
                if (sayac.Enabled) calistir();
            };
            kutu.Disposed += (s, e) => sayac.Dispose();   // sayfa kapanınca bekleyen arama çalışmaz
        }

        // ---------------- Klavye kısayolları ----------------

        private class Kisayol
        {
            public Control Sayfa;
            public DataGridView Tablo;
            public TextBox Arama;
            public Action Yenile, Ac, Sil;
        }

        private static readonly List<Kisayol> kisayollar = new List<Kisayol>();

        /// <summary>
        /// F5 yenile, Ctrl+F arama kutusu, Enter aç, Delete sil; arama kutusunda Esc yazıyı temizler. Kullanılmayanlar null verilir.
        /// Tuşları ana pencere <see cref="TusIsle"/> ile iletir: odak sol menüdeyken de F5 ve Ctrl+F çalışır.
        /// Enter ve Delete yalnız odak tablodayken geçerlidir; yazı kutusunda yazarken çalışmaz.
        /// </summary>
        public static void Kisayollar(Control sayfa, DataGridView tablo, TextBox arama, Action yenile, Action ac, Action sil)
        {
            if (sayfa == null) throw new ArgumentException("Sayfa verilmedi.");
            Kisayol k = new Kisayol { Sayfa = sayfa, Tablo = tablo, Arama = arama, Yenile = yenile, Ac = ac, Sil = sil };
            kisayollar.Add(k);
            sayfa.Disposed += (s, e) => kisayollar.Remove(k);
        }

        /// <summary>Açık sayfanın kısayolunu çalıştırır; tuş kullanıldıysa true.</summary>
        internal static bool TusIsle(Control acikSayfa, Keys tus)
        {
            if (acikSayfa == null) return false;
            List<Kisayol> adaylar = kisayollar.FindAll(k => k.Sayfa == acikSayfa || acikSayfa.Contains(k.Sayfa));
            if (adaylar.Count == 0) return false;

            // Birden çok tablolu sayfada (raporlar) görünen sekmenin kaydı geçerlidir
            Kisayol gorunen = adaylar.Find(k => k.Tablo == null || k.Tablo.Visible) ?? adaylar[0];
            Kisayol odakli = adaylar.Find(k => k.Tablo != null && k.Tablo.Focused);
            switch (tus)
            {
                case Keys.F5:
                    return Calistir(gorunen.Yenile);
                case Keys.Control | Keys.F:
                    if (gorunen.Arama == null || !gorunen.Arama.CanFocus) return false;
                    gorunen.Arama.Focus();
                    gorunen.Arama.SelectAll();
                    return true;
                case Keys.Escape:
                    Kisayol arayan = adaylar.Find(k => k.Arama != null && k.Arama.Focused && k.Arama.TextLength > 0);
                    if (arayan == null) return false;
                    arayan.Arama.Clear();
                    return true;
                case Keys.Enter:
                    return odakli != null && odakli.Tablo.CurrentRow != null && Calistir(odakli.Ac);
                case Keys.Delete:
                    return odakli != null && odakli.Tablo.CurrentRow != null && Calistir(odakli.Sil);
                default:
                    return false;
            }
        }

        private static bool Calistir(Action islem)
        {
            if (islem == null) return false;
            islem();
            return true;
        }

        // ---------------- Boş durum ----------------

        private class BosYazi { public string Baslik, Aciklama; }

        private static readonly ConditionalWeakTable<DataGridView, BosYazi> bosYazilar = new ConditionalWeakTable<DataGridView, BosYazi>();
        private static readonly Font BosBaslikYazisi = new Font("Segoe UI Semibold", 11F);

        /// <summary>Tablo boşken ortasında görünecek açıklama (ör. "Kayıt bulunamadı", "Filtreyi temizleyin"). Yeniden çağrılınca yazı değişir.</summary>
        public static void BosDurum(DataGridView tablo, string baslik, string aciklama)
        {
            BosYazi y;
            if (!bosYazilar.TryGetValue(tablo, out y))
            {
                y = new BosYazi();
                bosYazilar.Add(tablo, y);
                tablo.Paint += BosDurumCiz;
                tablo.Resize += BosDurumYenile;
                tablo.Scroll += BosDurumYenile;
                tablo.DataBindingComplete += BosDurumYenile;
            }
            y.Baslik = baslik;
            y.Aciklama = aciklama;
            tablo.Invalidate();
        }

        /// <summary>Tablo yalnız değişen parçayı çizdiği için ortadaki yazı bozulmasın diye tamamı yenilenir.</summary>
        private static void BosDurumYenile(object sender, EventArgs e)
        {
            DataGridView g = (DataGridView)sender;
            if (g.Rows.Count == 0) g.Invalidate();
        }

        private static void BosDurumCiz(object sender, PaintEventArgs e)
        {
            DataGridView g = (DataGridView)sender;
            BosYazi y;
            // Henüz yüklenmemiş tabloda (kaynak yok) "kayıt yok" denmez
            if (g.Rows.Count > 0 || g.DataSource == null || !bosYazilar.TryGetValue(g, out y)) return;

            const int ikonBoyu = 36, kenar = 16;
            const TextFormatFlags bicim = TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
            int ust = g.ColumnHeadersVisible ? g.ColumnHeadersHeight : 0;
            int gen = Math.Min(460, g.ClientSize.Width - 2 * kenar), alan = g.ClientSize.Height - ust;
            if (gen < 80) return;
            int baslikBoyu = TextRenderer.MeasureText(e.Graphics, y.Baslik, BosBaslikYazisi, new Size(gen, 0), bicim).Height;
            int aciklamaBoyu = string.IsNullOrEmpty(y.Aciklama) ? 0
                : TextRenderer.MeasureText(e.Graphics, y.Aciklama, Tema.Yazi, new Size(gen, 0), bicim).Height;
            bool ikonVar = alan >= ikonBoyu + baslikBoyu + aciklamaBoyu + 32;
            int toplam = (ikonVar ? ikonBoyu + 10 : 0) + baslikBoyu + (aciklamaBoyu > 0 ? 4 + aciklamaBoyu : 0);
            int x = (g.ClientSize.Width - gen) / 2, yy = ust + Math.Max(4, (alan - toplam) / 2);

            if (ikonVar)
            {
                using (Bitmap ik = Tema.IkonResmi(Tema.Ikon.Ara, Tema.GirisKenari, ikonBoyu))
                    e.Graphics.DrawImage(ik, (g.ClientSize.Width - ikonBoyu) / 2, yy);
                yy += ikonBoyu + 10;
            }
            TextRenderer.DrawText(e.Graphics, y.Baslik, BosBaslikYazisi, new Rectangle(x, yy, gen, baslikBoyu), Tema.Metin, bicim);
            if (aciklamaBoyu > 0)
                TextRenderer.DrawText(e.Graphics, y.Aciklama, Tema.Yazi, new Rectangle(x, yy + baslikBoyu + 4, gen, aciklamaBoyu), Tema.IkincilMetin, bicim);
        }
    }
}
