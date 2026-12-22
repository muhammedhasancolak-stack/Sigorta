using System;
using System.Collections.Generic;
using System.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>6 haneli doğrulama kodları (e-posta doğrulama, şifre sıfırlama).</summary>
    public class DogrulamaIslemleri
    {
        protected readonly VeriTabani vt = new VeriTabani();
        public const string Kayit = "Kayit", SifreSifirla = "SifreSifirla";

        /// <summary>Kod üretir, özetini saklar ve kodun kendisini döndürür (e-postayla gönderilir ya da test modunda gösterilir).</summary>
        public string KodUret(int kullaniciId, string amac) { throw new NotImplementedException(); }

        public bool Dogrula(int kullaniciId, string amac, string kod) { throw new NotImplementedException(); }
    }
}
