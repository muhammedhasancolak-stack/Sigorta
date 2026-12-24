// Sürüm 1.0 kayıt, doğrulama kodu, giriş ve şifre sıfırlama denemesi (E1, E2). Yalnız SigortaDB_TestA veritabanında çalışır;
// e-posta ayarlıysa da durur (hiç e-posta gönderilmez). Yalnız kendi açtığı kullanıcıları siler.
//   bash testdb.sh A && bash derle.sh A ; sonra csc /r:SigortaPoliceYonetimi.exe test_kimlik.cs  (C# 5 sözdizimi)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

class V3Kimlik
{
    static int gecti, kaldi;
    static VeriTabani vt;
    static readonly KayitIslemleri ki = new KayitIslemleri();
    static readonly DogrulamaIslemleri di = new DogrulamaIslemleri();
    static readonly KullaniciIslemleri kul = new KullaniciIslemleri();
    const string Sifre = "Deneme123", Yeni = "YeniSifre9";
    static readonly string Ek = DateTime.Now.ToString("HHmmssfff");

    static void Bak(string ad, bool kosul, string ayrinti = "")
    {
        if (kosul) gecti++; else kaldi++;
        Console.WriteLine((kosul ? "GEÇTİ  " : "KALDI  ") + ad + (ayrinti == "" ? "" : "  → " + ayrinti));
    }
    static void Hata<T>(string ad, Action isi, string parca) where T : Exception
    {
        try { isi(); Bak(ad, false, "hata bekleniyordu"); }
        catch (Exception ex) { Bak(ad, ex is T && ex.Message.IndexOf(parca, StringComparison.CurrentCultureIgnoreCase) >= 0, ex.GetType().Name + ": " + ex.Message); }
    }
    static object Tek(string sql, params object[] p) { return vt.ExecuteScalar(sql, p.Select((d, i) => VeriTabani.Parametre("@" + i, d)).ToArray()); }
    static void Sql(string sql, params object[] p) { vt.ExecuteNonQuery(sql, p.Select((d, i) => VeriTabani.Parametre("@" + i, d)).ToArray()); }

    static string Ad(string k) { return "t_" + k + Ek; }
    static string Posta(string k) { return "t_" + k + Ek + "@ornek.com"; }
    static int Kaydet(string k) { return ki.KayitOl("Test Kişi", Posta(k), Ad(k), Sifre, true, true); }
    static void BeklemeyiGec(int id) { Sql("UPDATE DogrulamaKodlari SET OlusturmaTarihi = DATEADD(SECOND, -61, OlusturmaTarihi) WHERE KullaniciId = @0", id); }
    static string Yanlis(string kod) { return kod == "111111" ? "222222" : "111111"; }

    static int Main()
    {
        vt = new VeriTabani();
        string db = Tek("SELECT DB_NAME()").ToString();
        if (db != "SigortaDB_TestA") { Console.WriteLine("DURDURULDU: test veritabanı değil (" + db + ")"); return 2; }
        if (EpostaGonderici.Ayarli) { Console.WriteLine("DURDURULDU: e-posta ayarlı, deneme test modunda çalışır."); return 2; }
        Console.WriteLine("Veritabanı: " + db);
        Action[] bolumler = { EskiKullanicilar, KayitKurallari, Kayit, EszamanliKayit, Kodlar, DogrulanmamisGiris, Sifirlama, PersonelSifirlama };
        try
        {
            foreach (Action b in bolumler)
            {
                Console.WriteLine("\n--- " + b.Method.Name);
                Oturum.Kapat();
                try { b(); } catch (Exception ex) { Bak(b.Method.Name + " yarıda kaldı", false, ex.ToString()); }
            }
        }
        finally { Temizle(); }
        Console.WriteLine("\nÖZET: " + gecti + " geçti, " + kaldi + " kaldı");
        return kaldi == 0 ? 0 : 1;
    }

    static void Temizle()
    {
        string kim = "(SELECT KullaniciId FROM Kullanicilar WHERE KullaniciAdi LIKE N't[_]%" + Ek + "')";
        foreach (string t in new[] { "Onaylar", "DogrulamaKodlari", "Bildirimler", "Loglar", "Kullanicilar" })
            Sql("DELETE FROM " + t + " WHERE KullaniciId IN " + kim);
    }

    static void EskiKullanicilar()
    {
        foreach (string ad in new[] { "acente", "uzman", "yonetici" })
        {
            Kullanici k = kul.GirisYap(ad, "1234");
            Bak(ad + " 1234 ile girer", k != null && k.KullaniciAdi == ad);
            Oturum.Kapat();
        }
        Bak("yanlış şifre null döner", kul.GirisYap("uzman", "yanlis") == null);
        Hata<ArgumentException>("boş giriş", () => kul.GirisYap("", ""), "yazın");
    }

    static void Kural(string ad, string alan, Func<int> kayit)
    {
        int once = (int)Tek("SELECT COUNT(*) FROM Kullanicilar");
        try { kayit(); Bak(ad, false, "hata bekleniyordu"); }
        catch (KayitHatasiException ex) { Bak(ad, ex.Alan == alan && (int)Tek("SELECT COUNT(*) FROM Kullanicilar") == once, ex.Alan + ": " + ex.Message); }
    }

    static void KayitKurallari()
    {
        string p = Posta("k"), a = Ad("k");
        Kural("ad soyad boş", "AdSoyad", () => ki.KayitOl(" ", p, a, Sifre, true, true));
        Kural("ad soyad 81 karakter", "AdSoyad", () => ki.KayitOl(new string('a', 81), p, a, Sifre, true, true));
        foreach (string e in new[] { "", "abc", "a@b", "a b@c.com", "a@@b.com", "a@b.com\r\nBcc: x@y.com", "a@b..com", new string('a', 95) + "@b.com" })
        {
            string ep = e;
            Kural("e-posta uygun değil (" + ep.Replace("\r\n", "|").Substring(0, Math.Min(12, ep.Length)) + ")", "Eposta", () => ki.KayitOl("Test Kişi", ep, a, Sifre, true, true));
        }
        foreach (string u in new[] { "ab", new string('a', 31), "ali@veli", "ali veli", "ali-veli" })
        {
            string ad = u;
            Kural("kullanıcı adı uygun değil (" + ad + ")", "KullaniciAdi", () => ki.KayitOl("Test Kişi", p, ad, Sifre, true, true));
        }
        Kural("kısa şifre", "Sifre", () => ki.KayitOl("Test Kişi", p, a, "abc12", true, true));
        Kural("rakamsız şifre", "Sifre", () => ki.KayitOl("Test Kişi", p, a, "abcdefgh", true, true));
        Kural("KVKK onaysız", "Kvkk", () => ki.KayitOl("Test Kişi", p, a, Sifre, false, true));
        Kural("sözleşme onaysız", "Sozlesme", () => ki.KayitOl("Test Kişi", p, a, Sifre, true, false));
        Bak("eksiklerin hepsi birlikte listelenir", KayitIslemleri.Denetle("", "", "", "", false, false).Count == 6);
    }

    static void Kayit()
    {
        int id = ki.KayitOl("  Test Kişi ", Posta("A").ToUpperInvariant(), Ad("A"), Sifre, true, true);
        Bak("rol Musteri, doğrulanmamış, e-posta küçük harf", (int)Tek(@"SELECT COUNT(*) FROM Kullanicilar WHERE KullaniciId = @0 AND Rol = N'Musteri'
            AND EpostaDogrulandi = 0 AND AdSoyad = N'Test Kişi' AND Eposta COLLATE Latin1_General_BIN = @1", id, Posta("a").ToLowerInvariant()) == 1);
        Bak("şifre özet olarak saklanır", Tek("SELECT SifreHash FROM Kullanicilar WHERE KullaniciId = @0", id).ToString().StartsWith("pbkdf2$"));
        Bak("iki onay sürümüyle yazıldı", (int)Tek("SELECT COUNT(DISTINCT Tur) FROM Onaylar WHERE KullaniciId = @0 AND MetinSurumu = @1", id, KayitIslemleri.MetinSurumu) == 2);
        Bak("log kullanıcı numarasıyla yazıldı", (int)Tek("SELECT COUNT(*) FROM Loglar WHERE KullaniciId = @0 AND Islem = N'KayitOl'", id) == 1);
        Kural("aynı kullanıcı adı", "KullaniciAdi", () => ki.KayitOl("Test Kişi", Posta("b"), Ad("A").ToUpperInvariant(), Sifre, true, true));
        Kural("aynı e-posta", "Eposta", () => ki.KayitOl("Test Kişi", Posta("a"), Ad("b"), Sifre, true, true));
    }

    static void EszamanliKayit()
    {
        for (int tur = 0; tur < 2; tur++)
        {
            bool epostaAyni = tur == 1;
            var sonuc = new System.Collections.Concurrent.ConcurrentBag<string>();
            var hazir = new System.Threading.Barrier(6);
            Task.WaitAll(Enumerable.Range(0, 6).Select(i => Task.Factory.StartNew(() =>
            {
                hazir.SignalAndWait();
                try { ki.KayitOl("Test Kişi", epostaAyni ? Posta("es") : Posta("eş".Replace("ş", "s") + "x" + i), epostaAyni ? Ad("y" + i) : Ad("es"), Sifre, true, true); sonuc.Add("OK"); }
                catch (KayitHatasiException ex) { sonuc.Add(ex.Alan); }
                catch (Exception ex) { sonuc.Add("HAM:" + ex.GetType().Name + " " + ex.Message); }
            }, TaskCreationOptions.LongRunning)).ToArray());
            string alan = epostaAyni ? "Eposta" : "KullaniciAdi";
            Bak("aynı anda 6 kayıt, aynı " + alan + ": 1 hesap, 5 anlaşılır mesaj", sonuc.Count(s => s == "OK") == 1 && sonuc.Count(s => s == alan) == 5, string.Join(", ", sonuc));
        }
    }

    static void Kodlar()
    {
        const string amac = DogrulamaIslemleri.Kayit;
        int id = Kaydet("kod");
        string k1 = di.KodUret(id, amac);
        Bak("kod 6 rakam", k1.Length == 6 && k1.All(char.IsDigit));
        Bak("kodun kendisi saklanmaz", !Tek("SELECT KodHash FROM DogrulamaKodlari WHERE KullaniciId = @0", id).ToString().Contains(k1));
        Bak("kod loglara yazılmaz", (int)Tek("SELECT COUNT(*) FROM Loglar WHERE KullaniciId = @0 AND Aciklama LIKE '%' + @1 + '%'", id, k1) == 0);
        Hata<KodBeklemeException>("60 saniye dolmadan yeni kod yok", () => di.KodUret(id, amac), "saniye sonra");
        BeklemeyiGec(id);
        string k2 = di.KodUret(id, amac);
        Bak("yeni kod eskisini geçersiz kılar", k1 == k2 || !di.Dogrula(id, amac, k1));
        Bak("kod başka amaçla kullanılamaz", !di.Dogrula(id, DogrulamaIslemleri.SifreSifirla, k2));
        Sql("UPDATE DogrulamaKodlari SET SonGecerlilik = DATEADD(SECOND, -1, GETDATE()) WHERE KullaniciId = @0 AND Kullanildi = 0", id);
        Bak("süresi dolan kod reddedilir", !di.Dogrula(id, amac, k2));
        BeklemeyiGec(id);
        string k3 = di.KodUret(id, amac);
        Bak("geçerlilik 10 dakika", Math.Abs((int)Tek("SELECT DATEDIFF(SECOND, GETDATE(), SonGecerlilik) FROM DogrulamaKodlari WHERE KullaniciId = @0 AND Kullanildi = 0", id) - 600) < 5);
        for (int i = 0; i < 5; i++) di.Dogrula(id, amac, Yanlis(k3));
        Bak("5 hatalı denemeden sonra doğru kod da reddedilir", di.KalanDeneme(id, amac) == 0 && !di.Dogrula(id, amac, k3));
        BeklemeyiGec(id);
        string k4 = di.KodUret(id, amac);
        for (int i = 0; i < 4; i++) di.Dogrula(id, amac, Yanlis(k4));
        Bak("4 hatadan sonra 1 hak kalır", di.KalanDeneme(id, amac) == 1);
        Bak("5. denemede doğru kod kabul edilir", di.Dogrula(id, amac, k4));
        Bak("e-posta doğrulandı", (bool)Tek("SELECT EpostaDogrulandi FROM Kullanicilar WHERE KullaniciId = @0", id));
        Bak("aynı kod ikinci kez kullanılamaz", !di.Dogrula(id, amac, k4));
        Hata<InvalidOperationException>("olmayan kullanıcıya kod yok", () => di.KodUret(-5, amac), "bulunamadı");
    }

    static void DogrulanmamisGiris()
    {
        int id = Kaydet("gir");
        Hata<EpostaDogrulanmadiException>("doğrulanmamış hesap şifreyle giremez", () => kul.GirisYap(Ad("gir"), Sifre), "doğrulayın");
        Bak("oturum açılmadı", Oturum.Aktif == null);
        Hata<EpostaDogrulanmadiException>("doğrulanmamış hesap QR yolundan da giremez", () => kul.OturumuBaslat(id, "GirisQr"), "doğrulayın");
        Bak("doğrulanmamış hesapta yanlış şifre null döner", kul.GirisYap(Ad("gir"), "yanlis123") == null);
        Bak("doğrulanmamış hesap Google ile giremez", kul.GoogleIleGiris(Posta("gir")) == null);
        Bak("kod doğru", di.Dogrula(id, DogrulamaIslemleri.Kayit, di.KodUret(id, DogrulamaIslemleri.Kayit)));
        Kullanici k = kul.OturumuBaslat(id, "Giris");
        Bak("doğrulanınca oturum açılır, rol müşteri", k != null && Oturum.MusteriMi);
        Oturum.Kapat();
        Bak("kullanıcı adıyla giriş", kul.GirisYap(Ad("gir"), Sifre) != null);
        Oturum.Kapat();
        k = kul.GirisYap(" " + Posta("gir").ToUpperInvariant() + " ", Sifre);
        Bak("e-posta ile giriş (büyük harf ve boşlukla)", k != null && k.KullaniciId == id);
        Oturum.Kapat();
        Sql("UPDATE Kullanicilar SET Aktif = 0 WHERE KullaniciId = @0", id);
        Hata<GirisReddedildiException>("kapalı hesap giremez", () => kul.GirisYap(Ad("gir"), Sifre), "kapalı");
    }

    static void Sifirlama()
    {
        int id = Kaydet("sif");
        Sql("UPDATE Kullanicilar SET EpostaDogrulandi = 1 WHERE KullaniciId = @0", id);
        string p = Posta("sif");
        for (int i = 0; i < 4; i++) kul.GirisYap(p, "yanlis123");
        Hata<GirisReddedildiException>("e-posta ile 5 hatalı denemede kilit", () => kul.GirisYap(p, "yanlis123"), "dakika sonra");

        Hata<ArgumentException>("biçimsiz e-posta", () => kul.SifirlamaKoduIste("abc"), "Geçerli");
        Bak("bilinmeyen e-postada kod yok, hata yok", kul.SifirlamaKoduIste(Posta("yok")) == null);
        Bak("bilinmeyen e-postada kod denetimi false", !kul.SifirlamaKoduDogru(Posta("yok"), "123456") && !kul.SifreSifirla(Posta("yok"), "123456", Yeni));
        string kod = kul.SifirlamaKoduIste(p);
        Bak("test modunda müşteriye kod döner", kod != null && kod.Length == 6);
        Bak("60 saniye dolmadan ikinci istek sessizce boş", kul.SifirlamaKoduIste(p) == null);
        Bak("yanlış kod", !kul.SifirlamaKoduDogru(p, Yanlis(kod)));
        Bak("doğru kod denetlenince tükenmez", kul.SifirlamaKoduDogru(p, kod) && kul.SifirlamaKoduDogru(p, kod));
        Hata<ArgumentException>("zayıf yeni şifre", () => kul.SifreSifirla(p, kod, "1234"), "8 karakter");
        Bak("yanlış kodla şifre değişmez", !kul.SifreSifirla(p, Yanlis(kod), Yeni));
        Bak("doğru kodla şifre değişir", kul.SifreSifirla(p, kod, Yeni));
        Bak("aynı kodla ikinci kez değişmez", !kul.SifreSifirla(p, kod, "Baska1234"));
        Bak("kilit ve sayaç sıfırlandı", (int)Tek("SELECT COUNT(*) FROM Kullanicilar WHERE KullaniciId = @0 AND HataliGirisSayisi = 0 AND KilitBitis IS NULL", id) == 1);
        Bak("sıfırlama loglandı", (int)Tek("SELECT COUNT(*) FROM Loglar WHERE KullaniciId = @0 AND Islem = N'SifreSifirlandi'", id) == 1);
        Bak("eski şifre geçmez", kul.GirisYap(p, Sifre) == null);
        Bak("yeni şifreyle girilir", kul.GirisYap(p, Yeni) != null);
        Console.WriteLine("BİLGİ   yazılan bildirim: " + Tek("SELECT COUNT(*) FROM Bildirimler WHERE KullaniciId = @0", id));
    }

    static void PersonelSifirlama()
    {
        foreach (string rol in new[] { "Acente", "HasarUzmani", "Yonetici" })
        {
            string k = "p" + rol.Substring(0, 2);
            int id = Kaydet(k);
            Sql("UPDATE Kullanicilar SET Rol = @1, EpostaDogrulandi = 1 WHERE KullaniciId = @0", id, rol);
            Bak(rol + ": test modunda kod verilmez ve üretilmez", kul.SifirlamaKoduIste(Posta(k)) == null
                && (int)Tek("SELECT COUNT(*) FROM DogrulamaKodlari WHERE KullaniciId = @0", id) == 0);
            string kod = di.KodUret(id, DogrulamaIslemleri.SifreSifirla);
            Bak(rol + ": elde kod olsa da test modunda sıfırlanmaz", !kul.SifreSifirla(Posta(k), kod, Yeni) && kul.GirisYap(Ad(k), Sifre) != null);
            Oturum.Kapat();
        }
    }
}
