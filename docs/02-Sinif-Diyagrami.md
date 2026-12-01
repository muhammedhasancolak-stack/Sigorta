# 2. Sınıf Diyagramı

> Diyagram [Mermaid](https://mermaid.js.org/) ile yazılmıştır; GitHub bu dosyayı açtığınızda otomatik olarak çizer.
> Operatörler Mermaid'in özel karakter sorunu nedeniyle C#'ın derlenmiş adlarıyla gösterilmiştir
> (`op_Addition` = `+`, `op_LessThan` = `<` vb.).

```mermaid
classDiagram
    direction TB

    class Police {
        <<abstract>>
        #int PoliceId
        +string PoliceNo
        +Musteri Musteri
        +DateTime BaslangicTarihi
        +DateTime BitisTarihi
        +Prim TeminatTutari
        +string Durum
        +Police(string policeNo, Musteri musteri, DateTime baslangic, DateTime bitis)
        +virtual PrimHesapla() Prim
        +virtual HasarKarsilanirMi(Prim hasarTutari) bool
        +virtual BilgiYaz() string
        +GecerliMi() bool
    }

    class KaskoPolice {
        +string Plaka
        +string MarkaModel
        +int ModelYili
        +Prim AracDegeri
        +int HasarsizlikYili
        +KaskoPolice(...)
        +override PrimHesapla() Prim
        +override BilgiYaz() string
    }

    class TrafikPolice {
        +string Plaka
        +string AracTuru
        +TrafikPolice(...)
        +override PrimHesapla() Prim
        +override BilgiYaz() string
    }

    class KonutPolice {
        +string KonutAdresi
        +int Metrekare
        +int DepremBolgesi
        +int BinaYasi
        +KonutPolice(...)
        +override PrimHesapla() Prim
        +override HasarKarsilanirMi(Prim hasarTutari) bool
        +override BilgiYaz() string
    }

    class Musteri {
        +int MusteriId
        +string Ad
        +string Soyad
        +string TcKimlikNo
        +string Telefon
        +string Adres
        +string Eposta
        +Musteri(string ad, string tc)
        +Musteri(string ad, string tc, string telefon, string adres)
        +static TcGecerliMi(string tc) bool
    }

    class Prim {
        <<deger sinifi>>
        +decimal Tutar
        +Prim(decimal tutar)
        +op_Addition(Prim a, Prim b)$ Prim
        +op_Subtraction(Prim a, Prim b)$ Prim
        +op_Multiply(Prim a, decimal oran)$ Prim
        +op_LessThan(Prim a, Prim b)$ bool
        +op_GreaterThan(Prim a, Prim b)$ bool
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
        +List~string~ Fotograflar
        +Hasar(Police police, DateTime tarih, Prim talepTutari)
        +Onayla(Prim tutar) void
        +Reddet(string neden) void
    }

    class Odeme {
        +int OdemeId
        +Police Police
        +Prim Tutar
        +DateTime OdemeTarihi
        +int TaksitNo
        +string OdemeTuru
    }

    class Kullanici {
        +int KullaniciId
        +string KullaniciAdi
        +string AdSoyad
        +string Rol
    }

    class VeriTabani {
        <<IDisposable>>
        -SqlConnection baglanti
        +ExecuteQuery(string sql, params SqlParameter[] p) DataTable
        +ExecuteNonQuery(string sql, params SqlParameter[] p) int
        +ExecuteScalar(string sql, params SqlParameter[] p) object
        +Dispose() void
        ~VeriTabani()
    }

    class LogYazici {
        +static Yaz(string islem, string aciklama) void
    }

    class IHasarAnalizServisi {
        <<interface>>
        +AnalizEt(string fotografYolu) HasarAnalizSonucu
    }

    class YapayZekaHasarAnalizi {
        +AnalizEt(string fotografYolu) HasarAnalizSonucu
    }

    class HasarAnalizSonucu {
        +string HasarTuru
        +string Siddet
        +Prim TahminiTutar
        +string Aciklama
    }

    class MobilYuklemeSunucusu {
        <<IDisposable>>
        +Baslat(int hasarId) string
        +QrKodUret(string adres) Bitmap
        +FotografAlindi event
        +Dispose() void
    }

    Police <|-- KaskoPolice : kalıtım
    Police <|-- TrafikPolice : kalıtım
    Police <|-- KonutPolice : kalıtım
    Musteri "1" --> "0..*" Police : sahip olur
    Police "1" --> "0..*" Hasar : içerir
    Police "1" --> "0..*" Odeme : ödenir
    Police ..> Prim : kullanır
    Hasar ..> Prim : kullanır
    Odeme ..> Prim : kullanır
    Kullanici "1" --> "0..*" Police : düzenler
    Kullanici "1" --> "0..*" Hasar : değerlendirir
    VeriTabani ..> LogYazici : log yazar
    IHasarAnalizServisi <|.. YapayZekaHasarAnalizi : uygular
    YapayZekaHasarAnalizi ..> HasarAnalizSonucu : üretir
    Hasar ..> IHasarAnalizServisi : analiz ettirir
    MobilYuklemeSunucusu ..> Hasar : fotoğraf ekler
```

## 2.1 OOP Konularının Sınıflara Dağılımı

| OOP Konusu | Nerede? | Hafta |
|---|---|---|
| **Sınıf / nesne** | Tüm `Models` sınıfları (`Musteri`, `Police`, `Hasar`, `Odeme`...) | 1 – 2 |
| **Kurucu fonksiyon + aşırı yükleme** | `Musteri(ad, tc)` ve `Musteri(ad, tc, telefon, adres)`; `Prim(decimal)` | 2 |
| **Kurucuda doğrulama** | Geçersiz TC, boş ad, bitiş < başlangıç, eksik zorunlu alan → `ArgumentException` | 2 – 3 |
| **Kalıtım** | `Police` → `KaskoPolice`, `TrafikPolice`, `KonutPolice` | 3 |
| **Çok şekillilik** | `virtual PrimHesapla()`, `virtual HasarKarsilanirMi()`, `virtual BilgiYaz()` + `override`; `List<Police>` üzerinde döngü | 3 |
| **Operatör yeniden tanımlama** | `Prim` sınıfında `+ - * < > == !=` | 4 |
| **Yıkıcı / IDisposable** | `VeriTabani` (bağlantı kapatma + log), `MobilYuklemeSunucusu` | 4 |
| **Arayüz (interface)** | `IHasarAnalizServisi` – yapay zeka servisi değiştirilebilir | 5 |

## 2.2 Prim Hesaplama Kuralları (taslak – Hafta 3'te kodlanacak)

| Poliçe | Formül |
|---|---|
| **Kasko** | `AracDegeri × %2,5` → her hasarsız yıl için %10 indirim (en fazla %50) |
| **Trafik** | Araç türüne göre taban prim: Otomobil 4.500 ₺, Kamyonet 6.000 ₺, Motosiklet 2.500 ₺, Kamyon 9.000 ₺ |
| **Konut** | `Metrekare × 12 ₺ × deprem katsayısı` (1. bölge 1,50 … 5. bölge 1,00); bina yaşı 20+ ise %15 ek |
