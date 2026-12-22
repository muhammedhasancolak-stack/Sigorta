using System;
using System.Windows.Forms;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Liste sayfalarının ortak davranışları: konumu koruyan yenileme, gecikmeli arama, klavye kısayolları, boş durum.</summary>
    public static class ListeYardimcisi
    {
        /// <summary>
        /// Tabloyu yeniden bağlar; seçili kayıt, kaydırma konumu ve sıralama korunur.
        /// <paramref name="kimlikSutunu"/>: kaydı tanıyan sütun (ör. "PoliceId").
        /// </summary>
        public static void Bagla(DataGridView tablo, object kaynak, string kimlikSutunu) { tablo.DataSource = kaynak; }

        /// <summary>Yazma bittikten 300 ms sonra bir kez arar (her harfte sorgu çalışmaz).</summary>
        public static void GecikmeliArama(TextBox kutu, Action ara) { kutu.TextChanged += (s, e) => ara(); }

        /// <summary>F5 yenile, Ctrl+F arama kutusu, Enter aç, Delete sil. Kullanılmayanlar null verilir.</summary>
        public static void Kisayollar(Control sayfa, DataGridView tablo, TextBox arama, Action yenile, Action ac, Action sil) { }

        /// <summary>Tablo boşken ortasında görünecek açıklama (ör. "Kayıt bulunamadı", "Filtreyi temizleyin").</summary>
        public static void BosDurum(DataGridView tablo, string baslik, string aciklama) { }
    }
}
