using System;
using System.Collections.Generic;
using System.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Taksit planı ve alınan ödemeler.</summary>
    public class OdemeIslemleri
    {
        protected readonly VeriTabani vt = new VeriTabani();

        public DataTable Listele(string durum, string arama) { throw new NotImplementedException(); }

        /// <summary>Müşterinin kendi taksitleri (müşteri paneli).</summary>
        public DataTable MusteriOdemeleri(int musteriId) { throw new NotImplementedException(); }
    }
}
