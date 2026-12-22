using System;
using System.Collections.Generic;
using System.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Yönetici: kullanıcı hesaplarını açma, rol, kapatma, kilit ve şifre sıfırlama.</summary>
    public class KullaniciYonetimi
    {
        protected readonly VeriTabani vt = new VeriTabani();

        public DataTable Listele(string arama, string rol) { throw new NotImplementedException(); }
    }
}
