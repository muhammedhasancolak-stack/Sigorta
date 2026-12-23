# 2. Sınıf Diyagramı

> Diyagram [Mermaid](https://mermaid.js.org/) ile yazılmıştır; GitHub bu dosyayı açtığınızda otomatik olarak çizer.
> Operatörler Mermaid'in özel karakter sorunu nedeniyle C#'ın derlenmiş adlarıyla gösterilmiştir
> (`op_Addition` = `+`, `op_LessThan` = `<` vb.). Diyagram ana sınıfları ve önemli üyelerini gösterir; ekranlar ve
> `*Islemleri` sınıfları çizilmemiştir. `Police` müşterisini `MusteriId` ile tutar; kullanıcı bağlantıları veritabanındadır.
> Boş olabilen (`?`) türler ve varsayılan değerler sade yazılmıştır.

```mermaid
classDiagram
    direction TB

    class Police {
        <<abstract>>
        +int PoliceId
        +string PoliceNo
        +int MusteriId
        +string MusteriAdi
        +DateTime BaslangicTarihi
        +DateTime BitisTarihi
        +decimal TeminatTutari
        +Prim Teminat
        +decimal KayitliPrim
        +string Durum
        +string GosterilenDurum
        +abstract string Tur
        #Police(string policeNo, int musteriId, DateTime baslangic, DateTime bitis, decimal teminatTutari)
        +TarihleriAyarla(DateTime baslangic, DateTime bitis) void
        +virtual PrimHesapla() Prim
        +virtual HasarKarsilanirMi(Prim hasarTutari) bool
        +virtual KapsamDisiNedeni(Prim hasarTutari, DateTime hasarTarihi) string
        +virtual PrimBilgisiAyniMi(Police diger) bool
        +virtual KayitliDegerleriKoru(Police kayitli) void
        +virtual BilgiYaz() string
        +GecerliMi() bool
    }

    class KaskoPolice {
        +string Plaka
        +string MarkaModel
        +int ModelYili
        +decimal AracDegeri
        +int HasarsizlikYili
        +decimal HasarsizlikIndirimi
        +KaskoPolice(string policeNo, int musteriId, DateTime baslangic, DateTime bitis, string plaka, string markaModel, int modelYili, decimal aracDegeri, int hasarsizlikYili)
        +override PrimHesapla() Prim
        +override PrimBilgisiAyniMi(Police diger) bool
        +override BilgiYaz() string
    }

    class TrafikPolice {
        +string Plaka
        +string AracTuru
        +string Il
        +int Basamak
        +TrafikPolice(string policeNo, int musteriId, DateTime baslangic, DateTime bitis, string plaka, string aracTuru, decimal teminatTutari, string il, int basamak)
        +TrafikPolice(string policeNo, int musteriId, DateTime baslangic, DateTime bitis, string plaka, string aracTuru, decimal teminatTutari)
        +TrafikPolice(string policeNo, int musteriId, DateTime baslangic, DateTime bitis, string plaka, string aracTuru)
        +override PrimHesapla() Prim
        +override PrimBilgisiAyniMi(Police diger) bool
        +override BilgiYaz() string
    }

    class KonutPolice {
        +string KonutAdresi
        +int Metrekare
        +int DepremBolgesi
        +int YapimYili
        +int BinaYasi
        +string YapiTarzi
        +Prim Muafiyet
        +KonutPolice(string policeNo, int musteriId, DateTime baslangic, DateTime bitis, string konutAdresi, int metrekare, int depremBolgesi, int binaYasi, string yapiTarzi)
        +KonutPolice(string policeNo, int musteriId, DateTime baslangic, DateTime bitis, string konutAdresi, int metrekare, int depremBolgesi, int binaYasi)
        +override PrimHesapla() Prim
        +override HasarKarsilanirMi(Prim hasarTutari) bool
        +override KapsamDisiNedeni(Prim hasarTutari, DateTime hasarTarihi) string
        +override PrimBilgisiAyniMi(Police diger) bool
        +override KayitliDegerleriKoru(Police kayitli) void
        +override BilgiYaz() string
    }

    class PoliceFabrikasi {
        <<static>>
        +Olustur(DataRow r)$ Police
    }

    class Tarife {
        <<static>>
        +Deger(string tur, string parametre)$ decimal
        +Var(string tur, string parametre)$ bool
        +Secenekler(string tur, string onEk)$ List~string~
        +Yenile()$ void
    }

    class Musteri {
        +int MusteriId
        +string Ad
        +string Soyad
        +string TcKimlikNo
        +string Telefon
        +string Adres
        +string Eposta
        +DateTime DogumTarihi
        +Musteri(string ad, string soyad, string tcKimlikNo)
        +Musteri(string ad, string soyad, string tcKimlikNo, string telefon, string adres)
        +TcGecerliMi(string tc)$ bool
        +TcMaskele(string tc)$ string
    }

    class Prim {
        <<deger sinifi>>
        +decimal Tutar
        +Prim(decimal tutar)
        +Prim(int lira, int kurus)
        +op_Addition(Prim a, Prim b)$ Prim
        +op_Subtraction(Prim a, Prim b)$ Prim
        +op_Multiply(Prim a, decimal oran)$ Prim
        +op_LessThan(Prim a, Prim b)$ bool
        +op_GreaterThan(Prim a, Prim b)$ bool
        +op_LessThanOrEqual(Prim a, Prim b)$ bool
        +op_GreaterThanOrEqual(Prim a, Prim b)$ bool
        +op_Equality(Prim a, Prim b)$ bool
        +op_Inequality(Prim a, Prim b)$ bool
        +ToString() string
    }

    class Hasar {
        +int HasarId
        +Police Police
        +DateTime HasarTarihi
        +string Aciklama
        +Prim TalepTutari
        +Prim OnaylananTutar
        +string Durum
        +string KararNotu
        +bool TeminatiAsiyor
        +bool KarsilanirMi
        +string KapsamDisiNedeni
        +Hasar(Police police, DateTime hasarTarihi, Prim talepTutari, string aciklama)
        +Hasar(Police police, Prim talepTutari, string aciklama)
        +Onayla(Prim tutar, string not) void
        +Reddet(string neden) void
    }

    class Odeme {
        +int TaksitNo
        +DateTime VadeTarihi
        +Prim Tutar
        +Prim Odenen
        +DateTime OdemeTarihi
        +string OdemeTuru
        +string Durum
        +int GecikmeGunu
        +Odeme(Prim kalanBorc)
        +Odeme(int taksitNo, DateTime vade, Prim tutar)
        +Odeme(int taksitNo, DateTime vade, Prim odenen, DateTime odemeTarihi, string tur)
    }

    class PoliceOdemeleri {
        +int PoliceId
        +string PoliceNo
        +Prim PrimTutari
        +Prim Odenen
        +Prim Kalan
        +PlanHesapla(int taksitSayisi, DateTime ilkVade) List~Odeme~
    }

    class Kullanici {
        +int KullaniciId
        +string KullaniciAdi
        +string AdSoyad
        +KullaniciRolu Rol
        +int MusteriId
        +string RolAdi
        +Kullanici(int kullaniciId, string kullaniciAdi, string adSoyad, string rol, int musteriId)
        +Yetkili(params KullaniciRolu[] roller) bool
    }

    class KullaniciRolu {
        <<enumeration>>
        Acente
        HasarUzmani
        Yonetici
        Musteri
    }

    class Oturum {
        <<static>>
        +Kullanici Aktif$
        +bool MusteriMi$
        +Ac(Kullanici kullanici)$ void
        +Kapat()$ void
        +YetkiIste(params KullaniciRolu[] roller)$ void
    }

    class VeriTabani {
        +string BaglantiDizesi
        +VeriTabani()
        +VeriTabani(string baglantiDizesi)
        +ExecuteQuery(string sql, params SqlParameter[] parametreler) DataTable
        +ExecuteNonQuery(string sql, params SqlParameter[] parametreler) int
        +ExecuteScalar(string sql, params SqlParameter[] parametreler) object
        +IslemIcinde(Action~IslemBaglami~ yapilacak) void
        +Parametre(string ad, object deger)$ SqlParameter
    }

    class IslemBaglami {
        -SqlConnection baglanti
        -SqlTransaction islem
        +ExecuteQuery(string sql, params SqlParameter[] parametreler) DataTable
        +ExecuteNonQuery(string sql, params SqlParameter[] parametreler) int
        +ExecuteScalar(string sql, params SqlParameter[] parametreler) object
        +Logla(string islemAdi, string aciklama) void
    }

    class LogYazici {
        <<IDisposable>>
        -SqlConnection baglanti
        +LogYazici()
        +LogYazici(string baglantiDizesi)
        +Yaz(string islem, string aciklama) void
        +Yaz(string islem, string aciklama, int kullaniciId) void
        +HataYaz(Exception hata)$ void
        +Dispose() void
        ~LogYazici()
    }

    Police <|-- KaskoPolice : kalıtım
    Police <|-- TrafikPolice : kalıtım
    Police <|-- KonutPolice : kalıtım
    PoliceFabrikasi ..> Police : üretir
    Police ..> Tarife : değerleri okur
    Musteri "1" --> "0..*" Police : sahip olur
    Police "1" --> "0..*" Hasar : içerir
    Police "1" --> "1" PoliceOdemeleri : ödenir
    PoliceOdemeleri "1" --> "0..*" Odeme : taksitler
    Police ..> Prim : kullanır
    Hasar ..> Prim : kullanır
    Odeme ..> Prim : kullanır
    Musteri "0..1" --> "0..1" Kullanici : hesabı
    Kullanici "1" --> "0..*" Police : düzenler
    Kullanici "1" --> "0..*" Hasar : değerlendirir
    Kullanici --> KullaniciRolu : rolü
    Oturum --> Kullanici : açık oturum
    VeriTabani ..> IslemBaglami : işlem başlatır
    LogYazici ..> VeriTabani : bağlantı dizesi
    LogYazici ..> Oturum : kullanıcıyı alır
```

## 2.1 OOP Konularının Sınıflara Dağılımı

| OOP Konusu | Nerede? | Hafta |
|---|---|---|
| **Sınıf / nesne** | Tüm `Models` sınıfları (`Musteri`, `Police`, `Hasar`, `Odeme`...) | 1 – 2 |
| **Kurucu fonksiyon + aşırı yükleme** | `Musteri(ad, soyad, tc)` ve `Musteri(ad, soyad, tc, telefon, adres)`; `Prim`, `Hasar`, `VeriTabani`, `LogYazici`, `KonutPolice` ikişer; `TrafikPolice` ve `Odeme` üçer kurucu | 2 |
| **Kurucuda doğrulama** | Geçersiz TC, boş ad, bitiş ≤ başlangıç, eksik zorunlu alan → `ArgumentException` | 2 – 3 |
| **Kalıtım** | `Police` → `KaskoPolice`, `TrafikPolice`, `KonutPolice` | 3 |
| **Çok şekillilik** | `virtual PrimHesapla()`, `virtual HasarKarsilanirMi()`, `virtual KapsamDisiNedeni()`, `virtual BilgiYaz()` + `override`; `List<Police>` üzerinde döngü | 3 |
| **Operatör yeniden tanımlama** | `Prim` sınıfında `+ - * < > <= >= == !=` | 4 |
| **Yıkıcı / IDisposable** | `LogYazici` (`Dispose` bağlantıyı kapatır; unutulursa yıkıcı `~LogYazici` durumu dosyaya yazar) | 4 |
| **Arayüz (interface)** | `Prim` → `IComparable<Prim>`, `IEquatable<Prim>`; `LogYazici` → `IDisposable` | 4 |

## 2.2 Prim Hesaplama Kuralları (değerler `PrimTarifeleri` tablosundan okunur)

Aşağıdaki sayılar `SigortaDB.sql` ile gelen Aralık 2026 değerleridir; yönetici Tarifeler ekranından değiştirebilir.

| Poliçe | Formül |
|---|---|
| **Kasko** | `AracDegeri × %3,5 × (1 − hasarsızlık indirimi)`; indirim 1 yıl %30, 2 yıl %40, 3 yıl %50, 4 yıl %55, 5 yıl ve üzeri %60 |
| **Trafik** | `Tavan prim × il katsayısı × basamak katsayısı`; tavan: Otomobil 20.092 ₺, Kamyonet 26.266 ₺, Motosiklet 8.191 ₺, Kamyon 53.986 ₺; basamak 0 (× 3,00) … 4 (× 1,00) … 8 (× 0,50) |
| **Konut** | `Sigorta bedeli × binde oran`; bedel = `Metrekare × birim bedel` (Betonarme 12.288 ₺, Diğer 8.192 ₺; en çok 2.605.100 ₺), oran risk grubuna (1–7) ve yapı tarzına göre; 2000'den önce yapılan binaya %10 ek |
