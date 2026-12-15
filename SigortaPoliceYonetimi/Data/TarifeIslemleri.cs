using System;
using System.Collections.Generic;
using System.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>PrimTarifeleri ve SigortaTurleri tabloları: tarife okuma, listeleme ve güncelleme.</summary>
    public class TarifeIslemleri
    {
        private readonly VeriTabani vt = new VeriTabani();

        /// <summary>Tüm tarife değerleri ("Tür|Parametre" → değer). Tarife sınıfının yükleyicisi budur.</summary>
        public Dictionary<string, decimal> Hepsi()
        {
            DataTable t = vt.ExecuteQuery("SELECT TurKodu, Parametre, Deger FROM PrimTarifeleri");
            Dictionary<string, decimal> d = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow r in t.Rows)
                d[r["TurKodu"] + "|" + r["Parametre"]] = Convert.ToDecimal(r["Deger"]);
            return d;
        }

        /// <summary>Tarife ekranı için liste (türe göre filtrelenebilir).</summary>
        public DataTable Listele(string tur)
        {
            return vt.ExecuteQuery(@"
                SELECT TarifeId, TurKodu AS [Tür], Parametre, Deger AS [Değer], Aciklama AS [Açıklama],
                       Kaynak, GuncellemeTarihi AS [Güncelleme]
                FROM   PrimTarifeleri
                WHERE  @tur = N'' OR TurKodu = @tur
                ORDER BY TurKodu, Parametre",
                VeriTabani.Parametre("@tur", tur ?? ""));
        }

        /// <summary>Bir tarife değerini günceller, loglar ve önbelleği yeniler.</summary>
        public void Guncelle(int tarifeId, decimal yeniDeger)
        {
            if (yeniDeger < 0)
                throw new ArgumentException("Tarife değeri negatif olamaz.", nameof(yeniDeger));

            DataTable t = vt.ExecuteQuery("SELECT TurKodu, Parametre, Deger FROM PrimTarifeleri WHERE TarifeId = @id",
                VeriTabani.Parametre("@id", tarifeId));
            if (t.Rows.Count == 0)
                throw new InvalidOperationException("Tarife kaydı bulunamadı.");

            vt.ExecuteNonQuery(
                "UPDATE PrimTarifeleri SET Deger = @deger, GuncellemeTarihi = GETDATE() WHERE TarifeId = @id",
                VeriTabani.Parametre("@deger", yeniDeger), VeriTabani.Parametre("@id", tarifeId));

            using (LogYazici log = new LogYazici(vt.BaglantiDizesi))
                log.Yaz("TarifeGuncelle", t.Rows[0]["TurKodu"] + " " + t.Rows[0]["Parametre"] + ": "
                    + t.Rows[0]["Deger"] + " → " + yeniDeger);

            Tarife.Yenile();
        }

        /// <summary>Tanımlı sigorta türleri (açılır listeler bu tablodan dolar).</summary>
        public DataTable SigortaTurleri()
        {
            return vt.ExecuteQuery(
                "SELECT TurKodu, Ad, PoliceOnEki FROM SigortaTurleri WHERE Aktif = 1 ORDER BY Sira, TurKodu");
        }
    }
}
