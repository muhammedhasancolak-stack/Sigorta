using System;
using System.Configuration;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>
    /// E-posta gönderimi (SMTP, şifreli bağlantı). Ayar GoogleGiris.config içindedir; yoksa uygulama "test modu"nda
    /// çalışır ve hiçbir şey gönderilmez. Uygulama şifresi hiçbir yere yazılmaz.
    /// </summary>
    public static class EpostaGonderici
    {
        private const int SureSaniye = 20;

        /// <summary>Gönderim ayarı girilmiş mi? Değilse kod ekranda "test modu" yazısıyla gösterilir.</summary>
        public static bool Ayarli { get { return Ayar("EpostaAdres") != null && Ayar("EpostaUygulamaSifresi") != null; } }

        /// <summary>E-postayı gönderir; en çok 20 saniye bekler. Arayüzden <see cref="GonderAsync"/> çağrılmalıdır.</summary>
        public static void Gonder(string kime, string konu, string metin)
        {
            if (!Ayarli) throw new InvalidOperationException("E-posta ayarı yapılmamış.");
            int port;
            if (!int.TryParse(Ayar("EpostaPort"), out port) || port < 1 || port > 65535) port = 587;
            try
            {
                using (SmtpClient istemci = new SmtpClient(Ayar("EpostaSunucu") ?? "smtp.gmail.com", port))
                using (MailMessage posta = new MailMessage())
                {
                    istemci.EnableSsl = true;
                    istemci.UseDefaultCredentials = false;
                    // Google uygulama şifresini dörderli gruplar hâlinde, boşluklu gösterir
                    istemci.Credentials = new NetworkCredential(Ayar("EpostaAdres"), Ayar("EpostaUygulamaSifresi").Replace(" ", ""));
                    istemci.Timeout = SureSaniye * 1000;
                    posta.From = new MailAddress(Ayar("EpostaAdres"), "Sigorta360", Encoding.UTF8);
                    posta.To.Add(new MailAddress(kime));
                    posta.Subject = konu;
                    posta.SubjectEncoding = posta.BodyEncoding = Encoding.UTF8;
                    posta.Body = metin;
                    istemci.Send(posta);
                }
            }
            catch (Exception ex) when (ex is SmtpException || ex is FormatException)
            {
                throw new InvalidOperationException(Aciklama(ex), ex);
            }
        }

        /// <summary>E-postayı arayüzü dondurmadan gönderir; süre dolarsa ya da gönderilemezse anlaşılır mesajlı hata verir.</summary>
        public static async Task GonderAsync(string kime, string konu, string metin)
        {
            Task gonderim = Task.Run(() => Gonder(kime, konu, metin));
            // Sunucu adı aranırken geçen süre SmtpClient'ın kendi sınırına girmez; toplam süre burada da sınırlanır
            if (await Task.WhenAny(gonderim, Task.Delay(TimeSpan.FromSeconds(SureSaniye + 5))) != gonderim)
            {
                Task gozlenen = gonderim.ContinueWith(t => t.Exception, TaskContinuationOptions.OnlyOnFaulted);
                throw new InvalidOperationException("E-posta sunucusu yanıt vermedi. İnternet bağlantınızı kontrol edip tekrar deneyin.");
            }
            await gonderim;
        }

        /// <summary>Doğrulama kodu e-postasını gönderir.</summary>
        public static Task KodGonderAsync(string kime, string kod, string amac)
        {
            bool sifirlama = amac == DogrulamaIslemleri.SifreSifirla;
            return GonderAsync(kime, sifirlama ? "Sigorta360 şifre sıfırlama kodu" : "Sigorta360 doğrulama kodu",
                "Merhaba,\r\n\r\n" + (sifirlama ? "Şifrenizi sıfırlamak" : "E-posta adresinizi doğrulamak") + " için kodunuz: " + kod
                + "\r\n\r\nKod " + DogrulamaIslemleri.GecerlilikDakika + " dakika geçerlidir. Kodu kimseyle paylaşmayın."
                + "\r\nBu isteği siz yapmadıysanız bu e-postayı dikkate almayın.\r\n\r\nSigorta360");
        }

        /// <summary>Ekranda gösterilecek kısmen gizli adres: ornek@site.com → or***@site.com.</summary>
        public static string Maskele(string eposta)
        {
            int at = (eposta ?? "").IndexOf('@');
            if (at < 1) return "***";
            return eposta.Substring(0, at > 3 ? 2 : 1) + "***" + eposta.Substring(at);
        }

        private static string Aciklama(Exception ex)
        {
            SmtpException s = ex as SmtpException;
            if (s == null) return "E-posta adresi geçerli değil.";
            if (s is SmtpFailedRecipientException) return "E-posta bu adrese teslim edilemedi. Adresi kontrol edin.";
            if (s.StatusCode == SmtpStatusCode.MustIssueStartTlsFirst || s.StatusCode == SmtpStatusCode.ClientNotPermitted
                || s.Message.IndexOf("5.7", StringComparison.Ordinal) >= 0)
                return "E-posta gönderilemedi: gönderen hesabın adresi veya uygulama şifresi kabul edilmedi. Yöneticinize başvurun.";
            return "E-posta gönderilemedi. İnternet bağlantınızı kontrol edip tekrar deneyin.";
        }

        /// <summary>Ayarın değeri; boşsa ya da örnek dosyadaki yer tutucuysa null.</summary>
        private static string Ayar(string ad)
        {
            string d = (ConfigurationManager.AppSettings[ad] ?? "").Trim();
            return d.Length == 0 || d.StartsWith("BURAYA", StringComparison.OrdinalIgnoreCase) ? null : d;
        }
    }
}
