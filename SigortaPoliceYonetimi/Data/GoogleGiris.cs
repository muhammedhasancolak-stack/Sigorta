using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>
    /// "Google ile giriş" (OAuth 2.0, masaüstü uygulaması / loopback yöntemi, PKCE ile).
    /// 1) Varsayılan tarayıcıda Google giriş sayfası açılır.
    /// 2) Google, girişten sonra http://127.0.0.1:PORT/ adresine döner; uygulama bu adresi dinler.
    /// 3) Gelen tek kullanımlık kod, Google'dan kimlik belirtecine (id_token) çevrilir ve e-posta okunur.
    /// İstemci kimliği (Client ID) GoogleGiris.config dosyasından okunur; bu dosya GitHub'a gönderilmez.
    /// </summary>
    public class GoogleGiris
    {
        private const string YetkiAdresi = "https://accounts.google.com/o/oauth2/v2/auth";
        private const string TokenAdresi = "https://oauth2.googleapis.com/token";

        private readonly string clientId;
        private readonly string clientSecret;

        /// <summary>GoogleGiris.config içinde istemci kimliği tanımlı mı?</summary>
        public static bool Ayarli
        {
            get { return !string.IsNullOrWhiteSpace(ConfigurationManager.AppSettings["GoogleClientId"]); }
        }

        public GoogleGiris()
        {
            if (!Ayarli)
                throw new InvalidOperationException(
                    "Google ile giriş bu bilgisayarda henüz ayarlanmamış.");   // ayar adımları: docs/GOOGLE_GIRIS.md

            clientId = ConfigurationManager.AppSettings["GoogleClientId"].Trim();
            clientSecret = (ConfigurationManager.AppSettings["GoogleClientSecret"] ?? "").Trim();
        }

        /// <summary>
        /// Tarayıcıda Google girişini başlatır, kullanıcının doğrulanmış Gmail adresini döndürür.
        /// Kullanıcı Google sayfasında vazgeçerse OperationCanceledException, süre dolarsa TimeoutException fırlatır.
        /// </summary>
        public Task<string> EpostaAlAsync(TimeSpan zamanAsimi)
        {
            return EpostaAlAsync(zamanAsimi, CancellationToken.None);
        }

        /// <summary>
        /// Beklemesi uygulamadan da iptal edilebilen giriş (aşırı yüklenmiş metot): <paramref name="iptal"/> verilince
        /// dinleme durur ve OperationCanceledException fırlatılır.
        /// </summary>
        public async Task<string> EpostaAlAsync(TimeSpan zamanAsimi, CancellationToken iptal)
        {
            string state = RastgeleMetin(16);
            string codeVerifier = RastgeleMetin(32);
            string codeChallenge = Base64Url(Sha256(Encoding.ASCII.GetBytes(codeVerifier)));
            string donusAdresi = "http://" + IPAddress.Loopback + ":" + BosPort() + "/";

            using (HttpListener dinleyici = new HttpListener())
            {
                dinleyici.Prefixes.Add(donusAdresi);
                dinleyici.Start();

                string adres = YetkiAdresi
                    + "?response_type=code"
                    + "&scope=" + Uri.EscapeDataString("openid email")
                    + "&redirect_uri=" + Uri.EscapeDataString(donusAdresi)
                    + "&client_id=" + Uri.EscapeDataString(clientId)
                    + "&state=" + state
                    + "&code_challenge=" + codeChallenge
                    + "&code_challenge_method=S256"
                    + "&prompt=select_account";
                Process.Start(adres);

                string kod = await KoduBekleAsync(dinleyici, state, zamanAsimi, iptal);
                string idToken = await KoduBelirteceCevirAsync(kod, codeVerifier, donusAdresi, iptal);
                return IdTokendanEposta(idToken, clientId);
            }
        }

        /// <summary>
        /// Google'ın dönüşünü bekler. Yalnız bu girişin gizli değerini (state) taşıyan istek kabul edilir; tarayıcının
        /// ya da başka bir programın gönderdiği diğer istekler reddedilir ve beklemeye devam edilir.
        /// </summary>
        private static async Task<string> KoduBekleAsync(HttpListener dinleyici, string state, TimeSpan zamanAsimi, CancellationToken iptal)
        {
            using (CancellationTokenSource sure = CancellationTokenSource.CreateLinkedTokenSource(iptal))
            {
                sure.CancelAfter(zamanAsimi);
                Task dolma = Task.Delay(Timeout.Infinite, sure.Token);
                while (true)
                {
                    Task<HttpListenerContext> bekleyen = dinleyici.GetContextAsync();
                    if (await Task.WhenAny(bekleyen, dolma) != bekleyen)
                    {
                        // Dinleyici kapanınca bekleyen istek hata verir; hata gözlenmiş sayılsın.
                        Task gozlem = bekleyen.ContinueWith(t => t.Exception, TaskContinuationOptions.OnlyOnFaulted);
                        iptal.ThrowIfCancellationRequested();
                        throw new TimeoutException("Google girişi zaman aşımına uğradı. Tekrar deneyin.");
                    }

                    HttpListenerContext baglam = await bekleyen;
                    string hata = baglam.Request.QueryString["error"];
                    string kod = baglam.Request.QueryString["code"];
                    if (baglam.Request.QueryString["state"] != state || (hata == null && string.IsNullOrEmpty(kod)))
                    {
                        TarayiciyaYaz(baglam, 400, "Bu istek Sigorta360 girişine ait değil.");
                        continue;
                    }

                    TarayiciyaYaz(baglam, 200, hata == null
                        ? "Giriş tamamlandı. Bu sekmeyi kapatıp Sigorta360'a dönebilirsiniz."
                        : "Giriş iptal edildi. Bu sekmeyi kapatabilirsiniz.");
                    if (hata != null)
                        throw new OperationCanceledException("Google girişi iptal edildi.");
                    return kod;
                }
            }
        }

        private async Task<string> KoduBelirteceCevirAsync(string kod, string codeVerifier, string donusAdresi, CancellationToken iptal)
        {
            Dictionary<string, string> alanlar = new Dictionary<string, string>
            {
                { "code", kod },
                { "client_id", clientId },
                { "code_verifier", codeVerifier },
                { "redirect_uri", donusAdresi },
                { "grant_type", "authorization_code" }
            };
            if (clientSecret.Length > 0) alanlar.Add("client_secret", clientSecret);

            using (HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) })
            using (FormUrlEncodedContent icerik = new FormUrlEncodedContent(alanlar))
            {
                HttpResponseMessage yanit;
                try { yanit = await http.PostAsync(TokenAdresi, icerik, iptal); }
                catch (HttpRequestException ex)
                {
                    throw new InvalidOperationException("Google'a ulaşılamadı. İnternet bağlantınızı kontrol edin.", ex);
                }
                catch (OperationCanceledException) when (!iptal.IsCancellationRequested)
                {
                    throw new TimeoutException("Google yanıt vermedi. Tekrar deneyin.");
                }
                string json = await yanit.Content.ReadAsStringAsync();
                if (!yanit.IsSuccessStatusCode)
                    throw new InvalidOperationException("Google girişi tamamlanamadı. Tekrar deneyin.", new Exception(json));

                Dictionary<string, object> veri = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
                object idToken;
                if (!veri.TryGetValue("id_token", out idToken))
                    throw new InvalidOperationException("Google girişi tamamlanamadı (kimlik bilgisi gelmedi).");
                return idToken.ToString();
            }
        }

        /// <summary>
        /// id_token (JWT) içinden e-postayı okur. Belirteç doğrudan Google'ın token adresinden HTTPS ile
        /// alındığı için imza yerine hedef (aud), yayıncı (iss) ve e-posta doğrulaması kontrol edilir.
        /// </summary>
        public static string IdTokendanEposta(string idToken, string beklenenClientId)
        {
            string[] parcalar = (idToken ?? "").Split('.');
            if (parcalar.Length != 3)
                throw new InvalidOperationException("Geçersiz kimlik belirteci.");

            string govde = Encoding.UTF8.GetString(Base64UrlCoz(parcalar[1]));
            Dictionary<string, object> c = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(govde);

            string aud = Deger(c, "aud");
            string iss = Deger(c, "iss");
            string eposta = Deger(c, "email");
            string dogrulandi = Deger(c, "email_verified").ToLowerInvariant();

            if (aud != beklenenClientId)
                throw new InvalidOperationException("Kimlik belirteci bu uygulama için verilmemiş.");
            if (iss != "https://accounts.google.com" && iss != "accounts.google.com")
                throw new InvalidOperationException("Kimlik belirteci Google'dan gelmiyor.");
            if (string.IsNullOrEmpty(eposta) || dogrulandi != "true")
                throw new InvalidOperationException("Google hesabının e-posta adresi doğrulanmamış.");

            return eposta.Trim().ToLowerInvariant();
        }

        // ---------------- Yardımcılar ----------------

        private static string Deger(Dictionary<string, object> s, string anahtar)
        {
            object d;
            return s.TryGetValue(anahtar, out d) && d != null ? d.ToString() : "";
        }

        private static void TarayiciyaYaz(HttpListenerContext baglam, int durumKodu, string mesaj)
        {
            string html = "<html><head><meta charset='utf-8'><title>Sigorta360</title></head>"
                + "<body style='font-family:Segoe UI,sans-serif;background:#F6F8F7;color:#14231D;text-align:center;padding-top:80px'>"
                + "<h2 style='color:#0B4F3C'>Sigorta360</h2><p>" + WebUtility.HtmlEncode(mesaj) + "</p></body></html>";
            byte[] veri = Encoding.UTF8.GetBytes(html);
            try
            {
                baglam.Response.StatusCode = durumKodu;
                baglam.Response.ContentType = "text/html; charset=utf-8";
                baglam.Response.ContentLength64 = veri.Length;
                baglam.Response.OutputStream.Write(veri, 0, veri.Length);
                baglam.Response.OutputStream.Close();
            }
            catch (HttpListenerException) { /* tarayıcı sekmesi kapanmış; giriş yine de sürer */ }
        }

        private static int BosPort()
        {
            TcpListener l = new TcpListener(IPAddress.Loopback, 0);
            l.Start();
            int port = ((IPEndPoint)l.LocalEndpoint).Port;
            l.Stop();
            return port;
        }

        private static string RastgeleMetin(int bayt)
        {
            byte[] b = new byte[bayt];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(b);
            return Base64Url(b);
        }

        private static byte[] Sha256(byte[] veri)
        {
            using (SHA256 sha = SHA256.Create()) return sha.ComputeHash(veri);
        }

        public static string Base64Url(byte[] veri)
        {
            return Convert.ToBase64String(veri).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        public static byte[] Base64UrlCoz(string metin)
        {
            string s = metin.Replace('-', '+').Replace('_', '/');
            switch (s.Length % 4)
            {
                case 2: s += "=="; break;
                case 3: s += "="; break;
            }
            return Convert.FromBase64String(s);
        }
    }
}
