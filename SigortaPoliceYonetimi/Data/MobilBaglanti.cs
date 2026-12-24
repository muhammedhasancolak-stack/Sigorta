using System;
using System.Configuration;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>
    /// Telefon sayfalarını sunan Sigorta360 Mobil sunucusuyla (SigortaPoliceYonetimi.Mobil) bağlantı.
    /// Sunucu bu bilgisayarda 5080 portunda çalışır; telefon aynı Wi-Fi'dan bilgisayarın IP adresiyle bağlanır.
    /// </summary>
    public static class MobilBaglanti
    {
        public const int Port = 5080;
        private const string YerelAdres = "http://127.0.0.1:5080";   // localhost önce IPv6 denediği için IPv4 adresi

        /// <summary>Uygulama klasöründe yayınlanmış mobil sunucu (kısayol sürümü için).</summary>
        private static string SunucuDosyasi
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Mobil", "SigortaPoliceYonetimi.Mobil.exe"); }
        }

        /// <summary>Telefonun açacağı adres, ör. http://172.16.0.236:5080/hasar. App.config'te MobilAdres ile değiştirilebilir.</summary>
        public static string TelefonAdresi(string yol)
        {
            string taban = ConfigurationManager.AppSettings["MobilAdres"];
            if (string.IsNullOrWhiteSpace(taban))
                taban = "http://" + (YerelIp() ?? "localhost") + ":" + Port;
            return taban.TrimEnd('/') + "/" + yol.TrimStart('/');
        }

        /// <summary>Bilgisayarın Wi-Fi/Ethernet IPv4 adresi (sanal ve Bluetooth bağdaştırıcıları atlanır).</summary>
        public static string YerelIp()
        {
            foreach (NetworkInterface ag in NetworkInterface.GetAllNetworkInterfaces()
                         .Where(a => a.OperationalStatus == OperationalStatus.Up)
                         .OrderBy(a => a.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? 0 : 1))
            {
                if (ag.NetworkInterfaceType != NetworkInterfaceType.Wireless80211 &&
                    ag.NetworkInterfaceType != NetworkInterfaceType.Ethernet) continue;
                string aciklama = (ag.Description + " " + ag.Name).ToLowerInvariant();
                if (aciklama.Contains("virtual") || aciklama.Contains("hyper-v") || aciklama.Contains("vmware")
                    || aciklama.Contains("bluetooth") || aciklama.Contains("vpn")) continue;

                IPInterfaceProperties ozellik = ag.GetIPProperties();
                if (!ozellik.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork)) continue;

                UnicastIPAddressInformation ip = ozellik.UnicastAddresses
                    .FirstOrDefault(u => u.Address.AddressFamily == AddressFamily.InterNetwork);
                if (ip != null) return ip.Address.ToString();
            }
            return null;
        }

        /// <summary>Mobil sunucu çalışıyor mu? (1,5 sn içinde yanıt bekler)</summary>
        public static bool SunucuCalisiyorMu()
        {
            try
            {
                HttpWebRequest istek = (HttpWebRequest)WebRequest.Create(YerelAdres + "/api/saglik");
                istek.Timeout = 1500;
                using (HttpWebResponse yanit = (HttpWebResponse)istek.GetResponse())
                    return yanit.StatusCode == HttpStatusCode.OK;
            }
            catch (WebException)
            {
                return false;
            }
        }

        private static readonly object kilit = new object();
        private static Process baslatilan;            // yalnız bu uygulamanın başlattığı sunucu
        private static volatile bool kapaniyor;

        /// <summary>
        /// Sunucu kapalıysa uygulama klasöründeki Mobil\SigortaPoliceYonetimi.Mobil.exe'yi arka planda başlatır.
        /// Başlatıldıysa veya zaten çalışıyorsa true döner. 10 saniye sürebilir; arayüz iş parçacığında çağrılmaz.
        /// </summary>
        public static bool SunucuyuHazirla()
        {
            lock (kilit)   // pencere kapatılıp yeniden açılırsa ikinci sunucu başlatılmasın
            {
                if (SunucuCalisiyorMu()) return true;
                if (kapaniyor || !File.Exists(SunucuDosyasi)) return false;

                if (baslatilan == null || baslatilan.HasExited)
                {
                    if (baslatilan != null) baslatilan.Dispose();
                    baslatilan = Process.Start(new ProcessStartInfo(SunucuDosyasi)
                    {
                        WorkingDirectory = Path.GetDirectoryName(SunucuDosyasi),
                        WindowStyle = ProcessWindowStyle.Minimized,
                        UseShellExecute = true
                    });
                }

                for (int i = 0; i < 20 && !kapaniyor; i++)   // en fazla ~10 sn bekle
                {
                    System.Threading.Thread.Sleep(500);
                    if (SunucuCalisiyorMu()) return true;
                }
                return false;
            }
        }

        /// <summary>
        /// Uygulama kapanırken çağrılır: telefon sunucusunu bu uygulama başlattıysa durdurur (ağa açık kalmasın).
        /// Elle ya da başka bir pencereden başlatılmış sunucuya dokunmaz.
        /// </summary>
        public static void SunucuyuDurdur()
        {
            kapaniyor = true;
            lock (kilit)
            {
                if (baslatilan == null) return;
                try
                {
                    if (!baslatilan.HasExited) baslatilan.Kill();
                }
                catch (InvalidOperationException) { /* bu arada kendisi kapandı */ }
                catch (System.ComponentModel.Win32Exception ex) { LogYazici.HataYaz(ex); }
                baslatilan.Dispose();
                baslatilan = null;
            }
        }

        /// <summary>Verilen metnin QR kod resmi (sunucu üretir; en çok 5 sn beklenir).</summary>
        public static Image QrResmi(string metin)
        {
            HttpWebRequest istek = (HttpWebRequest)WebRequest.Create(YerelAdres + "/api/qrkod?metin=" + Uri.EscapeDataString(metin));
            istek.Timeout = 5000;
            using (WebResponse yanit = istek.GetResponse())
            using (Stream akis = yanit.GetResponseStream())
            using (MemoryStream ms = new MemoryStream())
            {
                akis.CopyTo(ms);
                using (Image gecici = Image.FromStream(ms)) return new Bitmap(gecici);
            }
        }
    }
}
