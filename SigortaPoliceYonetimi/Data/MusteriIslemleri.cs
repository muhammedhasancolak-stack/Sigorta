using System;
using System.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Musteriler tablosu için ekleme, güncelleme, silme ve listeleme işlemleri.</summary>
    public class MusteriIslemleri
    {
        private readonly VeriTabani vt = new VeriTabani();

        /// <summary>Ad-soyad veya TC'ye göre filtrelenmiş müşteri listesi.</summary>
        public DataTable Listele(string arama)
        {
            const string sql = @"
                SELECT MusteriId, Ad, Soyad, TcKimlikNo AS [TC Kimlik No], Telefon, Eposta AS [E-posta], Adres
                FROM   Musteriler
                WHERE  @arama = N''
                   OR  Ad + N' ' + Soyad LIKE N'%' + @arama + N'%'
                   OR  TcKimlikNo LIKE @arama + N'%'
                ORDER BY Ad, Soyad";

            return vt.ExecuteQuery(sql, VeriTabani.Parametre("@arama", (arama ?? "").Trim()));
        }

        /// <summary>ComboBox'larda kullanmak için kısa liste.</summary>
        public DataTable SecimListesi()
        {
            return vt.ExecuteQuery(@"
                SELECT MusteriId, Ad + N' ' + Soyad + N' (' + TcKimlikNo + N')' AS Gosterim
                FROM   Musteriler ORDER BY Ad, Soyad");
        }

        public Musteri Getir(int musteriId)
        {
            DataTable t = vt.ExecuteQuery("SELECT * FROM Musteriler WHERE MusteriId = @id",
                VeriTabani.Parametre("@id", musteriId));
            if (t.Rows.Count == 0) return null;

            DataRow r = t.Rows[0];
            Musteri m = new Musteri(
                r["Ad"].ToString(), r["Soyad"].ToString(), r["TcKimlikNo"].ToString(),
                r["Telefon"] as string, r["Adres"] as string);
            m.MusteriId = musteriId;
            m.Eposta = r["Eposta"] as string;
            m.DogumTarihi = r["DogumTarihi"] == DBNull.Value ? (DateTime?)null : (DateTime)r["DogumTarihi"];
            return m;
        }

        public bool TcKayitliMi(string tc, int haricMusteriId)
        {
            object sonuc = vt.ExecuteScalar(
                "SELECT COUNT(*) FROM Musteriler WHERE TcKimlikNo = @tc AND MusteriId <> @id",
                VeriTabani.Parametre("@tc", tc), VeriTabani.Parametre("@id", haricMusteriId));
            return Convert.ToInt32(sonuc) > 0;
        }

        public int Ekle(Musteri m)
        {
            if (TcKayitliMi(m.TcKimlikNo, 0))
                throw new InvalidOperationException("Bu TC kimlik numarasıyla kayıtlı bir müşteri zaten var.");

            object yeniId = vt.ExecuteScalar(@"
                INSERT INTO Musteriler (Ad, Soyad, TcKimlikNo, Telefon, Adres, Eposta, DogumTarihi)
                VALUES (@ad, @soyad, @tc, @tel, @adres, @eposta, @dogum);
                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                Parametreler(m));

            m.MusteriId = Convert.ToInt32(yeniId);
            return m.MusteriId;
        }

        public void Guncelle(Musteri m)
        {
            if (TcKayitliMi(m.TcKimlikNo, m.MusteriId))
                throw new InvalidOperationException("Bu TC kimlik numarası başka bir müşteriye ait.");

            var p = new System.Collections.Generic.List<System.Data.SqlClient.SqlParameter>(Parametreler(m));
            p.Add(VeriTabani.Parametre("@id", m.MusteriId));

            vt.ExecuteNonQuery(@"
                UPDATE Musteriler
                SET Ad = @ad, Soyad = @soyad, TcKimlikNo = @tc, Telefon = @tel,
                    Adres = @adres, Eposta = @eposta, DogumTarihi = @dogum
                WHERE MusteriId = @id", p.ToArray());
        }

        public void Sil(int musteriId)
        {
            object policeSayisi = vt.ExecuteScalar("SELECT COUNT(*) FROM Policeler WHERE MusteriId = @id",
                VeriTabani.Parametre("@id", musteriId));
            if (Convert.ToInt32(policeSayisi) > 0)
                throw new InvalidOperationException("Bu müşterinin poliçeleri var; önce poliçeleri silmelisiniz.");

            vt.ExecuteNonQuery("DELETE FROM Musteriler WHERE MusteriId = @id", VeriTabani.Parametre("@id", musteriId));
        }

        private static System.Data.SqlClient.SqlParameter[] Parametreler(Musteri m)
        {
            return new[]
            {
                VeriTabani.Parametre("@ad", m.Ad),
                VeriTabani.Parametre("@soyad", m.Soyad),
                VeriTabani.Parametre("@tc", m.TcKimlikNo),
                VeriTabani.Parametre("@tel", m.Telefon),
                VeriTabani.Parametre("@adres", m.Adres),
                VeriTabani.Parametre("@eposta", m.Eposta),
                VeriTabani.Parametre("@dogum", m.DogumTarihi)
            };
        }
    }
}
