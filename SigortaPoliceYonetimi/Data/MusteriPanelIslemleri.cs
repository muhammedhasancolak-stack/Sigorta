using System;
using System.Collections.Generic;
using System.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Müşteri paneli sorguları: her sorgu yalnız oturumdaki müşterinin kaydını döndürür.</summary>
    public class MusteriPanelIslemleri
    {
        protected readonly VeriTabani vt = new VeriTabani();
    }
}
