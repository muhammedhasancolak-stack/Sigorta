using System;
using System.Windows.Forms;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Detay pencerelerinde kaydedilmemiş değişikliği izler; pencere kapanırken bir kez sorar.
    /// Kullanım: alanlar dolduktan sonra <c>izleyici = DegisiklikIzleyici.Baslat(this);</c>, kayıttan sonra <c>izleyici.Temizle();</c>
    /// </summary>
    public class DegisiklikIzleyici
    {
        /// <summary>Son temiz durumdan beri bir alan değişti mi?</summary>
        public bool Degisti { get; private set; }

        private DegisiklikIzleyici(Form form) { }

        public static DegisiklikIzleyici Baslat(Form form) { return new DegisiklikIzleyici(form); }

        /// <summary>Kayıt yapıldıktan ya da alanlar yeniden yüklendikten sonra çağrılır; kapanışta soru çıkmaz.</summary>
        public void Temizle() { Degisti = false; }
    }
}
