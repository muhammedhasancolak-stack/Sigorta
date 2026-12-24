// Sürüm 1.0 ödeme ve taksit denemesi (E4). Yalnız SigortaDB_TestC veritabanında çalışır.
//   bash testdb.sh C && bash derle.sh C ; sonra csc /r:SigortaPoliceYonetimi.exe test_odeme.cs  (C# 5 sözdizimi)
//   test_odeme.exe            → kurallar
//   test_odeme.exe resim KLASÖR → pencereleri göstermeden resme çizer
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

class V3Odeme
{
    static int gecti, kaldi;
    static readonly DateTime Bugun = DateTime.Today;
    static VeriTabani vt;
    static OdemeIslemleri oi;
    static readonly Kullanici acente = new Kullanici(1, "acente", "Test Acente", "Acente");
    static readonly Kullanici uzman = new Kullanici(2, "uzman", "Test Uzman", "HasarUzmani");
    static readonly Kullanici musteri = new Kullanici(2, "musteri", "Test Müşteri", "Musteri", 1);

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
    static string Yaz(IEnumerable<Odeme> l) { return string.Join(" | ", l.Select(o => o.TaksitNo + ":" + o.Tutar + ":" + o.Durum)); }

    [STAThread]
    static int Main(string[] a)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        vt = new VeriTabani();
        string db = Tek("SELECT DB_NAME()").ToString();
        if (db != "SigortaDB_TestC") { Console.WriteLine("DURDURULDU: test veritabanı değil (" + db + ")"); return 2; }
        Tarife.Yukleyici = () => new TarifeIslemleri().Hepsi(); TcIslemleri.Hazirla();
        oi = new OdemeIslemleri();
        Oturum.Ac(acente);
        if (a.Length == 2 && a[0] == "resim") { Resim(a[1]); return 0; }

        Console.WriteLine("--- Model");
        Hata<ArgumentException>("Taksit no 13 olamaz", () => new Odeme(13, Bugun, new Prim(1)), "1 ile 12");
        Hata<ArgumentException>("Sıfır tutar olamaz", () => new Odeme(1, Bugun, Prim.Sifir), "sıfırdan büyük");
        Hata<ArgumentException>("Bilinmeyen ödeme türü olamaz", () => new Odeme(1, null, new Prim(1), Bugun, "Çek"), "türünü");
        Bak("Vade günü gecikme sayılmaz", new Odeme(1, Bugun, new Prim(1)).Durum == "Bekliyor");
        Odeme g = new Odeme(1, Bugun.AddDays(-5), new Prim(1));
        Bak("5 gün geçen taksit gecikmiş", g.Durum == "Gecikmiş" && g.GecikmeGunu == 5);

        Console.WriteLine("--- Plansız borç");
        List<Odeme> t11 = oi.Taksitler(11);
        Bak("Planı olmayan poliçede kalan borç tek satır", t11.Count == 1 && t11[0].Plansiz && t11[0].Tutar == new Prim(29133.40m), Yaz(t11));
        DataTable l = oi.Listele("Plansız", "");
        Bak("Plansız süzgeci", l.Rows.Count == 1 && (string)l.Rows[0]["Taksit"] == "Plansız");

        Console.WriteLine("--- Plan");
        int log = (int)Tek("SELECT COUNT(*) FROM Loglar WHERE Islem = N'TaksitPlani'");
        oi.PlanOlustur(11, 3, new DateTime(2027, 1, 31));
        t11 = oi.Taksitler(11);
        Bak("Kuruş farkı son taksitte", Yaz(t11) == "1:9.711,13 TL:Bekliyor | 2:9.711,13 TL:Bekliyor | 3:9.711,14 TL:Bekliyor", Yaz(t11));
        Bak("Ay sonu vadeleri kaymaz", t11[1].VadeTarihi == new DateTime(2027, 2, 28) && t11[2].VadeTarihi == new DateTime(2027, 3, 31));
        Bak("Plan loglandı", (int)Tek("SELECT COUNT(*) FROM Loglar WHERE Islem = N'TaksitPlani'") == log + 1);
        Hata<ArgumentException>("13 taksit olmaz", () => oi.PlanOlustur(11, 13, Bugun), "1 ile 12");
        Hata<ArgumentException>("Vade başlangıçtan önce olmaz", () => oi.PlanOlustur(11, 2, new DateTime(2026, 12, 1)), "başlangıcından önce");
        Hata<InvalidOperationException>("Borcu olmayan poliçeye plan yapılmaz", () => oi.PlanOlustur(1, 2, Bugun), "kalan borcu yok");

        Console.WriteLine("--- Ödeme");
        int satir = (int)Tek("SELECT COUNT(*) FROM Odemeler"), olog = (int)Tek("SELECT COUNT(*) FROM Loglar WHERE Islem = N'OdemeAl'");
        Hata<ArgumentException>("Eksik ödeme olmaz", () => oi.OdemeAl(11, 1, 100m, Bugun, "Nakit"), "tam ödenmelidir");
        Hata<ArgumentException>("Prim aşılamaz", () => oi.OdemeAl(11, 1, 30000m, Bugun, "Nakit"), "aşamaz");
        Hata<ArgumentException>("İleri tarih olmaz", () => oi.OdemeAl(11, 1, 9711.13m, Bugun.AddDays(1), "Nakit"), "sonra olamaz");
        Hata<ArgumentException>("Geçersiz tür olmaz", () => oi.OdemeAl(11, 1, 9711.13m, Bugun, ""), "türünü");
        Hata<InvalidOperationException>("Olmayan taksit", () => oi.OdemeAl(11, 7, 9711.13m, Bugun, "Nakit"), "bulunamadı");
        Hata<InvalidOperationException>("Olmayan poliçe", () => oi.OdemeAl(9999, 1, 1m, Bugun, "Nakit"), "bulunamadı");
        Bak("Başarısız denemeler iz bırakmaz", (int)Tek("SELECT COUNT(*) FROM Odemeler") == satir
            && (int)Tek("SELECT COUNT(*) FROM Loglar WHERE Islem = N'OdemeAl'") == olog);
        Prim ayOnce = oi.Ozet().BuAyTahsilEdilen;
        oi.OdemeAl(11, 2, 9711.13m, Bugun, "KrediKarti");
        Bak("Ödeme kaydedildi ve loglandı", oi.Taksitler(11)[1].OdendiMi && (int)Tek("SELECT COUNT(*) FROM Loglar WHERE Islem = N'OdemeAl'") == olog + 1);
        Bak("Bu ay tahsil edilene eklendi", oi.Ozet().BuAyTahsilEdilen == ayOnce + new Prim(9711.13m));
        Hata<InvalidOperationException>("Aynı taksit iki kez ödenmez", () => oi.OdemeAl(11, 2, 9711.13m, Bugun, "Nakit"), "daha önce ödenmiş");
        oi.PlanOlustur(11, 4, new DateTime(2027, 1, 15));
        t11 = oi.Taksitler(11);
        Bak("Yeniden planda ödenen korunur, yalnız kalan bölünür", t11.Count == 5 && t11[1].OdendiMi && t11[1].VadeTarihi == new DateTime(2027, 2, 28)
            && Prim.Topla(t11.Select(o => o.Tutar)) == new Prim(29133.40m), Yaz(t11));
        Hata<ArgumentException>("1 ödeme varken 12 yeni taksit olmaz", () => oi.PlanOlustur(11, 12, Bugun), "1 ile 11");

        Console.WriteLine("--- Prim değişikliği");
        Sql("UPDATE Policeler SET PrimTutari = 31133.40 WHERE PoliceId = 11");
        Bak("Prim artınca fark plansız borç olur", oi.Taksitler(11).Last().Plansiz && oi.Taksitler(11).Last().Tutar == new Prim(2000m), Yaz(oi.Taksitler(11)));
        Sql("UPDATE Policeler SET PrimTutari = 20000 WHERE PoliceId = 11");
        Bak("Prim azalınca borç primi aşmaz", Prim.Topla(oi.Taksitler(11).Select(o => o.Tutar)) == new Prim(20000m), Yaz(oi.Taksitler(11)));
        Sql("UPDATE Policeler SET PrimTutari = 29133.40 WHERE PoliceId = 11");

        Console.WriteLine("--- Gecikme, plansız ödeme, iptal");
        Sql("UPDATE TaksitPlani SET VadeTarihi = DATEADD(DAY, -12, CAST(GETDATE() AS DATE)) WHERE PoliceId = 11 AND TaksitNo = 1");
        l = oi.Listele("Gecikmiş", "");
        Bak("Gecikmiş süzgeci ve gün", l.Rows.Count == 1 && (int)l.Rows[0]["Gecikme"] == 12 && (string)l.Rows[0]["Taksit"] == "1/5");
        Bak("Geciken en üstte", (string)oi.Listele("", "").Rows[0]["Durum"] == "Gecikmiş");
        Sql("DELETE FROM Odemeler WHERE PoliceId = 4 AND TaksitNo = 3");
        oi.OdemeAl(4, 0, 8750m, Bugun, "Havale");
        Bak("Plansız borç sıradaki numarayla ödenir", oi.Taksitler(4).Count == 3 && oi.Taksitler(4)[2].OdendiMi && oi.PoliceDurumu(4).Kalan == Prim.Sifir);
        Sql("DELETE FROM Odemeler WHERE PoliceId = 7 AND TaksitNo = 2");
        Sql("UPDATE Policeler SET Durum = N'Iptal' WHERE PoliceId = 7");
        Bak("İptal poliçede borç yok, alınan ödeme görünür", oi.Taksitler(7).Count == 1 && oi.PoliceDurumu(7).Kalan == Prim.Sifir);
        Hata<InvalidOperationException>("İptal poliçeden ödeme alınmaz", () => oi.OdemeAl(7, 2, 16800m, Bugun, "Nakit"), "İptal");
        Hata<InvalidOperationException>("İptal poliçeye plan yapılmaz", () => oi.PlanOlustur(7, 2, Bugun), "İptal");

        Console.WriteLine("--- Liste ve özet");
        l = oi.Listele("", "");
        List<DataRow> r = l.Rows.Cast<DataRow>().ToList();
        Bak("Satır kimliği benzersiz", r.Select(x => (int)x["TaksitId"]).Distinct().Count() == r.Count);
        OdemeOzeti oz = oi.Ozet();
        Bak("Kartlar listeyle aynı", oz.Geciken.Tutar == r.Where(x => (string)x["Durum"] == "Gecikmiş").Sum(x => (decimal)x["Tutar"])
            && oz.Bekleyen.Tutar == r.Where(x => (string)x["Durum"] == "Bekliyor").Sum(x => (decimal)x["Tutar"]));
        Bak("Ödenen toplamı tabloyla aynı", r.Sum(x => (decimal)x["Ödenen"]) == (decimal)Tek("SELECT SUM(Tutar) FROM Odemeler"));
        Bak("Kalan borç prim - ödenenle aynı", oz.Geciken.Tutar + oz.Bekleyen.Tutar == (decimal)Tek("SELECT SUM(PrimTutari) FROM Policeler WHERE Durum <> N'Iptal'")
            - (decimal)Tek("SELECT SUM(o.Tutar) FROM Odemeler o JOIN Policeler p ON p.PoliceId = o.PoliceId WHERE p.Durum <> N'Iptal'"));
        string plaka = Tek("SELECT Plaka FROM Policeler WHERE PoliceId = 1").ToString(), ad = Tek("SELECT Ad + N' ' + Soyad FROM Musteriler WHERE MusteriId = 1").ToString();
        Bak("Boşluksuz küçük harf plakayla arama", oi.Listele("", plaka.Replace(" ", "").ToLowerInvariant()).Rows.Count > 0);
        Bak("Müşteri ve poliçe no ile arama", oi.Listele("", ad).Rows.Count > 0 && oi.Listele("", "TRF-2026-0002").Rows.Count == 5);
        Bak("% işareti her şeyi getirmez", oi.Listele("", "%").Rows.Count == 0);

        Console.WriteLine("--- Yetki");
        Oturum.Ac(uzman);
        Hata<UnauthorizedAccessException>("Uzman ödeme alamaz", () => oi.OdemeAl(11, 1, 1m, Bugun, "Nakit"), "yetkiniz yok");
        Hata<UnauthorizedAccessException>("Uzman plan yapamaz", () => oi.PlanOlustur(11, 2, Bugun), "yetkiniz yok");
        Oturum.Ac(musteri);
        Hata<UnauthorizedAccessException>("Müşteri ödeme alamaz", () => oi.OdemeAl(11, 1, 1m, Bugun, "Nakit"), "yetkiniz yok");
        Hata<UnauthorizedAccessException>("Müşteri başkasının ödemesini göremez", () => oi.MusteriOdemeleri(2), "kendi");
        Bak("Müşteri kendi ödemelerini görür", oi.MusteriOdemeleri(1).Rows.Count == 2);

        Oturum.Ac(acente);
        Console.WriteLine("--- İleri tarihli eski kayıt");
        Sql("UPDATE Odemeler SET OdemeTarihi = DATEADD(DAY, 1, CAST(GETDATE() AS DATE)) WHERE PoliceId = 1");
        Bak("İleri tarihli kayıt sayfayı kapatmaz", oi.Listele("", "").Rows.Count > 0 && oi.Taksitler(1)[0].OdendiMi && oi.Ozet() != null);
        Hata<ArgumentException>("Ödeme alırken ileri tarih yine olmaz", () => oi.OdemeAl(11, 1, oi.Taksitler(11)[0].Tutar.Tutar, Bugun.AddDays(1), "Nakit"), "sonra olamaz");

        Console.WriteLine("\nÖZET: " + gecti + " geçti, " + kaldi + " kaldı");
        return kaldi == 0 ? 0 : 1;
    }

    // ---------------- Resim ----------------

    /// <summary>Pencereyi ekrana çıkarmadan "görünür" sayar; yoksa tablo ve kutular resme çizilmez.</summary>
    static void GorunurSay(Control c) { IntPtr h = c.Handle; typeof(Control).GetMethod("SetState", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(c, new object[] { 2, true }); }
    static void Gorunur(Control c) { foreach (Control k in c.Controls) { IntPtr h = k.Handle; Gorunur(k); } }

    static void Ciz(Control c, string dosya)
    {
        GorunurSay(c); Gorunur(c); c.PerformLayout();
        using (Bitmap b = new Bitmap(c.Width, c.Height)) { c.DrawToBitmap(b, new Rectangle(Point.Empty, c.Size)); b.Save(dosya); }
    }

    static void Resim(string klasor)
    {
        Directory.CreateDirectory(klasor);
        Application.EnableVisualStyles();
        OdemeListeForm f = new OdemeListeForm();
        f.FormBorderStyle = FormBorderStyle.None;
        f.ClientSize = new Size(1080, 600);   // 1366 pencerede menüden kalan alan
        GorunurSay(f); f.CreateControl(); Gorunur(f);
        BindingFlags ic = BindingFlags.NonPublic | BindingFlags.Instance;
        typeof(OdemeListeForm).GetField("yuklendi", ic).SetValue(f, true);
        typeof(OdemeListeForm).GetMethod("Listele", ic).Invoke(f, null);
        DataGridView g = (DataGridView)f.Controls.Find("dgvOdemeler", true)[0];
        Console.WriteLine("satır=" + g.Rows.Count + " sütun toplamı=" + g.Columns.GetColumnsWidth(DataGridViewElementStates.Visible) + " tablo=" + g.ClientSize.Width);
        Ciz(f, Path.Combine(klasor, "liste.png"));
        Ciz(new OdemeAlForm(11, 1), Path.Combine(klasor, "odeme.png"));
        Ciz(new TaksitPlaniForm(11), Path.Combine(klasor, "plan.png"));
    }
}
