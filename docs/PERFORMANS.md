# Sigorta360 – Performans ve Bellek Bulguları

Arayüz yenilenirken (0.9) ve sonrasında bakılacak performans, bellek ve kod temizliği notları.
Her adım bittikçe "Durum" sütunu güncellenir.

| # | Bulgu | Nerede | Etkisi | Ne yapılacak | Hangi adımda | Durum |
|---|---|---|---|---|---|---|
| 1 | DataGridView'lerde çift tamponlama (DoubleBuffered) kapalı | Tüm liste ve rapor tabloları (`Forms/Tema.cs` → `TabloBoya`) | Hap rozetler ve özel çizim eklenince kaydırırken titreme ve kasma | `TabloBoya` içinde tablolar için çift tamponlama açılır (tek yer, tüm tablolar) | 0.9 · Adım 4 (tablolar) | Düzeltildi (adım 4) |
| 2 | Kendi çizdiğimiz yeni kontrollerde çift tamponlama | Yuvarlak butonlar ve yeni kabuk parçaları | Çizim sırasında titreme | Kendi çizdiğimiz her kontrolde baştan açık olur | 0.9 · Adım 2–3 | Düzeltildi (butonlar, menü, hesap kartı, zil, kartlar) |
| 3 | Hücre biçimlendirmede her seferinde yeni yazı tipi oluşturuluyor | `Forms/RaporForm.cs:143` ve `:175` (`e.CellStyle.Font = new Font(...)`) | Tablo her çizildiğinde ve kaydırıldıkça gereksiz GDI nesnesi; Windows geç temizler | Yazı tipi bir kez oluşturulup tekrar kullanılır (`Tema.KalinYazi`) | 0.9 · Adım 4 | Düzeltildi (adım 4) |
| 4 | Yeni çizim kodunda yazı tipi, kalem ve fırçalar | Adım 2–6'da yazılacak `Paint` / `CellPainting` kodları | Tekrar tekrar oluşturulursa bellek ve GDI israfı | Sabit nesneler bir kez oluşturulur, geçiciler `using` ile kapatılır | 0.9 · Adım 2–6 | Bekliyor |
| 5 | Veritabanı bağlantıları | `Data/VeriTabani.cs` | Sorun yok: her sorgu `using` ile açılıp kapanıyor | Değişiklik gerekmez | — | Kontrol edildi |
| 6 | Form açılışında oluşturulan yazı tipleri | `AnaForm.cs:138, 186, 398`, `OzetPaneli.cs:47, 52, 189` | Sorun değil: form açılırken bir kez oluşturuluyor | Kapanış kontrolünde tekrar bakılır | 0.9 · Kapanış | Bekliyor |
| 7 | Sayfalama yok (tüm kayıtlar tek seferde yükleniyor) | Liste ekranları | Şu an 10 poliçe, 6 müşteri, 5 hasar: etkisi yok. Uygulama canlıda kullanıldıkça veri büyüyünce gerekecek | 50/100'erli sayfalama ya da sanal mod; arama, filtre ve "seçilenleri dışa aktar" ile birlikte tasarlanır | Sonra (yol haritası) | Bekliyor |
| 8 | Genel bellek ve kod temizliği kontrolü | Tüm proje | GDI nesneleri, `Dispose` edilmeyen nesneler, gereksiz döngüler | Kısa bir tarama yapılıp bulgular bu tabloya eklenir | 0.9 · Kapanış | Bekliyor |
