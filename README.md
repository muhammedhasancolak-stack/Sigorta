# 🛡️ Sigorta Poliçe Yönetimi

**Nesne Yönelimli Programlama – Dönem Projesi**
**Öğrenci:** Muhammet Hasan Ali ÇOLAK · 363425016

Kasko, trafik ve konut poliçelerinin **prim hesabını**, **müşteri** ve **hasar** kayıtlarını yöneten
C# Windows Forms uygulaması. Proje; sınıf, kurucu, yıkıcı, kalıtım, çok şekillilik ve operatör yeniden
tanımlama konularını **SQL Server + DataGridView** ile birlikte uygular.
Ek olarak **telefon kamerasıyla hasar fotoğrafı yükleme** ve **yapay zeka ile hasar ön analizi** içerir.

| | |
|---|---|
| **Dil / Platform** | C# · .NET Framework 4.8 · Windows Forms |
| **Veritabanı** | Microsoft SQL Server (`SigortaDB`) |
| **IDE** | Visual Studio |
| **Uygulama adı** | Sigorta360 (geçici ad) |
| **Güncel sürüm** | `gorunum-saas` branch'i – Sürüm 0.9 (yeşil görünüm, yeni sol menü ve hesap menüsü, seçerek dışa aktarma) · `v2` ve `main` branch'lerinde Sürüm 0.8 (Excel/PDF çıktısı, QR + Bluetooth ile giriş) |

---

## 📅 Haftalık İlerleme

| Hafta | Konu | Teslim | Durum |
|---|---|---|---|
| **1** | Analiz, sınıf diyagramı, veritabanı tasarımı | Sınıf diyagramı + SQL script + boş proje iskeleti | ✅ Tamamlandı |
| **2** | Sınıflar, kurucular, veri erişimi | `VeriTabani` sınıfı, müşteri ve poliçe CRUD ekranları (DataGridView) | ✅ Tamamlandı |
| **3** | Kalıtım ve çok şekillilik | `Police` → `KaskoPolice` / `TrafikPolice` / `KonutPolice`, `virtual PrimHesapla()` | ✅ Tamamlandı |
| **4** | Operatörler ve kaynak temizliği | `Prim` operatörleri, `IDisposable`/yıkıcı + log, hasar onay/red ekranı | ✅ Tamamlandı (v2) |
| **5** | İş kuralları, raporlar, filtreleme + **yapay zeka ve telefon** | Raporlar, arama/filtre, doğrulamalar | ✅ Tamamlandı (v2) · telefon ve yapay zeka sonraki adımda |
| 6 | Test, dokümantasyon, sunum | Test senaryoları, rapor, demo | ⏳ |

---

## ✅ Hafta 1 Teslimleri

| Teslim | Dosya |
|---|---|
| Gereksinim özeti (roller, akış, ekranlar, iş kuralları) | [`docs/01-Gereksinim-Analizi.md`](docs/01-Gereksinim-Analizi.md) |
| Sınıf diyagramı + OOP konu–sınıf tablosu | [`docs/02-Sinif-Diyagrami.md`](docs/02-Sinif-Diyagrami.md) |
| ER diyagramı (PK/FK) | [`docs/03-ER-Diyagrami.md`](docs/03-ER-Diyagrami.md) |
| SQL scripti (7 tablo, 7 FK, örnek veriler) | [`Veritabani/SigortaDB.sql`](Veritabani/SigortaDB.sql) |
| Visual Studio çözümü (`Models`, `Data`, `Forms`) | [`SigortaPoliceYonetimi.sln`](SigortaPoliceYonetimi.sln) |

### Roller ve akış

- **Acente** → müşteri kaydı, poliçe düzenleme, ödeme alma
- **Hasar uzmanı** → hasar inceleme, onay / red
- **Yönetici** → raporlar, kullanıcılar, loglar

```
Müşteri → Poliçe düzenle (prim hesapla) → Ödeme → Hasar kaydı → Telefondan fotoğraf → Yapay zeka analizi → Uzman onay/red
```

### Sınıf hiyerarşisi (özet)

```mermaid
classDiagram
    Police <|-- KaskoPolice
    Police <|-- TrafikPolice
    Police <|-- KonutPolice
    Musteri "1" --> "0..*" Police
    Police "1" --> "0..*" Hasar
    Police ..> Prim
    class Police {
        <<abstract>>
        +virtual PrimHesapla() Prim
        +virtual HasarKarsilanirMi(Prim tutar) bool
        +virtual BilgiYaz() string
    }
    class Prim {
        +decimal Tutar
        +Operatorler() toplama cikarma carpma karsilastirma
    }
```

Ayrıntılı diyagram için: [`docs/02-Sinif-Diyagrami.md`](docs/02-Sinif-Diyagrami.md)

### Veritabanı (özet)

```mermaid
erDiagram
    Kullanicilar ||--o{ Policeler : duzenler
    Musteriler   ||--o{ Policeler : sahiptir
    Policeler    ||--o{ Hasarlar : icerir
    Policeler    ||--o{ Odemeler : odenir
    Hasarlar     ||--o{ HasarFotograflari : fotograflari
    Kullanicilar ||--o{ Hasarlar : degerlendirir
    Kullanicilar ||--o{ Loglar : islem
```

Örnek veriler: **6 müşteri**, **10 poliçe** (4 kasko, 3 trafik, 3 konut), **4 hasar**, 14 ödeme, 3 kullanıcı.

---

## ✅ Hafta 2 – Sınıflar, kurucular ve veri erişimi

| Madde | Nerede? |
|---|---|
| `VeriTabani` sınıfı: bağlantı dizesi, parametreli `ExecuteQuery` / `ExecuteNonQuery` / `ExecuteScalar` | [`Data/VeriTabani.cs`](SigortaPoliceYonetimi/Data/VeriTabani.cs) |
| `Musteri` sınıfı: aşırı yüklenmiş kurucular `Musteri(ad, soyad, tc)` ve `Musteri(ad, soyad, tc, telefon, adres)`; geçersiz veride `ArgumentException` (TC algoritması, telefon, e-posta) | [`Models/Musteri.cs`](SigortaPoliceYonetimi/Models/Musteri.cs) |
| Müşteri yönetim formu: DataGridView ile listeleme + ad/TC araması, ayrı ekleme/güncelleme formu, silme | `Forms/MusteriListeForm`, `Forms/MusteriDetayForm` |
| Poliçe listeleme formu: DataGridView, türe göre filtre, arama, silme | `Forms/PoliceListeForm` |

## ✅ Hafta 3 – Kalıtım ve çok şekillilik

| Madde | Nerede? |
|---|---|
| `Police` taban sınıfı ve 3 türetilmiş sınıf | [`Models/Police.cs`](SigortaPoliceYonetimi/Models/Police.cs), `KaskoPolice.cs`, `TrafikPolice.cs`, `KonutPolice.cs` |
| `virtual PrimHesapla()`, `virtual HasarKarsilanirMi()`, `virtual BilgiYaz()` → alt sınıflarda `override` | Kasko: araç değeri × %2,5, hasarsızlık indirimi · Trafik: araç türüne göre · Konut: m² × deprem katsayısı, eski bina eki, muafiyet |
| Her poliçe türü için kurucuda zorunlu alan kontrolü (plaka, araç değeri, m², deprem bölgesi, tarih sırası...) | Alt sınıf kurucuları |
| Veritabanındaki `Tur` değerine göre doğru nesneyi üreten fabrika metodu | [`Models/PoliceFabrikasi.cs`](SigortaPoliceYonetimi/Models/PoliceFabrikasi.cs) |
| Poliçe oluşturma/düzenleme formu: türe göre alanlar, çok şekilli prim hesabı | `Forms/PoliceDetayForm` |
| `List<Police>` üzerinde döngüyle çok şekilli prim ve hasar kontrolü | `Forms/PrimListesiForm` (sol menü: Prim listesi) |

## ✅ Hafta 4 – Operatörler ve kaynak temizliği (v2)

| Madde | Nerede? |
|---|---|
| `Prim` değer sınıfı: `+`, `-`, `*`, `<`, `>`, `<=`, `>=`, `==`, `!=`; iki kurucu, negatif tutar engeli. `PrimHesapla()` artık `Prim` döndürür | [`Models/Prim.cs`](SigortaPoliceYonetimi/Models/Prim.cs) |
| Hasar tutarı ile teminat karşılaştırması `<` / `>` ile (`HasarKarsilanirMi(Prim)`, `Hasar.TeminatiAsiyor`) | `Models/Police.cs`, [`Models/Hasar.cs`](SigortaPoliceYonetimi/Models/Hasar.cs) |
| `IDisposable` + yıkıcı (`~LogYazici`): bağlantıyı açık tutan log sınıfı; poliçe kapanırken (iptal) `using` ile log yazılır | [`Data/LogYazici.cs`](SigortaPoliceYonetimi/Data/LogYazici.cs), `PoliceIslemleri.IptalEt` |
| Hasar bildirimi ve onay/red ekranı: liste (durum filtresi, arama), bildirim, fotoğraf, uzman kararı | `Forms/HasarListeForm`, `Forms/HasarDetayForm` |
| Giriş ekranı (SHA-256 şifre) ve rol bazlı menü (acente, hasar uzmanı, yönetici) | `Forms/GirisForm`, [`Models/Kullanici.cs`](SigortaPoliceYonetimi/Models/Kullanici.cs) |
| Tema tüm formlarda (v0.7'de "Kurumsal lacivert", açık/koyu mod, sol menü ve özet ekranı) | [`Forms/Tema.cs`](SigortaPoliceYonetimi/Forms/Tema.cs), [`docs/DESIGN.md`](docs/DESIGN.md) |

## ✅ Hafta 5 – İş kuralları ve raporlar (v2)

| Madde | Nerede? |
|---|---|
| Raporlar ekranı (menü: Raporlar, yönetici): üç sekme, her biri DataGridView | `Forms/RaporForm` |
| Müşteri bazlı poliçe ve prim raporu: poliçe sayısı, toplam prim, ödenen, kalan; seçilen müşterinin poliçeleri. Müşterinin primleri `Prim` `+` operatörüyle toplanır | [`Data/RaporIslemleri.cs`](SigortaPoliceYonetimi/Data/RaporIslemleri.cs) |
| Bitişi yaklaşan poliçeler: gün sayısı seçilebilir, süresi dolup yenilenmeyenler ayrıca gösterilir, kalan güne göre renk | `RaporIslemleri.BitisiYaklasanlar` |
| Hasar oranı raporu: türe göre onaylanan hasar ÷ toplam prim, genel toplam | `RaporIslemleri.HasarOraniRaporu` |
| Tür, müşteri ve tarihe göre filtre: poliçe listesine bitiş tarihi aralığı eklendi (aşırı yüklenmiş `Listele`) | `Forms/PoliceListeForm`, `PoliceIslemleri.Listele` |
| Doğrulama: bitiş tarihi başlangıçtan önce olamaz, TC algoritma kontrolü, ters tarih aralığı engeli | `Police.TarihleriAyarla`, `Musteri.TcGecerliMi` |

## ✨ Ek geliştirmeler (v2)

| Özellik | Nerede? |
|---|---|
| **Gerçek piyasa değerleriyle prim (Aralık 2026):** Kasko araç değerinin %3,5'i + hasarsızlık indirimi; Trafik SEDDK tavan primi × il × basamak (0-8); Konut DASK birim bedeli ve binde oranı (risk grubu 1-7, yapı tarzı) | [`Models/Tarife.cs`](SigortaPoliceYonetimi/Models/Tarife.cs), `KaskoPolice`, `TrafikPolice`, `KonutPolice` |
| Piyasa değerleri kodda değil **`PrimTarifeleri`** tablosunda; yönetici **Tarifeler** ekranından günceller (kayıtlı poliçelerin primi değişmez) | `Data/TarifeIslemleri.cs`, `Forms/TarifeForm` |
| **Genişletilebilir sigorta türleri:** türler ve poliçe no ön ekleri `SigortaTurleri` tablosunda | `Veritabani/SigortaDB.sql` |
| **Google (Gmail) ile giriş:** OAuth 2.0, kurulum için [`docs/GOOGLE_GIRIS.md`](docs/GOOGLE_GIRIS.md) | `Data/GoogleGiris.cs` |
| **Excel ve PDF çıktısı (0.8):** tüm listeler ve 3 rapor "Dışa aktar" ile Excel/PDF; tek poliçe belgesi ve hasar dosyası (fotoğraflı) PDF | `Forms/DisariAktarma.cs`, `Forms/BelgePdf.cs` |
| **QR + Bluetooth ile giriş (0.8):** QR telefonda onaylanır, ardından kullanıcının bağlı telefonunun Bluetooth ile yakında olduğu kontrol edilir; telefon Hesap ayarları'ndaki "Telefonumu bağla" ile bağlanır | `Data/BluetoothYakinlik.cs`, `Forms/TelefonBaglaForm.cs` |
| **Yeni görünüm (0.9):** yeşil açık tema, yuvarlak butonlar ve giriş kutuları, tablolarda renkli durum rozetleri, gruplu sol menü, kart düzeninde poliçe / müşteri / hasar pencereleri, Özet'te poliçe dağılımı grafiği | `Forms/Tema.cs`, `Forms/Parcalar.cs`, `Forms/AnaForm.cs`, `Forms/OzetPaneli.cs` |
| **Hesap menüsü ve Hesap ayarları (0.9):** sol alttaki hesap kartından açılır; Google hesabı ve telefon bağlama bu sayfadadır | `Forms/HesapKarti.cs`, `Forms/HesapAyarlariPaneli.cs` |
| **Seçerek dışa aktarma (0.9):** liste, tarife ve rapor tablolarında satırlar kutucukla işaretlenir; işaretli satır varsa o tablodan Excel/PDF'e yalnız işaretliler yazılır | `Forms/SatirSecimi.cs`, `Forms/DisariAktarma.cs` |

> Tarife değerleri haber ve karşılaştırma sitelerinden derlenmiştir; resmî SEDDK ve DASK tablolarıyla doğrulanmalıdır.
> Kaynaklar Tarifeler ekranındaki "Kaynak" sütununda yazar.

Ayrıntılı ilerleme: [`docs/GUNLUK.md`](docs/GUNLUK.md) · Plan: [`docs/PLAN.md`](docs/PLAN.md)

---

## 📱 Telefon Bağlantısı (v2)

Telefon sayfaları ayrı bir ASP.NET Core projesidir (`SigortaPoliceYonetimi.Mobil`, .NET 10). Bilgisayarda 5080 portunda
çalışır; aynı Wi-Fi'daki telefon kamerasıyla QR okutarak açar. Masaüstü uygulamasıyla aynı `SigortaDB`'yi kullanır.

| Özellik | Nasıl? | Nerede? |
|---|---|---|
| **QR ile giriş** (WhatsApp Web gibi) | Giriş ekranı → "Telefonla giriş (QR + Bluetooth)"; telefonda kullanıcı bilgileriyle onaylanıp Bluetooth kontrolü geçilince masaüstü oturumu açılır (hesaba bağlı telefon yoksa uyarıyla geçilir). Kod 2 dk geçerli, tek kullanımlık | `Forms/QrForm`, `Data/QrIslemleri.cs`, `wwwroot/qgiris.html` |
| **Müşterinin telefondan hasar bildirimi** | Hasarlar → "Telefonla Bildir (QR)"; müşteri TC + poliçe no ile doğrular, kameradan fotoğraf çeker, bildirir | `wwwroot/hasar.html`, `Mobil/Veri.cs` |
| **Hasara telefondan fotoğraf** | Hasar detayı → "Telefondan (QR)"; çekilen fotoğraflar o hasara anında eklenir | `wwwroot/foto.html` |

Fotoğraflar veritabanında (`HasarFotograflari.Veri`) saklanır. Telefon sunucusu kapalıysa masaüstü uygulaması
`Mobil\SigortaPoliceYonetimi.Mobil.exe`'yi kendisi başlatır (kısayol sürümünde).

## 🤖 Yapay Zeka (sıradaki adım)

| Özellik | Açıklama |
|---|---|
| **Yapay zeka hasar analizi** | Fotoğraftan hasar türü, şiddeti (Hafif / Orta / Ağır) ve tahmini tutar önerilir; hasar uzmanı son kararı verir. Veritabanı alanları hazır (`Hasarlar.Yz*`). |

## 🗺️ Yol haritası (gelecek güncellemeler)

| Sürüm | Planlanan |
|---|---|
| ✅ **0.8** | Excel ve PDF çıktısı, QR + Bluetooth ile giriş (tamamlandı) |
| ✅ **0.9** | Modern SaaS görünüm: yuvarlak butonlar, renkli durum rozetleri, hesap menüsü (Hesap ayarları, Oturumu kapat), seçerek dışa aktarma (tamamlandı) |
| **1.0** | E-posta ile giriş, müşteri kaydı, KVKK onayı, e-posta doğrulama kodu, şifremi unuttum, hesap kilidi, TC şifreleme, şifre değiştirme, tema seçimi ve hesap silme |
| **1.1** | Müşteri paneli: profil tamamlama kartı, sigorta türü kartları, kasko seçenekleri ve teklif |
| **1.2** | Bildirimler (e-posta ve uygulama içi), yenileme hatırlatması, ödemeler / taksit takibi |
| **1.3** | Kullanıcı yönetimi (yönetici paneli) |

Ayrıntılar: [`docs/YOL_HARITASI.md`](docs/YOL_HARITASI.md)

---

## 🚀 Kurulum

1. **Veritabanı:** `Veritabani/SigortaDB.sql` dosyasını SQL Server Management Studio'da açıp çalıştırın (F5).
   Eski bir `SigortaDB` kullanılıyorsa verileri silmeden `Veritabani/Guncelleme_01_GoogleEposta.sql` ve `Guncelleme_02_Bluetooth.sql` sırayla çalıştırılır.
2. **Bağlantı dizesi:** `SigortaPoliceYonetimi/App.config` içindeki `Data Source` değerini kendi sunucunuza göre düzenleyin
   (`.\SQLEXPRESS` veya `(localdb)\MSSQLLocalDB`).
3. **Çalıştırma:** `SigortaPoliceYonetimi.sln` dosyasını Visual Studio ile açıp **F5**'e basın.

Demo kullanıcıları (şifre: `1234`):

| Kullanıcı | Rol | Görebildikleri |
|---|---|---|
| `acente` | Acente | Müşteriler, poliçeler (ekle/düzenle/sil/iptal), hasar bildirimi |
| `uzman` | Hasar uzmanı | Poliçe listesi (salt okunur), hasar onay/red |
| `yonetici` | Yönetici | Tüm ekranlar ve raporlar |

---

## 📁 Klasör Yapısı

```
├── CLAUDE.md                     Proje kuralları (hocanın asgari koşulları dahil)
├── docs/                         Analiz, diyagramlar, plan, tasarım, aktivite günlüğü
│   └── hoca/                     Hocanın proje planı
├── Veritabani/SigortaDB.sql      Veritabanı scripti
├── SigortaPoliceYonetimi.sln     Visual Studio çözümü
└── SigortaPoliceYonetimi/
    ├── Models/                   Police (+3 alt sınıf), Musteri, Prim, Hasar, Kullanici/Oturum
    ├── Data/                     VeriTabani, *Islemleri sınıfları, LogYazici (IDisposable), RaporIslemleri
    ├── Forms/                    Windows Forms ekranları + Tema (yeşil, açık) + ortak parçalar + Logo
    ├── App.config                Bağlantı dizesi
    └── Program.cs                Giriş ekranı → ana menü
```
