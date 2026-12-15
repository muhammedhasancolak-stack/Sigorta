using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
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
                    "Google ile giriş ayarlanmamış. Uygulama klasöründeki GoogleGiris.config dosyasına "
                    + "Google Cloud'dan alınan Client ID ve Client Secret yazılmalıdır (bkz. docs/GOOGLE_GIRIS.md).");

            clientId = ConfigurationManager.AppSettings["GoogleClientId"].Trim();
            clientSecret = (ConfigurationManager.AppSettings["GoogleClientSecret"] ?? "").Trim();
        }

        /// <summary>
        /// Tarayıcıda Google girişini başlatır, kullanıcının doğrulanmış Gmail adresini döndürür.
        /// Kullanıcı vazgeçerse OperationCanceledException, süre dolarsa TimeoutException fırlatır.
        /// </summary>
        public async Task<string> EpostaAlAsync(TimeSpan zamanAsimi)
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

                Task<HttpListenerContext> bekleyen = dinleyici.GetContextAsync();
                if (await Task.WhenAny(bekleyen, Task.Delay(zamanAsimi)) != bekleyen)
                    throw new TimeoutException("Google girişi zaman aşımına uğradı. Tekrar deneyin.");

                HttpListenerContext baglam = bekleyen.Result;
                string hata = baglam.Request.QueryString["error"];
                string kod = baglam.Request.QueryString["code"];
                string gelenState = baglam.Request.QueryString["state"];

                TarayiciyaYaz(baglam, hata == null
                    ? "Giriş tamamlandı. Bu sekmeyi kapatıp Sigorta360'a dönebilirsiniz."
                    : "Giriş iptal edildi. Bu sekmeyi kapatabilirsiniz.");

                if (hata != null)
                    throw new OperationCanceledException("Google girişi iptal edildi (" + hata + ").");
                if (gelenState != state || string.IsNullOrEmpty(kod))
                    throw new InvalidOperationException("Google'dan gelen yanıt doğrulanamadı (state uyuşmuyor).");

                string idToken = await KoduBelirteceCevirAsync(kod, codeVerifier, donusAdresi);
                return IdTokendanEposta(idToken, clientId);
            }
        }

        private async Task<string> KoduBelirteceCevirAsync(string kod, string codeVerifier, string donusAdresi)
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

            using (HttpClient http = new HttpClient())
            using (FormUrlEncodedContent icerik = new FormUrlEncodedContent(alanlar))
            {
                HttpResponseMessage yanit = await http.PostAsync(TokenAdresi, icerik);
                string json = await yanit.Content.ReadAsStringAsync();
                if (!yanit.IsSuccessStatusCode)
                    throw new InvalidOperationException("Google oturum belirteci alınamadı: " + json);

                Dictionary<string, object> veri = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
                object idToken;
                if (!veri.TryGetValue("id_token", out idToken))
                    throw new InvalidOperationException("Google yanıtında kimlik bilgisi (id_token) yok.");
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

        private static void TarayiciyaYaz(HttpListenerContext baglam, string mesaj)
        {
            string html = "<html><head><meta charset='utf-8'><title>Sigorta360</title></head>"
                + "<body style='font-family:Segoe UI,sans-serif;background:#F5F8F7;color:#12302B;text-align:center;padding-top:80px'>"
                + "<h2 style='color:#0B6B5D'>Sigorta360</h2><p>" + WebUtility.HtmlEncode(mesaj) + "</p></body></html>";
            byte[] veri = Encoding.UTF8.GetBytes(html);
            baglam.Response.ContentType = "text/html; charset=utf-8";
            baglam.Response.ContentLength64 = veri.Length;
            baglam.Response.OutputStream.Write(veri, 0, veri.Length);
            baglam.Response.OutputStream.Close();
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
