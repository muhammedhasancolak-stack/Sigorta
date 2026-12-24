using System;
using System.Data;

namespace SigortaPoliceYonetimi.Models
{
    /// <summary>
    /// Veritabanındaki "Tur" sütununa bakarak doğru alt sınıf nesnesini üretir
    /// (KaskoPolice / TrafikPolice / KonutPolice). Dönüş tipi taban sınıf: Police.
    /// </summary>
    public static class PoliceFabrikasi
    {
        public static Police Olustur(DataRow r)
        {
            string tur = r["Tur"].ToString();
            string no = r["PoliceNo"].ToString();
            int musteriId = Convert.ToInt32(r["MusteriId"]);
            DateTime bas = Convert.ToDateTime(r["BaslangicTarihi"]);
            DateTime bit = Convert.ToDateTime(r["BitisTarihi"]);
            decimal teminat = Convert.ToDecimal(r["TeminatTutari"]);

            Police police;
            switch (tur)
            {
                case "Kasko":
                    police = new KaskoPolice(no, musteriId, bas, bit,
                        r["Plaka"].ToString(), r["MarkaModel"].ToString(),
                        IntDeger(r, "ModelYili"), Convert.ToDecimal(r["AracDegeri"]), IntDeger(r, "HasarsizlikYili"));
                    break;

                case "Trafik":
                    police = new TrafikPolice(no, musteriId, bas, bit,
                        r["Plaka"].ToString(), r["AracTuru"].ToString(), teminat,
                        r["Il"] == DBNull.Value ? TrafikPolice.VarsayilanIl : r["Il"].ToString(),
                        r["Basamak"] == DBNull.Value ? TrafikPolice.BaslangicBasamagi : IntDeger(r, "Basamak"));
                    break;

                case "Konut":
                    police = new KonutPolice(no, musteriId, bas, bit,
                        r["KonutAdresi"].ToString(), IntDeger(r, "Metrekare"),
                        IntDeger(r, "DepremBolgesi"), BinaYasi(r),
                        r["YapiTarzi"] == DBNull.Value ? KonutPolice.VarsayilanYapiTarzi : r["YapiTarzi"].ToString());
                    // Kayıtlı poliçenin teminatı, düzenlendiği günkü bedeldir; tarife sonradan değişse de korunur.
                    police.TeminatTutari = teminat;
                    break;

                default:
                    throw new ArgumentException("Bilinmeyen poliçe türü: " + tur);
            }

            police.PoliceId = Convert.ToInt32(r["PoliceId"]);
            police.Durum = r["Durum"].ToString();
            police.KayitliPrim = Convert.ToDecimal(r["PrimTutari"]);
            if (r.Table.Columns.Contains("MusteriAdi"))
                police.MusteriAdi = r["MusteriAdi"].ToString();

            return police;
        }

        /// <summary>Bina yaşı yapım yılından hesaplanır; yapım yılı boş olan eski kayıtta saklanan yaş kullanılır.</summary>
        private static int BinaYasi(DataRow r)
        {
            int yapimYili = IntDeger(r, "YapimYili");
            return yapimYili > 0 ? DateTime.Today.Year - yapimYili : IntDeger(r, "BinaYasi");
        }

        private static int IntDeger(DataRow r, string sutun)
        {
            return r[sutun] == DBNull.Value ? 0 : Convert.ToInt32(r[sutun]);
        }
    }
}
