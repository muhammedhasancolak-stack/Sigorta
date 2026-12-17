# Sigorta360 – Ajan Kayıtları

Alt ajanların (Sonnet) ve danışmanın (Fable) yaptıkları. Hata olursa takip ve kontrol için.
Ana oturumun (Opus) yaptıkları: [`GUNLUK.md`](GUNLUK.md).

| Tarih-saat | Ajan / model | Verilen görev | Yaptığı işlemler | Sonuç ve kontrol |
|---|---|---|---|---|
| 17.12.2026 17:10 | Danışman (advisor) | 0.8 Excel/PDF başlangıç planının kontrolü | Konuşma geçmişini inceledi; NuGet lisans/hedef bulgularını değerlendirdi | Öneriler: önce derlemeyi exit koduyla doğrula, branch aç; PDFsharp-MigraDoc-GDI `[6.2.4]` (6.5 AGPL); eski csproj'da PackageReference + `-restore`; SixLabors.Fonts lisansını kontrol et; Türkçe karakterli gerçek dosya üretip aç; DataGridView'den `FormattedValue` ile tek ortak dışa aktarıcı; yeni butonlar Tema'ya ve dar pencere kontrolü; tek poliçe/hasar PDF formatını Hiro'ya sor; masaüstü kopyasına yeni DLL'ler. Derleme exit=0 doğrulandı |
| 17.12.2026 17:21 | Danışman (advisor) | Excel/PDF işinin bitiş kontrolü | Commit'i, test çıktılarını ve günlük satırını inceledi | Buldukları: Prim listesi ve "seçili müşterinin poliçeleri" testte boş aktarılmıştı (test programı tarife yükleyicisini kurmamış, müşteri seçmemişti); ikinci tablo başlığında müşteri adı yoktu; Excel'de tarife saatleri düşüyordu. Hepsi düzeltildi ve yeniden test edildi (8 tablo dolu, Rapor0'da 2 sayfa/2 tablo). Tek poliçe/hasar PDF'i için formatın Hiro'ya sorulması önerildi |
