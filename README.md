# 🛡️ Sigorta Poliçe Yönetimi

**Nesne Yönelimli Programlama – Dönem Projesi**
**Öğrenci:** Muhammet Hasan Ali ÇOLAK · 363425016

Kasko, trafik ve konut poliçelerinin **prim hesabını**, **müşteri** ve **hasar** kayıtlarını yöneten
C# Windows Forms uygulaması. Proje; sınıf, kurucu, yıkıcı, kalıtım, çok şekillilik ve operatör yeniden
tanımlama konularını **SQL Server + DataGridView** ile birlikte uygular.
Ek olarak **telefon kamerasıyla hasar fotoğrafı yükleme** içerir. **Yapay zeka ile hasar ön analizi** planlanmıştır, henüz yapılmadı.

| | |
|---|---|
| **Dil / Platform** | C# · .NET Framework 4.8 · Windows Forms |
| **Veritabanı** | Microsoft SQL Server (`SigortaDB`) |
| **IDE** | Visual Studio |
| **Uygulama adı** | Sigorta360 (geçici ad) |
| **Güncel sürüm** | `surum-1.0` branch'i – Sürüm 1.0 (yerelde geliştiriliyor): iş kuralları, güvenlik, kayıt, ödemeler, bildirimler, kullanıcı yönetimi, müşteri paneli · `main` ve `v2` branch'leri – Sürüm 0.9 |

---

## 📅 Haftalık İlerleme

| Hafta | Konu | Teslim | Durum |
|---|---|---|---|
| **1** | Analiz, sınıf diyagramı, veritabanı tasarımı | Sınıf diyagramı + SQL script + boş proje iskeleti | ✅ Tamamlandı |
| **2** | Sınıflar, kurucular, veri erişimi | `VeriTabani` sınıfı, müşteri ve poliçe CRUD ekranları (DataGridView) | ✅ Tamamlandı |
| **3** | Kalıtım ve çok şekillilik | `Police` → `KaskoPolice` / `TrafikPolice` / `KonutPolice`, `virtual PrimHesapla()` | ✅ Tamamlandı |
| **4** | Operatörler ve kaynak temizliği | `Prim` operatörleri, `IDisposable`/yıkıcı + log, hasar onay/red ekranı | ✅ Tamamlandı (v2) |
| **5** | İş kuralları, raporlar, filtreleme + **yapay zeka ve telefon** | Raporlar, arama/filtre, doğrulamalar | ✅ Tamamlandı (v2) · telefon bağlantısı yapıldı, yapay zeka henüz yapılmadı |
| 6 | Test, dokümantasyon, sunum | Test senaryoları, rapor, demo | ⏳ |

---

## ✅ Hafta 1 Teslimleri

| Teslim | Dosya |
|---|---|
| Gereksinim özeti (roller, akış, ekranlar, iş kuralları) | [`docs/01-Gereksinim-Analizi.md`](docs/01-Gereksinim-Analizi.md) |
| Sınıf diyagramı + OOP konu–sınıf tablosu | [`docs/02-Sinif-Diyagrami.md`](docs/02-Sinif-Diyagrami.md) |
| ER diyagramı (PK/FK) | [`docs/03-ER-Diyagrami.md`](docs/03-ER-Diyagrami.md) |
| SQL scripti (güncel hâli: 14 tablo, 16 FK, örnek veriler) | [`Veritabani/SigortaDB.sql`](Veritabani/SigortaDB.sql) |
| Visual Studio çözümü (`Models`, `Data`, `Forms`) | [`SigortaPoliceYonetimi.sln`](SigortaPoliceYonetimi.sln) |

### Roller ve akış

- **Acente** → müşteri kaydı, poliçe düzenleme, ödeme alma, hasar bildirimi
- **Hasar uzmanı** → hasar inceleme, onay / red
- **Yönetici** → raporlar, tarifeler, kullanıcılar; diğer rollerin tüm işlemleri
- **Müşteri** → kendi poliçe, hasar ve ödemeleri; hasar bildirme, ön teklif

```
Müşteri → Poliçe düzenle (prim hesapla) → Ödeme → Hasar kaydı → Telefondan fotoğraf → (planlanan: yapay zeka ön analizi) → Uzman onay/red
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
    Musteriler   |o--o| Kullanicilar : hesabi
    Kullanicilar ||--o{ Onaylar : onaylar
    Kullanicilar ||--o{ DogrulamaKodlari : kodlari
    Kullanicilar ||--o{ Bildirimler : bildirimleri
    Policeler    ||--o{ TaksitPlani : taksitleri
    SigortaTurleri ||--o{ Policeler : turu
    SigortaTurleri ||--o{ PrimTarifeleri : tarifesi
    Kullanicilar |o--o{ QrOturumlari : onaylar
    Hasarlar     |o--o{ QrOturumlari : fotograf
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
| `virtual PrimHesapla()`, `virtual HasarKarsilanirMi()`, `virtual BilgiYaz()` → alt sınıflarda `override` (`HasarKarsilanirMi` yalnız Konut'ta) | Kasko: araç değeri × oran, hasarsızlık indirimi · Trafik: araç türü tavan primi × il × basamak · Konut: m² × birim bedel × binde oran, eski bina eki, muafiyet (güncel oranlar aşağıda, "Ek geliştirmeler"de) |
| Her poliçe türü için kurucuda zorunlu alan kontrolü (plaka, araç değeri, m², deprem risk grubu, tarih sırası...) | Alt sınıf kurucuları |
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
| Giriş ekranı (v2'de SHA-256, 1.0'da tuzlu PBKDF2 şifre özeti) ve rol bazlı menü (acente, hasar uzmanı, yönetici; 1.0'da müşteri) | `Forms/GirisForm`, [`Models/Kullanici.cs`](SigortaPoliceYonetimi/Models/Kullanici.cs) |
| Tema tüm formlarda (v0.7'de "Kurumsal lacivert"; 0.9'dan beri yeşil ve yalnız açık mod), sol menü ve özet ekranı | [`Forms/Tema.cs`](SigortaPoliceYonetimi/Forms/Tema.cs), [`docs/DESIGN.md`](docs/DESIGN.md) |

## ✅ Hafta 5 – İş kuralları ve raporlar (v2)

| Madde | Nerede? |
|---|---|
| Raporlar ekranı (menü: Raporlar, yönetici): üç sekme, her biri DataGridView | `Forms/RaporForm` |
| Müşteri bazlı poliçe ve prim raporu: poliçe sayısı, toplam prim, ödenen, kalan; seçilen müşterinin poliçeleri. Müşterinin primleri `Prim` `+` operatörüyle toplanır | [`Data/RaporIslemleri.cs`](SigortaPoliceYonetimi/Data/RaporIslemleri.cs) |
| Bitişi yaklaşan poliçeler: gün sayısı seçilebilir, süresi dolup yenilenmeyenler ayrıca gösterilir, kalan güne göre renk | `RaporIslemleri.BitisiYaklasanlar` |
| Hasar oranı raporu: türe göre onaylanan hasar ÷ toplam prim, genel toplam | `RaporIslemleri.HasarOraniRaporu` |
| Tür, müşteri ve tarihe göre filtre: poliçe listesine bitiş tarihi aralığı eklendi (aşırı yüklenmiş `Listele`) | `Forms/PoliceListeForm`, `PoliceIslemleri.Listele` |
| Doğrulama: bitiş tarihi başlangıçtan önce olamaz, TC algoritma kontrolü, ters tarih aralığı engeli | `Police.TarihleriAyarla`, `Musteri.TcGecerliMi` |

## ✨ Ek geliştirmeler (v2 ve 1.0)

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
| **İş kuralları (1.0):** prime etki eden bilgi değişmedikçe kayıtlı prim korunur; aynı plakaya aynı türde çakışan poliçe açılamaz; onaylanan hasarların toplamı teminatı aşamaz; kapsam dışı hasarı onaylamak için karar notu zorunludur; süresi içinde olan hasar bitişten sonra en çok 10 gün içinde bildirilebilir; iptal edilen poliçe geri açılamaz; poliçe yenileme | `Models/Police.cs`, `Models/Hasar.cs`, `Data/PoliceIslemleri.cs`, `Data/HasarIslemleri.cs` |
| **Güvenlik (1.0):** TC kimlik no veritabanında AES-256 ile şifreli, arama anahtarlı özetle yapılır, anahtar veritabanının dışında durur (`Data/TcSifreleme`, `Data/TcIslemleri`); tuzlu PBKDF2 şifre özeti (eski SHA-256 kayıtlar ilk başarılı girişte dönüşür); 5 hatalı denemede 15 dakika hesap kilidi (masaüstü ve telefonda ortak); veri değiştiren işlemlerde rol denetimi; TC ekranda ve çıktıda maskeli (veritabanında şifreli değil); telefon sayfalarında deneme sınırı | `Data/KullaniciIslemleri.cs`, `Models/Kullanici.cs`, `Models/Musteri.cs`, `Mobil/Program.cs` |
| **Kayıt ol, KVKK onayı ve şifre sıfırlama (1.0):** müşteri kendi hesabını açar; KVKK ve sözleşme onayı zorunludur ve kaydedilir; e-posta 6 haneli kodla doğrulanır; "Şifremi unuttum" aynı yolla çalışır. E-posta ayarı yoksa test modu: kod ekranda gösterilir, personel şifresi bu yolla sıfırlanamaz | `Forms/KayitForm.cs`, `Forms/KodDogrulamaForm.cs`, `Forms/SifreSifirlaForm.cs`, `Data/KayitIslemleri.cs`, `Data/DogrulamaIslemleri.cs`, `Data/EpostaGonderici.cs` |
| **Hesap işlemleri (1.0):** şifre değiştirme, giriş geçmişi, hesap silme isteği (istek yalnız işaretlenir, veri silinmez; 30 gün içinde giriş yapılırsa iptal olur) | `Data/HesapIslemleri.cs`, `Forms/HesapAyarlariPaneli.cs` |
| **Ödemeler (1.0):** kalan borcu taksitlere bölme (en çok 12), ödeme alma, geciken / bekleyen / bu ay tahsil edilen toplamları | `Models/Odeme.cs`, `Data/OdemeIslemleri.cs`, `Forms/OdemeListeForm.cs`, `Forms/TaksitPlaniForm.cs`, `Forms/OdemeAlForm.cs` |
| **Bildirimler (1.0):** zilde okunmamış sayısı; yeni hasar, hasar kararı, yaklaşan poliçe bitişi (30/7/1 gün), geciken taksit ve şifre değişikliği. Yalnız uygulama içi, e-posta gönderilmez | `Data/BildirimIslemleri.cs`, `Forms/BildirimPaneli.cs`, `Forms/TumBildirimlerForm.cs` |
| **Kullanıcı yönetimi (1.0):** yönetici personel hesabı açar ve kapatır, rol verir, kilidi kaldırır, şifre sıfırlar | `Data/KullaniciYonetimi.cs`, `Forms/KullaniciListeForm.cs` |
| **Müşteri paneli (1.0):** müşteri kendi poliçe, hasar ve ödemelerini görür, hasar bildirir, ön teklif alır; hesabını TC + poliçe no ile müşteri kaydına bağlar | `Data/MusteriPanelIslemleri.cs`, `Forms/MusteriOzetPaneli.cs`, `Forms/MusteriKayitlarPaneli.cs` |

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
| **Müşterinin telefondan hasar bildirimi** | Hasarlar → "Telefonla bildir (QR)"; müşteri TC + poliçe no ile doğrular, kameradan fotoğraf çeker, bildirir | `wwwroot/hasar.html`, `Mobil/Veri.cs` |
| **Hasara telefondan fotoğraf** | Hasar detayı → "Telefondan (QR)"; çekilen fotoğraflar o hasara anında eklenir | `wwwroot/foto.html` |

Yeni eklenen fotoğraflar veritabanında (`HasarFotograflari.Veri`) saklanır. Telefon sunucusu kapalıysa masaüstü uygulaması
`Mobil\SigortaPoliceYonetimi.Mobil.exe`'yi kendisi başlatır (kısayol sürümünde) ve kapanırken kendi başlattığını durdurur.

## 🤖 Yapay Zeka (henüz yapılmadı)

| Özellik | Açıklama |
|---|---|
| **Yapay zeka hasar analizi** | Planlanan: fotoğraftan hasar türü, şiddeti (Hafif / Orta / Ağır) ve tahmini tutar önerilecek, son kararı hasar uzmanı verecek. Veritabanı alanları hazır (`Hasarlar.Yz*`) ama bu alanları dolduran kod yok; dolu değerler örnek veridir. |

## 🗺️ Yol haritası (gelecek güncellemeler)

| Sürüm | Planlanan |
|---|---|
| ✅ **0.8** | Excel ve PDF çıktısı, QR + Bluetooth ile giriş (tamamlandı) |
| ✅ **0.9** | Modern SaaS görünüm: yuvarlak butonlar, renkli durum rozetleri, hesap menüsü (Hesap ayarları, Oturumu kapat), seçerek dışa aktarma (tamamlandı) |
| **1.0** | ✅ 1.0'da: e-posta ile giriş, müşteri kaydı, KVKK onayı, e-posta doğrulama kodu, şifremi unuttum, hesap kilidi, giriş geçmişi, şifre değiştirme, hesap silme isteği, TC maskeleme · Kalan: TC'nin veritabanında şifrelenmesi, tema seçimi |
| **1.1** | ✅ 1.0'da: müşteri paneli, profil tamamlama kartı, sigorta türü kartları, ön teklif · Kalan: kasko ek teminatları ve teklif karşılaştırma |
| **1.2** | ✅ 1.0'da: uygulama içi bildirimler, yenileme hatırlatması, ödemeler / taksit takibi · Kalan: e-posta ile bildirim |
| **1.3** | ✅ 1.0'da: kullanıcı yönetimi (yönetici) |

Ayrıntılar: [`docs/YOL_HARITASI.md`](docs/YOL_HARITASI.md)

---

## 🚀 Kurulum

1. **Gereksinimler:** Visual Studio (".NET masaüstü geliştirme" iş yükü), .NET Framework 4.8, SQL Server Express;
   telefon sayfaları için ayrıca .NET 10 SDK.
2. **Veritabanı:** `Veritabani/SigortaDB.sql` dosyasını SQL Server Management Studio'da açıp çalıştırın (F5).
   `SigortaDB` zaten kuruluysa script veriler silinmesin diye kendini durdurur; her şeyi silip sıfırdan kurmak için scriptin başındaki `SifirdanKur` satırı açılır.
   Eski bir `SigortaDB` kullanılıyorsa önce yedek alın, sonra verileri silmeden `Veritabani/Guncelleme_01_GoogleEposta.sql`, `Guncelleme_02_Bluetooth.sql` ve `Guncelleme_03.sql` sırayla çalıştırılır.
   03'ün içinde veritabanı adı yoktur: SSMS'te üstteki listeden `SigortaDB`'yi seçin ya da komut satırında adını verin:
   `sqlcmd -S SUNUCU_ADI -E -C -d SigortaDB -i Veritabani\Guncelleme_03.sql`
3. **Bağlantı dizesi:** `SigortaPoliceYonetimi/App.config` içindeki `Data Source` değerini kendi sunucunuza göre düzenleyin
   (`.\SQLEXPRESS` veya `(localdb)\MSSQLLocalDB`). Telefon projesinin bağlantı dizesi ayrıdır:
   `SigortaPoliceYonetimi.Mobil/appsettings.json` içindeki `Server` değeri de aynı sunucuyu göstermelidir.
4. **İsteğe bağlı ayarlar:** `SigortaPoliceYonetimi/GoogleGiris.ornek.config` dosyasını aynı klasöre `GoogleGiris.config` adıyla kopyalayın.
   Google ile giriş için `GoogleClientId` ve `GoogleClientSecret` ([`docs/GOOGLE_GIRIS.md`](docs/GOOGLE_GIRIS.md)), kodların e-postayla gitmesi için
   `EpostaAdres` ve `EpostaUygulamaSifresi` (Gmail uygulama şifresi) yazılır. E-posta ayarı yoksa uygulama test modunda çalışır: kod ekranda gösterilir.
   Bu dosya GitHub'a gönderilmez.
5. **Çalıştırma:** `SigortaPoliceYonetimi.sln` dosyasını Visual Studio ile açıp başlangıç projesi `SigortaPoliceYonetimi` iken **F5**'e basın.
6. **Telefon sayfaları:** F5 ile çalıştırırken telefon sunucusu ayrıca başlatılır: `dotnet run --project SigortaPoliceYonetimi.Mobil`.
   Telefon ve bilgisayar aynı Wi-Fi'da olmalı, Windows güvenlik duvarında 5080 portuna izin verilmelidir.

Demo kullanıcıları (şifre: `1234`):

| Kullanıcı | Rol | Görebildikleri |
|---|---|---|
| `acente` | Acente | Müşteriler, poliçeler (ekle/düzenle/sil/iptal/yenile), hasar bildirimi, ödemeler ve taksit planı |
| `uzman` | Hasar uzmanı | Poliçe listesi (salt okunur), prim listesi, hasar onay/red |
| `yonetici` | Yönetici | Tüm personel ekranları, raporlar, tarifeler ve kullanıcılar |

Müşteri rolü için hazır kullanıcı yoktur; giriş ekranındaki "Kayıt ol" ile hesap açılır.

---

## 📁 Klasör Yapısı

```
├── CLAUDE.md                     Proje kuralları (hocanın asgari koşulları dahil)
├── docs/                         Analiz, diyagramlar, plan, tasarım, aktivite günlüğü
│   └── hoca/                     Hocanın proje planı
├── Veritabani/                   SigortaDB.sql (sıfırdan kurulum) + Guncelleme_01, 02, 03 (eski veritabanı için)
├── SigortaPoliceYonetimi.sln     Visual Studio çözümü
├── SigortaPoliceYonetimi.Mobil/  Telefon sayfaları (ASP.NET Core, .NET 10)
└── SigortaPoliceYonetimi/
    ├── Models/                   Police (+3 alt sınıf), Musteri, Prim, Hasar, Odeme, Tarife, Kullanici/Oturum
    ├── Data/                     VeriTabani, *Islemleri sınıfları, LogYazici (IDisposable), RaporIslemleri
    ├── Forms/                    Windows Forms ekranları + Tema (yeşil, açık) + ortak parçalar + Logo
    ├── App.config                Bağlantı dizesi
    └── Program.cs                Giriş ekranı → ana menü
```
