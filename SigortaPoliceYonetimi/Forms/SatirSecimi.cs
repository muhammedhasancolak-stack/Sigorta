using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Bir listeye en başta onay kutusu sütunu ekler (başlıkta "tümünü seç").
    /// İşaretler hücrede değil burada tutulur (satırın bağlı nesnesine göre); böylece sıralamada satırı izler.
    /// Dışa aktarma, işaretli satır varsa yalnızca onları yazar (<see cref="AktarilacakSatirlar"/>).
    /// </summary>
    public class SatirSecimi
    {
        /// <summary>Onay kutusu sütununun adı; dışa aktarmada bu sütun atlanır.</summary>
        public const string SutunAdi = "colSec";

        private static readonly ConditionalWeakTable<DataGridView, SatirSecimi> Kayitlar = new ConditionalWeakTable<DataGridView, SatirSecimi>();

        private readonly DataGridView tablo;
        private readonly DataGridViewTextBoxColumn sutun;
        private readonly HashSet<object> secili = new HashSet<object>();

        /// <summary>İşaretler değişince (tıklama, tümünü seç, temizle, yeniden yükleme) tetiklenir.</summary>
        public event Action SecimDegisti;

        private SatirSecimi(DataGridView tablo)
        {
            this.tablo = tablo;
            sutun = new DataGridViewTextBoxColumn
            {
                Name = SutunAdi,
                HeaderText = "",
                Width = 42,
                MinimumWidth = 42,
                Resizable = DataGridViewTriState.False,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,   // tablo Fill modundaysa genişlemesin
                SortMode = DataGridViewColumnSortMode.NotSortable,
                ReadOnly = true,
                Frozen = false
            };
            tablo.Columns.Add(sutun);
            sutun.DisplayIndex = 0;

            tablo.CellPainting += HucreCiz;
            tablo.CellMouseClick += HucreTiklandi;
            tablo.CellFormatting += SatirRengi;
            tablo.KeyDown += TusBasildi;
            tablo.DataBindingComplete += (s, e) => { sutun.DisplayIndex = 0; Ayikla(); };
            tablo.ColumnAdded += (s, e) => { if (e.Column != sutun) sutun.DisplayIndex = 0; };
        }

        /// <summary>Tabloya seçim sütununu ekler (iki kez çağrılırsa ilkini döndürür).</summary>
        public static SatirSecimi Ekle(DataGridView tablo)
        {
            if (tablo == null) throw new ArgumentException("Tablo verilmedi.");
            SatirSecimi kayit;
            if (Kayitlar.TryGetValue(tablo, out kayit)) return kayit;
            var yeni = new SatirSecimi(tablo);
            Kayitlar.Add(tablo, yeni);
            return yeni;
        }

        /// <summary>Tabloya eklenmiş seçim; yoksa null.</summary>
        public static SatirSecimi Bul(DataGridView tablo)
        {
            SatirSecimi kayit;
            return tablo != null && Kayitlar.TryGetValue(tablo, out kayit) ? kayit : null;
        }

        /// <summary>Verilen sütun seçim sütunu mu? (Çift tıklama/hücre tıklaması olaylarında atlamak için.)</summary>
        public bool SecimSutunu(int sutunIndex) { return sutunIndex == sutun.Index; }

        /// <summary>Şu an listede görünen işaretli satır sayısı.</summary>
        public int SeciliSayisi { get { return SeciliSatirlar().Count(); } }

        /// <summary>Tüm işaretleri kaldırır.</summary>
        public void Temizle()
        {
            if (secili.Count == 0) return;
            secili.Clear();
            Degisti();
        }

        /// <summary>
        /// Dışa aktarılacak satırlar: tabloda seçim varsa ve işaretli satır varsa yalnızca onlar, yoksa görünen tüm satırlar.
        /// </summary>
        public static IEnumerable<DataGridViewRow> AktarilacakSatirlar(DataGridView tablo)
        {
            SatirSecimi sec = Bul(tablo);
            if (sec != null && sec.SeciliSayisi > 0) return sec.SeciliSatirlar().ToList();
            return tablo.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow && r.Visible).ToList();
        }

        /// <summary>Dışa aktarılacak satır sayısı.</summary>
        public static int SatirSayisi(DataGridView tablo) { return AktarilacakSatirlar(tablo).Count(); }

        // ---------------- İç işler ----------------

        private static object Anahtar(DataGridViewRow r) { return r.DataBoundItem ?? r; }

        private IEnumerable<DataGridViewRow> SeciliSatirlar()
        {
            return tablo.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow && r.Visible && secili.Contains(Anahtar(r)));
        }

        private List<DataGridViewRow> GorunenSatirlar()
        {
            return tablo.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow && r.Visible).ToList();
        }

        /// <summary>Yeniden yüklemeden sonra listede artık olmayan işaretleri düşürür.</summary>
        private void Ayikla()
        {
            if (secili.Count == 0) { Degisti(); return; }
            var mevcut = new HashSet<object>(GorunenSatirlar().Select(Anahtar));
            secili.IntersectWith(mevcut);
            Degisti();
        }

        private void Degisti()
        {
            tablo.Invalidate();
            if (SecimDegisti != null) SecimDegisti();
        }

        private void Degistir(DataGridViewRow r)
        {
            object k = Anahtar(r);
            if (!secili.Remove(k)) secili.Add(k);
            Degisti();
        }

        private void HucreTiklandi(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || e.ColumnIndex != sutun.Index) return;
            if (e.RowIndex >= 0)
            {
                Degistir(tablo.Rows[e.RowIndex]);
                return;
            }
            // Başlık: hepsi işaretliyse temizle, değilse görünenlerin hepsini işaretle
            List<DataGridViewRow> gorunen = GorunenSatirlar();
            if (gorunen.Count > 0 && gorunen.All(r => secili.Contains(Anahtar(r))))
                secili.Clear();
            else
                foreach (DataGridViewRow r in gorunen) secili.Add(Anahtar(r));
            Degisti();
        }

        private void TusBasildi(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Space || tablo.CurrentRow == null || tablo.CurrentRow.IsNewRow) return;
            Degistir(tablo.CurrentRow);
            e.Handled = true;
        }

        private void SatirRengi(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= tablo.Rows.Count) return;
            if (secili.Count > 0 && secili.Contains(Anahtar(tablo.Rows[e.RowIndex])))
                e.CellStyle.BackColor = Tema.BasariZemini;
        }

        /// <summary>
        /// Başlık kutusunun durumu: 0 boş, 1 yarım, 2 hepsi işaretli. Başlık her çizildiğinde çağrıldığı için
        /// işaret yoksa satırlara hiç bakılmaz, sonuç belli olunca da tarama bırakılır.
        /// </summary>
        private int BaslikDurumu()
        {
            if (secili.Count == 0) return 0;
            bool isaretliVar = false, bosVar = false;
            foreach (DataGridViewRow r in tablo.Rows)
            {
                if (r.IsNewRow || !r.Visible) continue;
                if (secili.Contains(Anahtar(r))) isaretliVar = true; else bosVar = true;
                if (isaretliVar && bosVar) return 1;
            }
            return isaretliVar ? 2 : 0;
        }

        private void HucreCiz(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.ColumnIndex != sutun.Index) return;

            int durum;   // 0: boş, 1: yarım (başlık), 2: işaretli
            if (e.RowIndex < 0)
            {
                durum = BaslikDurumu();
                e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.Border);
            }
            else
            {
                durum = secili.Contains(Anahtar(tablo.Rows[e.RowIndex])) ? 2 : 0;
                e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.Border | DataGridViewPaintParts.SelectionBackground);
            }

            GraphicsState onceki = e.Graphics.Save();
            try
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                const int boy = 18;
                var kutu = new Rectangle(e.CellBounds.Left + (e.CellBounds.Width - boy) / 2,
                    e.CellBounds.Top + (e.CellBounds.Height - boy) / 2, boy, boy);
                using (GraphicsPath yol = YuvarlakYol(kutu, 5))
                {
                    if (durum == 0)
                    {
                        using (var zemin = new SolidBrush(Color.White)) e.Graphics.FillPath(zemin, yol);
                        using (var kenar = new Pen(ColorTranslator.FromHtml("#9AA8A2"), 1.5f)) e.Graphics.DrawPath(kenar, yol);
                    }
                    else
                    {
                        using (var zemin = new SolidBrush(Tema.Ana)) e.Graphics.FillPath(zemin, yol);
                        using (var kalem = new Pen(Color.White, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                        {
                            if (durum == 2)
                                e.Graphics.DrawLines(kalem, new[] { new PointF(kutu.Left + 4.5f, kutu.Top + 9.5f), new PointF(kutu.Left + 7.8f, kutu.Top + 12.8f), new PointF(kutu.Left + 13.5f, kutu.Top + 5.5f) });
                            else
                                e.Graphics.DrawLine(kalem, kutu.Left + 5, kutu.Top + boy / 2f, kutu.Right - 5, kutu.Top + boy / 2f);
                        }
                    }
                }
            }
            finally { e.Graphics.Restore(onceki); }
            e.Handled = true;
        }

        private static GraphicsPath YuvarlakYol(Rectangle r, int yaricap)
        {
            int d = yaricap * 2;
            var yol = new GraphicsPath();
            yol.AddArc(r.Left, r.Top, d, d, 180, 90);
            yol.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            yol.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            yol.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            yol.CloseFigure();
            return yol;
        }
    }
}
