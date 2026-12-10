# Nesne Yönelimli Programlama – Haftalık Proje Planları

Her projede sınıf, kurucu, yıkıcı, çok şekillilik, operatör yeniden tanımlama ve kalıtım konularıyla SQL Server + DataGridView birlikte kullanılır.

## Genel Çerçeve

| Hafta | Ortak hedef | İlgili konu | Hafta sonunda teslim |
| :--- | :--- | :--- | :--- |
| **1** | Analiz, sınıf diyagramı, veritabanı tasarımı | Sınıf kavramı | Sınıf diyagramı + SQL script + boş proje iskeleti |
| **2** | Sınıfların yazılması, veri erişimi, ilk forms | Sınıf, kurucu fonksiyonlar | Çalışan CRUD ekranı (DataGridView ile listeleme) |
| **3** | Taban sınıf ve türetilmiş sınıflar | Kalıtım, çok şekillilik | Kalıtım hiyerarşisi + `virtual/override` metotlar çalışır durumda |
| **4** | Değer sınıfları, kaynak temizliği | Operatör yeniden tanımlama, yıkıcı fonksiyon | `+`, `-`, karşılaştırma operatörleri + `IDisposable`/yıkıcı örneği |
| **5** | İş kuralları, filtreleme, raporlama, doğrulama | Tüm konuların birleşimi | Tüm modüller çalışan sürüm |
| **6** | Test, hata düzeltme, dokümantasyon, sunum | — | Final kod + rapor + kısa demo |

### Her Proje İçin Asgari Teknik Koşullar
* En az 1 taban sınıf ve ondan türeyen en az 3 sınıf; taban sınıfta en az 2 `virtual` metot.
* En az 2 sınıfta aşırı yüklenmiş (overload) kurucu fonksiyon; kurucuda doğrulama (geçersiz veriye `ArgumentException`).
* En az 1 sınıfta yıkıcı (`~Sinif`) veya `IDisposable` ile bağlantı/kaynak temizliği ve log yazımı.
* En az 1 değer sınıfında (`Para`, `Sure`, `Agirlik` vb.) `+`, `-`, `==/!=` ve `</>` operatörlerinin yeniden tanımlanması.
* SQL Server'da en az 5 tablo, en az 2 yabancı anahtar ilişkisi; veri erişimi ayrı bir sınıfta (ör. `VeriTabani`).
* Listeleme için DataGridView, ekleme/güncelleme/silme için ayrı formlar; arama veya filtreleme en az bir ekranda.

---

# 18. Sigorta Poliçe Yönetimi

**Öğrenci:** MUHAMMET HASAN ALİ ÇOLAK · 363425016  
**Hedef:** Kasko, trafik ve konut poliçelerinin prim hesabını, müşteri ve hasar kayıtlarını yöneten sigorta uygulaması.

### Hafta 1 – Analiz ve veritabanı tasarımı
* [ ] Roller (acente, hasar uzmanı, yönetici) ve akışı (müşteri $\rightarrow$ poliçe düzenle $\rightarrow$ hasar kaydı) yaz.
* [ ] Sınıf diyagramı: `Police` (taban), `KaskoPolice`, `TrafikPolice`, `KonutPolice`, `Musteri`, `Hasar`, `Prim`.
* [ ] ER diyagramı: `Musteriler`, `Policeler` (Tur sütunlu), `Hasarlar`, `Odemeler`.
* [ ] SQL scriptini yaz; 6 müşteri, 10 poliçe, 4 hasar örnek verisi ekle.
* [ ] Çözüm iskeletini oluştur.

### Hafta 2 – Sınıflar, kurucular ve veri erişimi
* [ ] `VeriTabani` sınıfı ve parametreli sorgular.
* [ ] `Musteri` sınıfı: `Musteri(ad, tc)` ve `Musteri(ad, tc, telefon, adres)` kurucuları.
* [ ] Poliçe listeleme formu (DataGridView, ekle/güncelle/sil).
* [ ] Müşteri yönetim formu.

### Hafta 3 – Kalıtım ve çok şekillilik
* [ ] `Police` taban sınıfından `KaskoPolice`, `TrafikPolice`, `KonutPolice` türet.
* [ ] `virtual PrimHesapla()` metodunu `override` et (kaskoda araç değeri ve hasarsızlık indirimi, trafikte araç türü, konutta $\text{m}^2$ ve deprem bölgesi).
* [ ] Her poliçe türü için kurucuda zorunlu alan kontrolü.
* [ ] Poliçe oluşturma formu: `List<Police>` ile çok şekilli prim gösterimi.

### Hafta 4 – Operatörler ve kaynak temizliği
* [ ] `Prim` sınıfında `+`, `-`, `*`, `<`, `>`, `==`, `!=` operatörlerini yaz; müşterinin tüm poliçe primlerini `+` ile topla.
* [ ] Hasar tutarı ile teminat karşılaştırması için `</>` kullan.
* [ ] Poliçe kapanırken `IDisposable`/yıkıcı ile log yaz.
* [ ] Hasar bildirimi ve onay/red ekranı.

### Hafta 5 – İş kuralları ve raporlar
* [ ] Müşteri bazlı poliçe ve prim raporu; bitişi yaklaşan poliçeler listesi.
* [ ] Hasar oranı raporu.
* [ ] Tür, müşteri ve tarihe göre arama/filtre.
* [ ] Doğrulama: bitiş tarihi başlangıçtan önce olamaz, geçersiz TC.

### Hafta 6 – Test, rapor ve sunum
* [ ] 20 maddelik test senaryosu.
* [ ] Kod temizliği ve açıklama satırları.
* [ ] Rapor: ER, sınıf diyagramı, ekran görüntüleri, OOP konu-sınıf tablosu.
* [ ] Veritabanı yedeği ve 5–7 dakikalık demo.