using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Policeler tablosu için listeleme, ekleme, güncelleme ve silme işlemleri.</summary>
    public class PoliceIslemleri
    {
        /// <summary>Oturum yoksa (ör. test) poliçeyi "acente" kullanıcısı (Id = 1) düzenlemiş sayılır.</summary>
        public const int VarsayilanKullaniciId = 1;

        private readonly VeriTabani vt = new VeriTabani();

        /// <summary>
        /// Poliçeyi kapatır (iptal eder) ve bunu loglar. LogYazici IDisposable olduğu için
        /// using bloğu bitince veritabanı bağlantısı otomatik kapanır.
        /// </summary>
        public void IptalEt(int policeId, string neden)
        {
            if (string.IsNullOrWhiteSpace(neden))
                throw new ArgumentException("İptal nedeni yazılmalıdır.", nameof(neden));

            using (LogYazici log = new LogYazici(vt.BaglantiDizesi))
            {
                object policeNo = vt.ExecuteScalar("SELECT PoliceNo FROM Policeler WHERE PoliceId = @id",
                    VeriTabani.Parametre("@id", policeId));

                int etkilenen = vt.ExecuteNonQuery(
                    "UPDATE Policeler SET Durum = N'Iptal' WHERE PoliceId = @id AND Durum = N'Aktif'",
                    VeriTabani.Parametre("@id", policeId));

                if (etkilenen == 0)
                    throw new InvalidOperationException("Yalnızca aktif poliçeler iptal edilebilir.");

                log.Yaz("PoliceIptal", policeNo + " iptal edildi. Neden: " + neden.Trim());
            }
        }

        /// <summary>Türe ve arama metnine (poliçe no, müşteri, TC, plaka/adres) göre poliçe listesi.</summary>
        public DataTable Listele(string tur, string arama)
        {
            return Listele(tur, arama, null, null);
        }

        /// <summary>
        /// Tür, arama metni (müşteri dahil) ve bitiş tarihi aralığına göre poliçe listesi (aşırı yüklenmiş).
        /// Tarih verilmezse o sınır uygulanmaz.
        /// </summary>
        public DataTable Listele(string tur, string arama, DateTime? bitisBaslangic, DateTime? bitisSon)
        {
            if (bitisBaslangic.HasValue && bitisSon.HasValue && bitisSon.Value.Date < bitisBaslangic.Value.Date)
                throw new ArgumentException("Tarih aralığında bitiş tarihi başlangıçtan önce olamaz.");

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
                  AND  (@bas IS NULL OR BitisTarihi >= @bas)
                  AND  (@son IS NULL OR BitisTarihi <= @son)
                ORDER BY BitisTarihi";

            return vt.ExecuteQuery(sql,
                VeriTabani.Parametre("@tur", tur ?? ""),
                VeriTabani.Parametre("@arama", (arama ?? "").Trim()),
                VeriTabani.Parametre("@bas", bitisBaslangic.HasValue ? (object)bitisBaslangic.Value.Date : null),
                VeriTabani.Parametre("@son", bitisSon.HasValue ? (object)bitisSon.Value.Date : null));
        }

        /// <summary>
        /// Tüm poliçeleri nesne olarak getirir. Liste taban sınıf tipindedir (List&lt;Police&gt;),
        /// içindeki her eleman PoliceFabrikasi ile doğru alt sınıftan üretilir.
        /// </summary>
        public List<Police> TumunuGetir()
        {
            DataTable t = vt.ExecuteQuery(@"
                SELECT p.*, m.Ad + N' ' + m.Soyad AS MusteriAdi
                FROM   Policeler p
                JOIN   Musteriler m ON m.MusteriId = p.MusteriId
                ORDER BY p.Tur, p.PoliceNo");

            List<Police> liste = new List<Police>();
            foreach (DataRow r in t.Rows)
                liste.Add(PoliceFabrikasi.Olustur(r));
            return liste;
        }

        public Police Getir(int policeId)
        {
            DataTable t = vt.ExecuteQuery(@"
                SELECT p.*, m.Ad + N' ' + m.Soyad AS MusteriAdi
                FROM   Policeler p
                JOIN   Musteriler m ON m.MusteriId = p.MusteriId
                WHERE  p.PoliceId = @id", VeriTabani.Parametre("@id", policeId));

            return t.Rows.Count == 0 ? null : PoliceFabrikasi.Olustur(t.Rows[0]);
        }

        /// <summary>Türe göre sıradaki poliçe numarası: KSK-2026-0005 gibi.</summary>
        public string YeniPoliceNo(string tur)
        {
            // Ön ek SigortaTurleri tablosundan gelir; yeni tür eklemek için kod değişmez.
            object onEkDeger = vt.ExecuteScalar("SELECT PoliceOnEki FROM SigortaTurleri WHERE TurKodu = @tur",
                VeriTabani.Parametre("@tur", tur ?? ""));
            if (onEkDeger == null || onEkDeger == DBNull.Value)
                throw new ArgumentException("Bilinmeyen poliçe türü: " + tur);
            string onEk = onEkDeger.ToString();

            string kalip = onEk + "-" + DateTime.Today.Year + "-";
            object son = vt.ExecuteScalar(
                "SELECT MAX(PoliceNo) FROM Policeler WHERE PoliceNo LIKE @kalip + N'%'",
                VeriTabani.Parametre("@kalip", kalip));

            int sira = 1;
            if (son != null && son != DBNull.Value)
            {
                int eski;
                if (int.TryParse(son.ToString().Substring(kalip.Length), out eski))
                    sira = eski + 1;
            }
            return kalip + sira.ToString("0000");
        }

        public int Ekle(Police p)
        {
            object yeniId = vt.ExecuteScalar(@"
                INSERT INTO Policeler
                    (PoliceNo, MusteriId, KullaniciId, Tur, BaslangicTarihi, BitisTarihi, TeminatTutari, PrimTutari, Durum,
                     Plaka, MarkaModel, ModelYili, AracDegeri, HasarsizlikYili, AracTuru,
                     KonutAdresi, Metrekare, DepremBolgesi, BinaYasi, Il, Basamak, YapiTarzi)
                VALUES
                    (@no, @musteri, @kullanici, @tur, @bas, @bit, @teminat, @prim, @durum,
                     @plaka, @marka, @modelYili, @aracDegeri, @hasarsizlik, @aracTuru,
                     @adres, @m2, @deprem, @binaYasi, @il, @basamak, @yapi);
                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                Parametreler(p).ToArray());

            p.PoliceId = Convert.ToInt32(yeniId);
            return p.PoliceId;
        }

        public void Guncelle(Police p)
        {
            List<SqlParameter> prm = Parametreler(p);
            prm.Add(VeriTabani.Parametre("@id", p.PoliceId));

            vt.ExecuteNonQuery(@"
                UPDATE Policeler SET
                    PoliceNo = @no, MusteriId = @musteri, Tur = @tur,
                    BaslangicTarihi = @bas, BitisTarihi = @bit, TeminatTutari = @teminat, PrimTutari = @prim, Durum = @durum,
                    Plaka = @plaka, MarkaModel = @marka, ModelYili = @modelYili, AracDegeri = @aracDegeri,
                    HasarsizlikYili = @hasarsizlik, AracTuru = @aracTuru,
                    KonutAdresi = @adres, Metrekare = @m2, DepremBolgesi = @deprem, BinaYasi = @binaYasi,
                    Il = @il, Basamak = @basamak, YapiTarzi = @yapi
                WHERE PoliceId = @id", prm.ToArray());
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

        /// <summary>Ortak alanlar + nesnenin gerçek türüne göre türe özel alanlar.</summary>
        private static List<SqlParameter> Parametreler(Police p)
        {
            List<SqlParameter> prm = new List<SqlParameter>
            {
                VeriTabani.Parametre("@no", p.PoliceNo),
                VeriTabani.Parametre("@musteri", p.MusteriId),
                VeriTabani.Parametre("@kullanici", Oturum.KullaniciId ?? VarsayilanKullaniciId),
                VeriTabani.Parametre("@tur", p.Tur),
                VeriTabani.Parametre("@bas", p.BaslangicTarihi),
                VeriTabani.Parametre("@bit", p.BitisTarihi),
                VeriTabani.Parametre("@teminat", p.TeminatTutari),
                VeriTabani.Parametre("@prim", p.PrimHesapla().Tutar),     // çok şekilli çağrı
                VeriTabani.Parametre("@durum", p.Durum)
            };

            KaskoPolice kasko = p as KaskoPolice;
            TrafikPolice trafik = p as TrafikPolice;
            KonutPolice konut = p as KonutPolice;

            prm.Add(VeriTabani.Parametre("@plaka", kasko != null ? kasko.Plaka : trafik != null ? trafik.Plaka : null));
            prm.Add(VeriTabani.Parametre("@marka", kasko != null ? kasko.MarkaModel : null));
            prm.Add(VeriTabani.Parametre("@modelYili", kasko != null ? (object)kasko.ModelYili : null));
            prm.Add(VeriTabani.Parametre("@aracDegeri", kasko != null ? (object)kasko.AracDegeri : null));
            prm.Add(VeriTabani.Parametre("@hasarsizlik", kasko != null ? (object)kasko.HasarsizlikYili : null));
            prm.Add(VeriTabani.Parametre("@aracTuru", trafik != null ? trafik.AracTuru : null));
            prm.Add(VeriTabani.Parametre("@adres", konut != null ? konut.KonutAdresi : null));
            prm.Add(VeriTabani.Parametre("@m2", konut != null ? (object)konut.Metrekare : null));
            prm.Add(VeriTabani.Parametre("@deprem", konut != null ? (object)konut.DepremBolgesi : null));
            prm.Add(VeriTabani.Parametre("@binaYasi", konut != null ? (object)konut.BinaYasi : null));
            prm.Add(VeriTabani.Parametre("@il", trafik != null ? trafik.Il : null));
            prm.Add(VeriTabani.Parametre("@basamak", trafik != null ? (object)trafik.Basamak : null));
            prm.Add(VeriTabani.Parametre("@yapi", konut != null ? konut.YapiTarzi : null));
            return prm;
        }
    }
}
