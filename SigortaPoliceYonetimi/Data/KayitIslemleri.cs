using System;
using System.Collections.Generic;
using System.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Kayıt ol: müşteri hesabı açma, KVKK ve sözleşme onay kaydı.</summary>
    public class KayitIslemleri
    {
        protected readonly VeriTabani vt = new VeriTabani();

        /// <summary>Yeni müşteri hesabı açar (rol Musteri, e-posta doğrulanmamış); yeni kullanıcı numarasını döndürür.</summary>
        public int KayitOl(string adSoyad, string eposta, string kullaniciAdi, string sifre, bool kvkk, bool sozlesme) { throw new NotImplementedException(); }
    }
}
