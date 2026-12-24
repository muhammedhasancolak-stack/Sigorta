// Sürüm 1.0 bildirim denemesi (E5). Yalnız SigortaDB_TestD veritabanında çalışır.
//   bash testdb.sh D && bash derle.sh D ; sonra csc /r:SigortaPoliceYonetimi.exe test_bildirim.cs  (C# 5 sözdizimi)
//   test_bildirim.exe              → kurallar
//   test_bildirim.exe resim KLASÖR → panel ve pencereyi göstermeden resme çizer (kurallardan sonra çalıştırın)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Forms;
using SigortaPoliceYonetimi.Models;

class V3Bildirim
{
    static int gecti, kaldi;
    static VeriTabani vt;
    static BildirimIslemleri bi;
    static readonly Kullanici acente = new Kullanici(1, "acente", "Test Acente", "Acente");
    static readonly Kullanici uzman = new Kullanici(2, "uzman", "Test Uzman", "HasarUzmani");
    static readonly Kullanici yonetici = new Kullanici(3, "yonetici", "Test Yönetici", "Yonetici");

    static void Bak(string ad, bool kosul, string ayrinti = "")
    {
        if (kosul) gecti++; else kaldi++;
        Console.WriteLine((kosul ? "GEÇTİ  " : "KALDI  ") + ad + (ayrinti == "" ? "" : "  → " + ayrinti));
    }
    static void Yasak(string ad, Action isi)
    {
        try { isi(); Bak(ad, false, "engellenmedi"); }
        catch (UnauthorizedAccessException) { Bak(ad, true); }
    }
    static object Tek(string sql) { return vt.ExecuteScalar(sql); }
    static int Sayi(string sql) { return Convert.ToInt32(Tek(sql)); }
    static void Sql(string sql) { vt.ExecuteNonQuery(sql); }
    static List<Bildirim> Uret(Kullanici k)
    {
        Oturum.Ac(k); bi.Uret(k);
        return bi.Tumu(k.KullaniciId, "Tümü");
    }
    static string Yaz(IEnumerable<Bildirim> l) { return string.Join(" || ", l.Select(b => b.Baslik + " / " + b.Metin + " / " + b.HedefSayfa)); }

    [STAThread]
    static int Main(string[] a)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        vt = new VeriTabani();
        string db = Tek("SELECT DB_NAME()").ToString();
        if (db != "SigortaDB_TestD") { Console.WriteLine("DURDURULDU: test veritabanı değil (" + db + ")"); return 2; }
        bi = new BildirimIslemleri();
        if (a.Length == 2 && a[0] == "resim") { Resim(a[1]); return 0; }

        // Hazırlık: bilinen durum
        Sql("DELETE FROM Bildirimler; DELETE FROM TaksitPlani; DELETE FROM Kullanicilar WHERE KullaniciAdi IN (N'bldmusteri', N'bldbaska')");
        Sql("UPDATE Policeler SET Durum = N'Aktif', KullaniciId = 1, BitisTarihi = DATEADD(DAY, 200, CAST(GETDATE() AS DATE)) WHERE PoliceId IN (1,2,3,4)");
        Sql("UPDATE Policeler SET KullaniciId = 3 WHERE PoliceId = 11");
        Sql("UPDATE Policeler SET BitisTarihi = DATEADD(DAY, 25, CAST(GETDATE() AS DATE)) WHERE PoliceId = 1");
        Sql("UPDATE Policeler SET BitisTarihi = DATEADD(DAY, 5, CAST(GETDATE() AS DATE)) WHERE PoliceId = 2");
        Sql("UPDATE Policeler SET BitisTarihi = CAST(GETDATE() AS DATE) WHERE PoliceId = 3");
        Sql("UPDATE Policeler SET BitisTarihi = DATEADD(DAY, 3, CAST(GETDATE() AS DATE)), Durum = N'Iptal' WHERE PoliceId = 4");
        Sql("UPDATE Hasarlar SET BildirimTarihi = DATEADD(DAY, -3, GETDATE()), Durum = N'Beklemede', OnaylananTutar = NULL, BildirimKaynagi = N'Telefon', TalepTutari = 25000 WHERE HasarId = 5");
        Sql("UPDATE Hasarlar SET BildirimTarihi = DATEADD(DAY, -40, GETDATE()), Durum = N'Beklemede' WHERE HasarId = 2");
        Sql("UPDATE Hasarlar SET BildirimTarihi = DATEADD(DAY, -10, GETDATE()) WHERE HasarId = 4");
        Sql("DELETE FROM Loglar WHERE Islem = N'HasarKarar' AND Aciklama LIKE N'Hasar #1 %'");
        Sql("INSERT INTO Loglar (Tarih, KullaniciId, Islem, Aciklama) VALUES (DATEADD(DAY, -2, GETDATE()), 2, N'HasarKarar', N'Hasar #1 Onaylandı, tutar 42.000,00 TL')");
        Sql("DELETE FROM Odemeler WHERE PoliceId IN (1, 4) ");
        Sql("INSERT INTO TaksitPlani (PoliceId, TaksitNo, VadeTarihi, Tutar) SELECT 1, 1, DATEADD(DAY, -6, CAST(GETDATE() AS DATE)), 100 UNION ALL SELECT 1, 2, DATEADD(DAY, -4, CAST(GETDATE() AS DATE)), 1500.5 UNION ALL SELECT 1, 3, CAST(GETDATE() AS DATE), 100 UNION ALL SELECT 1, 4, DATEADD(DAY, -45, CAST(GETDATE() AS DATE)), 100 UNION ALL SELECT 4, 1, DATEADD(DAY, -4, CAST(GETDATE() AS DATE)), 100");
        Sql("INSERT INTO Odemeler (PoliceId, Tutar, OdemeTarihi, TaksitNo, OdemeTuru) VALUES (1, 100, CAST(GETDATE() AS DATE), 1, N'Nakit')");
        Sql("INSERT INTO Kullanicilar (KullaniciAdi, SifreHash, AdSoyad, Rol, MusteriId) VALUES (N'bldmusteri', 'x', N'Test Müşteri', N'Musteri', 1), (N'bldbaska', 'x', N'Test Bağsız', N'Musteri', NULL)");
        Kullanici musteri = new Kullanici(Sayi("SELECT KullaniciId FROM Kullanicilar WHERE KullaniciAdi = N'bldmusteri'"), "bldmusteri", "Test Müşteri", "Musteri", 1);
        Kullanici bagsiz = new Kullanici(Sayi("SELECT KullaniciId FROM Kullanicilar WHERE KullaniciAdi = N'bldbaska'"), "bldbaska", "Test Bağsız", "Musteri");

        Console.WriteLine("--- Üretme");
        List<Bildirim> u = Uret(uzman);
        Bak("Hasar uzmanı yalnız yeni bekleyen hasarı alır", u.Count == 1 && u[0].Tur == "YeniHasar" && u[0].HedefSayfa == "Hasarlar", Yaz(u));
        string ad = Tek("SELECT m.Ad + N' ' + m.Soyad FROM Musteriler m WHERE MusteriId = 1").ToString();
        Bak("Hasar metni maketteki gibi", u.Count == 1 && u[0].Metin == "KSK-2026-0001 · " + ad + " · telefondan, talep 25.000,00 TL");
        Bak("Tarih, hasarın bildirildiği zaman", u.Count == 1 && Math.Abs((DateTime.Now.AddDays(-3) - u[0].Tarih).TotalMinutes) < 5);
        List<Bildirim> y = Uret(yonetici);
        Bak("Yönetici yeni hasarı da alır", y.Any(b => b.Tur == "YeniHasar"), Yaz(y));

        List<Bildirim> ac = Uret(acente);
        Bak("Acente yeni hasar bildirimi almaz", ac.All(b => b.Tur != "YeniHasar"), Yaz(ac));
        Bak("Karar: log tarihine göre eski hasar da gelir", ac.Any(b => b.Baslik == "Hasar onaylandı" && b.Metin.EndsWith("42.000,00 TL")));
        Bak("Karar: ret gelir", ac.Any(b => b.Baslik == "Hasar reddedildi"));
        Bak("Karar: 30 günden eskisi gelmez", !ac.Any(b => b.Metin.Contains("12.500")));
        Bak("Karar: başkasının poliçesi gelmez", !ac.Any(b => b.Metin.Contains("TRF-2026-0002")));
        Bak("Bitiş: 25 gün", ac.Any(b => b.Baslik == "Poliçe bitişine 25 gün kaldı" && b.HedefSayfa == "Poliçeler"));
        Bak("Bitiş: 5 gün", ac.Any(b => b.Baslik == "Poliçe bitişine 5 gün kaldı"));
        Bak("Bitiş: bugün", ac.Any(b => b.Baslik == "Poliçe bugün bitiyor"));
        Bak("Bitiş: iptal poliçe gelmez", !ac.Any(b => b.Tur == "PoliceBitis" && b.Metin.Contains("KSK-2026-0002")));
        List<Bildirim> od = ac.Where(b => b.Tur == "Odeme").ToList();
        Bak("Taksit: yalnız geciken ve ödenmemiş (ödenen, bugünkü, eski, iptal gelmez)", od.Count == 1 && od[0].Metin.Contains("1.500,50 TL, 2. taksit"), Yaz(od));

        List<Bildirim> mu = Uret(musteri);
        Bak("Müşteri yalnız kendi poliçelerini alır", mu.Count > 0 && mu.All(b => b.Metin.StartsWith("KSK-2026-0001") || b.Metin.StartsWith("TRF-2026-0001")), Yaz(mu));
        Bak("Müşteride sayfa adları", mu.All(b => b.HedefSayfa == "Poliçelerim" || b.HedefSayfa == "Hasarlarım" || b.HedefSayfa == "Ödemelerim"));
        Bak("Bağlanmamış müşteri hesabı bir şey almaz", Uret(bagsiz).Count == 0);

        Console.WriteLine("--- Tekrar ve eşik");
        Bak("İkinci üretim yeni satır yazmaz", Uret(acente).Count == ac.Count);
        Sql("UPDATE Policeler SET BitisTarihi = DATEADD(DAY, 7, CAST(GETDATE() AS DATE)) WHERE PoliceId = 1");
        Bak("7 gün eşiğinde yeniden bildirilir", Uret(acente).Count == ac.Count + 1);
        Oturum.Ac(uzman);
        int once = Sayi("SELECT COUNT(*) FROM Bildirimler");
        Exception hata = null;
        try { Parallel.For(0, 60, i => new BildirimIslemleri().Ekle(2, "Hesap", "Deneme", "Eşzamanlı", null, "Yaris:" + i / 20)); }
        catch (Exception ex) { hata = ex; }
        Bak("Eşzamanlı aynı anahtar: hata yok, tek satır", hata == null && Sayi("SELECT COUNT(*) FROM Bildirimler") == once + 3, hata == null ? "" : hata.ToString());
        bi.Ekle(2, "Hesap", "Uzun", new string('x', 500), "Hesap ayarları", "Uzun:1");
        Bak("Uzun metin kısaltılır", Sayi("SELECT LEN(Metin) FROM Bildirimler WHERE Anahtar = N'Uzun:1'") == 300);

        Console.WriteLine("--- Okuma ve yetki");
        Bak("Okunmamış sayısı", bi.OkunmamisSayisi(2) == 5, bi.OkunmamisSayisi(2).ToString());
        Bak("Son 3 bildirim", bi.SonBildirimler(2, 3).Count == 3);
        int baskasi = Sayi("SELECT TOP 1 BildirimId FROM Bildirimler WHERE KullaniciId = 1");
        bi.OkunduYap(2, baskasi);
        Bak("Başkasının bildirimi işaretlenemez", Sayi("SELECT CAST(Okundu AS INT) FROM Bildirimler WHERE BildirimId = " + baskasi) == 0);
        bi.OkunduYap(2, bi.Tumu(2, "Hasarlar")[0].BildirimId);
        Bak("Okundu yapılınca sayı düşer", bi.OkunmamisSayisi(2) == 4 && bi.Tumu(2, "Okunmamış").Count == 4);
        bi.TumunuOkunduYap(2);
        Bak("Tümünü okundu say yalnız kendisini etkiler", bi.OkunmamisSayisi(2) == 0 && Sayi("SELECT COUNT(*) FROM Bildirimler WHERE KullaniciId = 1 AND Okundu = 0") > 0);
        Oturum.Ac(yonetici);
        Yasak("Yönetici başkasınınkini okuyamaz", () => bi.Tumu(1, "Tümü"));
        Yasak("Yönetici başkasınınkini işaretleyemez", () => bi.OkunduYap(1, baskasi));
        Yasak("Başkasının sayısı görülmez", () => bi.OkunmamisSayisi(1));
        Yasak("Başkasının son bildirimleri görülmez", () => bi.SonBildirimler(1, 5));
        Yasak("Başkası adına tümü okundu olmaz", () => bi.TumunuOkunduYap(1));
        Yasak("Başkası adına üretilmez", () => bi.Uret(acente));
        Oturum.Kapat();
        Yasak("Oturum yokken okunmaz", () => bi.Tumu(1, "Tümü"));
        Oturum.Ac(acente);
        Bak("Sekmeler ayrılır", bi.Tumu(1, "Hasarlar").All(b => b.Tur == "HasarKarar") && bi.Tumu(1, "Poliçeler").Count == 4 && bi.Tumu(1, "Ödemeler").Count == 1);

        Console.WriteLine("--- Göreli zaman");
        DateTime s = new DateTime(2026, 12, 18, 14, 0, 0);
        Bak("Zaman yazıları", string.Join("|", new[] { s, s.AddMinutes(-5), s.AddHours(-5), s.AddDays(-1), new DateTime(2026, 12, 10), new DateTime(2025, 12, 10) }
            .Select(t => Bildirim.GoreliZaman(t, s))) == "Az önce|5 dk önce|Bugün 09:00|Dün 14:00|10 Aralık|10 Aralık 2025");

        Console.WriteLine("--- Prim değişince Ödemeler ile aynı");
        Tarife.Yukleyici = () => new TarifeIslemleri().Hepsi(); TcIslemleri.Hazirla();
        Sql("DELETE FROM TaksitPlani; DELETE FROM Bildirimler WHERE Tur = N'Odeme'; DELETE FROM Odemeler WHERE PoliceId = 1; UPDATE Policeler SET PrimTutari = 4000 WHERE PoliceId = 1");
        Sql("INSERT INTO TaksitPlani (PoliceId, TaksitNo, VadeTarihi, Tutar) SELECT 1, n, DATEADD(DAY, n - 10, CAST(GETDATE() AS DATE)), 1000 FROM (VALUES (1),(2),(3),(4)) x(n)");
        Func<Kullanici, List<Bildirim>> odemeler = k => Uret(k).Where(b => b.Tur == "Odeme").ToList();
        Func<string> sayfa = () => { Oturum.Ac(acente); return string.Join(",", new OdemeIslemleri().Taksitler(1).Where(o => o.Durum == "Gecikmiş").Select(o => o.Tutar + ", " + o.TaksitNo + ".").OrderBy(x => x)); };
        Func<List<Bildirim>, string> bil = x => string.Join(",", x.Select(b => b.Metin.Split('·').Last().Trim()).Select(m => m.Substring(0, m.IndexOf(" taksit"))).OrderBy(m => m));
        Bak("Önce 4 geciken taksit", odemeler(acente).Count == 4 && odemeler(musteri).Count == 4 && bil(odemeler(acente)) == sayfa(), sayfa());
        Sql("UPDATE Bildirimler SET Okundu = 1 WHERE KullaniciId = 1 AND Metin LIKE N'%4. taksit%'");
        Sql("UPDATE Policeler SET PrimTutari = 1500 WHERE PoliceId = 1");
        string mb = bil(odemeler(musteri));
        Bak("Prim düşünce bildirim Ödemeler ile aynı (tutar düzelir, fazlası silinir)", mb == sayfa() && mb == "1.000,00 TL, 1.,500,00 TL, 2.", mb + " / " + sayfa());
        Bak("Okunmuş bildirim geçmişte kalır", odemeler(acente).Count == 3);
        Sql("DELETE FROM Bildirimler WHERE Tur = N'Odeme'");
        Bak("Yeni kullanıcı da yalnız gerçek borcu görür", bil(odemeler(acente)) == sayfa());
        Sql("INSERT INTO Odemeler (PoliceId, Tutar, OdemeTarihi, TaksitNo, OdemeTuru) VALUES (1, 1000, CAST(GETDATE() AS DATE), 1, N'Nakit')");
        Bak("Ödenen taksitin okunmamış bildirimi kalkar", odemeler(acente).Count == 1);
        Sql("UPDATE Policeler SET Durum = N'Iptal' WHERE PoliceId = 1");
        Bak("Poliçe iptal olunca gecikme bildirimi kalkar", odemeler(acente).Count == 0 && odemeler(musteri).Count == 0);

        Console.WriteLine("ÖZET: " + gecti + " geçti, " + kaldi + " kaldı");
        return kaldi == 0 ? 0 : 1;
    }

    static void GorunurSay(Control c) { IntPtr h = c.Handle; typeof(Control).GetMethod("SetState", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(c, new object[] { 2, true }); }
    static void Gorunur(Control c) { foreach (Control k in c.Controls) { IntPtr h = k.Handle; Gorunur(k); } }
    static void Ciz(Control c, string dosya)
    {
        GorunurSay(c); Gorunur(c); c.PerformLayout();
        using (Bitmap b = new Bitmap(c.Width, c.Height)) { c.DrawToBitmap(b, new Rectangle(Point.Empty, c.Size)); b.Save(dosya); }
    }

    static void Bekle(Func<bool> oldu) { DateTime son = DateTime.Now.AddSeconds(2); while (DateTime.Now < son && !oldu()) { Application.DoEvents(); System.Threading.Thread.Sleep(20); } }

    static void Resim(string klasor)
    {
        Directory.CreateDirectory(klasor);
        Application.EnableVisualStyles();
        Oturum.Ac(acente);
        Sql("UPDATE Bildirimler SET Okundu = 1 WHERE KullaniciId = 1 AND Tur = N'HasarKarar'");
        bi.Ekle(1, "Hesap", "Şifreniz değişti", "Şifreniz \"Şifremi unuttum\" ile yenilendi. Bu işlemi siz yapmadıysanız hemen yöneticinize başvurun.", "Hesap ayarları", "Resim:1");
        foreach (bool koyu in new[] { false, true })
        {
            typeof(Tema).GetProperty("Koyu").SetValue(null, koyu, null);
            string ek = koyu ? "_koyu.png" : ".png";
            BildirimPaneli p = new BildirimPaneli();
            p.Goster(bi.SonBildirimler(1, 5), bi.OkunmamisSayisi(1));
            Ciz(p, Path.Combine(klasor, "panel" + ek));
            BildirimPaneli bos = new BildirimPaneli();
            bos.Goster(new List<Bildirim>(), 0);
            Ciz(bos, Path.Combine(klasor, "panel_bos" + ek));
            TumBildirimlerForm f = new TumBildirimlerForm(x => true);
            GorunurSay(f); Gorunur(f);
            typeof(TumBildirimlerForm).GetMethod("Listele", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(f, null);
            Ciz(f, Path.Combine(klasor, "tum" + ek));
            AnaForm ana = new AnaForm();
            Control zil = (Control)typeof(AnaForm).GetField("zil", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ana);
            zil.GetType().GetProperty("Okunmamis").SetValue(zil, 12, null);
            Ciz(zil, Path.Combine(klasor, "zil" + ek));
            zil.GetType().GetProperty("Okunmamis").SetValue(zil, 0, null);
            MethodInfo isi = typeof(AnaForm).GetMethod("BildirimIsi", BindingFlags.NonPublic | BindingFlags.Instance);
            isi.Invoke(ana, new object[] { null, false });
            Bekle(() => (int)zil.GetType().GetProperty("Okunmamis").GetValue(zil, null) > 0);
            Bak("Zil arka planda doluyor", (int)zil.GetType().GetProperty("Okunmamis").GetValue(zil, null) == bi.OkunmamisSayisi(1));
            zil.GetType().GetProperty("Okunmamis").SetValue(zil, 0, null);
            isi.Invoke(ana, new object[] { (Action<BildirimIslemleri, int>)((b, ben) => { throw new InvalidOperationException("deneme"); }), false });
            isi.Invoke(ana, new object[] { null, false });
            Bekle(() => false);
            Bak("Hatalı iş sessiz geçer, sonraki iş çalışır", (int)zil.GetType().GetProperty("Okunmamis").GetValue(zil, null) == bi.OkunmamisSayisi(1));
            isi.Invoke(ana, new object[] { null, false });
            Exception ex = null;
            Application.ThreadException += (o, e) => ex = e.Exception;
            ana.Dispose();
            Bekle(() => false);
            Bak("İş sürerken form kapanınca hata olmaz", ex == null, ex == null ? "" : ex.Message);
        }
    }
}
