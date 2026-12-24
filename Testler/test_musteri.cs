// Sürüm 1.0 müşteri paneli denemesi (E7). Yalnız SigortaDB_TestE veritabanında çalışır.
//   bash testdb.sh E && bash derle.sh E ; sonra csc /r:SigortaPoliceYonetimi.exe test_musteri.cs  (C# 5 sözdizimi)
//   test_musteri.exe              → kurallar
//   test_musteri.exe resim KLASÖR → pencereleri göstermeden resme çizer
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Forms;
using SigortaPoliceYonetimi.Models;

class V3Musteri
{
    static int gecti, kaldi, sayac;
    static readonly DateTime Bugun = DateTime.Today;
    static readonly string Ek = DateTime.Now.ToString("HHmmssfff");
    static VeriTabani vt;
    static MusteriPanelIslemleri mp;

    static void Bak(string ad, bool kosul, string ayrinti = "")
    {
        if (kosul) gecti++; else kaldi++;
        Console.WriteLine((kosul ? "GEÇTİ  " : "KALDI  ") + ad + (ayrinti == "" ? "" : "  → " + ayrinti));
    }
    static string Hata<T>(string ad, Action isi, string parca) where T : Exception
    {
        try { isi(); Bak(ad, false, "hata bekleniyordu"); return ""; }
        catch (Exception ex)
        {
            string m = ex.Message.Split('\r', '\n')[0];
            Bak(ad, ex is T && m.IndexOf(parca, StringComparison.CurrentCultureIgnoreCase) >= 0, ex.GetType().Name + ": " + m);
            return m;
        }
    }
    static object Tek(string sql) { return vt.ExecuteScalar(sql); }
    static int Say(string sql) { return Convert.ToInt32(vt.ExecuteScalar(sql)); }
    static int Sql(string sql) { return vt.ExecuteNonQuery(sql); }
    static string Tc(int m) { return TcSifreleme.Coz((byte[])Tek("SELECT TcSifreli FROM Musteriler WHERE MusteriId = " + m)); }
    static string PoliceNo(int m) { return Tek("SELECT TOP 1 PoliceNo FROM Policeler WHERE MusteriId = " + m + " ORDER BY PoliceId").ToString(); }

    /// <summary>Kayıt ol + e-posta doğrulama + oturum; kullanıcı numarasını döndürür.</summary>
    static int YeniHesap()
    {
        string ad = "e7_" + Ek + "_" + (++sayac);
        int id = new KayitIslemleri().KayitOl("Test Müşteri", ad + "@ornek.com", ad, "Deneme123!", true, true);
        DogrulamaIslemleri d = new DogrulamaIslemleri();
        if (!d.Dogrula(id, DogrulamaIslemleri.Kayit, d.KodUret(id, DogrulamaIslemleri.Kayit))) throw new Exception("Doğrulama olmadı");
        new KullaniciIslemleri().OturumuBaslat(id, "Giris");
        return id;
    }
    static Kullanici Personel(string rol) { return new Kullanici(1, "personel", "Test Personel", rol); }

    [STAThread]
    static int Main(string[] a)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        vt = new VeriTabani();
        string db = Tek("SELECT DB_NAME()").ToString();
        if (db != "SigortaDB_TestE") { Console.WriteLine("DURDURULDU: test veritabanı değil (" + db + ")"); return 2; }
        Tarife.Yukleyici = () => new TarifeIslemleri().Hepsi(); TcIslemleri.Hazirla();
        mp = new MusteriPanelIslemleri();
        Sql("UPDATE Kullanicilar SET MusteriId = NULL WHERE KullaniciAdi LIKE N'e7[_]%'");   // önceki denemenin bağları
        // Müşteri 1 için bugün geçerli, 2 için de en az bir poliçe örnek veride var
        int benim = Say("SELECT TOP 1 PoliceId FROM Policeler WHERE MusteriId = 1 AND Durum = N'Aktif' AND CAST(GETDATE() AS DATE) BETWEEN BaslangicTarihi AND BitisTarihi ORDER BY PoliceId");
        int baskasi = Say("SELECT TOP 1 PoliceId FROM Policeler WHERE MusteriId = 2 AND Durum = N'Aktif' AND CAST(GETDATE() AS DATE) BETWEEN BaslangicTarihi AND BitisTarihi ORDER BY PoliceId");
        if (a.Length == 2 && a[0] == "resim") { Resim(a[1]); return 0; }

        Console.WriteLine("--- Yalnız müşteri rolü");
        Oturum.Kapat();
        Hata<UnauthorizedAccessException>("Oturumsuz kapalı", () => mp.Policelerim(), "müşteri");
        foreach (string rol in new[] { "Acente", "HasarUzmani", "Yonetici" })
        {
            Oturum.Ac(Personel(rol));
            Action[] hepsi = { () => mp.Policelerim(), () => mp.Hasarlarim(), () => mp.Odemelerim(), () => mp.ProfilDurumu(), () => mp.Bilgilerim(),
                () => mp.PoliceBilgisi(benim), () => mp.Bagla(Tc(1), PoliceNo(1)), () => mp.IletisimGuncelle(null, null, null),
                () => mp.HasarBildir(benim, Bugun, 1000m, "Deneme açıklaması", null) };
            int red = 0;
            foreach (Action i in hepsi) try { i(); } catch (UnauthorizedAccessException) { red++; }
            Bak(rol + " müşteri metotlarını kullanamaz", red == hepsi.Length, red + "/" + hepsi.Length);
        }

        Console.WriteLine("--- Bağlanmamış hesap");
        int k1 = YeniHesap();
        MusteriProfil pr = mp.ProfilDurumu();
        Bak("Profil 1/5 (yalnız e-posta)", pr.Tamamlanan == 1 && pr.EpostaDogrulandi && !pr.PoliceBagli);
        Bak("İlk girişte son giriş boş", pr.SonGiris == null);
        Bak("Listeler boş", mp.Policelerim().Rows.Count + mp.Hasarlarim().Rows.Count + mp.Odemelerim().Rows.Count == 0);
        Hata<InvalidOperationException>("Bağlı değilken poliçe açılmaz", () => mp.PoliceBilgisi(benim), "bağlayın");
        Hata<InvalidOperationException>("Bağlı değilken hasar bildirilmez", () => mp.HasarBildir(benim, Bugun, 1000m, "Deneme açıklaması", null), "bağlayın");
        Oturum.Ac(new Kullanici(k1, "sahte", "Sahte", "Musteri", 2));
        Bak("Oturuma yazılan sahte müşteri numarası işe yaramaz", mp.Policelerim().Rows.Count == 0 && mp.Odemelerim().Rows.Count == 0);

        Console.WriteLine("--- Bağlama");
        Hata<ArgumentException>("Geçersiz TC", () => mp.Bagla("12345678901", PoliceNo(1)), "TC");
        Hata<ArgumentException>("Boş poliçe no", () => mp.Bagla(Tc(1), " "), "Poliçe numara");
        string h1 = Hata<InvalidOperationException>("Doğru TC, başkasının poliçesi", () => mp.Bagla(Tc(1), PoliceNo(2)), "eşleşmedi");
        string h2 = Hata<InvalidOperationException>("Doğru poliçe, başka TC", () => mp.Bagla(Tc(2), PoliceNo(1)), "eşleşmedi");
        Bak("Hangisinin yanlış olduğu söylenmez", h1 == h2);
        mp.Bagla(Tc(1), " " + PoliceNo(1) + " ");
        Bak("Doğru bilgiyle bağlanır", Say("SELECT MusteriId FROM Kullanicilar WHERE KullaniciId = " + k1) == 1);
        Bak("Oturum da güncellenir", Oturum.Aktif.MusteriId == 1);
        Bak("Bağlama loglanır", Say("SELECT COUNT(*) FROM Loglar WHERE Islem = N'PoliceBagla' AND KullaniciId = " + k1) == 1);
        Hata<InvalidOperationException>("Bağlı hesap yeniden bağlanmaz", () => mp.Bagla(Tc(2), PoliceNo(2)), "zaten");
        int k2 = YeniHesap();
        string h3 = Hata<InvalidOperationException>("Müşteriye ikinci hesap bağlanmaz", () => mp.Bagla(Tc(1), PoliceNo(1)), "eşleşmedi");
        Bak("İkinci hesapta da aynı yazı", h3 == h1);

        Console.WriteLine("--- Deneme sınırı");
        for (int i = 2; i <= 5; i++) try { mp.Bagla(Tc(2), "YOK-" + i); } catch (InvalidOperationException) { }
        Bak("5 hatalı deneme kayıtlı", Say("SELECT COUNT(*) FROM Loglar WHERE Islem = N'PoliceBaglaBasarisiz' AND KullaniciId = " + k2) == 5);
        Hata<InvalidOperationException>("6. deneme doğru bilgiyle de bekletilir", () => mp.Bagla(Tc(2), PoliceNo(2)), "15 dakika");
        Bak("Bekleyen deneme bağlamadı ve sayılmadı", Tek("SELECT MusteriId FROM Kullanicilar WHERE KullaniciId = " + k2) == DBNull.Value
            && Say("SELECT COUNT(*) FROM Loglar WHERE Islem = N'PoliceBaglaBasarisiz' AND KullaniciId = " + k2) == 5);
        Bak("Logda TC yok", Say("SELECT COUNT(*) FROM Loglar WHERE Islem LIKE N'PoliceBagla%' AND (Aciklama LIKE N'%" + Tc(1) + "%' OR Aciklama LIKE N'%" + Tc(2) + "%')") == 0);
        Sql("UPDATE Loglar SET Tarih = DATEADD(MINUTE, -14, Tarih) WHERE Islem = N'PoliceBaglaBasarisiz' AND KullaniciId = " + k2);
        Hata<InvalidOperationException>("14 dakika sonra hâlâ bekler", () => mp.Bagla(Tc(2), PoliceNo(2)), "1 dakika");
        Sql("UPDATE Loglar SET Tarih = DATEADD(MINUTE, -2, Tarih) WHERE Islem = N'PoliceBaglaBasarisiz' AND KullaniciId = " + k2);
        mp.Bagla(Tc(2), PoliceNo(2));
        Bak("15 dakika dolunca bağlanır", Oturum.Aktif.MusteriId == 2);

        Console.WriteLine("--- Yalnız kendi kayıtları");
        new KullaniciIslemleri().OturumuBaslat(k1, "Giris");
        HashSet<int> benimkiler = new HashSet<int>(vt.ExecuteQuery("SELECT PoliceId FROM Policeler WHERE MusteriId = 1").Rows.Cast<DataRow>().Select(r => (int)r[0]));
        Bak("Poliçelerim tam olarak kendi poliçeleri", benimkiler.SetEquals(mp.Policelerim().Rows.Cast<DataRow>().Select(r => (int)r["PoliceId"])), benimkiler.Count + " poliçe");
        Bak("Hasarlarım tam olarak kendi hasarları", mp.Hasarlarim().Rows.Count == Say("SELECT COUNT(*) FROM Hasarlar h JOIN Policeler p ON p.PoliceId = h.PoliceId WHERE p.MusteriId = 1")
            && mp.Hasarlarim().Rows.Cast<DataRow>().All(r => Say("SELECT COUNT(*) FROM Hasarlar h JOIN Policeler p ON p.PoliceId = h.PoliceId WHERE p.MusteriId = 1 AND h.HasarId = " + r["HasarId"]) == 1));
        List<string> nolar = vt.ExecuteQuery("SELECT PoliceNo FROM Policeler WHERE MusteriId = 1").Rows.Cast<DataRow>().Select(r => r[0].ToString()).ToList();
        Bak("Ödemelerim yalnız kendi poliçeleri", mp.Odemelerim().Rows.Count > 0 && mp.Odemelerim().Rows.Cast<DataRow>().All(r => nolar.Contains(r["Poliçe No"].ToString())));
        string yok = Hata<InvalidOperationException>("Başkasının poliçesi (PDF kaynağı) alınamaz", () => mp.PoliceBilgisi(baskasi), "bulunamadı");
        Bak("Olmayan poliçeyle aynı yazı", yok == Hata<InvalidOperationException>("Olmayan poliçe", () => mp.PoliceBilgisi(999999), "bulunamadı"));
        int once = Say("SELECT COUNT(*) FROM Hasarlar");
        Hata<InvalidOperationException>("Başkasının poliçesine hasar bildirilemez", () => mp.HasarBildir(baskasi, Bugun, 1000m, "Deneme açıklaması", null), "bulunamadı");
        Bak("Hasar yazılmadı", Say("SELECT COUNT(*) FROM Hasarlar") == once);
        Bak("Bilgilerim kendi kaydı", mp.Bilgilerim().TcKimlikNo == Tc(1));
        string pdf = Path.Combine(Path.GetTempPath(), "e7_" + Ek + ".pdf");
        BelgePdf.PoliceBelgesi(pdf, mp.PoliceBilgisi(benim), mp.Bilgilerim());
        Bak("Kendi poliçesinin PDF'i üretilir", new FileInfo(pdf).Length > 1000);
        File.Delete(pdf);
        Bak("Son giriş bir önceki giriştir", mp.ProfilDurumu().SonGiris.HasValue);

        Console.WriteLine("--- Personel metotları müşteriye kapalı");
        Police p1 = mp.PoliceBilgisi(benim);
        Musteri m1 = mp.Bilgilerim();
        Kapali("PoliceIslemleri.Ekle", () => new PoliceIslemleri().Ekle(p1));
        Kapali("PoliceIslemleri.Guncelle", () => new PoliceIslemleri().Guncelle(p1));
        Kapali("PoliceIslemleri.IptalEt", () => new PoliceIslemleri().IptalEt(benim, "deneme"));
        Kapali("PoliceIslemleri.Sil", () => new PoliceIslemleri().Sil(benim));
        Kapali("MusteriIslemleri.Ekle", () => new MusteriIslemleri().Ekle(m1));
        Kapali("MusteriIslemleri.Guncelle", () => new MusteriIslemleri().Guncelle(m1));
        Kapali("MusteriIslemleri.Sil", () => new MusteriIslemleri().Sil(1));
        Kapali("HasarIslemleri.Ekle", () => new HasarIslemleri().Ekle(new Hasar(p1, new Prim(1000m), "Deneme açıklaması")));
        Kapali("HasarIslemleri.FotografEkle", () => new HasarIslemleri().FotografEkle(1, "yok.jpg", "Masaustu"));
        Hasar karar = new Hasar(p1, new Prim(1000m), "Deneme açıklaması");
        karar.Reddet("deneme");
        Kapali("HasarIslemleri.KararKaydet", () => new HasarIslemleri().KararKaydet(karar));
        Kapali("OdemeIslemleri.OdemeAl", () => new OdemeIslemleri().OdemeAl(benim, 0, 1m, Bugun, "Nakit"));
        Kapali("OdemeIslemleri.PlanOlustur", () => new OdemeIslemleri().PlanOlustur(benim, 2, Bugun));
        Kapali("TarifeIslemleri.Guncelle", () => new TarifeIslemleri().Guncelle(1, 1m));
        Kapali("Başkasının ödemeleri", () => new OdemeIslemleri().MusteriOdemeleri(2));

        Console.WriteLine("--- Hasar bildirimi");
        string klasor = Path.Combine(Path.GetTempPath(), "e7_" + Ek);
        Directory.CreateDirectory(klasor);
        string jpg = Path.Combine(klasor, "a.jpg"), sahte = Path.Combine(klasor, "sahte.jpg"), buyuk = Path.Combine(klasor, "buyuk.jpg");
        using (Bitmap b = new Bitmap(20, 20)) b.Save(jpg, System.Drawing.Imaging.ImageFormat.Jpeg);
        File.WriteAllText(sahte, "Bu bir fotoğraf değil, yalnız adı öyle.");
        byte[] veri = new byte[10 * 1024 * 1024 + 1]; veri[0] = 0xFF; veri[1] = 0xD8; veri[2] = 0xFF;
        File.WriteAllBytes(buyuk, veri);
        string ac = "Otoparkta kapı çizildi.";
        once = Say("SELECT COUNT(*) FROM Hasarlar");
        Hata<ArgumentException>("Gelecek tarih", () => mp.HasarBildir(benim, Bugun.AddDays(1), 1000m, ac, null), "ileri");
        Hata<ArgumentException>("Poliçe başlamadan önce", () => mp.HasarBildir(benim, p1.BaslangicTarihi.AddDays(-1), 1000m, ac, null), "süresi içinde");
        Hata<ArgumentException>("Sıfır tutar", () => mp.HasarBildir(benim, Bugun, 0m, ac, null), "sıfırdan");
        Hata<ArgumentException>("Eksi tutar", () => mp.HasarBildir(benim, Bugun, -5m, ac, null), "sıfırdan");
        Hata<ArgumentException>("Kısa açıklama", () => mp.HasarBildir(benim, Bugun, 1000m, "kısa", null), "10 karakter");
        Hata<ArgumentException>("Uzun açıklama", () => mp.HasarBildir(benim, Bugun, 1000m, new string('a', 501), null), "500");
        Hata<ArgumentException>("Sahte fotoğraf", () => mp.HasarBildir(benim, Bugun, 1000m, ac, new[] { jpg, sahte }), "yalnızca JPG");
        Hata<ArgumentException>("10 MB üstü fotoğraf", () => mp.HasarBildir(benim, Bugun, 1000m, ac, new[] { buyuk }), "10 MB");
        Hata<ArgumentException>("11 fotoğraf", () => mp.HasarBildir(benim, Bugun, 1000m, ac, Enumerable.Repeat(jpg, 11).ToList()), "En çok 10");
        Hata<ArgumentException>("Olmayan dosya", () => mp.HasarBildir(benim, Bugun, 1000m, ac, new[] { Path.Combine(klasor, "yok.jpg") }), "açılamadı");
        Sql("UPDATE Policeler SET Durum = N'Iptal' WHERE PoliceId = " + benim);
        Hata<ArgumentException>("İptal poliçe", () => mp.HasarBildir(benim, Bugun, 1000m, ac, null), "İptal");
        Sql("UPDATE Policeler SET Durum = N'Aktif' WHERE PoliceId = " + benim);
        string eskiBitis = p1.BitisTarihi.ToString("yyyyMMdd");
        Sql("UPDATE Policeler SET BitisTarihi = DATEADD(DAY, -11, CAST(GETDATE() AS DATE)) WHERE PoliceId = " + benim);
        Hata<ArgumentException>("Biteli 11 gün olmuş", () => mp.HasarBildir(benim, Bugun.AddDays(-12), 1000m, ac, null), "en çok 10 gün");
        Bak("Hatalı bildirimlerin hiçbiri yazılmadı", Say("SELECT COUNT(*) FROM Hasarlar") == once);
        Sql("UPDATE Policeler SET BitisTarihi = DATEADD(DAY, -10, CAST(GETDATE() AS DATE)) WHERE PoliceId = " + benim);
        int g10 = mp.HasarBildir(benim, Bugun.AddDays(-12), 1000m, ac, null);
        Bak("Biteli 10 gün olmuş, süresi içindeki hasar kabul", g10 > 0);
        Sql("UPDATE Policeler SET BitisTarihi = '" + eskiBitis + "' WHERE PoliceId = " + benim);
        int yeni = mp.HasarBildir(benim, Bugun, 1500.50m, ac, new[] { jpg, jpg });
        DataRow y = vt.ExecuteQuery("SELECT * FROM Hasarlar WHERE HasarId = " + yeni).Rows[0];
        Bak("Hasar doğru yazıldı", (string)y["Durum"] == "Beklemede" && (string)y["BildirimKaynagi"] == "Masaustu" && (decimal)y["TalepTutari"] == 1500.50m && (int)y["PoliceId"] == benim);
        Bak("2 fotoğraf veritabanında", Say("SELECT COUNT(*) FROM HasarFotograflari WHERE Kaynak = N'Masaustu' AND DATALENGTH(Veri) = " + new FileInfo(jpg).Length + " AND HasarId = " + yeni) == 2);
        Bak("Hasar loglandı", Say("SELECT COUNT(*) FROM Loglar WHERE Islem = N'HasarBildirim' AND KullaniciId = " + k1 + " AND Aciklama LIKE N'%#" + yeni + " %'") == 1);
        Bak("Hasarlarım'da görünür", mp.Hasarlarim().Rows.Cast<DataRow>().Any(r => (int)r["HasarId"] == yeni));
        new KullaniciIslemleri().OturumuBaslat(k2, "Giris");
        Bak("Diğer müşteri bu hasarı görmez", !mp.Hasarlarim().Rows.Cast<DataRow>().Any(r => (int)r["HasarId"] == yeni));
        Directory.Delete(klasor, true);

        Console.WriteLine("--- Profil");
        new KullaniciIslemleri().OturumuBaslat(k1, "Giris");
        string onceki2 = Convert.ToString(Tek("SELECT Telefon + Adres FROM Musteriler WHERE MusteriId = 2"));
        Hata<ArgumentException>("Geçersiz telefon", () => mp.IletisimGuncelle("123", "Adres", null), "05");
        Hata<ArgumentException>("Gelecek doğum tarihi", () => mp.IletisimGuncelle("05320000000", "Adres", Bugun.AddDays(1)), "Doğum");
        Hata<ArgumentException>("Uzun adres", () => mp.IletisimGuncelle("05320000000", new string('a', 251), null), "250");
        mp.IletisimGuncelle("", "Test Mah. No:1", null);
        Bak("Boş telefon ve doğum tarihi: 3/5", mp.ProfilDurumu().Tamamlanan == 3);
        mp.IletisimGuncelle("0532 000 00 00", "Test Mah. No:1", new DateTime(1990, 1, 1));
        Bak("Tamamı dolu: 5/5", mp.ProfilDurumu().Tamamlanan == 5 && mp.Bilgilerim().Telefon == "05320000000");
        Bak("Diğer müşterinin bilgisi değişmedi", onceki2 == Convert.ToString(Tek("SELECT Telefon + Adres FROM Musteriler WHERE MusteriId = 2")));
        Sql("UPDATE Kullanicilar SET Aktif = 0 WHERE KullaniciId = " + k1);
        Hata<UnauthorizedAccessException>("Kapatılan hesap açık oturumla da göremez", () => mp.Policelerim(), "kapatılmış");
        Sql("UPDATE Kullanicilar SET Aktif = 1 WHERE KullaniciId = " + k1);

        Console.WriteLine("\nÖZET: " + gecti + " geçti, " + kaldi + " kaldı");
        return kaldi == 0 ? 0 : 1;
    }

    static void Kapali(string ad, Action isi)
    {
        try { isi(); Bak(ad + " kapalı", false, "çalıştı!"); }
        catch (Exception ex) { Bak(ad + " kapalı", ex is UnauthorizedAccessException, ex is UnauthorizedAccessException ? "" : ex.GetType().Name + ": " + ex.Message); }
    }

    // ---------------- Resim ----------------

    static void GorunurSay(Control c) { IntPtr h = c.Handle; typeof(Control).GetMethod("SetState", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(c, new object[] { 2, true }); }
    static void Gorunur(Control c) { foreach (Control k in c.Controls) { IntPtr h = k.Handle; Gorunur(k); } }
    static void Ciz(Control c, string dosya)
    {
        GorunurSay(c); Gorunur(c); c.PerformLayout();
        using (Bitmap b = new Bitmap(c.Width, c.Height)) { c.DrawToBitmap(b, new Rectangle(Point.Empty, c.Size)); b.Save(dosya); }
        Console.WriteLine(Path.GetFileName(dosya) + " " + c.Size);
    }

    /// <summary>Sayfayı 1366 pencerede menüden kalan alan kadar bir formun içine koyup çizer.</summary>
    static void SayfaCiz(Control sayfa, string metot, string dosya)
    {
        Form f = new Form { FormBorderStyle = FormBorderStyle.None, ClientSize = new Size(1080, 640), ShowInTaskbar = false };
        f.Controls.Add(sayfa);
        GorunurSay(f); f.CreateControl(); Gorunur(f);
        sayfa.GetType().GetMethod(metot, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Invoke(sayfa, null);
        f.PerformLayout();
        Control[] g = sayfa.Controls.Find("dgvKayitlar", true);
        if (g.Length > 0)
        {
            DataGridView d = (DataGridView)g[0];
            Console.WriteLine("satır=" + d.Rows.Count + " sütun toplamı=" + d.Columns.GetColumnsWidth(DataGridViewElementStates.Visible) + " tablo=" + d.ClientSize.Width);
        }
        Ciz(f, dosya);
    }

    static void Resim(string klasor)
    {
        Directory.CreateDirectory(klasor);
        Application.EnableVisualStyles();
        YeniHesap();
        SayfaCiz(new MusteriOzetPaneli(), "Yenile", Path.Combine(klasor, "ozet_bagsiz.png"));
        Ciz(new MusteriBaglaForm(), Path.Combine(klasor, "bagla.png"));
        mp.Bagla(Tc(3), PoliceNo(3));
        Sql("UPDATE Policeler SET BitisTarihi = DATEADD(DAY, 12, CAST(GETDATE() AS DATE)) WHERE PoliceId = (SELECT TOP 1 PoliceId FROM Policeler WHERE MusteriId = 3 ORDER BY PoliceId)");
        SayfaCiz(new MusteriOzetPaneli(), "Yenile", Path.Combine(klasor, "ozet.png"));
        SayfaCiz(new MusteriKayitlarPaneli("Poliçelerim"), "Listele", Path.Combine(klasor, "policelerim.png"));
        SayfaCiz(new MusteriKayitlarPaneli("Hasarlarım"), "Listele", Path.Combine(klasor, "hasarlarim.png"));
        SayfaCiz(new MusteriKayitlarPaneli("Ödemelerim"), "Listele", Path.Combine(klasor, "odemelerim.png"));
        Ciz(new MusteriHasarForm(), Path.Combine(klasor, "hasar.png"));
        foreach (string tur in new[] { "Kasko", "Trafik", "Konut" })
        {
            TeklifForm t = new TeklifForm(tur);
            if (tur != "Kasko") { Control[] c = t.Controls.Find("cmbAracTuru", true); if (c.Length > 0) ((ComboBox)c[0]).SelectedIndex = 0; }
            t.GetType().GetMethod("Hesapla", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(t, null);
            Ciz(t, Path.Combine(klasor, "teklif_" + tur + ".png"));
        }
        Form b = (Form)Activator.CreateInstance(typeof(MusteriOzetPaneli).Assembly.GetType("SigortaPoliceYonetimi.Forms.MusteriIletisimForm"), true);
        Ciz(b, Path.Combine(klasor, "bilgilerim.png"));
    }
}
