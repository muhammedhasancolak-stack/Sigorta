using System;
using System.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Musteriler tablosu için ekleme, güncelleme, silme ve listeleme işlemleri.</summary>
    public class MusteriIslemleri
    {
        /// <summary>
        /// Listelerde TC'nin maskeli hâli (123******50); <see cref="Musteri.TcMaskele"/> ile aynı kural.
        /// Musteriler tablosu sorguda "m" adıyla geçmelidir.
        /// </summary>
        internal const string TcMaskeSql = "LEFT(m.TcKimlikNo, 3) + N'******' + RIGHT(m.TcKimlikNo, 2)";

        private const string KayitYok = "Müşteri bulunamadı; başka bir kullanıcı silmiş olabilir. Listeyi yenileyin.";

        private readonly VeriTabani vt = new VeriTabani();

        /// <summary>Ad-soyada ya da TC'nin 11 hanesine göre filtrelenmiş müşteri listesi (TC maskeli).</summary>
        public DataTable Listele(string arama)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            const string sql = @"
                SELECT m.MusteriId, m.Ad, m.Soyad, " + TcMaskeSql + @" AS [TC Kimlik No], m.Telefon, m.Eposta AS [E-posta], m.Adres
                FROM   Musteriler m
                WHERE  @arama = N''
                   OR  m.Ad + N' ' + m.Soyad LIKE N'%' + @arama + N'%'
                   OR  m.TcKimlikNo = @tam
                ORDER BY m.Ad, m.Soyad";

            return vt.ExecuteQuery(sql, VeriTabani.Parametre("@arama", VeriTabani.LikeKacis(arama)),
                VeriTabani.Parametre("@tam", (arama ?? "").Trim()));
        }

        /// <summary>ComboBox'larda kullanmak için kısa liste (TC maskeli).</summary>
        public DataTable SecimListesi()
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            return vt.ExecuteQuery(@"
                SELECT m.MusteriId, m.Ad + N' ' + m.Soyad + N' (' + " + TcMaskeSql + @" + N')' AS Gosterim
                FROM   Musteriler m ORDER BY m.Ad, m.Soyad");
        }

        public Musteri Getir(int musteriId)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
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
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            object sonuc = vt.ExecuteScalar(
                "SELECT COUNT(*) FROM Musteriler WHERE TcKimlikNo = @tc AND MusteriId <> @id",
                VeriTabani.Parametre("@tc", tc), VeriTabani.Parametre("@id", haricMusteriId));
            return Convert.ToInt32(sonuc) > 0;
        }

        public int Ekle(Musteri m)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente);
            if (TcKayitliMi(m.TcKimlikNo, 0))
                throw new InvalidOperationException("Bu TC kimlik numarasıyla kayıtlı bir müşteri zaten var.");

            int yeniId = 0;
            vt.IslemIcinde(b =>
            {
                yeniId = Convert.ToInt32(b.ExecuteScalar(@"
                    INSERT INTO Musteriler (Ad, Soyad, TcKimlikNo, Telefon, Adres, Eposta, DogumTarihi)
                    VALUES (@ad, @soyad, @tc, @tel, @adres, @eposta, @dogum);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);",
                    Parametreler(m)));
                b.Logla("MusteriEkle", "Müşteri #" + yeniId + " (" + m.AdSoyad + ") eklendi.");
            });

            m.MusteriId = yeniId;
            return yeniId;
        }

        public void Guncelle(Musteri m)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente);
            if (TcKayitliMi(m.TcKimlikNo, m.MusteriId))
                throw new InvalidOperationException("Bu TC kimlik numarası başka bir müşteriye ait.");

            var p = new System.Collections.Generic.List<System.Data.SqlClient.SqlParameter>(Parametreler(m));
            p.Add(VeriTabani.Parametre("@id", m.MusteriId));

            vt.IslemIcinde(b =>
            {
                int etkilenen = b.ExecuteNonQuery(@"
                    UPDATE Musteriler
                    SET Ad = @ad, Soyad = @soyad, TcKimlikNo = @tc, Telefon = @tel,
                        Adres = @adres, Eposta = @eposta, DogumTarihi = @dogum
                    WHERE MusteriId = @id", p.ToArray());
                if (etkilenen == 0)
                    throw new InvalidOperationException(KayitYok);
                b.Logla("MusteriGuncelle", "Müşteri #" + m.MusteriId + " (" + m.AdSoyad + ") güncellendi.");
            });
        }

        /// <summary>Müşteriyi siler. Poliçesi ya da kullanıcı hesabı olan müşteri silinemez.</summary>
        public void Sil(int musteriId)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente);

            vt.IslemIcinde(b =>
            {
                object adSoyad = b.ExecuteScalar("SELECT Ad + N' ' + Soyad FROM Musteriler WITH (UPDLOCK) WHERE MusteriId = @id",
                    VeriTabani.Parametre("@id", musteriId));
                if (adSoyad == null)
                    throw new InvalidOperationException(KayitYok);
                if (Convert.ToInt32(b.ExecuteScalar("SELECT COUNT(*) FROM Policeler WHERE MusteriId = @id",
                        VeriTabani.Parametre("@id", musteriId))) > 0)
                    throw new InvalidOperationException("Bu müşterinin poliçeleri var; önce poliçeleri silmelisiniz.");
                if (Convert.ToInt32(b.ExecuteScalar("SELECT COUNT(*) FROM Kullanicilar WHERE MusteriId = @id",
                        VeriTabani.Parametre("@id", musteriId))) > 0)
                    throw new InvalidOperationException("Bu müşterinin kullanıcı hesabı var; müşteri silinemez.");

                b.ExecuteNonQuery("DELETE FROM Musteriler WHERE MusteriId = @id", VeriTabani.Parametre("@id", musteriId));
                b.Logla("MusteriSil", "Müşteri #" + musteriId + " (" + adSoyad + ") silindi.");
            });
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
