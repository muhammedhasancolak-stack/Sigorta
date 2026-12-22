using System;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>E-posta gönderimi (SMTP). Ayar GoogleGiris.config içindedir; yoksa uygulama "test modu"nda çalışır.</summary>
    public static class EpostaGonderici
    {
        /// <summary>Gönderim ayarı girilmiş mi? Değilse kod ekranda "test modu" yazısıyla gösterilir.</summary>
        public static bool Ayarli { get { return false; } }

        public static void Gonder(string kime, string konu, string metin) { throw new InvalidOperationException("E-posta ayarı yapılmamış."); }
    }
}
