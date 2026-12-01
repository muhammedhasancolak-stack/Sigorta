# 1. Gereksinim Analizi – Sigorta Poliçe Yönetimi

**Öğrenci:** Muhammet Hasan Ali ÇOLAK · 363425016
**Ders:** Nesne Yönelimli Programlama
**Teknolojiler:** C# · Windows Forms (.NET Framework 4.8) · SQL Server · DataGridView

## 1.1 Amaç

Bir sigorta acentesinde **kasko, trafik ve konut** poliçelerinin düzenlenmesini, poliçe türüne göre
**prim hesabını**, **müşteri** kayıtlarını ve poliçelere bağlı **hasar** bildirimlerini yöneten masaüstü uygulaması.
Uygulama ayrıca telefon kamerasıyla hasar fotoğrafı yüklemeyi ve bu fotoğrafların yapay zeka ile
ön değerlendirmesini destekleyecektir.

## 1.2 Kullanıcı Rolleri

| Rol | Yetkiler |
|---|---|
| **Acente** | Müşteri ekler/günceller, poliçe düzenler, prim hesaplatır, ödeme (taksit) alır, hasar bildirimi açar. |
| **Hasar Uzmanı** | Hasar kayıtlarını inceler, telefondan gelen fotoğrafları ve yapay zeka ön raporunu görür, hasarı **onaylar / reddeder**, onaylanan tutarı girer. |
| **Yönetici** | Tüm ekranlara erişir; kullanıcı yönetimi, raporlar (prim, hasar oranı, bitişi yaklaşan poliçeler) ve log kayıtlarını görür. |

## 1.3 Temel İş Akışı

```
Müşteri kaydı  →  Poliçe düzenle (tür seç → prim hesapla → kaydet)  →  Ödeme/taksit
                                         │
                                         ▼
                Hasar bildirimi  →  Telefondan fotoğraf  →  Yapay zeka ön analizi  →  Uzman onay / red
```

1. Acente müşteriyi TC kimlik no ile arar; yoksa yeni müşteri kaydı açar.
2. Poliçe türü seçilir (Kasko / Trafik / Konut); türe özel bilgiler girilir (araç değeri, plaka, m², deprem bölgesi...).
3. Sistem **çok şekilli** `PrimHesapla()` metodu ile primi hesaplar, poliçe kaydedilir.
4. Müşteri primi peşin veya taksitle öder; ödemeler poliçeye bağlanır.
5. Hasar olduğunda acente hasar kaydı açar; müşteri/eksper **telefon kamerasıyla** fotoğraf yükler.
6. Yapay zeka fotoğraftan hasar şiddeti ve tahmini tutar önerir; hasar uzmanı son kararı verir.

## 1.4 Ekranlar (Formlar)

| Ekran | Açıklama | Hafta |
|---|---|---|
| Giriş ekranı | Kullanıcı adı/şifre (ileride telefon parmak izi onayı) | 2 / 5 |
| Ana menü | Tüm modüllere erişim | 1 |
| Müşteri yönetimi | DataGridView ile listele, ekle/güncelle/sil, TC/ada göre ara | 2 |
| Poliçe listesi | DataGridView, tür/müşteri/tarihe göre filtre | 2 – 5 |
| Poliçe oluşturma | Türe göre dinamik alanlar, çok şekilli prim gösterimi | 3 |
| Hasar bildirimi ve onay/red | Hasar kaydı, fotoğraflar, yapay zeka önerisi, uzman kararı | 4 |
| Ödemeler | Taksit/ödeme kaydı | 4 |
| Raporlar | Müşteri bazlı prim raporu, hasar oranı, bitişi yaklaşan poliçeler | 5 |

## 1.5 İş Kuralları (özet)

- TC kimlik no 11 hane olmalı ve algoritma kontrolünden geçmelidir.
- Poliçe bitiş tarihi başlangıç tarihinden önce olamaz.
- Her poliçe türünün zorunlu alanları kurucuda kontrol edilir (ör. kaskoda plaka ve araç değeri).
- Kasko primi: araç değeri × oran, hasarsızlık yılı başına indirim.
- Trafik primi: araç türüne göre (otomobil, kamyonet, motosiklet...) taban prim.
- Konut primi: m² × birim fiyat × deprem bölgesi katsayısı.
- Hasar talep tutarı poliçe teminatını aşıyorsa uyarı verilir (`Prim` operatörleri `<` / `>` ile).
- Süresi dolmuş veya iptal edilmiş poliçeye hasar kaydı açılamaz.

## 1.6 Ek Özellikler (Hocanın istediği)

| Özellik | Açıklama |
|---|---|
| **Yapay zeka** | Hasar fotoğrafını analiz ederek hasar türü, şiddeti (Hafif/Orta/Ağır) ve tahmini onarım tutarı önerir; ayrıca müşteriye uygun poliçe/teminat önerisi verir. |
| **Telefon bağlantısı** | Masaüstü uygulama bir **QR kod** gösterir; telefon kameradan QR'ı okutup açılan sayfada **hasar fotoğrafını çeker ve doğrudan hasar kaydına yükler**. İleri aşamada telefonun parmak izi ile giriş onayı. |
