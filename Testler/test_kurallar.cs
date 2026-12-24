// Sürüm 1.0 iş kuralları denemesi (V1–V18, G11). Yalnız SigortaDB_TestA veritabanında çalışır.
//   bash testdb.sh A && bash derle.sh A ; sonra csc /r:SigortaPoliceYonetimi.exe test_kurallar.cs
// Eski csc ile derlendiği için C# 5 sözdizimi kullanılır.
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

class V3Kurallar
{
    static int gecti, kaldi;
    static readonly DateTime Bugun = DateTime.Today;
    static VeriTabani vt;
    static PoliceIslemleri pi; static HasarIslemleri hi; static MusteriIslemleri mi; static TarifeIslemleri ti; static RaporIslemleri ri;
    static Kullanici yonetici;
    static readonly Kullanici acente = new Kullanici(1, "acente", "Test Acente", "Acente");
    static readonly Kullanici uzman = new Kullanici(2, "uzman", "Test Uzman", "HasarUzmani");
    static readonly Kullanici musteri = new Kullanici(2, "musteri", "Test Müşteri", "Musteri", 1);

    static void Bak(string ad, bool kosul, string ayrinti = "")
    {
        if (kosul) gecti++; else kaldi++;
        Console.WriteLine((kosul ? "GEÇTİ  " : "KALDI  ") + ad + (ayrinti == "" ? "" : "  → " + ayrinti));
    }

    /// <summary>İş, beklenen türde ve beklenen metni içeren hatayı vermeli.</summary>
    static void Hata<T>(string ad, Action isi, string parca) where T : Exception
    {
        try { isi(); Bak(ad, false, "hata bekleniyordu"); }
        catch (Exception ex)
        {
            string m = ex.Message.Split('\r', '\n')[0];
            Bak(ad, ex is T && m.IndexOf(parca, StringComparison.CurrentCultureIgnoreCase) >= 0, ex.GetType().Name + ": " + m);
        }
    }

    static object Tek(string sql, params object[] p)
    {
        return vt.ExecuteScalar(sql, p.Select((d, i) => VeriTabani.Parametre("@" + i, d)).ToArray());
    }
    static int Sql(string sql, params object[] p)
    {
        return vt.ExecuteNonQuery(sql, p.Select((d, i) => VeriTabani.Parametre("@" + i, d)).ToArray());
    }
    static int LogSayisi(string islem) { return (int)Tek("SELECT COUNT(*) FROM Loglar WHERE Islem = @0", islem); }

    static KaskoPolice Kasko(string plaka, DateTime bas, DateTime bit, decimal deger = 1000000m, int yil = 0)
    { return new KaskoPolice("ON-GOSTERIM", 1, bas, bit, plaka, "Test Araç", 2020, deger, yil); }
    static TrafikPolice Trafik(string plaka, DateTime bas, DateTime bit)
    { return new TrafikPolice("ON-GOSTERIM", 1, bas, bit, plaka, "Otomobil", 300000m, "Ankara", 4); }

    static string Durum(int id)
    { return pi.Listele("", "").Select("PoliceId = " + id)[0]["Durum"].ToString(); }

    [STAThread]
    static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        vt = new VeriTabani();
        string db = Tek("SELECT DB_NAME()").ToString();
        if (db != "SigortaDB_TestA") { Console.WriteLine("DURDURULDU: test veritabanı değil (" + db + ")"); return 2; }
        Console.WriteLine("Veritabanı: " + db);

        Tarife.Yukleyici = () => new TarifeIslemleri().Hepsi(); TcIslemleri.Hazirla();
        pi = new PoliceIslemleri(); hi = new HasarIslemleri(); mi = new MusteriIslemleri(); ti = new TarifeIslemleri(); ri = new RaporIslemleri();

        Action[] bolumler = { SureDolanlar, PrimKoruma, TarifeDegerleri, DurumKorumasi, KapsamVeTeminat, PlakaCakismasi, Yetkiler,
            IslemVeLog, PoliceNumarasi, HasarBildirimSuresi, TarihUyarilari, LogVeSatir, Fotograf, YapimYiliVeTarife, Raporlar, BozukKayitVeArama, TcMaskesi, Tur3 };
        foreach (Action b in bolumler)
        {
            Console.WriteLine("\n--- " + b.Method.Name);
            if (yonetici != null) Oturum.Ac(yonetici);
            try { b(); }
            catch (Exception ex) { Bak(b.Method.Name + " yarıda kaldı", false, ex.ToString()); }
        }
        Console.WriteLine("\nÖZET: " + gecti + " geçti, " + kaldi + " kaldı");
        return kaldi == 0 ? 0 : 1;
    }

    static void SureDolanlar()   // V3 (oturumsuz çalışmalı; bu yüzden ilk bölüm, giriş burada yapılır)
    {
        yonetici = new KullaniciIslemleri().GirisYap("yonetici", "1234");
        Bak("Oturum açıldı", Oturum.Aktif != null && Oturum.Aktif.Rol == KullaniciRolu.Yonetici);
        int id = (int)Tek("SELECT MIN(PoliceId) FROM Policeler WHERE Durum = N'Aktif' AND BitisTarihi < CAST(GETDATE() AS DATE)");
        int beklenen = (int)Tek("SELECT COUNT(*) FROM Policeler WHERE Durum = N'Aktif' AND BitisTarihi < CAST(GETDATE() AS DATE)");
        Bak("V3 kayıtta Aktif olan bitmiş poliçe listede SuresiDoldu", Durum(id) == "SuresiDoldu");
        Bak("V3 süresi devam eden poliçe Aktif kalır", Durum(1) == "Aktif");
        int listeAktif = pi.Listele("", "").Select("Durum = 'Aktif'").Length;
        int raporAktif = ri.MusteriPrimRaporu("").AsEnumerable().Sum(r => (int)r["Aktif"]);
        int ozetAktif = Convert.ToInt32(ri.Ozet()["AktifPolice"]);
        Bak("V3 liste, rapor ve özet aynı aktif sayısı", listeAktif == raporAktif && raporAktif == ozetAktif, listeAktif + "/" + raporAktif + "/" + ozetAktif);
        int once = ri.BitisiYaklasanlar(30, true).Rows.Count, log = LogSayisi("PoliceKapandi");
        Oturum.Kapat();
        Bak("V3 SuresiDolanlariIsle oturumsuz çalışır", pi.SuresiDolanlariIsle() == beklenen, beklenen + " poliçe");
        Oturum.Ac(yonetici);
        Bak("V3 kayıtlı durum güncellendi", (string)Tek("SELECT Durum FROM Policeler WHERE PoliceId=@0", id) == "SuresiDoldu");
        Bak("V3 her biri loglandı", LogSayisi("PoliceKapandi") == log + beklenen);
        Bak("V3 ikinci çağrı bir şey yapmaz", pi.SuresiDolanlariIsle() == 0);
        Bak("V3 'süresi dolanlar dahil' raporu işlemden sonra değişmez", ri.BitisiYaklasanlar(30, true).Rows.Count == once);
    }

    static void Tur3()   // Tur 3 inceleme düzeltmeleri
    {
        Bak("T3 güncel veritabanı tanınır", vt.SemaGuncel());
        Sql("EXEC sp_rename N'dbo.Bildirimler', N'Bildirimler_x'");
        Bak("T3 eksik tablo tanınır", !vt.SemaGuncel());
        Sql("EXEC sp_rename N'dbo.Bildirimler_x', N'Bildirimler'");
        Sql("UPDATE PrimTarifeleri SET Parametre=N'MuafiyetX' WHERE Parametre=N'MuafiyetOrani'");
        Bak("T3 eksik tarife değeri tanınır", !vt.SemaGuncel());
        Sql("UPDATE PrimTarifeleri SET Parametre=N'MuafiyetOrani' WHERE Parametre=N'MuafiyetX'");
        Hata<System.Data.SqlClient.SqlException>("T3 veritabanı yoksa hata verir (açılışta denetim atlanır)",
            () => new VeriTabani(vt.BaglantiDizesi.Replace("SigortaDB_TestA", "SigortaDB_YokBoyle")).SemaGuncel(), "");

        KaskoPolice k = Kasko("06 TUR 301", Bugun.AddDays(-20), Bugun.AddDays(345)); pi.Ekle(k);
        Bak("T3 100 milyon talep kabul", new Hasar(k, Bugun, new Prim(100000000m), "on karakterden uzun").TalepTutari.Tutar == Hasar.EnBuyukTalep);
        Hata<ArgumentException>("T3 100 milyonu aşan talep ret", () => new Hasar(k, Bugun, new Prim(100000000.01m), "on karakterden uzun"), "en çok 100.000.000,00 TL");
        int buyuk = (int)Tek("INSERT INTO Hasarlar(PoliceId,HasarTarihi,Aciklama,TalepTutari,BildirimKaynagi) OUTPUT inserted.HasarId VALUES(@0,@1,N'eski büyük talep',999999999,N'Telefon')", k.PoliceId, Bugun.AddDays(-5));
        Bak("T3 kayıtlı büyük talep okunur", hi.Getir(buyuk).TalepTutari.Tutar == 999999999m);
        using (SigortaPoliceYonetimi.Forms.HasarDetayForm f = new SigortaPoliceYonetimi.Forms.HasarDetayForm(buyuk))
        {
            string m = "";
            try { typeof(SigortaPoliceYonetimi.Forms.HasarDetayForm).GetMethod("HasariYukle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(f, null); }
            catch (System.Reflection.TargetInvocationException ex) { m = ex.InnerException.Message; }
            Bak("T3 kayıtlı büyük talep pencerede açılır", m == "", m);
        }

        Func<int, int, KaskoPolice> tarih = (bas, bit) => { KaskoPolice y = Kasko("06 TUR 301", Bugun.AddDays(bas), Bugun.AddDays(bit)); y.PoliceId = k.PoliceId; return y; };
        Hata<InvalidOperationException>("T3 hasarı dışarıda bırakan başlangıç ret", () => pi.Guncelle(tarih(-4, 345)), Bugun.AddDays(-5).ToString("dd.MM.yyyy"));
        pi.Guncelle(tarih(-5, 345)); Bak("T3 hasar günü başlayan poliçe olur", pi.Getir(k.PoliceId).BaslangicTarihi == Bugun.AddDays(-5));
        Sql("UPDATE Hasarlar SET Durum=N'Reddedildi', OnaylananTutar=0 WHERE HasarId=@0", buyuk);
        pi.Guncelle(tarih(-4, 345)); Bak("T3 reddedilmiş hasar tarihi engellemez", pi.Getir(k.PoliceId).BaslangicTarihi == Bugun.AddDays(-4));
        Sql("UPDATE Hasarlar SET Durum=N'Beklemede', OnaylananTutar=NULL WHERE HasarId=@0", buyuk);
        KaskoPolice marka = new KaskoPolice("X", 1, Bugun.AddDays(-4), Bugun.AddDays(345), "06 TUR 301", "Yeni Marka", 2020, 1000000m, 0); marka.PoliceId = k.PoliceId;
        pi.Guncelle(marka); Bak("T3 tarih değişmeyen düzenleme eski kayıtta da olur", ((KaskoPolice)pi.Getir(k.PoliceId)).MarkaModel == "Yeni Marka");

        Func<int, string, int, KonutPolice> konut = (mus, adres, bas) => new KonutPolice("X", mus, Bugun.AddDays(bas), Bugun.AddDays(bas).AddYears(1), adres, 100, 2, 10);
        KonutPolice ko = konut(1, "Çınar Sk. No:3 Kadıköy", 0); pi.Ekle(ko);
        Hata<InvalidOperationException>("T3 aynı konut ikinci kez sigortalanmaz (boşluk, harf farkı)", () => pi.Ekle(konut(1, "  ÇINAR SK. NO:3 KADIKÖY ", 10)), "zaten bir konut poliçesi var: " + ko.PoliceNo);
        Bak("T3 başka müşteri aynı adres olur", pi.Ekle(konut(2, "Çınar Sk. No:3 Kadıköy", 0)) > 0);
        Bak("T3 aynı müşteri başka adres olur", pi.Ekle(konut(1, "Çınar Sk. No:4 Kadıköy", 0)) > 0);
        KonutPolice ye = new KonutPolice("X", 1, ko.BitisTarihi, ko.BitisTarihi.AddYears(1), "Çınar Sk. No:3 Kadıköy", 100, 2, 10);
        Bak("T3 bittiği gün başlayan konut yenilemesi olur", pi.Ekle(ye) > 0);
        ko.PoliceId = ko.PoliceId; pi.Guncelle(ko); Bak("T3 konut kendisiyle çakışmaz", true);
        pi.IptalEt(ko.PoliceId, "Deneme"); Bak("T3 iptalden sonra yeniden düzenlenir", pi.Ekle(konut(1, "Çınar Sk. No:3 Kadıköy", 0)) > 0);

        int tid = (int)Tek("SELECT TarifeId FROM PrimTarifeleri WHERE TurKodu=N'Trafik' AND Parametre=N'Teminat'");
        Hata<ArgumentException>("T3 trafik teminatı 100 milyonu aşamaz", () => ti.Guncelle(tid, 100000001m), "100.000.000");

        OdemeIslemleri oi = new OdemeIslemleri();
        Func<decimal> rapor = () => ri.MusteriPrimRaporu("").AsEnumerable().Sum(r => (decimal)r["Kalan"]);
        Func<decimal> odeme = () => { OdemeOzeti o = oi.Ozet(); return (o.Geciken + o.Bekleyen).Tutar; };
        Sql("UPDATE Policeler SET PrimTutari=5000 WHERE PoliceId=1");   // 21.000 ödenmişti: fazla ödeme
        Bak("T3 fazla ödeme olsa da rapor ve Ödemeler aynı kalan", rapor() == odeme() && odeme() > 0, rapor() + " / " + odeme());
        Sql("UPDATE Policeler SET PrimTutari=21000 WHERE PoliceId=1");

        Dictionary<string, Action> oku = new Dictionary<string, Action> {
            { "müşteri listesi", () => mi.Listele("") }, { "müşteri seçimi", () => mi.SecimListesi() }, { "müşteri", () => mi.Getir(1) }, { "TC denetimi", () => mi.TcKayitliMi("1", 0) },
            { "hasar listesi", () => hi.Listele("", "") }, { "hasar", () => hi.Getir(1) }, { "hasar poliçeleri", () => hi.AktifPoliceler() }, { "fotoğraflar", () => hi.Fotograflar(1) },
            { "fotoğraf", () => hi.FotografVerisi(1) }, { "fotoğraf baytları", () => hi.FotografBaytlari(1) }, { "belge bilgisi", () => hi.BelgeBilgisi(1) }, { "YZ", () => hi.YzAnalizi(1) },
            { "kalan teminat", () => hi.KalanTeminat(1, 0) }, { "poliçe listesi", () => pi.Listele("", "") }, { "poliçe", () => pi.Getir(1) }, { "tüm poliçeler", () => pi.TumunuGetir() },
            { "sıradaki no", () => pi.YeniPoliceNo("Kasko") }, { "rapor müşteri", () => ri.MusteriPrimRaporu("") }, { "rapor poliçeler", () => ri.MusteriPoliceleri(1) },
            { "rapor bitiş", () => ri.BitisiYaklasanlar(30, true) }, { "rapor hasar", () => ri.HasarOraniRaporu() }, { "özet", () => ri.Ozet() }, { "dağılım", () => ri.TurDagilimi() },
            { "ödemeler", () => oi.Listele("", "") }, { "poliçe borcu", () => oi.PoliceDurumu(1) }, { "taksitler", () => oi.Taksitler(1) }, { "ödeme özeti", () => oi.Ozet() } };
        foreach (KeyValuePair<string, Action> a in oku)
        {
            Oturum.Ac(musteri); Hata<UnauthorizedAccessException>("T3 müşteri okuyamaz: " + a.Key, a.Value, "yetkiniz yok");
            foreach (Kullanici u in new[] { acente, uzman })
            {
                Oturum.Ac(u);
                try { a.Value(); } catch (Exception ex) { Bak("T3 " + u.KullaniciAdi + " okur: " + a.Key, false, ex.Message); }
            }
        }
        Oturum.Ac(musteri); Bak("T3 müşteri kendi ödemelerini okur", oi.MusteriOdemeleri(1).Rows.Count > 0);
        Oturum.Kapat(); Hata<UnauthorizedAccessException>("T3 oturumsuz okuma yok", () => mi.Listele(""), "giriş yapmanız");
        Tarife.Yenile(); Bak("T3 tarife oturumsuz okunur", Tarife.Deger("Trafik", "Teminat") > 0);
    }

    static void PrimKoruma()   // V1
    {
        KaskoPolice k = Kasko("06 PRM 101", Bugun, Bugun.AddYears(1), 1000000m, 5);
        pi.Ekle(k);
        decimal ilk = k.KayitliPrim;
        int oran = (int)Tek("SELECT TarifeId FROM PrimTarifeleri WHERE Parametre = N'TemelOran'");
        ti.Guncelle(oran, 0.05m);

        KaskoPolice ayni = new KaskoPolice(k.PoliceNo, 2, Bugun, Bugun.AddYears(1).AddDays(-1), "06PRM101", "Başka Marka", 2021, 1000000m, 6);
        ayni.PoliceId = k.PoliceId;
        Bak("V1 marka/müşteri/tarih değişince KaydedilecekPrim eski prim", pi.KaydedilecekPrim(ayni) == ilk, ilk.ToString());
        pi.Guncelle(ayni);
        Bak("V1 tarife değişse de kayıtlı prim korunur", pi.Getir(k.PoliceId).KayitliPrim == ilk);

        KaskoPolice farkli = Kasko("06 PRM 101", Bugun, Bugun.AddYears(1), 1100000m, 5);
        farkli.PoliceId = k.PoliceId;
        decimal yeni = pi.KaydedilecekPrim(farkli);
        Bak("V1 araç değeri değişince yeni prim", yeni == 1100000m * 0.05m * 0.4m, yeni.ToString());
        pi.Guncelle(farkli);
        Bak("V1 yeni prim ve teminat yazıldı", pi.Getir(k.PoliceId).KayitliPrim == yeni && pi.Getir(k.PoliceId).TeminatTutari == 1100000m);
        Bak("V1 yeni poliçede KaydedilecekPrim güncel hesap", pi.KaydedilecekPrim(Kasko("06 PRM 999", Bugun, Bugun.AddYears(1))) == 50000m);
        ti.Guncelle(oran, 0.035m);

        KonutPolice eski = (KonutPolice)pi.Getir(3);
        int bedel = (int)Tek("SELECT TarifeId FROM PrimTarifeleri WHERE Parametre = N'BirimBedel.Betonarme'");
        ti.Guncelle(bedel, 15000m);
        KonutPolice adres = new KonutPolice(eski.PoliceNo, 2, eski.BaslangicTarihi, eski.BitisTarihi, "Yeni adres yazısı", eski.Metrekare, eski.DepremBolgesi, eski.BinaYasi, eski.YapiTarzi);
        adres.PoliceId = 3;
        Bak("V1 (deneme anlamlı) formdaki konut teminatı tarifeyle değişti", adres.TeminatTutari != eski.TeminatTutari);
        pi.Guncelle(adres);
        Police sonra = pi.Getir(3);
        Bak("V1 konutta prim ve teminat korunur", sonra.KayitliPrim == eski.KayitliPrim && sonra.TeminatTutari == eski.TeminatTutari);
        ti.Guncelle(bedel, 12288m);

        TrafikPolice t = (TrafikPolice)pi.Getir(2);
        TrafikPolice t2 = new TrafikPolice(t.PoliceNo, 1, t.BaslangicTarihi, t.BitisTarihi, t.Plaka, t.AracTuru, 500000m, t.Il, t.Basamak);
        t2.PoliceId = 2; pi.Guncelle(t2);
        Bak("V1 trafikte teminat değişir, prim aynı kalır", pi.Getir(2).TeminatTutari == 500000m && pi.Getir(2).KayitliPrim == t.KayitliPrim);
        Bak("V1 farklı türler aynı sayılmaz", !t.PrimBilgisiAyniMi(eski) && !t.PrimBilgisiAyniMi(null));
    }

    static void TarifeDegerleri()   // V2
    {
        object[,] ornek = { { "0.95", 0.95m }, { "0,95", 0.95m }, { "20.092", 20092m }, { "20092", 20092m }, { "20,092", 20.092m },
            { "1.200.000", 1200000m }, { "1.200,50", 1200.5m }, { "1,200.50", 1200.5m }, { "0.035", 0.035m }, { ",5", 0.5m }, { " 2,35 ", 2.35m }, { "2.35", 2.35m } };
        for (int i = 0; i < ornek.GetLength(0); i++)
        {
            decimal d; bool ok = TarifeIslemleri.DegerOku((string)ornek[i, 0], out d);
            Bak("V2 '" + ornek[i, 0] + "' okunur", ok && d == (decimal)ornek[i, 1], d.ToString());
        }
        foreach (string s in new[] { "", "abc", "-5", "1.2.3", "5,", "1,2,3", "1e5", null })
        { decimal d; Bak("V2 '" + s + "' reddedilir", !TarifeIslemleri.DegerOku(s, out d)); }

        Bak("V2 katsayıda 1.250 → 1,25", TarifeIslemleri.DegerOku("Trafik", "Basamak.3", "1.250") == 1.25m);
        Bak("V2 tutarda 20.092 → 20092", TarifeIslemleri.DegerOku("Trafik", "Tavan.Otomobil", "20.092") == 20092m);
        Hata<ArgumentException>("V2 katsayıya 95 yazılamaz (metin)", () => TarifeIslemleri.DegerOku("Trafik", "Basamak.5", "95"), "uygun değil");
        Hata<ArgumentException>("V2 tutara 20,092 yazılamaz", () => TarifeIslemleri.DegerOku("Trafik", "Tavan.Otomobil", "20,092"), "uygun değil");

        Func<string, int> id = p => (int)Tek("SELECT TarifeId FROM PrimTarifeleri WHERE Parametre = @0", p);
        Hata<ArgumentException>("V2 katsayı 95 kaydedilemez", () => ti.Guncelle(id("Basamak.5"), 95m), "uygun değil");
        Hata<ArgumentException>("V2 indirim 1,2 kaydedilemez", () => ti.Guncelle(id("Hasarsizlik.1"), 1.2m), "0 ile 1");
        Hata<ArgumentException>("V2 sürprim 10 kaydedilemez", () => ti.Guncelle(id("EskiBinaSurprim"), 10m), "0 ile 1");
        Hata<ArgumentException>("V2 muafiyet 0,6 kaydedilemez", () => ti.Guncelle(id("MuafiyetOrani"), 0.6m), "0,5");
        Hata<ArgumentException>("V2 tutar 0 kaydedilemez", () => ti.Guncelle(id("Teminat"), 0m), "uygun değil");
        Hata<ArgumentException>("V2 eski bina yılı 2000,5 olamaz", () => ti.Guncelle(id("EskiBinaYili"), 2000.5m), "tam sayı");
        Hata<InvalidOperationException>("V2 olmayan tarife", () => ti.Guncelle(-1, 1m), "bulunamadı");
        ti.Guncelle(id("Basamak.5"), 0.96m);
        Bak("V2 geçerli değer yazılır ve hemen kullanılır", Tarife.Deger("Trafik", "Basamak.5") == 0.96m);
        ti.Guncelle(id("Basamak.5"), 0.95m);
        // Kayıtlı bütün tarifeler kendi aralığında olmalı; yoksa mevcut değer yeniden kaydedilemez
        foreach (DataRow r in ti.Listele("").Rows) ti.Guncelle((int)r["TarifeId"], (decimal)r["Değer"]);
        Bak("V2 tablodaki tüm mevcut değerler aralığına uyuyor", true);
    }

    static void DurumKorumasi()   // V4
    {
        KaskoPolice k = Kasko("06 DRM 200", Bugun, Bugun.AddYears(1)); pi.Ekle(k);
        KaskoPolice g = Kasko("06 DRM 200", Bugun, Bugun.AddYears(1)); g.PoliceId = k.PoliceId; g.Durum = "Iptal"; g.PoliceNo = "UYDURMA-1";
        pi.Guncelle(g);
        Police son = pi.Getir(k.PoliceId);
        Bak("V4 Guncelle durumu ve numarayı değiştirmez", son.Durum == "Aktif" && son.PoliceNo == k.PoliceNo);
        pi.IptalEt(k.PoliceId, "Deneme");
        g.Durum = "Aktif";
        Hata<InvalidOperationException>("V4 iptal poliçe güncellenemez", () => pi.Guncelle(g), "İptal edilmiş");
        Hata<InvalidOperationException>("V4 iptal poliçe yeniden iptal edilemez", () => pi.IptalEt(k.PoliceId, "Deneme"), "aktif");
        Hata<ArgumentException>("V4 nedensiz iptal olmaz", () => pi.IptalEt(1, " "), "neden");
        Police d = pi.Getir(9); d.Durum = "Aktif";
        Hata<InvalidOperationException>("V4 süresi dolmuş poliçe güncellenemez", () => pi.Guncelle(d), "Süresi dolmuş");
        Sql("UPDATE Policeler SET Durum=N'Aktif' WHERE PoliceId=9");
        Hata<InvalidOperationException>("V4 kayıtta Aktif kalmış ama bitmiş poliçe güncellenemez", () => pi.Guncelle(d), "Süresi dolmuş");
        Hata<InvalidOperationException>("V4 bitmiş poliçe iptal edilemez", () => pi.IptalEt(9, "Deneme"), "aktif");
        Sql("UPDATE Policeler SET Durum=N'SuresiDoldu' WHERE PoliceId=9");
    }

    static Hasar YeniHasar(int policeId, decimal talep, DateTime? tarih = null)
    {
        Hasar h = new Hasar(pi.Getir(policeId), tarih ?? Bugun, new Prim(talep), "Deneme için yazılan hasar açıklaması.");
        hi.Ekle(h); return hi.Getir(h.HasarId);
    }

    static void KapsamVeTeminat()   // V5, V6
    {
        Hasar kucuk = YeniHasar(3, 10000m);
        Bak("V5 muafiyet altı neden veriyor", (kucuk.KapsamDisiNedeni ?? "").StartsWith("Muafiyet sınırının (29.491,20 TL) altında"), kucuk.KapsamDisiNedeni);
        Hata<ArgumentException>("V5 kapsam dışı hasar notsuz onaylanamaz", () => kucuk.Onayla(new Prim(10000m), " "), "karar notu");
        kucuk.Onayla(new Prim(10000m), "Yönetim kararıyla ödendi."); hi.KararKaydet(kucuk);
        Bak("V5 notla onaylanır", hi.Getir(kucuk.HasarId).Durum == Hasar.Onaylandi);
        Bak("V5 muafiyet üstü kapsamda", YeniHasar(3, 50000m).KapsamDisiNedeni == null);

        // Poliçe bugün bitmiş olsa da hasar tarihinde geçerliyse kapsamdadır
        Bak("V5 bitmiş poliçede süresi içindeki hasar kapsamda", pi.Getir(9).KapsamDisiNedeni(new Prim(1000m), new DateTime(2026, 8, 1)) == null);
        Bak("V5 süre dışındaki hasar kapsam dışı", (pi.Getir(9).KapsamDisiNedeni(new Prim(1000m), new DateTime(2026, 10, 1)) ?? "").Contains("süresinin dışında"));

        KaskoPolice k = Kasko("06 HSR 300", Bugun, Bugun.AddYears(1), 100000m); pi.Ekle(k);
        Hasar a = YeniHasar(k.PoliceId, 70000m), b = YeniHasar(k.PoliceId, 50000m), c = YeniHasar(k.PoliceId, 5000m);
        Bak("V6 başta kalan teminat tam", hi.KalanTeminat(k.PoliceId, 0) == 100000m);
        a.Onayla(new Prim(70000m), null); hi.KararKaydet(a);
        Bak("V6 onaydan sonra kalan teminat", hi.KalanTeminat(k.PoliceId, 0) == 30000m && hi.KalanTeminat(k.PoliceId, a.HasarId) == 100000m);
        b.Onayla(new Prim(50000m), "Notlu da olsa sınır geçilemez.");
        Hata<InvalidOperationException>("V6 toplam teminatı aşan onay engellenir", () => hi.KararKaydet(b), "30.000,00 TL");
        Bak("V6 engellenen hasar beklemede kalır", hi.Getir(b.HasarId).Durum == Hasar.Beklemede);
        b = hi.Getir(b.HasarId); b.Onayla(new Prim(30000m), null); hi.KararKaydet(b);
        Bak("V6 kalan kadar onay geçer", hi.KalanTeminat(k.PoliceId, 0) == 0m);
        Hata<InvalidOperationException>("V6 aynı hasara ikinci karar yazılamaz", () => hi.KararKaydet(b), "başka bir kullanıcı");

        KaskoPolice dusuk = Kasko("06 HSR 300", Bugun, Bugun.AddYears(1), 60000m); dusuk.PoliceId = k.PoliceId;
        Hata<InvalidOperationException>("V6 teminat onaylanan toplamın altına inemez", () => pi.Guncelle(dusuk), "az olamaz");

        c = hi.Getir(c.HasarId);                       // form açıkken poliçe iptal ediliyor
        KaskoPolice k2 = Kasko("06 HSR 301", Bugun, Bugun.AddYears(1), 100000m); pi.Ekle(k2);
        Hasar i = YeniHasar(k2.PoliceId, 5000m); i.Onayla(new Prim(5000m), null);
        pi.IptalEt(k2.PoliceId, "Deneme");
        Hata<InvalidOperationException>("V5 karar anında iptal edilmiş poliçe notsuz onaylanamaz", () => hi.KararKaydet(i), "iptal edilmiş");
        Hasar r = hi.Getir(i.HasarId); r.Reddet("Poliçe iptal."); hi.KararKaydet(r);
        Bak("V5 iptal poliçedeki hasar reddedilebilir", hi.Getir(i.HasarId).Durum == Hasar.Reddedildi);
        Hasar bekleyen = hi.Getir(c.HasarId);
        Hata<InvalidOperationException>("V5 kararsız hasar kaydedilmez", () => hi.KararKaydet(bekleyen), "karar");
    }

    static void PlakaCakismasi()   // V7
    {
        KaskoPolice k = Kasko("06plk400", Bugun, Bugun.AddYears(1)); pi.Ekle(k);
        Bak("V7 plaka tek biçimde yazılır", (string)Tek("SELECT Plaka FROM Policeler WHERE PoliceId=@0", k.PoliceId) == "06 PLK 400");
        Hata<InvalidOperationException>("V7 aynı tür kesişen tarih engellenir", () => pi.Ekle(Kasko("06 PLK400", Bugun.AddMonths(6), Bugun.AddMonths(18))), k.PoliceNo);
        KaskoPolice yenileme = Kasko("06 PLK 400", Bugun.AddYears(1), Bugun.AddYears(2)); pi.Ekle(yenileme);
        Bak("V7 bittiği gün başlayan yenileme serbest", yenileme.PoliceId > 0);
        TrafikPolice t = Trafik("06 PLK 400", Bugun, Bugun.AddYears(1)); pi.Ekle(t);
        Bak("V7 aynı plakaya farklı tür serbest", t.PoliceId > 0);
        KaskoPolice kay = Kasko("06 PLK 400", Bugun, Bugun.AddYears(1).AddDays(5)); kay.PoliceId = k.PoliceId;
        Hata<InvalidOperationException>("V7 Guncelle de çakışmayı engeller", () => pi.Guncelle(kay), yenileme.PoliceNo);
        pi.Guncelle(k); Bak("V7 poliçe kendisiyle çakışmaz", true);
        pi.IptalEt(k.PoliceId, "Deneme");
        KaskoPolice yeniden = Kasko("06 PLK 400", Bugun, Bugun.AddYears(1)); pi.Ekle(yeniden);
        Bak("V7 iptal edilen poliçe çakışma sayılmaz", yeniden.PoliceId > 0);

        // Eski sürümden kalma boşluksuz plaka taklidi (uydurma)
        vt.ExecuteNonQuery("UPDATE Policeler SET Plaka=N'34KRM034' WHERE PoliceId=(SELECT MAX(PoliceId) FROM Policeler WHERE Tur=N'Trafik' AND Plaka NOT LIKE N'06%')");
        DataRow eski = vt.ExecuteQuery("SELECT TOP 1 Plaka, BaslangicTarihi, BitisTarihi FROM Policeler WHERE Tur=N'Trafik' AND Plaka NOT LIKE N'% %'").Rows[0];
        Hata<InvalidOperationException>("V7 eski boşluksuz kayıtla da çakışır", () => pi.Ekle(Trafik(eski["Plaka"].ToString(), (DateTime)eski["BaslangicTarihi"], (DateTime)eski["BitisTarihi"])), "zaten bir trafik");
        Bak("V7 boşluksuz arama boşluklu kaydı bulur", pi.Listele("", "06plk400").Rows.Count == 4, pi.Listele("", "06plk400").Rows.Count.ToString());
        Bak("V7 boşluklu arama boşluksuz kaydı bulur", pi.Listele("", "34 KRM 034").Rows.Count == 1);
        Hata<ArgumentException>("V7 geçersiz plaka", () => Kasko("99 ABC 1", Bugun, Bugun.AddYears(1)), "Geçersiz plaka");
    }

    static void Yetkiler()   // V8
    {
        KaskoPolice k = Kasko("06 YTK 500", Bugun, Bugun.AddYears(1)); pi.Ekle(k);
        Hasar h = YeniHasar(k.PoliceId, 1000m); h.Onayla(new Prim(1000m), null);
        Hasar yeniH = new Hasar(pi.Getir(k.PoliceId), Bugun, new Prim(500m), "Yetki denemesi açıklaması");
        Musteri m = mi.Getir(1);
        Dictionary<string, Action> acenteIsi = new Dictionary<string, Action> {
            { "poliçe ekle", () => pi.Ekle(Kasko("06 YTK 501", Bugun, Bugun.AddYears(1))) }, { "poliçe güncelle", () => pi.Guncelle(k) },
            { "poliçe sil", () => pi.Sil(k.PoliceId) }, { "poliçe iptal", () => pi.IptalEt(k.PoliceId, "x") },
            { "müşteri ekle", () => mi.Ekle(m) }, { "müşteri güncelle", () => mi.Guncelle(m) }, { "müşteri sil", () => mi.Sil(1) },
            { "hasar bildir", () => hi.Ekle(yeniH) } };
        foreach (KeyValuePair<string, Action> a in acenteIsi)
        {
            Oturum.Ac(uzman); Hata<UnauthorizedAccessException>("V8 uzman: " + a.Key + " yasak", a.Value, "yetkiniz yok");
            Oturum.Ac(musteri); Hata<UnauthorizedAccessException>("V8 müşteri: " + a.Key + " yasak", a.Value, "yetkiniz yok");
        }
        Oturum.Ac(acente); Hata<UnauthorizedAccessException>("V8 acente hasar kararı veremez", () => hi.KararKaydet(h), "yetkiniz yok");
        Hata<UnauthorizedAccessException>("V8 acente tarife değiştiremez", () => ti.Guncelle(1, 0.03m), "yetkiniz yok");
        pi.Guncelle(k); hi.Ekle(yeniH); mi.Guncelle(m); Bak("V8 acente kendi işlerini yapar", yeniH.HasarId > 0);
        Oturum.Ac(musteri); Hata<UnauthorizedAccessException>("V8 müşteri fotoğraf ekleyemez", () => hi.FotografEkle(1, "yok.jpg", "Masaustu"), "yetkiniz yok");
        Hata<UnauthorizedAccessException>("V8 müşteri karar veremez", () => hi.KararKaydet(h), "yetkiniz yok");
        Oturum.Ac(uzman); hi.KararKaydet(h); Bak("V8 uzman karar verir", hi.Getir(h.HasarId).Durum == Hasar.Onaylandi);
        Hata<UnauthorizedAccessException>("V8 uzman tarife değiştiremez", () => ti.Guncelle(1, 0.03m), "yetkiniz yok");
        Oturum.Kapat(); Hata<UnauthorizedAccessException>("V8 oturumsuz kayıt yok", () => pi.Guncelle(k), "giriş yapmanız");
    }

    static void IslemVeLog()   // V9
    {
        int once = (int)Tek("SELECT COUNT(*) FROM Loglar");
        try { vt.IslemIcinde(b => { b.Logla("Deneme", "geri alınacak"); b.ExecuteNonQuery("UPDATE Musteriler SET Adres=N'GERİ ALINACAK' WHERE MusteriId=1"); throw new ApplicationException("dur"); }); }
        catch (ApplicationException) { }
        Bak("V9 hata olunca kayıt ve log birlikte geri alınır", (int)Tek("SELECT COUNT(*) FROM Loglar") == once
            && (string)Tek("SELECT Adres FROM Musteriler WHERE MusteriId=1") != "GERİ ALINACAK");

        Sql("ALTER TABLE Loglar WITH NOCHECK ADD CONSTRAINT CK_TestLogKapali CHECK (Islem NOT LIKE N'Police%' AND Islem NOT LIKE N'Hasar%')");
        try
        {
            KaskoPolice k = Kasko("06 LOG 600", Bugun, Bugun.AddYears(1)); pi.Ekle(k);
            Bak("V9 log yazılamasa da poliçe kaydedilir", pi.Getir(k.PoliceId) != null);
            Hasar h = YeniHasar(k.PoliceId, 1000m); h.Onayla(new Prim(1000m), null); hi.KararKaydet(h);
            Bak("V9 log yazılamasa da hasar ve karar kaydedilir", hi.Getir(h.HasarId).Durum == Hasar.Onaylandi);
            pi.IptalEt(k.PoliceId, "Deneme");
            Bak("V9 log yazılamasa da iptal geçerli", pi.Getir(k.PoliceId).Durum == "Iptal");
        }
        finally { Sql("ALTER TABLE Loglar DROP CONSTRAINT CK_TestLogKapali"); }
    }

    static void PoliceNumarasi()   // V10
    {
        string on = pi.YeniPoliceNo("Kasko");
        KaskoPolice k = Kasko("06 NUM 700", Bugun, Bugun.AddYears(1)); pi.Ekle(k);
        Bak("V10 Ekle numarayı kendisi verir", k.PoliceNo == on && pi.Getir(k.PoliceId).PoliceNo == on, k.PoliceNo);

        string kalip = "KSK-" + Bugun.Year + "-";
        Sql("UPDATE Policeler SET PoliceNo=@0 WHERE PoliceId=@1", kalip + "9999", k.PoliceId);
        KaskoPolice k1 = Kasko("06 NUM 701", Bugun, Bugun.AddYears(1)), k2 = Kasko("06 NUM 702", Bugun, Bugun.AddYears(1));
        pi.Ekle(k1); pi.Ekle(k2);
        Bak("V10 9999'dan sonra 10000 ve 10001", k1.PoliceNo == kalip + "10000" && k2.PoliceNo == kalip + "10001", k1.PoliceNo + ", " + k2.PoliceNo);

        List<string> nolar = new List<string>(), hatalar = new List<string>(); List<Thread> isler = new List<Thread>();
        for (int i = 0; i < 24; i++)
        {
            int n = i;
            Thread th = new Thread(() =>
            {
                try
                {
                    Police p = n % 3 == 0 ? (Police)Kasko("06 PAR " + (100 + n), Bugun, Bugun.AddYears(1)) : n % 3 == 1 ? (Police)Trafik("06 PAR " + (100 + n), Bugun, Bugun.AddYears(1))
                        : new KonutPolice("X", 1, Bugun, Bugun.AddYears(1), "Paralel deneme adresi " + n, 100, 3, 10);
                    new PoliceIslemleri().Ekle(p); lock (nolar) nolar.Add(p.PoliceNo);
                }
                catch (Exception ex) { lock (hatalar) hatalar.Add(ex.Message); }
            });
            isler.Add(th);
        }
        isler.ForEach(t => t.Start()); isler.ForEach(t => t.Join());
        Bak("V10 aynı anda 24 kayıt: hepsi farklı numara", nolar.Distinct().Count() == 24 && hatalar.Count == 0, nolar.Count + " kayıt; " + string.Join(" / ", hatalar.Take(2)));

        int ok = 0, engel = 0; isler.Clear();
        for (int i = 0; i < 8; i++)
            isler.Add(new Thread(() => { try { new PoliceIslemleri().Ekle(Kasko("06 AYN 1234", Bugun, Bugun.AddYears(1))); Interlocked.Increment(ref ok); }
                catch (InvalidOperationException) { Interlocked.Increment(ref engel); } }));
        isler.ForEach(t => t.Start()); isler.ForEach(t => t.Join());
        Bak("V7+V10 aynı plaka aynı anda 8 kez: yalnız biri geçer", ok == 1 && engel == 7, ok + "/" + engel);
    }

    static void HasarBildirimSuresi()   // V11
    {
        KaskoPolice y = Kasko("06 BLD 800", Bugun.AddDays(-375), Bugun.AddDays(-10)), g = Kasko("06 BLD 801", Bugun.AddDays(-376), Bugun.AddDays(-11));
        pi.Ekle(y); pi.Ekle(g); pi.SuresiDolanlariIsle();
        List<int> secim = hi.AktifPoliceler().AsEnumerable().Select(r => (int)r["PoliceId"]).ToList();
        Bak("V11 10 gün önce biten poliçe seçilebilir", secim.Contains(y.PoliceId));
        Bak("V11 11 gün önce biten poliçe seçilemez", !secim.Contains(g.PoliceId));
        Bak("V11 süresi içindeki hasar bitişten sonra bildirilir", YeniHasar(y.PoliceId, 1000m, Bugun.AddDays(-10)).HasarId > 0);
        Hata<ArgumentException>("V11 bitişten sonra olan hasar bildirilemez", () => YeniHasar(y.PoliceId, 1000m, Bugun.AddDays(-9)), "poliçe süresi içinde");
        Hata<ArgumentException>("V11 11. gün bildirim yok", () => YeniHasar(g.PoliceId, 1000m, Bugun.AddDays(-20)), "10 gün");
        Hata<ArgumentException>("V11 ileri tarihli hasar yok", () => YeniHasar(1, 1000m, Bugun.AddDays(1)), "ileri");
        KaskoPolice i = Kasko("06 BLD 802", Bugun, Bugun.AddYears(1)); pi.Ekle(i);
        Hasar bekleyen = new Hasar(pi.Getir(i.PoliceId), Bugun, new Prim(1000m), "Form açıkken iptal edilen poliçe");
        pi.IptalEt(i.PoliceId, "Deneme");
        Hata<ArgumentException>("V11 form açıkken iptal edilen poliçeye bildirim yok", () => hi.Ekle(bekleyen), "İptal");
        Bak("V11 iptal poliçe seçim listesinde yok", !hi.AktifPoliceler().AsEnumerable().Any(r => (int)r["PoliceId"] == i.PoliceId));
    }

    static void TarihUyarilari()   // V12
    {
        Bak("V12 bugün başlayan 1 yıllık poliçede uyarı yok", Kasko("06 TRH 900", Bugun, Bugun.AddYears(1)).TarihUyarilari().Count == 0);
        List<string> u = Kasko("06 TRH 900", Bugun.AddDays(-3), Bugun.AddMonths(6)).TarihUyarilari();
        Bak("V12 geriye dönük ve kısa süre uyarır", u.Count == 2 && u[0].Contains("geçmişte") && u[1].Contains("1 yıl"), string.Join(" ", u));
        Bak("V12 kayıtlı poliçede de geçmiş başlangıç uyarısı döner", pi.Getir(1).TarihUyarilari().Count == 1);
    }

    static void LogVeSatir()   // V13
    {
        int e = LogSayisi("PoliceEkle"), g = LogSayisi("PoliceGuncelle"), s = LogSayisi("PoliceSil");
        KaskoPolice k = Kasko("06 LGS 910", Bugun, Bugun.AddYears(1)); pi.Ekle(k); pi.Guncelle(k); pi.Sil(k.PoliceId);
        Bak("V13 poliçe ekle/güncelle/sil loglanır", LogSayisi("PoliceEkle") == e + 1 && LogSayisi("PoliceGuncelle") == g + 1 && LogSayisi("PoliceSil") == s + 1);
        Hata<InvalidOperationException>("V13 silinmiş poliçe güncellenemez", () => pi.Guncelle(k), "bulunamadı");
        Hata<InvalidOperationException>("V13 silinmiş poliçe yeniden silinemez", () => pi.Sil(k.PoliceId), "bulunamadı");
        Hata<InvalidOperationException>("V13 olmayan poliçe iptal edilemez", () => pi.IptalEt(-1, "x"), "bulunamadı");
        Hata<InvalidOperationException>("V13 hasarlı poliçe silinemez", () => pi.Sil(1), "silinemez");

        int me = LogSayisi("MusteriEkle"), mg = LogSayisi("MusteriGuncelle"), ms = LogSayisi("MusteriSil");
        Musteri m = new Musteri("Deneme", "Kişi", "10000000146"); mi.Ekle(m); m.Adres = "Yeni"; mi.Guncelle(m);
        Hata<InvalidOperationException>("V13 aynı TC ikinci kez eklenemez", () => mi.Ekle(new Musteri("A", "B", "10000000146")), "zaten var");
        Sql("UPDATE Kullanicilar SET MusteriId=@0 WHERE KullaniciId=1", m.MusteriId);
        Hata<InvalidOperationException>("V13 hesabı olan müşteri silinemez", () => mi.Sil(m.MusteriId), "hesabı var");
        Sql("UPDATE Kullanicilar SET MusteriId=NULL WHERE KullaniciId=1");
        mi.Sil(m.MusteriId);
        Bak("V13 müşteri ekle/güncelle/sil loglanır", LogSayisi("MusteriEkle") == me + 1 && LogSayisi("MusteriGuncelle") == mg + 1 && LogSayisi("MusteriSil") == ms + 1);
        Hata<InvalidOperationException>("V13 silinmiş müşteri güncellenemez", () => mi.Guncelle(m), "bulunamadı");
        Hata<InvalidOperationException>("V13 silinmiş müşteri silinemez", () => mi.Sil(m.MusteriId), "bulunamadı");
        Hata<InvalidOperationException>("V13 poliçesi olan müşteri silinemez", () => mi.Sil(1), "poliçeleri var");
        Bak("V13 loglarda TC yok", (int)Tek("SELECT COUNT(*) FROM Loglar WHERE Aciklama LIKE N'%10000000146%'") == 0);
    }

    static void Fotograf()   // V14
    {
        int hid = Convert.ToInt32(vt.ExecuteScalar("SELECT MIN(HasarId) FROM Hasarlar WHERE Durum=N'Beklemede'"));
        int kararli = Convert.ToInt32(vt.ExecuteScalar("SELECT MIN(HasarId) FROM Hasarlar WHERE Durum<>N'Beklemede'"));
        string kl = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "v3test"); Directory.CreateDirectory(kl);
        Func<string, byte[], string> yaz = (ad, v) => { string y = Path.Combine(kl, ad); File.WriteAllBytes(y, v); return y; };
        byte[] png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3 }, jpg = { 0xFF, 0xD8, 0xFF, 0xE0, 5 };
        byte[] webp = { 0x52, 0x49, 0x46, 0x46, 0, 0, 0, 0, 0x57, 0x45, 0x42, 0x50, 9 };
        int once = hi.FotografBaytlari(hid).Count;
        hi.FotografEkle(hid, yaz("yanlis_uzanti.txt", png), "Masaustu"); hi.FotografEkle(hid, yaz("a.jpg", jpg), "Masaustu"); hi.FotografEkle(hid, yaz("a.webp", webp), "Masaustu");
        DataTable t = vt.ExecuteQuery("SELECT TOP 3 DosyaYolu, Veri FROM HasarFotograflari WHERE HasarId=" + hid + " ORDER BY FotografId DESC");
        Bak("V14 içerik veritabanında, uzantı içerikten", ((byte[])t.Rows[2]["Veri"]).SequenceEqual(png) && t.Rows[2]["DosyaYolu"].ToString().EndsWith(".png")
            && t.Rows[1]["DosyaYolu"].ToString().EndsWith(".jpg") && t.Rows[0]["DosyaYolu"].ToString().EndsWith(".webp"));
        Hata<ArgumentException>("V14 fotoğraf olmayan dosya reddedilir", () => hi.FotografEkle(hid, yaz("sahte.jpg", new byte[] { 77, 90, 1, 2 }), "Masaustu"), "Yalnızca");
        byte[] buyuk = new byte[10 * 1024 * 1024 + 1]; jpg.CopyTo(buyuk, 0);
        Hata<ArgumentException>("V14 10 MB üstü reddedilir", () => hi.FotografEkle(hid, yaz("buyuk.jpg", buyuk), "Masaustu"), "10 MB");
        byte[] sinir = new byte[10 * 1024 * 1024]; jpg.CopyTo(sinir, 0);
        hi.FotografEkle(hid, yaz("sinir.jpg", sinir), "Masaustu"); Bak("V14 tam 10 MB kabul edilir", true);
        Hata<InvalidOperationException>("V14 olmayan hasar", () => hi.FotografEkle(-1, Path.Combine(kl, "a.jpg"), "Masaustu"), "bulunamadı");
        Directory.CreateDirectory(HasarIslemleri.FotografKlasoru);
        File.WriteAllBytes(Path.Combine(HasarIslemleri.FotografKlasoru, "eski_test.jpg"), jpg);
        Sql("INSERT INTO HasarFotograflari (HasarId, DosyaYolu, Kaynak) VALUES (" + hid + ", N'Fotograflar\\eski_test.jpg', N'Masaustu')");
        Bak("V14 eski klasör kaydı da okunur", hi.FotografBaytlari(hid).Count == once + 5, (hi.FotografBaytlari(hid).Count - once).ToString());
        Hata<InvalidOperationException>("V14 karara bağlanmış hasara fotoğraf eklenemez", () => hi.FotografEkle(kararli, yaz("b.jpg", jpg), "Masaustu"), "Karara");
        Directory.Delete(kl, true);
    }

    static void YapimYiliVeTarife()   // V15, V16
    {
        KonutPolice k = new KonutPolice("X", 1, Bugun, Bugun.AddYears(1), "Yapım yılı deneme adresi", 100, 3, 30); pi.Ekle(k);
        DataRow r = vt.ExecuteQuery("SELECT YapimYili, BinaYasi FROM Policeler WHERE PoliceId=" + k.PoliceId).Rows[0];
        Bak("V15 YapimYili ve BinaYasi yazılır", (int)r["YapimYili"] == Bugun.Year - 30 && (int)r["BinaYasi"] == 30);
        Sql("UPDATE Policeler SET BinaYasi=25 WHERE PoliceId=@0", k.PoliceId);   // 5 yıl önce kaydedilmiş gibi
        KonutPolice o = (KonutPolice)pi.Getir(k.PoliceId);
        Bak("V15 eski yaş değil yapım yılı esas", o.YapimYili == Bugun.Year - 30 && o.BinaYasi == 30 && o.PrimHesapla().Tutar == o.KayitliPrim);
        Sql("UPDATE Policeler SET YapimYili=NULL WHERE PoliceId=@0", k.PoliceId);
        Bak("V15 yapım yılı boşsa yaş kullanılır", ((KonutPolice)pi.Getir(k.PoliceId)).BinaYasi == 25);
        Sql("UPDATE Policeler SET YapimYili=@1, BinaYasi=30 WHERE PoliceId=@0", k.PoliceId, Bugun.Year - 30);

        int t = (int)Tek("SELECT TarifeId FROM PrimTarifeleri WHERE TurKodu=N'Trafik' AND Parametre=N'Teminat'"), m = (int)Tek("SELECT TarifeId FROM PrimTarifeleri WHERE Parametre=N'MuafiyetOrani'");
        ti.Guncelle(t, 400000m); ti.Guncelle(m, 0.05m);
        Bak("V16 trafik teminatı tarifeden", new TrafikPolice("X", 1, Bugun, Bugun.AddYears(1), "06 TMN 100", "Otomobil").TeminatTutari == 400000m);
        Prim uc = o.Teminat * 0.03m;
        Bak("V16 muafiyet oranı tarifeden (%5)", o.KapsamDisiNedeni(uc, Bugun) != null && !o.HasarKarsilanirMi(uc));
        ti.Guncelle(m, 0.02m); ti.Guncelle(t, 300000m);
        Bak("V16 muafiyet %2'ye dönünce karşılanır", o.KapsamDisiNedeni(uc, Bugun) == null && o.HasarKarsilanirMi(uc));
    }

    static void Raporlar()   // V17, V3
    {
        Func<string, string, decimal> al = (tur, s) => Convert.ToDecimal(ri.HasarOraniRaporu().Select("[Tür] = '" + tur + "'")[0][s]);
        decimal odenen = al("Kasko", "Ödenen Hasar"), sayi = al("Kasko", "Poliçe");
        KaskoPolice k = Kasko("06 RPR 920", Bugun, Bugun.AddYears(1), 100000m); pi.Ekle(k);
        Hasar h = YeniHasar(k.PoliceId, 4000m); h.Onayla(new Prim(4000m), null); hi.KararKaydet(h);
        Bak("V17 onaylanan hasar rapora girer", al("Kasko", "Ödenen Hasar") == odenen + 4000m);
        pi.IptalEt(k.PoliceId, "Deneme");
        Bak("V17 poliçe iptal olsa da ödenen sayılır, poliçe sayılmaz", al("Kasko", "Ödenen Hasar") == odenen + 4000m && al("Kasko", "Poliçe") == sayi);
        Sql("INSERT INTO SigortaTurleri (TurKodu, Ad, PoliceOnEki, Sira) VALUES (N'Seyahat', N'Seyahat', N'SYH', 4)");
        Bak("V17 yeni tür raporda kendiliğinden çıkar", ri.HasarOraniRaporu().Select("[Tür] = 'Seyahat'").Length == 1);
        Sql("DELETE FROM SigortaTurleri WHERE TurKodu=N'Seyahat'");

        KaskoPolice e = Kasko("06 RPR 921", Bugun.AddDays(-400), Bugun.AddDays(-35)); pi.Ekle(e);
        Func<int> var = () => ri.BitisiYaklasanlar(30, true).Select("PoliceId = " + e.PoliceId).Length;
        int once = var(); pi.Ekle(Kasko("06 RPR 921", Bugun.AddDays(-35), Bugun.AddDays(330)));
        Bak("V3 yenilenen eski poliçe 'süresi dolanlar'dan düşer", once == 1 && var() == 0);
        Bak("V3 dolmuşlar istenmezse gelmez", ri.BitisiYaklasanlar(30, false).AsEnumerable().All(r => (int)r["Kalan Gün"] >= 0));
        Bak("Kimlik sütunları listelerde var", ri.MusteriPoliceleri(1).Columns.Contains("PoliceId") && ri.MusteriPrimRaporu("").Columns.Contains("MusteriId")
            && hi.Listele("", "").Columns.Contains("HasarId") && ti.Listele("").Columns.Contains("TarifeId") && mi.Listele("").Columns.Contains("MusteriId"));
        Bak("V3 müşteri poliçeleri tablosu 'Süresi doldu' yazar", ri.MusteriPoliceleri(1).Select("PoliceId = " + e.PoliceId)[0]["Durum"].ToString() == "Süresi doldu");
    }

    static void BozukKayitVeArama()   // V18
    {
        int tumu = (int)Tek("SELECT COUNT(*) FROM Policeler");
        Bak("V18 sağlam veride hata yok", pi.TumunuGetir().Count == tumu && pi.Hatalar.Count == 0, string.Join(" / ", pi.Hatalar));
        Sql("UPDATE Policeler SET Plaka=N'BOZUK' WHERE PoliceId=1");
        List<Police> l = pi.TumunuGetir();
        Bak("V18 bozuk satır atlanır ve bildirilir", l.Count == tumu - 1 && pi.Hatalar.Count == 1 && pi.Hatalar[0].StartsWith("KSK-2026-0001"), string.Join(" / ", pi.Hatalar));
        Sql("UPDATE Policeler SET Plaka=N'34 ABC 123' WHERE PoliceId=1");
        foreach (string s in new[] { "%", "_", "[a-z]" })
            Bak("V18 '" + s + "' joker sayılmaz", pi.Listele("", s).Rows.Count == 0 && mi.Listele(s).Rows.Count == 0 && ri.MusteriPrimRaporu(s).Rows.Count == 0 && hi.Listele("", s).Rows.Count == 0);
        Sql("UPDATE Musteriler SET Soyad=N'Yıl_maz%' WHERE MusteriId=1");
        Bak("V18 gerçek % ve _ aranınca bulunur", mi.Listele("l_maz%").Rows.Count == 1);
        Sql("UPDATE Musteriler SET Soyad=N'Yılmaz' WHERE MusteriId=1");
        Bak("V18 normal arama çalışır", mi.Listele("ahmet").Rows.Count == 1 && pi.Listele("Kasko", "KSK-2026-0001").Rows.Count == 1);
    }

    static void TcMaskesi()   // G11
    {
        string tc = mi.Getir(1).TcKimlikNo, maske = Musteri.TcMaskele(tc);
        Bak("G11 Getir ham TC döner", tc.Length == 11 && !tc.Contains("*"));
        Bak("G11 müşteri listesi maskeli", (string)mi.Listele(tc).Rows[0]["TC Kimlik No"] == maske, maske);
        Bak("G11 seçim listesi maskeli", mi.SecimListesi().Select("MusteriId = 1")[0]["Gosterim"].ToString().EndsWith("(" + maske + ")"));
        Bak("G11 poliçe listesi maskeli", pi.Listele("", tc).AsEnumerable().All(r => (string)r["TC Kimlik No"] == maske) && pi.Listele("", tc).Rows.Count > 0);
        Bak("G11 rapor maskeli", (string)ri.MusteriPrimRaporu(tc).Rows[0]["TC Kimlik No"] == maske);
        string yarim = tc.Substring(0, 10);
        Bak("G11 eksik TC ile arama eşleşmez", mi.Listele(yarim).Rows.Count == 0 && pi.Listele("", yarim).Rows.Count == 0 && ri.MusteriPrimRaporu(yarim).Rows.Count == 0);
        Bak("G11 Musteri.ToString maskeli", !mi.Getir(1).ToString().Contains(tc));
    }
}
