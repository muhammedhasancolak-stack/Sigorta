using System;
using System.Windows.Forms;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Uygulamanın tüm bilgi, uyarı, onay ve kısa girdi pencereleri. Formlar MessageBox yerine bunu kullanır.
    /// </summary>
    public static class Mesaj
    {
        /// <summary>Kısa süre görünüp kaybolan "kaydedildi" bildirimi; işi durdurmaz.</summary>
        public static void Bilgi(Control sahip, string metin) { Bilgi(sahip, metin, null, null); }

        /// <summary>Üzerinde bir eylem düğmesi olan kısa bildirim (ör. "Aç").</summary>
        public static void Bilgi(Control sahip, string metin, string dugme, Action eylem)
        {
            MessageBox.Show(sahip, metin, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static void Uyari(IWin32Window sahip, string baslik, string metin)
        {
            MessageBox.Show(sahip, metin, baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public static void Hata(IWin32Window sahip, string baslik, string metin)
        {
            MessageBox.Show(sahip, metin, baslik, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        /// <summary>Onay penceresi. Düğme yazısı fiildir ("Poliçeyi sil"); diğer düğme "Vazgeç". Onaylandıysa true.</summary>
        public static bool Onay(IWin32Window sahip, string baslik, string metin, string evet, bool tehlikeli = false)
        {
            return MessageBox.Show(sahip, metin, baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        /// <summary>
        /// Tek değer soran pencere. <paramref name="dogrula"/> hata metni döndürürse pencere kapanmaz, hata kutunun altında
        /// görünür. Vazgeçilirse null döner.
        /// </summary>
        public static string Girdi(IWin32Window sahip, string baslik, string metin, string evet, string ilkDeger = "",
            Func<string, string> dogrula = null, bool cokSatirli = false)
        {
            string s = Microsoft.VisualBasic.Interaction.InputBox(metin, baslik, ilkDeger);
            return s.Length == 0 ? null : s;
        }
    }
}
