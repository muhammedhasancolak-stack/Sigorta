using System;
using System.Data;
using System.Data.SqlClient;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Kişinin kendi hesabı: şifre değiştirme, giriş geçmişi, hesap silme isteği. Kimse başkası için çağıramaz.</summary>
    public class HesapIslemleri
    {
        /// <summary>Silme isteğinin, giriş yapılarak iptal edilebileceği süre.</summary>
        public const int SilmeBeklemeGun = 30;

        /// <summary>Giriş geçmişinde başarılı girişin sonuç yazısı.</summary>
        public const string Basarili = "Başarılı";

        /// <summary>Başarılı giriş kayıtları (Loglar.Islem).</summary>
        internal const string GirisKayitlari = "N'Giris', N'GirisGoogle', N'GirisQr'";

        protected readonly VeriTabani vt = new VeriTabani();

        private static void KendisiMi(int kullaniciId)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani, KullaniciRolu.Musteri);
            if (Oturum.KullaniciId != kullaniciId)
                throw new UnauthorizedAccessException("Yalnız kendi hesabınız için işlem yapabilirsiniz.");
        }

        // ---------------- Şifre ----------------

        /// <summary>
        /// Eski şifre doğruysa yenisini yazar. Hatalı eski şifre, giriş ekranındaki sayaca eklenir: 5 hatalı denemede hesap
        /// 15 dakika kilitlenir. Alan hataları <see cref="ArgumentException"/> ("eskiSifre", "yeniSifre") ile döner.
        /// </summary>
        public void SifreDegistir(int kullaniciId, string eskiSifre, string yeniSifre)
        {
            KendisiMi(kullaniciId);
            if (string.IsNullOrEmpty(eskiSifre)) throw new ArgumentException("Şu anki şifrenizi yazın.", nameof(eskiSifre));
            string kural = SifreKurali(yeniSifre);
            if (kural != null) throw new ArgumentException(kural, nameof(yeniSifre));

            DataTable t = vt.ExecuteQuery(@"SELECT SifreHash, DATEDIFF(SECOND, GETDATE(), KilitBitis) AS KilitSaniye
                FROM Kullanicilar WHERE KullaniciId = @id AND Aktif = 1", VeriTabani.Parametre("@id", kullaniciId));
            if (t.Rows.Count == 0) throw new InvalidOperationException("Hesabınız kullanıma kapalı. Yöneticinize başvurun.");
            KilitliyseReddet(t.Rows[0]["KilitSaniye"]);

            string kayitli = t.Rows[0]["SifreHash"].ToString();
            if (!KullaniciIslemleri.SifreDogru(eskiSifre, kayitli))
            {
                HataliDenemeYaz(kullaniciId);
                throw new ArgumentException("Şu anki şifreniz yanlış.", nameof(eskiSifre));
            }
            if (yeniSifre == eskiSifre) throw new ArgumentException("Yeni şifre eskisiyle aynı olamaz.", nameof(yeniSifre));

            string ozet = KullaniciIslemleri.SifreOzeti(yeniSifre);
            vt.IslemIcinde(b =>
            {
                // Denetim sürerken şifre başka yerden değiştiyse ya da hesap kilitlendiyse yazılmaz
                int n = b.ExecuteNonQuery(@"UPDATE Kullanicilar SET SifreHash = @yeni, HataliGirisSayisi = 0, KilitBitis = NULL
                    WHERE KullaniciId = @id AND Aktif = 1 AND SifreHash = @eski AND (KilitBitis IS NULL OR KilitBitis <= GETDATE())",
                    VeriTabani.Parametre("@yeni", ozet), VeriTabani.Parametre("@id", kullaniciId), VeriTabani.Parametre("@eski", kayitli));
                if (n == 0) throw new InvalidOperationException("Hesabınız bu sırada değişti. Yeniden deneyin.");
                b.Logla("SifreDegisti", "Kullanıcı şifresini değiştirdi.");
            });

            try
            {
                new BildirimIslemleri().Ekle(kullaniciId, "Hesap", "Şifreniz değişti",
                    "Şifreniz hesap ayarlarından değiştirildi. Bu işlemi siz yapmadıysanız hemen yöneticinize başvurun.",
                    "Hesap ayarları", "SifreDegisti:" + DateTime.Now.ToString("yyyyMMddHHmmss"));
            }
            catch (SqlException ex) { LogYazici.HataYaz(ex); }   // şifre değişti; bildirim yazılamasa da iş tamamdır
        }

        /// <summary>Şifre kurallarını denetler; uygunsa null, değilse nedeni (kayıt, değiştirme ve sıfırlamada ortak).</summary>
        public static string SifreKurali(string sifre)
        {
            if (string.IsNullOrEmpty(sifre) || sifre.Length < 8) return "Şifre en az 8 karakter olmalıdır.";
            bool harf = false, rakam = false;
            foreach (char c in sifre) { if (char.IsLetter(c)) harf = true; if (char.IsDigit(c)) rakam = true; }
            return harf && rakam ? null : "Şifre en az bir harf ve bir rakam içermelidir.";
        }

        /// <summary>
        /// Hatalı denemeyi hemen yazar (işlem dışında: hata fırlatılınca geri alınmasın); sınırda hesabı kilitler ve reddeder.
        /// Sayaç giriş ekranı ve telefonla ortaktır.
        /// </summary>
        private void HataliDenemeYaz(int kullaniciId)
        {
            object kalan = vt.ExecuteScalar(@"
                UPDATE Kullanicilar SET
                    KilitBitis = CASE WHEN KilitBitis > GETDATE() THEN KilitBitis
                                      WHEN HataliGirisSayisi + 1 >= @sinir THEN DATEADD(MINUTE, @dk, GETDATE()) END,
                    HataliGirisSayisi = CASE WHEN KilitBitis > GETDATE() OR HataliGirisSayisi + 1 >= @sinir THEN 0
                                             ELSE HataliGirisSayisi + 1 END
                OUTPUT DATEDIFF(SECOND, GETDATE(), inserted.KilitBitis)
                WHERE KullaniciId = @id",
                VeriTabani.Parametre("@sinir", KullaniciIslemleri.EnCokHataliDeneme),
                VeriTabani.Parametre("@dk", KullaniciIslemleri.KilitDakika), VeriTabani.Parametre("@id", kullaniciId));

            bool kilitlendi = kalan != null && kalan != DBNull.Value;
            vt.IslemIcinde(b =>
            {
                b.Logla("SifreDegistirmeBasarisiz", "Şifre değiştirirken şu anki şifre yanlış yazıldı.");
                if (kilitlendi)
                    b.Logla("HesapKilitlendi", KullaniciIslemleri.EnCokHataliDeneme + " hatalı deneme: hesap "
                        + KullaniciIslemleri.KilitDakika + " dakika kilitlendi.");
            });
            KilitliyseReddet(kalan);
        }

        private static void KilitliyseReddet(object kalanSaniye)
        {
            if (kalanSaniye == null || kalanSaniye == DBNull.Value) return;
            double sn = Convert.ToDouble(kalanSaniye);
            if (sn > 0)
                throw new InvalidOperationException("Çok fazla hatalı deneme. " + (int)Math.Ceiling(sn / 60) + " dakika sonra tekrar deneyin.");
        }

        // ---------------- Hesap bilgisi ----------------

        /// <summary>Hesabın e-posta adresi (yoksa null) ve doğrulanıp doğrulanmadığı.</summary>
        public string Eposta(int kullaniciId, out bool dogrulandi)
        {
            KendisiMi(kullaniciId);
            DataTable t = vt.ExecuteQuery("SELECT Eposta, EpostaDogrulandi FROM Kullanicilar WHERE KullaniciId = @id",
                VeriTabani.Parametre("@id", kullaniciId));
            string eposta = t.Rows.Count == 0 ? null : t.Rows[0]["Eposta"] as string;
            dogrulandi = eposta != null && Convert.ToBoolean(t.Rows[0]["EpostaDogrulandi"]);
            return eposta;
        }

        /// <summary>Şu an açık olan oturumdan bir önceki girişin zamanı; yoksa null.</summary>
        public DateTime? OncekiGiris(int kullaniciId)
        {
            KendisiMi(kullaniciId);
            object t = vt.ExecuteScalar("SELECT Tarih FROM Loglar WHERE KullaniciId = @id AND Islem IN (" + GirisKayitlari
                + ") ORDER BY LogId DESC OFFSET 1 ROWS FETCH NEXT 1 ROWS ONLY", VeriTabani.Parametre("@id", kullaniciId));
            return t == null || t == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(t);
        }

        /// <summary>Son girişler ve reddedilen denemeler, yeniden eskiye: Tarih, Yöntem, Sonuç.</summary>
        /// <param name="adet">En çok satır sayısı (1–200).</param>
        public DataTable GirisGecmisi(int kullaniciId, int adet)
        {
            KendisiMi(kullaniciId);
            return vt.ExecuteQuery(@"
                SELECT TOP (@adet) Tarih,
                       CASE Islem WHEN N'GirisGoogle' THEN N'Google hesabı'
                                  WHEN N'GirisQr' THEN N'Telefonla QR' WHEN N'QrGirisBasarisiz' THEN N'Telefonla QR'
                                  WHEN N'BluetoothRed' THEN N'Telefonla QR'
                                  WHEN N'Giris' THEN N'Şifre' WHEN N'GirisBasarisiz' THEN N'Şifre'
                                  WHEN N'SifreDegistirmeBasarisiz' THEN N'Şifre değiştirme' ELSE N'–' END AS [Yöntem],
                       CASE Islem WHEN N'GirisBasarisiz' THEN N'Şifre yanlış' WHEN N'QrGirisBasarisiz' THEN N'Şifre yanlış'
                                  WHEN N'SifreDegistirmeBasarisiz' THEN N'Şu anki şifre yanlış yazıldı'
                                  WHEN N'HesapKilitlendi' THEN N'Çok fazla deneme, hesap geçici olarak kilitlendi'
                                  WHEN N'BluetoothRed' THEN N'Bağlı telefon yakında bulunamadı'
                                  WHEN N'GirisReddedildi' THEN N'Hesap kapalıydı' ELSE @basarili END AS [Sonuç]
                FROM   Loglar
                WHERE  KullaniciId = @id AND Islem IN (" + GirisKayitlari + @", N'GirisBasarisiz', N'QrGirisBasarisiz',
                       N'SifreDegistirmeBasarisiz', N'HesapKilitlendi', N'BluetoothRed', N'GirisReddedildi')
                ORDER  BY LogId DESC",
                VeriTabani.Parametre("@adet", Math.Max(1, Math.Min(adet, 200))), VeriTabani.Parametre("@id", kullaniciId),
                VeriTabani.Parametre("@basarili", Basarili));
        }

        // ---------------- Silme isteği ----------------

        /// <summary>
        /// Hesap silme isteğini kaydeder; hiçbir veri silinmez. 30 gün içinde giriş yapılırsa istek iptal olur
        /// (<see cref="KullaniciIslemleri.OturumuBaslat"/>). Tek etkin yönetici istekte bulunamaz.
        /// </summary>
        public void SilmeIste(int kullaniciId)
        {
            KendisiMi(kullaniciId);
            vt.IslemIcinde(b =>
            {
                if (Oturum.Aktif.Rol == KullaniciRolu.Yonetici && !KullaniciYonetimi.BaskaYoneticiVar(b, kullaniciId))
                    throw new InvalidOperationException("Tek yönetici sizsiniz. Hesabınızı silmeden önce başka bir yönetici ekleyin.");
                if (b.ExecuteNonQuery("UPDATE Kullanicilar SET SilmeIstegiTarihi = GETDATE() WHERE KullaniciId = @id",
                        VeriTabani.Parametre("@id", kullaniciId)) == 0)
                    throw new InvalidOperationException("Hesabınız bulunamadı.");
                b.Logla("HesapSilmeIstegi", Oturum.Aktif + " hesabının silinmesini istedi.");
            });
        }
    }
}
