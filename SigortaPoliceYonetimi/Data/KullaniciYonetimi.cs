using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Düzenleme penceresinde gösterilen kullanıcı bilgisi.</summary>
    public class KullaniciBilgisi
    {
        public int KullaniciId { get; internal set; }
        public string KullaniciAdi { get; internal set; }
        public string AdSoyad { get; internal set; }
        public string Eposta { get; internal set; }
        public string Rol { get; internal set; }
        public bool Aktif { get; internal set; }
        public bool MusteriMi { get { return Rol == KullaniciYonetimi.MusteriRolu; } }
    }

    /// <summary>
    /// Yönetici: kullanıcı hesaplarını açma, rol, kapatma, kilit ve şifre sıfırlama. Hesap silinmez, kapatılır.
    /// Alan hataları <see cref="ArgumentException"/> ile, parametre adıyla birlikte döner.
    /// </summary>
    public class KullaniciYonetimi
    {
        /// <summary>Durum sütununda görünen adlar.</summary>
        public const string Etkin = "Etkin", Kapali = "Kapalı", Kilitli = "Kilitli", SilmeIstegi = "Silme isteği";

        internal const string MusteriRolu = "Musteri", YoneticiRolu = "Yonetici";

        /// <summary>Yöneticinin verebileceği roller; müşteri hesabını kişi kendisi açar.</summary>
        public static readonly string[] PersonelRolleri = { "Acente", "HasarUzmani", YoneticiRolu };

        private static readonly Regex AdDeseni = new Regex(@"^[A-Za-z0-9çğıöşüÇĞİÖŞÜ._]+$", RegexOptions.CultureInvariant);

        protected readonly VeriTabani vt = new VeriTabani();

        /// <summary>Rolün ekrandaki adı.</summary>
        public static string RolAdi(string rol)
        {
            switch (rol)
            {
                case "HasarUzmani": return "Hasar Uzmanı";
                case YoneticiRolu: return "Yönetici";
                case MusteriRolu: return "Müşteri";
                default: return rol;
            }
        }

        // ---------------- Okuma ----------------

        /// <summary>Kullanıcıları listeler. <paramref name="arama"/> ad, kullanıcı adı ve e-postada aranır; boş rol hepsidir.</summary>
        public DataTable Listele(string arama, string rol)
        {
            Oturum.YetkiIste();
            DataTable t = vt.ExecuteQuery(@"
                SELECT k.KullaniciId, k.AdSoyad AS [Ad Soyad], k.KullaniciAdi AS [Kullanıcı Adı], k.Eposta AS [E-posta], k.Rol,
                       CASE WHEN k.Aktif = 0 THEN @kapali WHEN k.KilitBitis > GETDATE() THEN @kilitli
                            WHEN k.SilmeIstegiTarihi IS NOT NULL THEN @silme ELSE @etkin END AS Durum,
                       g.Tarih AS [Son Giriş], k.Aktif,
                       CAST(CASE WHEN k.KilitBitis > GETDATE() THEN 1 ELSE 0 END AS BIT) AS KilitVar
                FROM   Kullanicilar k
                OUTER APPLY (SELECT MAX(l.Tarih) AS Tarih FROM Loglar l
                             WHERE l.KullaniciId = k.KullaniciId AND l.Islem IN (" + HesapIslemleri.GirisKayitlari + @")) g
                WHERE  (@rol = N'' OR k.Rol = @rol)
                  AND  (@ara = N'%%' OR k.AdSoyad LIKE @ara OR k.KullaniciAdi LIKE @ara OR k.Eposta LIKE @ara)
                ORDER  BY k.AdSoyad, k.KullaniciId",
                VeriTabani.Parametre("@rol", rol ?? ""), VeriTabani.Parametre("@ara", "%" + VeriTabani.LikeKacis(arama) + "%"),
                VeriTabani.Parametre("@kapali", Kapali), VeriTabani.Parametre("@kilitli", Kilitli),
                VeriTabani.Parametre("@silme", SilmeIstegi), VeriTabani.Parametre("@etkin", Etkin));
            foreach (DataRow r in t.Rows) r["Rol"] = RolAdi((string)r["Rol"]);
            t.AcceptChanges();
            return t;
        }

        public KullaniciBilgisi Getir(int kullaniciId)
        {
            Oturum.YetkiIste();
            KullaniciBilgisi k = null;
            vt.IslemIcinde(b => k = Oku(b, kullaniciId));
            return k;
        }

        private static KullaniciBilgisi Oku(IslemBaglami b, int id)
        {
            DataTable t = b.ExecuteQuery(@"SELECT KullaniciAdi, AdSoyad, Eposta, Rol, Aktif FROM Kullanicilar WITH (UPDLOCK)
                WHERE KullaniciId = @id", VeriTabani.Parametre("@id", id));
            if (t.Rows.Count == 0) throw new InvalidOperationException("Kullanıcı bulunamadı. Listeyi yenileyin.");
            DataRow r = t.Rows[0];
            return new KullaniciBilgisi
            {
                KullaniciId = id, KullaniciAdi = (string)r["KullaniciAdi"], AdSoyad = (string)r["AdSoyad"],
                Eposta = r["Eposta"] as string, Rol = (string)r["Rol"], Aktif = (bool)r["Aktif"]
            };
        }

        /// <summary>Verilen kişi dışında, silme isteği olmayan etkin bir yönetici var mı? (İşlem bitene kadar değişmez.)</summary>
        internal static bool BaskaYoneticiVar(IslemBaglami b, int kullaniciId)
        {
            return Convert.ToInt32(b.ExecuteScalar(@"SELECT COUNT(*) FROM Kullanicilar WITH (UPDLOCK, HOLDLOCK)
                WHERE Rol = N'Yonetici' AND Aktif = 1 AND SilmeIstegiTarihi IS NULL AND KullaniciId <> @id",
                VeriTabani.Parametre("@id", kullaniciId))) > 0;
        }

        // ---------------- Denetim ----------------

        /// <summary>Yeni kullanıcı bilgilerindeki bütün hatalar (parametre adı, mesaj); boş liste uygun demektir.</summary>
        public static List<KeyValuePair<string, string>> Denetle(string kullaniciAdi, string adSoyad, string eposta, string rol, string sifre)
        {
            List<KeyValuePair<string, string>> h = new List<KeyValuePair<string, string>>();
            string ad = (kullaniciAdi ?? "").Trim();
            if (ad.Length < 3 || ad.Length > 30) Hata(h, "kullaniciAdi", "3–30 karakter olmalıdır.");
            else if (ad.IndexOf('@') >= 0) Hata(h, "kullaniciAdi", "Kullanıcı adında @ olamaz.");
            else if (!AdDeseni.IsMatch(ad)) Hata(h, "kullaniciAdi", "Yalnız harf, rakam, nokta, alt çizgi.");
            h.AddRange(BilgiDenetle(adSoyad, eposta, false));
            if (Array.IndexOf(PersonelRolleri, rol) < 0) Hata(h, "rol", "Bir personel rolü seçin.");
            string kural = HesapIslemleri.SifreKurali(sifre);
            if (kural != null) Hata(h, "sifre", kural);
            return h;
        }

        /// <summary>Ad soyad ve e-posta hataları. E-posta personelde boş bırakılabilir, müşteride zorunludur.</summary>
        public static List<KeyValuePair<string, string>> BilgiDenetle(string adSoyad, string eposta, bool musteri)
        {
            List<KeyValuePair<string, string>> h = new List<KeyValuePair<string, string>>();
            string ad = (adSoyad ?? "").Trim();
            if (ad.Length < 3 || ad.Length > 80) Hata(h, "adSoyad", "Ad soyad 3–80 karakter olmalıdır.");
            if (string.IsNullOrWhiteSpace(eposta)) { if (musteri) Hata(h, "eposta", "Müşteri hesabında e-posta zorunludur."); }
            else if (!KayitIslemleri.EpostaUygun(eposta)) Hata(h, "eposta", "Geçerli bir e-posta adresi yazın.");
            return h;
        }

        private static void Hata(List<KeyValuePair<string, string>> h, string alan, string mesaj)
        {
            h.Add(new KeyValuePair<string, string>(alan, mesaj));
        }

        private static void IlkHatayiFirlat(List<KeyValuePair<string, string>> h)
        {
            if (h.Count > 0) throw new ArgumentException(h[0].Value, h[0].Key);
        }

        /// <summary>Küçük harfe çevirir; boşsa null (boş metin iki kullanıcıda çakışırdı).</summary>
        private static string EpostaDuzelt(string eposta)
        {
            return string.IsNullOrWhiteSpace(eposta) ? null : eposta.Trim().ToLowerInvariant();
        }

        /// <summary>İşlemi çalıştırır; aynı kullanıcı adı ya da e-posta varsa hatayı ilgili alana çevirir.</summary>
        private void TekilIslem(Action<IslemBaglami> yapilacak)
        {
            try { vt.IslemIcinde(yapilacak); }
            catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
            {
                bool eposta = ex.Message.IndexOf("UX_Kullanicilar_Eposta", StringComparison.OrdinalIgnoreCase) >= 0;
                throw new ArgumentException(eposta ? "Bu e-posta başka bir hesapta kayıtlı." : "Bu kullanıcı adı alınmış.",
                    eposta ? "eposta" : "kullaniciAdi");
            }
        }

        // ---------------- Yazma ----------------

        /// <summary>
        /// Yeni personel hesabı açar, numarasını döndürür. E-posta doğrulanmamış yazılır: yanlış yazılan adresin sahibi
        /// Google ile giremesin; kişi hesap ayarlarından Google hesabını bağlayınca doğrulanır.
        /// </summary>
        public int Ekle(string kullaniciAdi, string adSoyad, string eposta, string rol, string sifre)
        {
            Oturum.YetkiIste();
            IlkHatayiFirlat(Denetle(kullaniciAdi, adSoyad, eposta, rol, sifre));
            kullaniciAdi = kullaniciAdi.Trim();
            string ozet = KullaniciIslemleri.SifreOzeti(sifre);
            int id = 0;
            TekilIslem(b =>
            {
                id = Convert.ToInt32(b.ExecuteScalar(@"INSERT INTO Kullanicilar (KullaniciAdi, SifreHash, AdSoyad, Rol, Eposta, EpostaDogrulandi)
                    OUTPUT inserted.KullaniciId VALUES (@ad, @ozet, @adSoyad, @rol, @eposta, 0)",
                    VeriTabani.Parametre("@ad", kullaniciAdi), VeriTabani.Parametre("@ozet", ozet),
                    VeriTabani.Parametre("@adSoyad", adSoyad.Trim()), VeriTabani.Parametre("@rol", rol),
                    VeriTabani.Parametre("@eposta", EpostaDuzelt(eposta))));
                b.Logla("KullaniciEkle", "Kullanıcı eklendi: " + kullaniciAdi + " (" + RolAdi(rol) + ").");
            });
            return id;
        }

        /// <summary>Ad soyad, e-posta ve rolü günceller. Müşteri ile personel rolleri birbirine çevrilemez.</summary>
        public void Guncelle(int kullaniciId, string adSoyad, string eposta, string rol)
        {
            Oturum.YetkiIste();
            TekilIslem(b =>
            {
                KullaniciBilgisi eski = Oku(b, kullaniciId);
                IlkHatayiFirlat(BilgiDenetle(adSoyad, eposta, eski.MusteriMi));
                if (rol != eski.Rol)
                {
                    if (eski.MusteriMi) throw new ArgumentException("Müşteri hesabı personel rolüne çevrilemez.", nameof(rol));
                    if (rol == MusteriRolu) throw new ArgumentException("Personel hesabı müşteriye çevrilemez.", nameof(rol));
                    if (Array.IndexOf(PersonelRolleri, rol) < 0) throw new ArgumentException("Bir personel rolü seçin.", nameof(rol));
                    if (kullaniciId == Oturum.KullaniciId) throw new ArgumentException("Kendi rolünüzü değiştiremezsiniz.", nameof(rol));
                    if (eski.Rol == YoneticiRolu && eski.Aktif && !BaskaYoneticiVar(b, kullaniciId))
                        throw new ArgumentException("Son etkin yöneticinin rolü değiştirilemez.", nameof(rol));
                }

                string yeniEposta = EpostaDuzelt(eposta);
                bool epostaDegisti = yeniEposta != EpostaDuzelt(eski.Eposta);
                b.ExecuteNonQuery(@"UPDATE Kullanicilar SET AdSoyad = @adSoyad, Eposta = @eposta, Rol = @rol,
                    EpostaDogrulandi = CASE WHEN @degisti = 1 THEN 0 ELSE EpostaDogrulandi END WHERE KullaniciId = @id",
                    VeriTabani.Parametre("@adSoyad", adSoyad.Trim()), VeriTabani.Parametre("@eposta", yeniEposta),
                    VeriTabani.Parametre("@rol", rol), VeriTabani.Parametre("@degisti", epostaDegisti), VeriTabani.Parametre("@id", kullaniciId));
                if (epostaDegisti) KodlariGecersizYap(b, kullaniciId);   // eski adrese giden kod yeni adresi doğrulamasın
                b.Logla("KullaniciGuncelle", "Kullanıcı güncellendi: " + eski.KullaniciAdi
                    + (rol != eski.Rol ? ", rol " + RolAdi(eski.Rol) + " → " + RolAdi(rol) : "") + (epostaDegisti ? ", e-posta değişti" : "") + ".");
            });
        }

        /// <summary>Hesabı kapatır ya da yeniden açar. Kişi kendini, kimse son etkin yöneticiyi kapatamaz.</summary>
        public void AktifAyarla(int kullaniciId, bool aktif)
        {
            Oturum.YetkiIste();
            if (!aktif && kullaniciId == Oturum.KullaniciId) throw new InvalidOperationException("Kendi hesabınızı kapatamazsınız.");
            vt.IslemIcinde(b =>
            {
                KullaniciBilgisi k = Oku(b, kullaniciId);
                if (k.Aktif == aktif) return;
                if (!aktif && k.Rol == YoneticiRolu && !BaskaYoneticiVar(b, kullaniciId))
                    throw new InvalidOperationException("Son etkin yönetici hesabı kapatılamaz.");
                b.ExecuteNonQuery("UPDATE Kullanicilar SET Aktif = @aktif WHERE KullaniciId = @id",
                    VeriTabani.Parametre("@aktif", aktif), VeriTabani.Parametre("@id", kullaniciId));
                b.Logla(aktif ? "HesapAcildi" : "HesapKapatildi", "Hesap " + (aktif ? "açıldı: " : "kapatıldı: ") + k.KullaniciAdi + ".");
            });
        }

        /// <summary>Kişiye yeni şifre verir, kilidi kaldırır ve bildirim bırakır. Yönetici kendi şifresini buradan değiştiremez.</summary>
        public void SifreSifirla(int kullaniciId, string yeniSifre)
        {
            Oturum.YetkiIste();
            if (kullaniciId == Oturum.KullaniciId)
                throw new InvalidOperationException("Kendi şifrenizi Hesap ayarları sayfasından değiştirin.");
            string kural = HesapIslemleri.SifreKurali(yeniSifre);
            if (kural != null) throw new ArgumentException(kural, "sifre");

            string ozet = KullaniciIslemleri.SifreOzeti(yeniSifre);
            vt.IslemIcinde(b =>
            {
                KullaniciBilgisi k = Oku(b, kullaniciId);
                b.ExecuteNonQuery("UPDATE Kullanicilar SET SifreHash = @ozet, HataliGirisSayisi = 0, KilitBitis = NULL WHERE KullaniciId = @id",
                    VeriTabani.Parametre("@ozet", ozet), VeriTabani.Parametre("@id", kullaniciId));
                b.Logla("SifreSifirlandi", "Yönetici şifreyi sıfırladı: " + k.KullaniciAdi + ".");
            });
            try
            {
                new BildirimIslemleri().Ekle(kullaniciId, "Hesap", "Şifreniz değişti",
                    "Şifrenizi yönetici yeniledi. Hesap ayarlarından kendi belirlediğiniz bir şifreyle değiştirin.",
                    "Hesap ayarları", "SifreDegisti:" + DateTime.Now.ToString("yyyyMMddHHmmss"));
            }
            catch (SqlException ex) { LogYazici.HataYaz(ex); }   // şifre değişti; bildirim yazılamasa da iş tamamdır
        }

        /// <summary>Hatalı denemeler yüzünden konan geçici kilidi kaldırır.</summary>
        public void KilidiAc(int kullaniciId)
        {
            Oturum.YetkiIste();
            vt.IslemIcinde(b =>
            {
                KullaniciBilgisi k = Oku(b, kullaniciId);
                b.ExecuteNonQuery("UPDATE Kullanicilar SET HataliGirisSayisi = 0, KilitBitis = NULL WHERE KullaniciId = @id",
                    VeriTabani.Parametre("@id", kullaniciId));
                b.Logla("KilitAcildi", "Hesap kilidi açıldı: " + k.KullaniciAdi + ".");
            });
        }

        private static void KodlariGecersizYap(IslemBaglami b, int kullaniciId)
        {
            b.ExecuteNonQuery("UPDATE DogrulamaKodlari SET Kullanildi = 1 WHERE KullaniciId = @id AND Kullanildi = 0",
                VeriTabani.Parametre("@id", kullaniciId));
        }
    }
}
