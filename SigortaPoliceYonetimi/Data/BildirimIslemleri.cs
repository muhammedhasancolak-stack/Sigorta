using System;
using System.Collections.Generic;
using System.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Uygulama içi bildirimler.</summary>
    public class BildirimIslemleri
    {
        protected readonly VeriTabani vt = new VeriTabani();

        /// <summary>Kullanıcıya bildirim ekler; aynı anahtar ikinci kez yazılmaz.</summary>
        public void Ekle(int kullaniciId, string tur, string baslik, string metin, string hedefSayfa, string anahtar) { }

        public int OkunmamisSayisi(int kullaniciId) { return 0; }
    }
}
