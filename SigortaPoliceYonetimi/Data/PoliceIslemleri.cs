using System;
using System.Data;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Policeler tablosu için listeleme ve silme işlemleri.</summary>
    public class PoliceIslemleri
    {
        private readonly VeriTabani vt = new VeriTabani();

        /// <summary>Türe ve arama metnine (poliçe no, müşteri, TC, plaka/adres) göre poliçe listesi.</summary>
        public DataTable Listele(string tur, string arama)
        {
            const string sql = @"
                SELECT PoliceId, PoliceNo AS [Poliçe No], Tur AS [Tür], Musteri AS [Müşteri],
                       TcKimlikNo AS [TC Kimlik No], SigortaKonusu AS [Sigorta Konusu],
                       BaslangicTarihi AS [Başlangıç], BitisTarihi AS [Bitiş], KalanGun AS [Kalan Gün],
                       PrimTutari AS [Prim], TeminatTutari AS [Teminat], Durum
                FROM   vw_PoliceListesi
                WHERE  (@tur = N'' OR Tur = @tur)
                  AND  (@arama = N''
                        OR PoliceNo      LIKE N'%' + @arama + N'%'
                        OR Musteri       LIKE N'%' + @arama + N'%'
                        OR TcKimlikNo    LIKE @arama + N'%'
                        OR SigortaKonusu LIKE N'%' + @arama + N'%')
                ORDER BY BitisTarihi";

            return vt.ExecuteQuery(sql,
                VeriTabani.Parametre("@tur", tur ?? ""),
                VeriTabani.Parametre("@arama", (arama ?? "").Trim()));
        }

        /// <summary>
        /// Poliçeyi siler. Hasar veya ödeme kaydı olan poliçe silinemez (iptal edilmelidir).
        /// </summary>
        public void Sil(int policeId)
        {
            object bagliKayit = vt.ExecuteScalar(@"
                SELECT (SELECT COUNT(*) FROM Hasarlar WHERE PoliceId = @id)
                     + (SELECT COUNT(*) FROM Odemeler WHERE PoliceId = @id)",
                VeriTabani.Parametre("@id", policeId));

            if (Convert.ToInt32(bagliKayit) > 0)
                throw new InvalidOperationException(
                    "Bu poliçeye bağlı hasar veya ödeme kaydı var; silinemez. Poliçeyi iptal edebilirsiniz.");

            vt.ExecuteNonQuery("DELETE FROM Policeler WHERE PoliceId = @id", VeriTabani.Parametre("@id", policeId));
        }
    }
}
