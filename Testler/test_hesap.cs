// Sürüm 1.0 hesap ve kullanıcı yönetimi denemesi (E3, E6). Yalnız SigortaDB_TestB veritabanında çalışır.
//   bash testdb.sh B && bash derle.sh B ; sonra csc /r:SigortaPoliceYonetimi.exe test_hesap.cs  (C# 5 sözdizimi)
//   test_hesap.exe → kurallar ;  test_hesap.exe resim KLASÖR → pencereleri göstermeden resme çizer
using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Forms;
using SigortaPoliceYonetimi.Models;

class V3Hesap
{
    static int gecti, kaldi;
    static VeriTabani vt;
    static HesapIslemleri hi;
    static KullaniciYonetimi ky;
    static KullaniciIslemleri ki;
    const string S1 = "Deneme123", S2 = "Yenisi456";

    static void Bak(string ad, bool kosul, string ayrinti = "")
    {
        if (kosul) gecti++; else kaldi++;
        Console.WriteLine((kosul ? "GEÇTİ  " : "KALDI  ") + ad + (ayrinti == "" ? "" : "  → " + ayrinti));
    }
    static void Hata<T>(string ad, Action isi, string parca) where T : Exception
    {
        try { isi(); Bak(ad, false, "hata bekleniyordu"); }
        catch (Exception ex)
        {
            string m = ex.Message.Split('\r', '\n')[0];
            Bak(ad, ex is T && m.IndexOf(parca, StringComparison.CurrentCultureIgnoreCase) >= 0, ex.GetType().Name + ": " + m);
        }
    }
    static object Tek(string sql) { return vt.ExecuteScalar(sql); }
    static int Sql(string sql) { return vt.ExecuteNonQuery(sql); }
    static int LogSay(string islem) { return (int)Tek("SELECT COUNT(*) FROM Loglar WHERE Islem = N'" + islem + "'"); }
    static string Durum(int id) { return (string)ky.Listele("", "").Select("KullaniciId = " + id)[0]["Durum"]; }

    [STAThread]
    static int Main(string[] a)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        vt = new VeriTabani();
        string db = Tek("SELECT DB_NAME()").ToString();
        if (db != "SigortaDB_TestB") { Console.WriteLine("DURDURULDU: test veritabanı değil (" + db + ")"); return 2; }
        hi = new HesapIslemleri(); ky = new KullaniciYonetimi(); ki = new KullaniciIslemleri();
        Tarife.Yukleyici = () => new TarifeIslemleri().Hepsi(); TcIslemleri.Hazirla();
        Kullanici yon = new Kullanici(3, "yonetici", "Test Yönetici", "Yonetici");
        if (a.Length == 2 && a[0] == "resim") { Resim(a[1], yon); return 0; }

        Sql("UPDATE Kullanicilar SET Eposta = N'yonetici@ornek.com', AdSoyad = N'Test Yönetici' WHERE KullaniciId = 3");
        Console.WriteLine("--- Ekle");
        Oturum.Ac(yon);
        int u1 = ky.Ekle("ayse.k", "Ayşe Kaya", " AYSE@Ornek.com ", "Acente", S1);
        Bak("E-posta küçük harfle ve doğrulanmamış yazılır", (string)Tek("SELECT Eposta FROM Kullanicilar WHERE EpostaDogrulandi = 0 AND KullaniciId = " + u1) == "ayse@ornek.com");
        int u2 = ky.Ekle("bora", "Bora Demir", "", "HasarUzmani", S1);
        int u3 = ky.Ekle("cem", "Cem Ak", null, "Acente", S1);
        Bak("E-postasız iki personel eklenebilir", u3 > u2 && Tek("SELECT Eposta FROM Kullanicilar WHERE KullaniciId = " + u2) == DBNull.Value);
        Hata<ArgumentException>("Kullanıcı adında @ olmaz", () => ky.Ekle("a@b", "Ad Soyad", "", "Acente", S1), "@");
        Hata<ArgumentException>("Kısa kullanıcı adı", () => ky.Ekle("ab", "Ad Soyad", "", "Acente", S1), "3–30");
        Hata<ArgumentException>("31 karakterlik kullanıcı adı", () => ky.Ekle(new string('a', 31), "Ad Soyad", "", "Acente", S1), "3–30");
        Hata<ArgumentException>("Müşteri rolü eklenemez", () => ky.Ekle("musteri1", "Ad Soyad", "", "Musteri", S1), "personel");
        Hata<ArgumentException>("Zayıf şifre", () => ky.Ekle("dilek", "Ad Soyad", "", "Acente", "12345678"), "harf");
        Hata<ArgumentException>("Aynı kullanıcı adı", () => ky.Ekle("BORA", "Ad Soyad", "", "Acente", S1), "alınmış");
        Hata<ArgumentException>("Aynı e-posta", () => ky.Ekle("dilek", "Ad Soyad", "ayse@ORNEK.com", "Acente", S1), "e-posta");
        Bak("Ekleme loglandı", LogSay("KullaniciEkle") == 3);

        Console.WriteLine("--- Güncelle");
        int m = new KayitIslemleri().KayitOl("Mert Can", "mert@ornek.com", "mertcan", S1, true, true);
        ky.Guncelle(u1, "Ayşe Kaya Er", "ayse2@ornek.com", "HasarUzmani");
        KullaniciBilgisi b1 = ky.Getir(u1);
        Bak("Ad, e-posta, rol değişti", b1.AdSoyad == "Ayşe Kaya Er" && b1.Eposta == "ayse2@ornek.com" && b1.Rol == "HasarUzmani");
        Hata<ArgumentException>("Kendi rolü değişmez", () => ky.Guncelle(3, "Test Yönetici", "yonetici@ornek.com", "Acente"), "kendi");
        ky.Guncelle(3, "Test Yönetici", "yonetici@ornek.com", "Yonetici");
        Bak("E-posta aynıysa doğrulama korunur", (bool)Tek("SELECT EpostaDogrulandi FROM Kullanicilar WHERE KullaniciId = 3"));
        Hata<ArgumentException>("Müşteri personel olamaz", () => ky.Guncelle(m, "Mert Can", "mert@ornek.com", "Acente"), "müşteri");
        Hata<ArgumentException>("Personel müşteri olamaz", () => ky.Guncelle(u2, "Bora Demir", "", "Musteri"), "müşteri");
        Hata<ArgumentException>("Müşteride e-posta zorunlu", () => ky.Guncelle(m, "Mert Can", "", "Musteri"), "zorunlu");
        Hata<ArgumentException>("Başkasının e-postası", () => ky.Guncelle(u2, "Bora Demir", "mert@ornek.com", "HasarUzmani"), "kayıtlı");

        Console.WriteLine("--- Kapat, kilit, son yönetici");
        Hata<InvalidOperationException>("Kendini kapatamaz", () => ky.AktifAyarla(3, false), "kendi");
        ky.AktifAyarla(u3, false);
        Bak("Kapalı durumu", Durum(u3) == "Kapalı");
        Hata<GirisReddedildiException>("Kapalı hesap giremez", () => ki.GirisYap("cem", S1), "kapalı");
        ky.AktifAyarla(u3, true);
        Bak("Yeniden açılan hesap girer", ki.GirisYap("cem", S1) != null);
        Oturum.Ac(yon);
        int y2 = ky.Ekle("yonetici2", "İkinci Yönetici", "", "Yonetici", S1);
        Oturum.Ac(new Kullanici(y2, "yonetici2", "İkinci Yönetici", "Yonetici"));
        ky.AktifAyarla(3, false);
        Oturum.Ac(yon);   // hesabı kapatılmış ama penceresi açık kalmış yönetici
        Hata<InvalidOperationException>("Son etkin yönetici kapatılamaz", () => ky.AktifAyarla(y2, false), "son etkin");
        Hata<ArgumentException>("Son etkin yöneticinin rolü değişmez", () => ky.Guncelle(y2, "İkinci Yönetici", "", "Acente"), "son etkin");
        Oturum.Ac(new Kullanici(y2, "yonetici2", "İkinci Yönetici", "Yonetici"));
        Hata<InvalidOperationException>("Son yönetici silme isteyemez", () => hi.SilmeIste(y2), "tek yönetici");
        ky.AktifAyarla(3, true);
        hi.SilmeIste(y2);
        Bak("İkinci yönetici silme isteyebilir", Durum(y2) == "Silme isteği");
        Oturum.Ac(yon);
        Hata<InvalidOperationException>("Kalan yönetici artık isteyemez", () => hi.SilmeIste(3), "tek yönetici");

        Console.WriteLine("--- Şifre değiştir");
        Oturum.Ac(new Kullanici(u2, "bora", "Bora Demir", "HasarUzmani"));
        Hata<UnauthorizedAccessException>("Başkasının şifresi değişmez", () => hi.SifreDegistir(u3, S1, S2), "kendi");
        Hata<UnauthorizedAccessException>("Başkasının geçmişi görülmez", () => hi.GirisGecmisi(u3, 10), "kendi");
        Hata<UnauthorizedAccessException>("Başkası için silme istenmez", () => hi.SilmeIste(u3), "kendi");
        Hata<ArgumentException>("Aynı şifre olmaz", () => hi.SifreDegistir(u2, S1, S1), "aynı");
        Hata<ArgumentException>("Kısa şifre olmaz", () => hi.SifreDegistir(u2, S1, "a1"), "8 karakter");
        hi.SifreDegistir(u2, S1, S2);
        Bak("Yeni şifreyle girilir, eskisiyle girilmez", ki.GirisYap("bora", S1) == null && ki.GirisYap("bora", S2) != null);
        Bak("Log ve bildirim yazıldı", LogSay("SifreDegisti") == 1 && (int)Tek("SELECT COUNT(*) FROM Bildirimler WHERE Anahtar LIKE 'SifreDegisti:%' AND KullaniciId = " + u2) == 1);
        for (int i = 1; i <= 4; i++) { try { hi.SifreDegistir(u2, "yanlis" + i, S1); } catch (ArgumentException) { } }
        Bak("4 hatalı deneme sayıldı", (int)Tek("SELECT HataliGirisSayisi FROM Kullanicilar WHERE KullaniciId = " + u2) == 4);
        Hata<InvalidOperationException>("5. hatalı deneme kilitler", () => hi.SifreDegistir(u2, "yanlis5", S1), "çok fazla");
        Hata<InvalidOperationException>("Kilitliyken doğru şifre de kabul edilmez", () => hi.SifreDegistir(u2, S2, S1), "çok fazla");
        DataTable g = hi.GirisGecmisi(u2, 50);
        Bak("Geçmiş sütunları", string.Join(",", g.Columns.Cast<DataColumn>().Select(c => c.ColumnName)) == "Tarih,Yöntem,Sonuç");
        Bak("Geçmişte kilit en üstte, giriş ve yanlış şifre var", ((string)g.Rows[0]["Sonuç"]).Contains("kilitlendi")
            && g.Select("[Sonuç] = 'Başarılı'").Length == 1 && g.Select("[Sonuç] = 'Şifre yanlış'").Length == 1, g.Rows.Count + " satır");
        Bak("Adet sınırı", hi.GirisGecmisi(u2, 2).Rows.Count == 2);

        Console.WriteLine("--- Kilidi aç, şifre sıfırla");
        Oturum.Ac(yon);
        Bak("Kilitli durumu", Durum(u2) == "Kilitli");
        ky.KilidiAc(u2);
        Bak("Kilit açılınca girilir", Durum(u2) == "Etkin" && ki.GirisYap("bora", S2) != null);
        Oturum.Ac(yon);
        Hata<InvalidOperationException>("Kendi şifresini sıfırlayamaz", () => ky.SifreSifirla(3, S2), "Hesap ayarları");
        Hata<ArgumentException>("Sıfırlamada zayıf şifre", () => ky.SifreSifirla(u2, "kisa1"), "8 karakter");
        ky.SifreSifirla(u2, S1);
        Bak("Sıfırlanan şifreyle girilir", ki.GirisYap("bora", S1) != null);
        Oturum.Ac(yon);
        Bak("Kapat/aç/kilit/sıfırla loglandı", LogSay("HesapKapatildi") == 2 && LogSay("HesapAcildi") == 2 && LogSay("KilitAcildi") == 1 && LogSay("SifreSifirlandi") == 1);

        Console.WriteLine("--- Silme isteği");
        int once = (int)Tek("SELECT COUNT(*) FROM Kullanicilar");
        Oturum.Ac(new Kullanici(u2, "bora", "Bora Demir", "HasarUzmani"));
        hi.SilmeIste(u2);
        Bak("Yalnız tarih yazılır, kullanıcı silinmez", Tek("SELECT SilmeIstegiTarihi FROM Kullanicilar WHERE KullaniciId = " + u2) != DBNull.Value
            && (int)Tek("SELECT COUNT(*) FROM Kullanicilar") == once);
        ki.GirisYap("bora", S1);
        Bak("Giriş isteği iptal eder", Tek("SELECT SilmeIstegiTarihi FROM Kullanicilar WHERE KullaniciId = " + u2) == DBNull.Value);

        Console.WriteLine("--- Liste ve yetki");
        Oturum.Ac(yon);
        Bak("Rol süzgeci", ky.Listele("", "Musteri").Rows.Count == 1 && (string)ky.Listele("", "Musteri").Rows[0]["Rol"] == "Müşteri");
        Bak("Arama", ky.Listele("mert@", "").Rows.Count == 1 && ky.Listele("%", "").Rows.Count == 0);
        Bak("Listede şifre özeti yok", !ky.Listele("", "").Columns.Contains("SifreHash"));
        foreach (Kullanici k in new[] { new Kullanici(1, "acente", "A", "Acente"), new Kullanici(m, "mertcan", "M", "Musteri") })
        {
            Oturum.Ac(k);
            Hata<UnauthorizedAccessException>(k.RolAdi + " listeleyemez", () => ky.Listele("", ""), "yetkiniz yok");
            Hata<UnauthorizedAccessException>(k.RolAdi + " okuyamaz", () => ky.Getir(3), "yetkiniz yok");
            Hata<UnauthorizedAccessException>(k.RolAdi + " ekleyemez", () => ky.Ekle("xyz", "Ad Soyad", "", "Acente", S1), "yetkiniz yok");
            Hata<UnauthorizedAccessException>(k.RolAdi + " güncelleyemez", () => ky.Guncelle(k.KullaniciId, "Ad Soyad", "", "Yonetici"), "yetkiniz yok");
            Hata<UnauthorizedAccessException>(k.RolAdi + " kapatamaz", () => ky.AktifAyarla(u3, false), "yetkiniz yok");
            Hata<UnauthorizedAccessException>(k.RolAdi + " sıfırlayamaz", () => ky.SifreSifirla(u3, S2), "yetkiniz yok");
            Hata<UnauthorizedAccessException>(k.RolAdi + " kilit açamaz", () => ky.KilidiAc(u3), "yetkiniz yok");
        }
        Console.WriteLine("\nÖZET: " + gecti + " geçti, " + kaldi + " kaldı");
        return kaldi == 0 ? 0 : 1;
    }

    // ---------------- Resim (kural denemesinden sonra, onun verileriyle) ----------------

    static void GorunurSay(Control c) { IntPtr h = c.Handle; typeof(Control).GetMethod("SetState", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(c, new object[] { 2, true }); }
    static void Gorunur(Control c) { foreach (Control k in c.Controls) { IntPtr h = k.Handle; Gorunur(k); } }
    static void Cagir(object o, string ad) { o.GetType().GetMethod(ad, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(o, null); }
    static void Ciz(Control c, string dosya)
    {
        GorunurSay(c); Gorunur(c); c.PerformLayout();
        using (Bitmap b = new Bitmap(c.Width, c.Height)) { c.DrawToBitmap(b, new Rectangle(Point.Empty, c.Size)); b.Save(dosya); }
    }
    static void Panel(string dosya)
    {
        HesapAyarlariPaneli p = new HesapAyarlariPaneli { Dock = DockStyle.None, Size = new Size(1100, 860) };
        GorunurSay(p); Gorunur(p); Cagir(p, "DurumlariYenile"); Cagir(p, "Yerlestir");
        Ciz(p, dosya);
    }

    static void Resim(string klasor, Kullanici yon)
    {
        Directory.CreateDirectory(klasor);
        Application.EnableVisualStyles();
        Oturum.Ac(yon);
        Sql("UPDATE Kullanicilar SET KilitBitis = DATEADD(MINUTE, 10, GETDATE()) WHERE KullaniciAdi = N'ayse.k'; UPDATE Kullanicilar SET Aktif = 0 WHERE KullaniciAdi = N'cem'");
        KullaniciListeForm f = new KullaniciListeForm();
        f.FormBorderStyle = FormBorderStyle.None;
        f.ClientSize = new Size(1080, 600);   // 1366 pencerede menüden kalan alan
        GorunurSay(f); f.CreateControl(); Gorunur(f);
        typeof(KullaniciListeForm).GetField("yuklendi", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(f, true);
        Cagir(f, "Listele");
        DataGridView g = (DataGridView)f.Controls.Find("dgvKullanicilar", true)[0];
        Console.WriteLine("satır=" + g.Rows.Count + " sütun toplamı=" + g.Columns.GetColumnsWidth(DataGridViewElementStates.Visible) + " tablo=" + g.ClientSize.Width);
        Ciz(f, Path.Combine(klasor, "liste.png"));
        Ciz(new KullaniciDetayForm(), Path.Combine(klasor, "yeni.png"));
        Ciz(new KullaniciDetayForm(3), Path.Combine(klasor, "duzenle.png"));
        Panel(Path.Combine(klasor, "panel_yonetici.png"));
        Ciz(new SifreDegistirForm(), Path.Combine(klasor, "sifre.png"));
        HesapSilForm s = new HesapSilForm();
        Ciz(s, Path.Combine(klasor, "sil.png"));
        int bora = (int)Tek("SELECT KullaniciId FROM Kullanicilar WHERE KullaniciAdi = N'bora'"), mert = (int)Tek("SELECT KullaniciId FROM Kullanicilar WHERE KullaniciAdi = N'mertcan'");
        Oturum.Ac(new Kullanici(bora, "bora", "Bora Demir", "HasarUzmani"));
        GirisGecmisiForm gg = new GirisGecmisiForm();
        GorunurSay(gg); gg.CreateControl(); Gorunur(gg); Cagir(gg, "Yukle");
        Ciz(gg, Path.Combine(klasor, "gecmis.png"));
        Oturum.Ac(new Kullanici(mert, "mertcan", "Mert Can", "Musteri"));
        Panel(Path.Combine(klasor, "panel_musteri.png"));
    }
}
