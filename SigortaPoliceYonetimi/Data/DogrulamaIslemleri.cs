using System;
using System.Data;
using System.Security.Cryptography;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Yeni kod için bekleme süresi dolmadı.</summary>
    public class KodBeklemeException : Exception
    {
        public int KalanSaniye { get; private set; }

        public KodBeklemeException(int kalanSaniye)
            : base("Az önce bir kod istediniz. " + kalanSaniye + " saniye sonra yeni kod isteyebilirsiniz.")
        {
            KalanSaniye = kalanSaniye;
        }
    }

    /// <summary>
    /// 6 haneli doğrulama kodları (e-posta doğrulama, şifre sıfırlama). Kodun yalnız özeti saklanır; süreler
    /// veritabanının saatine göredir.
    /// </summary>
    public class DogrulamaIslemleri
    {
        protected readonly VeriTabani vt = new VeriTabani();
        public const string Kayit = "Kayit", SifreSifirla = "SifreSifirla";
        public const int GecerlilikDakika = 10, EnCokDeneme = 5, BeklemeSaniye = 60;

        /// <summary>
        /// Kod üretir, özetini saklar ve kodun kendisini döndürür (e-postayla gönderilir ya da test modunda gösterilir).
        /// Önceki kodlar geçersiz olur. Son koddan sonra 60 saniye geçmediyse <see cref="KodBeklemeException"/> fırlatır.
        /// </summary>
        public string KodUret(int kullaniciId, string amac)
        {
            string kod = RastgeleKod(), ozet = KullaniciIslemleri.SifreOzeti(kod);
            vt.IslemIcinde(b =>
            {
                // Kullanıcı satırı kilitlenir: aynı anda iki kod istenirse ikincisi sırasını bekler
                if (b.ExecuteScalar("SELECT KullaniciId FROM Kullanicilar WITH (UPDLOCK, HOLDLOCK) WHERE KullaniciId = @id",
                        VeriTabani.Parametre("@id", kullaniciId)) == null)
                    throw new InvalidOperationException("Hesap bulunamadı.");

                object kalan = b.ExecuteScalar(@"SELECT DATEDIFF(SECOND, GETDATE(), DATEADD(SECOND, @bekle, MAX(OlusturmaTarihi)))
                    FROM DogrulamaKodlari WHERE KullaniciId = @id AND Amac = @amac",
                    VeriTabani.Parametre("@bekle", BeklemeSaniye), VeriTabani.Parametre("@id", kullaniciId),
                    VeriTabani.Parametre("@amac", amac));
                if (kalan != DBNull.Value && Convert.ToInt32(kalan) > 0) throw new KodBeklemeException(Convert.ToInt32(kalan));

                b.ExecuteNonQuery("UPDATE DogrulamaKodlari SET Kullanildi = 1 WHERE KullaniciId = @id AND Amac = @amac AND Kullanildi = 0",
                    VeriTabani.Parametre("@id", kullaniciId), VeriTabani.Parametre("@amac", amac));
                b.ExecuteNonQuery(@"INSERT INTO DogrulamaKodlari (KullaniciId, Amac, KodHash, SonGecerlilik)
                    VALUES (@id, @amac, @ozet, DATEADD(MINUTE, @dk, GETDATE()))",
                    VeriTabani.Parametre("@id", kullaniciId), VeriTabani.Parametre("@amac", amac),
                    VeriTabani.Parametre("@ozet", ozet), VeriTabani.Parametre("@dk", GecerlilikDakika));
            });
            return kod;
        }

        /// <summary>Kod doğruysa kullanılmış yapar ve true döndürür. Kayıt amacında hesabın e-postası da doğrulanmış olur.</summary>
        public bool Dogrula(int kullaniciId, string amac, string kod)
        {
            bool tamam = false;
            vt.IslemIcinde(b =>
            {
                tamam = KodDenetle(b, kullaniciId, amac, kod, true);
                if (!tamam || amac != Kayit) return;
                b.ExecuteNonQuery("UPDATE Kullanicilar SET EpostaDogrulandi = 1 WHERE KullaniciId = @id",
                    VeriTabani.Parametre("@id", kullaniciId));
                LogEkle(b, kullaniciId, "EpostaDogrulandi", "Hesabın e-posta adresi kodla doğrulandı.");
            });
            return tamam;
        }

        /// <summary>Geçerli kod için kalan deneme hakkı; geçerli kod yoksa 0.</summary>
        public int KalanDeneme(int kullaniciId, string amac)
        {
            return Convert.ToInt32(vt.ExecuteScalar(@"SELECT ISNULL(MAX(@sinir - Deneme), 0) FROM DogrulamaKodlari
                WHERE KullaniciId = @id AND Amac = @amac AND Kullanildi = 0 AND SonGecerlilik > GETDATE()",
                VeriTabani.Parametre("@sinir", EnCokDeneme), VeriTabani.Parametre("@id", kullaniciId),
                VeriTabani.Parametre("@amac", amac)));
        }

        /// <summary>
        /// Kodu denetler. Deneme, karşılaştırmadan önce tek komutla sayılır; aynı anda gelen denemeler sınırı aşamaz.
        /// </summary>
        /// <param name="tuket">false ise doğru kod kullanılmış sayılmaz (şifre sıfırlamada kod, yeni şifreyle birlikte tüketilir).</param>
        internal static bool KodDenetle(IslemBaglami b, int kullaniciId, string amac, string kod, bool tuket)
        {
            if (string.IsNullOrWhiteSpace(kod)) return false;
            DataTable t = b.ExecuteQuery(@"UPDATE DogrulamaKodlari SET Deneme = Deneme + 1
                OUTPUT inserted.KodId, inserted.KodHash
                WHERE KullaniciId = @id AND Amac = @amac AND Kullanildi = 0 AND SonGecerlilik > GETDATE() AND Deneme < @sinir",
                VeriTabani.Parametre("@id", kullaniciId), VeriTabani.Parametre("@amac", amac),
                VeriTabani.Parametre("@sinir", EnCokDeneme));
            if (t.Rows.Count != 1 || !KullaniciIslemleri.SifreDogru(kod.Trim(), t.Rows[0]["KodHash"].ToString())) return false;

            return b.ExecuteNonQuery(tuket
                ? "UPDATE DogrulamaKodlari SET Kullanildi = 1 WHERE KodId = @kod AND Kullanildi = 0"
                : "UPDATE DogrulamaKodlari SET Deneme = Deneme - 1 WHERE KodId = @kod",
                VeriTabani.Parametre("@kod", t.Rows[0]["KodId"])) == 1;
        }

        /// <summary>Oturum açılmadan yapılan işlerin logu: kayıt, aynı işlemde ve verilen kullanıcının adına yazılır.</summary>
        internal static void LogEkle(IslemBaglami b, int kullaniciId, string islem, string aciklama)
        {
            b.ExecuteNonQuery("INSERT INTO Loglar (KullaniciId, Islem, Aciklama) VALUES (@id, @islem, @aciklama)",
                VeriTabani.Parametre("@id", kullaniciId), VeriTabani.Parametre("@islem", islem),
                VeriTabani.Parametre("@aciklama", aciklama));
        }

        /// <summary>000000–999999 arası, her değerin eşit olasılıklı olduğu rastgele kod.</summary>
        private static string RastgeleKod()
        {
            const uint sinir = uint.MaxValue - uint.MaxValue % 1000000;
            byte[] b = new byte[4];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                uint s;
                do { rng.GetBytes(b); s = BitConverter.ToUInt32(b, 0); } while (s >= sinir);
                return (s % 1000000).ToString("D6");
            }
        }
    }
}
