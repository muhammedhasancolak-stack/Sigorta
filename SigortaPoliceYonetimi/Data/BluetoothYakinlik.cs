using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Threading.Tasks;
using InTheHand.Net;
using InTheHand.Net.Sockets;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Bilgisayarla Bluetooth üzerinden eşleşmiş bir cihaz (ör. kullanıcının telefonu).</summary>
    public class EslesmisCihaz
    {
        public string Ad { get; private set; }
        public string Adres { get; private set; }

        public EslesmisCihaz(string ad, string adres)
        {
            Ad = ad;
            Adres = adres;
        }

        public override string ToString()
        {
            return Ad;
        }
    }

    /// <summary>
    /// Kayıtlı telefonun Bluetooth ile yakında olup olmadığını kontrol eder (32feet.NET).
    /// Yöntem: telefonda bulunmayan uydurma bir servise bağlanılmaya çalışılır. Telefon yakındaysa Windows
    /// telefona ulaşıp "servis yok" cevabını hızlıca alır (hata 10049); yakında değilse ya da Bluetooth'u
    /// kapalıysa cevap gelmez (hata 10060 / zaman aşımı). Telefona gerçek bir bağlantı kurulmadığı için
    /// telefonda bildirim çıkmaz. Telefonun bu bilgisayarla önceden eşleştirilmiş olması gerekir.
    /// </summary>
    public class BluetoothYakinlik
    {
        /// <summary>Telefonda olmayan, yalnızca yoklama için kullanılan servis kimliği.</summary>
        private static readonly Guid YoklamaServisi = new Guid("5b1c7a3e-0d2f-4c1e-9a77-53160a360000");

        private const int ServisYok = 10049;   // WSAEADDRNOTAVAIL: cihaza ulaşıldı, servis bulunamadı

        /// <summary>Bilgisayarda Bluetooth açık mı (adaptör var ve çalışıyor)?</summary>
        public static bool BluetoothAcikMi()
        {
            try { return InTheHand.Net.Bluetooth.BluetoothRadio.Default != null; }
            catch (Exception) { return false; }
        }

        /// <summary>Bu bilgisayarla eşleşmiş Bluetooth cihazları (ada göre sıralı).</summary>
        public List<EslesmisCihaz> EslesmisCihazlar()
        {
            using (var istemci = new BluetoothClient())
                return istemci.PairedDevices
                    .Select(d => new EslesmisCihaz(d.DeviceName, d.DeviceAddress.ToString()))
                    .OrderBy(c => c.Ad)
                    .ToList();
        }

        /// <summary>Verilen adresteki cihaz <paramref name="sure"/> içinde yakında bulunursa true.</summary>
        public async Task<bool> YakindaMiAsync(string adres, TimeSpan sure)
        {
            if (string.IsNullOrWhiteSpace(adres))
                throw new ArgumentException("Bluetooth adresi boş olamaz.", nameof(adres));

            BluetoothAddress hedef = BluetoothAddress.Parse(adres);
            Task<bool> yoklama = Task.Run(() => Yokla(hedef));
            Task bitti = await Task.WhenAny(yoklama, Task.Delay(sure)).ConfigureAwait(false);
            return bitti == yoklama && yoklama.Result;
        }

        private static bool Yokla(BluetoothAddress hedef)
        {
            try
            {
                using (var istemci = new BluetoothClient())
                    istemci.Connect(hedef, YoklamaServisi);
                return true;   // beklenmez ama bağlantı kurulduysa cihaz zaten yakındadır
            }
            catch (SocketException ex)
            {
                return ex.ErrorCode == ServisYok;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
