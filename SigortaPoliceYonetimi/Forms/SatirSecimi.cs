using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Bir listeye en başta onay kutusu sütunu ekler (başlıkta "tümünü seç").
    /// İşaretler hücrede değil burada, kayıt numarasıyla (PoliceId, MusteriId…) tutulur; sıralamada, yenilemede ve arama
    /// değişince korunur. Kayıt numarası olmayan tabloda satırın bağlı nesnesi kullanılır ve yenilemede işaretler düşer.
    /// Dışa aktarma, ekranda işaretli satır varsa yalnızca onları yazar (<see cref="AktarilacakSatirlar"/>).
    /// </summary>
    public class SatirSecimi
    {
        /// <summary>Onay kutusu sütununun adı; dışa aktarmada bu sütun atlanır.</summary>
        public const string SutunAdi = "colSec";

        private static readonly ConditionalWeakTable<DataGridView, SatirSecimi> Kayitlar = new ConditionalWeakTable<DataGridView, SatirSecimi>();

        private readonly DataGridView tablo;
        private readonly DataGridViewTextBoxColumn sutun;
        private readonly HashSet<object> secili = new HashSet<object>();

        /// <summary>Kaydı tanıyan sütun adları; tabloda bulunan ilki kullanılır.</summary>
        private static readonly string[] KimlikSutunlari = { "TaksitId", "PoliceId", "MusteriId", "HasarId", "TarifeId" };
        private string kimlikSutunu;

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
            tablo.KeyDown += TusBasildi;
            tablo.DataBindingComplete += (s, e) => { sutun.DisplayIndex = 0; KimlikBul(); Ayikla(); };
            tablo.ColumnAdded += (s, e) => { if (e.Column != sutun) sutun.DisplayIndex = 0; };
            KimlikBul();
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

        /// <summary>Tüm işaretli kayıtların sayısı (arama yüzünden ekranda olmayanlar dahil).</summary>
        public int SeciliSayisi { get { return secili.Count; } }

        /// <summary>İşaretli kayıtlardan şu an ekranda olanların sayısı; dışa aktarılacak sayı budur.</summary>
        public int GorunenSeciliSayisi { get { return secili.Count == 0 ? 0 : SeciliSatirlar().Count(); } }

        /// <summary>
        /// Silinen kaydın işaretini kaldırır (<paramref name="kimlik"/>: kayıt numarası). Listede olmayan kaydın silindiği mi
        /// yoksa aramaya mı takıldığı buradan anlaşılamaz; bu yüzden silen sayfa çağırır.
        /// </summary>
        public void Kaldir(int kimlik)
        {
            if (secili.Remove((long)kimlik)) Degisti();
        }

        /// <summary>Tüm işaretleri kaldırır.</summary>
        public void Temizle()
        {
            if (secili.Count == 0) return;
            secili.Clear();
            Degisti();
        }

        /// <summary>
        /// Dışa aktarılacak satırlar: ekranda işaretli satır varsa yalnızca onlar, yoksa görünen tüm satırlar.
        /// Aramaya takılıp ekranda olmayan işaretliler aktarılmaz; sayıları menüde ayrıca yazılır.
        /// </summary>
        public static IEnumerable<DataGridViewRow> AktarilacakSatirlar(DataGridView tablo)
        {
            SatirSecimi sec = Bul(tablo);
            if (sec != null && sec.GorunenSeciliSayisi > 0) return sec.SeciliSatirlar().ToList();
            return tablo.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow && r.Visible).ToList();
        }

        /// <summary>Dışa aktarılacak satır sayısı.</summary>
        public static int SatirSayisi(DataGridView tablo) { return AktarilacakSatirlar(tablo).Count(); }

        // ---------------- İç işler ----------------

        /// <summary>Satırın işaret anahtarı: kayıt numarası, yoksa bağlı nesne.</summary>
        private object Anahtar(DataGridViewRow r)
        {
            if (kimlikSutunu != null && tablo.Columns.Contains(kimlikSutunu))
            {
                object v = r.Cells[kimlikSutunu].Value;
                if (v != null && v != DBNull.Value) return Convert.ToInt64(v);
            }
            return r.DataBoundItem ?? r;
        }

        /// <summary>Kaydı tanıyan sütunu bulur; numaralar boş ya da tekrarlıysa kullanılmaz (iki satır birlikte işaretlenirdi).</summary>
        private void KimlikBul()
        {
            if (tablo.Rows.Count == 0) return;   // boş listede karar verilmez, eski işaretler korunur
            string bulunan = KimlikSutunlari.FirstOrDefault(ad => tablo.Columns.Contains(ad));
            if (bulunan != null)
            {
                var gorulen = new HashSet<long>();
                foreach (DataGridViewRow r in tablo.Rows)
                {
                    if (r.IsNewRow) continue;
                    object v = r.Cells[bulunan].Value;
                    if (v == null || v == DBNull.Value || !gorulen.Add(Convert.ToInt64(v))) { bulunan = null; break; }
                }
            }
            if (bulunan == kimlikSutunu) return;
            kimlikSutunu = bulunan;
            secili.Clear();   // anahtar türü değişti
        }


        private IEnumerable<DataGridViewRow> SeciliSatirlar()
        {
            return tablo.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow && r.Visible && secili.Contains(Anahtar(r)));
        }

        private List<DataGridViewRow> GorunenSatirlar()
        {
            return tablo.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow && r.Visible).ToList();
        }

        /// <summary>
        /// Yeniden yüklemeden sonra çağrılır. Kayıt numarası varsa işaretler korunur (arama geri alınınca yine görünür);
        /// yoksa listede artık olmayanlar düşürülür.
        /// </summary>
        private void Ayikla()
        {
            if (secili.Count > 0 && kimlikSutunu == null)
                secili.IntersectWith(new HashSet<object>(GorunenSatirlar().Select(Anahtar)));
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
            // Başlık: görünenlerin hepsi işaretliyse işaretlerini kaldır, değilse hepsini işaretle (ekranda olmayanlara dokunmaz)
            List<DataGridViewRow> gorunen = GorunenSatirlar();
            if (gorunen.Count > 0 && gorunen.All(r => secili.Contains(Anahtar(r))))
                foreach (DataGridViewRow r in gorunen) secili.Remove(Anahtar(r));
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

            Tema.OnayKutusuCiz(e.Graphics, new Point(e.CellBounds.Left + (e.CellBounds.Width - Tema.OnayBoyu) / 2,
                e.CellBounds.Top + (e.CellBounds.Height - Tema.OnayBoyu) / 2), durum, true);
            e.Handled = true;
        }
    }
}
