# Sigorta360 – v2 Planı

**Hedef teslim:** 20 Aralık 2026 (en erken) · Ders günü: çarşamba · Geliştirme branch'i: `v2`
Hocanın 6 haftalık planı: [`hoca/proje-plani.md`](hoca/proje-plani.md). Hafta 1–3 v1'de tamamlandı (`main`).

## Takvim

| Tarih | İş | Hocanın planında |
|---|---|---|
| 10 Ara | Kurulum (SSMS), `v2` branch, veritabanı, CLAUDE.md / PLAN / DESIGN / GÜNLÜK | — |
| 11–12 Ara | `Prim` değer sınıfı ve operatörleri, `IDisposable` + log, hasar bildirimi ve onay/red ekranı, sigorta türlerini genişletilebilir yapma | Hafta 4 |
| 13 Ara | Giriş ekranı + rol bazlı menü (acente, hasar uzmanı, yönetici), turkuaz tema ve logo | Hafta 4–5 |
| 14–15 Ara | Raporlar (müşteri bazlı prim, bitişi yaklaşan, hasar oranı), arama/filtre, doğrulamalar | Hafta 5 |
| 16 Ara (çarşamba) | Derste ilerleme gösterimi | — |
| 16–18 Ara | Telefon: QR ile giriş + müşterinin fotoğraflı hasar bildirimi (mobil web sayfası) | Hocanın telefon şartı |
| 18–19 Ara | 20 maddelik test, kod temizliği, rapor, ekran görüntüleri, veritabanı yedeği, demo provası | Hafta 6 |
| 20 Ara | Teslim | — |

## Görevler

### Hafta 4 – Operatörler ve kaynak temizliği
- [x] `Prim` değer sınıfı: `+`, `-`, `*`, `<`, `>`, `==`, `!=` (müşteri bazlı toplam `Prim.Topla` ile raporda kullanılacak)
- [x] Hasar tutarı ile teminat karşılaştırması `<` / `>` ile (`HasarKarsilanirMi`)
- [x] Poliçe kapanırken `IDisposable` / yıkıcı ile log yaz (`LogYazici`, `PoliceIslemleri.IptalEt`)
- [x] Hasar bildirimi ve onay/red ekranı (`HasarListeForm`, `HasarDetayForm`)
- [x] Sigorta türleri genişletilebilir yapı (`SigortaTurleri` ve `PrimTarifeleri` tabloları)

### Hafta 5 – İş kuralları ve raporlar
- [x] Giriş ekranı ve rol bazlı menü (turkuaz tema da uygulandı)
- [x] Müşteri bazlı poliçe ve prim raporu; bitişi yaklaşan poliçeler (`RaporForm`)
- [x] Hasar oranı raporu
- [x] Tür, müşteri ve tarihe göre arama/filtre (poliçe listesine tarih aralığı)
- [x] Doğrulama: bitiş tarihi başlangıçtan önce olamaz, geçersiz TC

### Telefon bağlantısı (MVP)
- [x] QR ile giriş (`QrForm`, telefonda `/q/{token}`)
- [x] Müşteri telefondan hasar bildirir, kaza fotoğrafı yükler; masaüstü hasar ekranında görünür (+ mevcut hasara telefondan fotoğraf)

### Hafta 6 – Test, rapor ve sunum
- [ ] 20 maddelik test senaryosu
- [ ] Kod temizliği ve açıklama satırları
- [ ] Rapor: ER, sınıf diyagramı, ekran görüntüleri, OOP konu–sınıf tablosu
- [ ] Veritabanı yedeği ve 5–7 dakikalık demo

## Teslimden sonra (sırasıyla)
Ayrıntılı ve sürümlere ayrılmış plan: [`YOL_HARITASI.md`](YOL_HARITASI.md)

1. Yapay zeka özelliği (hoca 1 tane istiyor): hasar fotoğrafı ön analizi; veritabanında alanları hazır (`Hasarlar.Yz*`). Başka bir YZ fikri de olabilir.
2. ~~Gmail ile giriş~~ ✅ çalışıyor (Google Cloud projesi `sigorta360`, test modunda)
3. Parmak izi ile giriş
4. Ayrı admin paneli
5. Hasar uzmanının sahada telefon kullanması
6. ~~Gerçek piyasa prim değerleri~~ ✅ (`piyasa-degerleri`, Aralık 2026 tarifesi)
7. Yeni sigorta türleri (sağlık, DASK, seyahat...)
8. Web ve mobil sürüm, herkese açık yayın

## Notlar
- Ad (Sigorta360), renkler ve logo geçici; sonradan değişebilir. Google Play'de benzer adlı "Sigortam360" var, herkese açık yayında ad değiştirilmeli.
- e-Devlet ile giriş iptal (resmi kurum anlaşması gerekiyor).
- sigortam.net örnek alınır, kopyalanmaz. İlham: Poliçelerim, hasar anında hızlı ulaşım, Kasko Notum.
