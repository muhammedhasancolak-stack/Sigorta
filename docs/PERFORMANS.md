# Sigorta360 – Performans ve Bellek Bulguları

Arayüz yenilenirken (0.9) ve sonrasında bakılacak performans, bellek ve kod temizliği notları.
Her adım bittikçe "Durum" sütunu güncellenir.

| # | Bulgu | Nerede | Etkisi | Ne yapılacak | Hangi adımda | Durum |
|---|---|---|---|---|---|---|
| 1 | DataGridView'lerde çift tamponlama (DoubleBuffered) kapalı | Tüm liste ve rapor tabloları (`Forms/Tema.cs` → `TabloBoya`) | Hap rozetler ve özel çizim eklenince kaydırırken titreme ve kasma | `TabloBoya` içinde tablolar için çift tamponlama açılır (tek yer, tüm tablolar) | 0.9 · Adım 4 (tablolar) | Düzeltildi (adım 4) |
| 2 | Kendi çizdiğimiz yeni kontrollerde çift tamponlama | Yuvarlak butonlar ve yeni kabuk parçaları | Çizim sırasında titreme | Kendi çizdiğimiz her kontrolde baştan açık olur | 0.9 · Adım 2–3 | Düzeltildi (butonlar, menü, hesap kartı, zil, kartlar) |
| 3 | Hücre biçimlendirmede her seferinde yeni yazı tipi oluşturuluyor | `Forms/RaporForm.cs:143` ve `:175` (`e.CellStyle.Font = new Font(...)`) | Tablo her çizildiğinde ve kaydırıldıkça gereksiz GDI nesnesi; Windows geç temizler | Yazı tipi bir kez oluşturulup tekrar kullanılır (`Tema.KalinYazi`) | 0.9 · Adım 4 | Düzeltildi (adım 4) |
| 4 | Yeni çizim kodunda yazı tipi, kalem ve fırçalar | Adım 2–6'da yazılacak `Paint` / `CellPainting` kodları | Tekrar tekrar oluşturulursa bellek ve GDI israfı | Sabit nesneler bir kez oluşturulur, geçiciler `using` ile kapatılır | 0.9 · Adım 2–6 | Düzeltildi (kapanış taraması; Paint kodlarında kapatılmayan nesne kalmadı) |
| 5 | Veritabanı bağlantıları | `Data/VeriTabani.cs` | Sorun yok: her sorgu `using` ile açılıp kapanıyor | Değişiklik gerekmez | — | Kontrol edildi |
| 6 | Form açılışında oluşturulan yazı tipleri | `AnaForm.cs:138, 186, 398`, `OzetPaneli.cs:47, 52, 189` | Sorun değil: form açılırken bir kez oluşturuluyor | Kapanış kontrolünde tekrar bakılır | 0.9 · Kapanış | Düzeltildi (Özet, Hesap ayarları ve ana pencerede ortak yazı tipi) |
| 7 | Sayfalama yok (tüm kayıtlar tek seferde yükleniyor) | Liste ekranları | Şu an 10 poliçe, 6 müşteri, 5 hasar: etkisi yok. Uygulama canlıda kullanıldıkça veri büyüyünce gerekecek | 50/100'erli sayfalama ya da sanal mod; arama, filtre ve "seçilenleri dışa aktar" ile birlikte tasarlanır | Sonra (yol haritası) | Bekliyor |
| 8 | Genel bellek ve kod temizliği kontrolü | Tüm proje | GDI nesneleri, `Dispose` edilmeyen nesneler, gereksiz döngüler | Kısa bir tarama yapılıp bulgular bu tabloya eklenir | 0.9 · Kapanış | Yapıldı; bulgular 9–14 |
| 9 | "Dışa aktar" menüsü, buton ikonları ve kutu kırpma bölgeleri kontrolle birlikte kapatılmıyordu | `Forms/DisariAktarma.cs`, `Forms/Tema.cs`, `Forms/Parcalar.cs` | Nesneler ancak çöp toplayıcı çalışınca kapanıyordu | Kontrolün `Disposed` olayında kapatılır | 0.9 · Kapanış | Düzeltildi |
| 10 | Seçim sütunu başlığı her çizimde tüm satırları tarıyordu | `Forms/SatirSecimi.cs` | Kayıt arttıkça gereksiz iş | İşaret yoksa taranmaz, sonuç belli olunca durur | 0.9 · Kapanış | Düzeltildi |
| 11 | Hasarlar'da her "Durum" hücresinde yeni yazı tipi; özet yenilenince eski yazılar kapanmıyordu | `Forms/HasarListeForm.cs`, `Forms/OzetPaneli.cs` | Gereksiz GDI nesnesi | Ortak yazı tipi, `Dispose` | 0.9 · Kapanış | Düzeltildi |
| 12 | QR resmi gösterilirken, PDF belgesi ise hiç kapatılmıyordu | `Forms/QrForm.cs`, `Forms/BelgePdf.cs` | Sunucu yanıt vermezse çizim hatası olabilirdi; bellek | Önce kutudan çıkarılıp kapatılır; `using` | 0.9 · Kapanış | Düzeltildi |
| 13 | Aynı veri iki kez okunuyordu | `Forms/HasarDetayForm.cs`, `Forms/RaporForm.cs` | Fazladan fotoğraf ve poliçe sorgusu | Tek seferde okunur | 0.9 · Kapanış | Düzeltildi |
| 14 | Ölçüm: 8 sayfa arasında 10 tur gezinme (çöp toplama sonrası) | Tüm sayfalar | GDI 48 → 48, USER 83 → 83; önceki sürümde de aynıydı, yani kalıcı bir sızıntı yoktu | — | 0.9 · Kapanış | Ölçüldü |
