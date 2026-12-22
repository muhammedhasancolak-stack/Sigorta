using System;
using System.Collections.Generic;
using System.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Kişinin kendi hesabı: şifre değiştirme, giriş geçmişi, hesap silme isteği.</summary>
    public class HesapIslemleri
    {
        protected readonly VeriTabani vt = new VeriTabani();

        public void SifreDegistir(int kullaniciId, string eskiSifre, string yeniSifre) { throw new NotImplementedException(); }

        /// <summary>Şifre kurallarını denetler; uygunsa null, değilse nedeni (kayıt, değiştirme ve sıfırlamada ortak).</summary>
        public static string SifreKurali(string sifre)
        {
            if (string.IsNullOrEmpty(sifre) || sifre.Length < 8) return "Şifre en az 8 karakter olmalıdır.";
            bool harf = false, rakam = false;
            foreach (char c in sifre) { if (char.IsLetter(c)) harf = true; if (char.IsDigit(c)) rakam = true; }
            return harf && rakam ? null : "Şifre en az bir harf ve bir rakam içermelidir.";
        }

        public DataTable GirisGecmisi(int kullaniciId, int adet) { throw new NotImplementedException(); }

        public void SilmeIste(int kullaniciId) { throw new NotImplementedException(); }
    }
}
