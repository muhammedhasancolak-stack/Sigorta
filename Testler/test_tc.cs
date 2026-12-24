using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using SigortaPoliceYonetimi.Data;
using SigortaPoliceYonetimi.Models;

/// <summary>TC'nin şifreli saklanması: dönüşüm, arama, tekrar denetimi, bozulma, anahtar kaybı ve yedeği.</summary>
static class TcTesti
{
    static int gecti, kaldi;
    static readonly VeriTabani vt = new VeriTabani();
    static readonly MusteriIslemleri mi = new MusteriIslemleri();

    static void Bak(string ad, bool tamam, string ayrinti = "")
    {
        if (tamam) gecti++; else kaldi++;
        Console.WriteLine((tamam ? "geçti  " : "KALDI  ") + ad + (tamam ? "" : "  → " + ayrinti));
    }

    static void Hata<T>(string ad, Action is_) where T : Exception
    {
        try { is_(); Bak(ad, false, "hata vermedi"); }
        catch (T) { Bak(ad, true); }
        catch (Exception ex) { Bak(ad, false, ex.GetType().Name + ": " + ex.Message); }
    }

    static int Say(string sql) { return Convert.ToInt32(vt.ExecuteScalar(sql)); }

    /// <summary>Verilen TC'lerden biri herhangi bir tablonun yazı sütununda geçiyor mu?</summary>
    static int AcikTcSayisi(string[] tcler)
    {
        int adet = 0;
        foreach (DataRow r in vt.ExecuteQuery("SELECT c.TABLE_NAME t, c.COLUMN_NAME s FROM INFORMATION_SCHEMA.COLUMNS c JOIN INFORMATION_SCHEMA.TABLES x ON x.TABLE_NAME = c.TABLE_NAME WHERE c.DATA_TYPE LIKE '%char%'").Rows)
            foreach (string tc in tcler)
                adet += Say("SELECT COUNT(*) FROM [" + r["t"] + "] WHERE [" + r["s"] + "] LIKE '%" + tc + "%'");
        return adet;
    }

    static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        string klasor = Path.Combine(Path.GetTempPath(), "s360tc_" + Guid.NewGuid().ToString("N"));
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(TcIslemleri).TypeHandle);   // ayardaki yol sonradan ezmesin
        string yol = TcSifreleme.AnahtarYolu = Path.Combine(klasor, "tc.anahtar");
        try { Calistir(klasor, yol); }
        catch (Exception ex) { Bak("beklenmeyen hata", false, ex.ToString()); }
        finally { if (Directory.Exists(klasor)) Directory.Delete(klasor, true); }
        Console.WriteLine("\nÖZET: " + gecti + " geçti, " + kaldi + " kaldı");
        return kaldi == 0 ? 0 : 1;
    }

    static void Calistir(string klasor, string yol)
    {
        // Dönüşüm
        DataTable once = vt.ExecuteQuery("SELECT MusteriId, TcKimlikNo FROM Musteriler ORDER BY MusteriId");
        string[] tcler = once.AsEnumerable().Select(r => r["TcKimlikNo"].ToString()).ToArray();
        Bak("başta TC'ler açık", tcler.Length > 0 && tcler.All(t => t.Length == 11));
        const string istatistik = "SELECT COUNT(*) FROM sys.stats s JOIN sys.stats_columns c ON c.object_id = s.object_id AND c.stats_id = s.stats_id WHERE s.object_id = OBJECT_ID('dbo.Musteriler') AND c.column_id = COLUMNPROPERTY(s.object_id, 'TcKimlikNo', 'ColumnId')";
        Say("SELECT COUNT(*) FROM Musteriler WHERE TcKimlikNo > '2'");   // SQL Server'a sütun istatistiği çıkartır (içinde açık TC örnekleri olur)
        Bak("dönüşümden önce istatistik var", Say(istatistik) > 0);
        Bak("bütün kayıtlar dönüştü", TcIslemleri.Hazirla() == tcler.Length);
        Bak("açık TC örneği tutan istatistik kalmadı", Say(istatistik) == 0);
        Bak("anahtar dosyası oluştu, içi açık değil", File.Exists(yol) && File.ReadAllBytes(yol).Length > 32);
        Bak("açık sütun boş", Say("SELECT COUNT(*) FROM Musteriler WHERE TcKimlikNo IS NOT NULL") == 0);
        Bak("hiçbir yazı sütununda TC yok", AcikTcSayisi(tcler) == 0);
        Bak("ikinci çağrı bir şey yapmaz", TcIslemleri.Hazirla() == 0);
        Bak("şema güncel sayılır", vt.SemaGuncel());

        new KullaniciIslemleri().GirisYap("yonetici", "1234");
        Bak("TC'ler aynen açılıyor", once.AsEnumerable().All(r => mi.Getir((int)r["MusteriId"]).TcKimlikNo == r["TcKimlikNo"].ToString()));
        string tc1 = tcler[0], maske = Musteri.TcMaskele(tc1);
        DataTable bulunan = mi.Listele(tc1);
        Bak("tam TC ile bulunur, maskeli gelir", bulunan.Rows.Count == 1 && (string)bulunan.Rows[0]["TC Kimlik No"] == maske);
        Bak("TC sütunu eski yerinde", mi.Listele("").Columns.IndexOf("TC Kimlik No") == 3);
        Bak("yarım TC eşleşmez", mi.Listele(tc1.Substring(0, 8)).Rows.Count == 0);
        Bak("seçim listesi maskeli", mi.SecimListesi().AsEnumerable().Any(r => r["Gosterim"].ToString().Contains(maske)));

        // Aynı TC
        byte[] a = TcSifreleme.Sifrele(tc1), b = TcSifreleme.Sifrele(tc1);
        Bak("aynı TC her seferinde farklı şifrelenir", !a.SequenceEqual(b));
        Bak("özeti hep aynı", TcSifreleme.Ozet(tc1).SequenceEqual(TcSifreleme.Ozet(" " + tc1 + " ")));
        Bak("özet anahtarsız SHA-256 değil", !TcSifreleme.Ozet(tc1).SequenceEqual(SHA256.Create().ComputeHash(System.Text.Encoding.ASCII.GetBytes(tc1))));
        Hata<InvalidOperationException>("aynı TC ikinci kez eklenemez", () => mi.Ekle(new Musteri("Deneme", "Kişi", tc1)));
        Hata<SqlException>("veritabanı da aynı özeti engeller", () => vt.ExecuteNonQuery("UPDATE Musteriler SET TcOzet = (SELECT TcOzet FROM Musteriler WHERE MusteriId = 1) WHERE MusteriId = 2"));
        int yeni = mi.Ekle(new Musteri("Deneme", "Kişi", "10000000146"));
        Bak("yeni müşteri şifreli yazılır", Say("SELECT COUNT(*) FROM Musteriler WHERE MusteriId = " + yeni + " AND TcKimlikNo IS NULL AND DATALENGTH(TcSifreli) = 73") == 1
            && mi.Getir(yeni).TcKimlikNo == "10000000146" && AcikTcSayisi(new[] { "10000000146" }) == 0);
        Hata<SqlException>("TC'siz müşteri yazılamaz", () => vt.ExecuteNonQuery("INSERT INTO Musteriler (Ad, Soyad) VALUES (N'A', N'B')"));

        // Bozulmuş kayıt
        byte[] saglam = (byte[])vt.ExecuteScalar("SELECT TcSifreli FROM Musteriler WHERE MusteriId = " + yeni), bozuk = (byte[])saglam.Clone();
        bozuk[30] ^= 1;
        Hata<CryptographicException>("değiştirilmiş kayıt açılmaz", () => TcSifreleme.Coz(bozuk));
        vt.ExecuteNonQuery("UPDATE Musteriler SET TcSifreli = @v WHERE MusteriId = @id", TcIslemleri.IkiliParametre("@v", bozuk), VeriTabani.Parametre("@id", yeni));
        DataTable liste = mi.Listele("");
        Bak("tek bozuk kayıt listeyi engellemez", liste.AsEnumerable().Count(r => (string)r["TC Kimlik No"] == TcIslemleri.Okunamadi) == 1 && liste.Rows.Count == tcler.Length + 1);
        vt.ExecuteNonQuery("UPDATE Musteriler SET TcSifreli = @v WHERE MusteriId = @id", TcIslemleri.IkiliParametre("@v", saglam), VeriTabani.Parametre("@id", yeni));

        // Anahtar yedeği ve kaybı
        byte[] yedek = TcSifreleme.YedekOlustur("dogru-parola");
        TcSifreleme.AnahtarYolu = Path.Combine(klasor, "bos", "tc.anahtar");
        Hata<TcAnahtariYokException>("anahtar yoksa açılış durur", () => TcIslemleri.Hazirla());
        Bak("yeni anahtar üretilmedi", !File.Exists(TcSifreleme.AnahtarYolu));
        Hata<ArgumentException>("yanlış parola reddedilir", () => TcSifreleme.YedektenYukle(yedek, "yanlis-parola", TcIslemleri.Ornek()));
        Hata<ArgumentException>("kısa parola reddedilir", () => TcSifreleme.YedekOlustur("kisa"));
        Bak("reddedilen yedek dosya bırakmaz", !File.Exists(TcSifreleme.AnahtarYolu));
        TcSifreleme.YedektenYukle(yedek, "dogru-parola", TcIslemleri.Ornek());
        Bak("yedekle geri açılır", TcIslemleri.Hazirla() == 0 && mi.Getir(yeni).TcKimlikNo == "10000000146");

        TcSifreleme.AnahtarYolu = Path.Combine(klasor, "baska", "tc.anahtar");
        TcSifreleme.AnahtarOlustur();
        byte[] baskaYedek = TcSifreleme.YedekOlustur("dogru-parola");
        Hata<TcAnahtariYokException>("başka anahtarla açılış durur", () => TcIslemleri.Hazirla());
        TcSifreleme.AnahtarYolu = yol;
        byte[] dosya = File.ReadAllBytes(yol);
        Hata<ArgumentException>("başka veritabanının yedeği reddedilir", () => TcSifreleme.YedektenYukle(baskaYedek, "dogru-parola", TcIslemleri.Ornek()));
        Bak("eldeki anahtar bozulmadı", File.ReadAllBytes(yol).SequenceEqual(dosya) && mi.Getir(1).TcKimlikNo == tc1);
        File.WriteAllBytes(Path.Combine(klasor, "bozuk.anahtar"), new byte[50]);
        TcSifreleme.AnahtarYolu = Path.Combine(klasor, "bozuk.anahtar");
        Hata<TcAnahtariYokException>("bozuk anahtar dosyasında açılış durur", () => TcIslemleri.Hazirla());

        TcSifreleme.AnahtarYolu = Path.Combine(klasor, "ayni", "tc.anahtar");
        Parallel.For(0, 8, i => TcSifreleme.AnahtarOlustur());
        Bak("aynı anda 8 program tek anahtar üretir", Directory.GetFiles(Path.GetDirectoryName(TcSifreleme.AnahtarYolu)).Length == 1 && TcSifreleme.Coz(TcSifreleme.Sifrele(tc1)) == tc1);
    }
}
