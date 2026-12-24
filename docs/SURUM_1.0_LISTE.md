# Sigorta360 – Sürüm 1.0 Eksik, Hata ve İyileştirme Listesi

23 Aralık 2026'da 5 denetim ajanı (Opus 5.6) projeyi yalnız okuyarak inceledi; tekrar eden bulgular birleştirildi. Uygulama `surum-1.0` branch'inde (ilk adı `v3`).
Önem: **Y** yüksek, **O** orta, **D** düşük. Her tur bittikçe "Durum" sütunu güncellenir.

## 1. İş kuralları ve veri

| # | Önem | Bulgu | Ne yapılacak | Tur | Durum |
|---|---|---|---|---|---|
| V1 | Y | Kayıtlı poliçede herhangi bir düzenleme primi (konutta teminatı da) güncel tarifeyle değiştiriyor | Prime etki eden alan değişmediyse kayıtlı prim korunur; değiştiyse "eski prim → yeni prim" onayı | 1 | ✅ Yapıldı |
| V2 | Y | Tarifede "0.95" yazınca 95 kaydediliyor; sınır ve onay yok | Nokta/virgül doğru okunur, parametreye göre aralık, "eski → yeni" onayı | 1 | ✅ Yapıldı |
| V3 | Y | Süresi dolan poliçe "Aktif" görünüyor; Özet ile raporlar farklı sayı veriyor | Durum tarihten türetilir, tüm ekranlar aynı tanımı kullanır | 1 | ✅ Yapıldı |
| V4 | Y | İptal, düzenleme ekranındaki durum kutusundan neden sorulmadan yapılıp geri alınabiliyor | Durum salt okunur; iptal yalnız "Poliçeyi iptal et" ile; iptal/dolmuş poliçe salt okunur açılır | 1 | ✅ Yapıldı |
| V5 | Y | Muafiyet altındaki ya da iptal poliçedeki hasar onaylanabiliyor | Kapsam hasar tarihine göre bakılır; kapsam dışıysa uyarı ve zorunlu karar notu | 1 | ✅ Yapıldı |
| V6 | Y | Aynı poliçede onaylanan hasarların toplamı teminatı aşabiliyor | Kalan teminat sınır olur | 1 | ✅ Yapıldı |
| V7 | Y | Aynı plakaya aynı türde çakışan aktif poliçe açılabiliyor; plaka boşluklu/boşluksuz karışık | Çakışma engellenir; plaka tek biçimde yazılır ve aranır | 1 | ✅ Yapıldı |
| V8 | Y | Yetki yalnız düğme gizleyerek sağlanıyor; uzman çift tıklayınca poliçe düzenleyebiliyor | Yazan metotlarda rol denetimi (`Oturum.YetkiIste`) | 1 | ✅ Yapıldı |
| V9 | O | Hasar/karar/iptal kaydında işlem (transaction) yok; log hatası kaydı başarısız gösteriyor | Tek işlemde yazma; log hatası ana işi bozmaz | 1 | ✅ Yapıldı |
| V10 | O | Poliçe no formda üretiliyor: iki acente aynı numarayı alır, 9999'dan sonra bozulur | Numara kaydederken üretilir, çakışmada yeniden denenir | 1 | ✅ Yapıldı |
| V11 | O | Süresi içinde olmuş hasar, poliçe bitince bildirilemiyor | Hasar tarihine göre denetim; bitişten sonra 10 gün bildirim süresi | 1 | ✅ Yapıldı |
| V12 | O | Poliçe başlangıcı/süresi sınırsız; başlangıç değişince bitiş kaymıyor | Bitiş +1 yıl gelir; geriye dönük ve 1 yıldan farklı sürede uyarı | 1 | ✅ Yapıldı |
| V13 | O | Poliçe ve müşteri ekleme/güncelleme/silme loglanmıyor; 0 satır güncellense de "kaydedildi" | Log ve etkilenen satır denetimi | 1 | ✅ Yapıldı |
| V14 | O | Masaüstünden eklenen fotoğraf yalnız o bilgisayarın klasöründe | Veritabanına yazılır (telefondaki gibi) | 1 | ✅ Yapıldı |
| V15 | O | Bina yaşı sabit saklandığı için yıl değişince prim kayıyor | `YapimYili` sütunu | 1 | ✅ Yapıldı |
| V16 | O | Trafik teminatı ve konut muafiyeti kodda sabit | Tarife tablosundan okunur | 1 | ✅ Yapıldı |
| V17 | D | Hasar oranı raporu iptal poliçedeki ödenmiş hasarı saymıyor; türler sabit yazılı | Ödenen hasar her durumda sayılır, türler tablodan | 1 | ✅ Yapıldı |
| V18 | D | Tek bozuk kayıt Prim listesini tamamen kapatıyor; aramada `%` ve `_` joker | Satır bazında yakalama; kaçış | 1 | ✅ Yapıldı |
| V19 | O | `SigortaDB.sql` uyarısız tüm veriyi siliyor; güncelleme scriptlerinde veritabanı adı sabit | Onay koruması; yeni script `USE` içermez | 0 | ✅ Yapıldı |
| V20 | D | Yabancı anahtar sütunlarında indeks yok | İndeksler eklenir | 0 | ✅ Yapıldı |

## 2. Güvenlik, giriş ve telefon

| # | Önem | Bulgu | Ne yapılacak | Tur | Durum |
|---|---|---|---|---|---|
| G1 | O | Şifreler tuzsuz, tek tur SHA-256 | PBKDF2 + tuz (masaüstü ve telefon aynı biçim); eski özet ilk girişte dönüştürülür | 1 | ✅ Yapıldı |
| G2 | O | Hatalı giriş sınırı kalıcı değil, telefonda hiç yok | 5 hatada 15 dk kilit (veritabanında, iki tarafta ortak) | 1 | ✅ Yapıldı |
| G3 | Y | Telefondan hasar doğrulaması sınırsız denenebiliyor | IP başına hız sınırı, başarısız deneme logu | 1 | Kodlandı; gerçek telefonla denenmedi |
| G4 | O | Yüklenen dosyanın türü/uzantısı istemciye güveniyor; adet ve toplam boyut sınırı yok | İlk baytlardan tür denetimi, uzantıyı sunucu verir, adet/boyut sınırı | 1 | Kodlandı; gerçek telefonla denenmedi |
| G5 | O | Geç tamamlanan Google girişi açık oturumun kullanıcısını değiştirebilir; beklemesi iptal edilemiyor | Oturum denetimi, iptal, yalnız doğru `state` kabul edilir | 1 | Kodlandı; gerçek Google ile denenmedi |
| G6 | O | Çıkış logu yazılamazsa oturum kapanmıyor; log dosyası yazılamazsa uygulama çöküyor | `finally` ile kapatma; dosya `%LocalAppData%`'ya | 1 | ✅ Yapıldı |
| G7 | O | Telefon sunucusu masaüstü kapansa da ağa açık kalıyor | Uygulama yalnız kendi başlattığını kapatır | 1 | ✅ Yapıldı |
| G8 | O | Telefon tarafında genel hata yakalama, güvenlik başlıkları ve anlaşılır hata yok | Ortak hata yanıtı, başlıklar, "bilgisayara ulaşılamadı" mesajı | 1 | Kodlandı; gerçek telefonla denenmedi |
| G9 | O | QR penceresi ve sunucu bekleme arayüzü donduruyor; hatada yanıltıcı durum | Arka planda çalışma, "Yeni kod al" | 1 | Kodlandı; gerçek telefonla denenmedi |
| G10 | D | QR onayında süre yeniden denetlenmiyor; onay sayfası hangi bilgisayar olduğunu göstermiyor | Süre koşulu, bilgisayar adı ve eşleşme kodu | 1 | Kodlandı; gerçek telefonla denenmedi |
| G11 | O | TC listelerde ve dışa aktarmada açık | Ekranda ve çıktıda maskeli; arama tam TC ile çalışır | 1 | ✅ Yapıldı |
| G12 | O | Yakalanmayan hatada .NET'in İngilizce teknik penceresi çıkıyor | Genel hata yakalayıcı: Türkçe mesaj + log | 1 | ✅ Yapıldı |

## 3. Kullanım ve görünüm

| # | Önem | Bulgu | Ne yapılacak | Tur | Durum |
|---|---|---|---|---|---|
| K1 | Y | Yeni poliçe/hasarda ilk müşteri/poliçe kendiliğinden seçili: yanlış kişiye kayıt riski | "Seçin…" ile boş başlar, yazarak aranır | 1 | ✅ Yapıldı |
| K2 | Y | Kaydedilmemiş değişiklik uyarısı yok | Kapatırken tek onay | 1 | ✅ Yapıldı |
| K3 | Y | Kasko penceresi "her yıl %10" diyor, tarife farklı | Metin tarifeden üretilir | 1 | ✅ Yapıldı |
| K4 | Y | 1366'da Poliçeler'de Durum görünmüyor, yatay kaydırma var | Sütun genişlikleri, Sigorta konusu esner, TC sütunu kalkar | 1 | ✅ Yapıldı |
| K5 | Y | İşaretli satır ile seçili satır aynı renkte; Sil/Düzenle hangisine uygulanacağı belirsiz | Seçilide sol şerit, işaretlide yalnız kutu | 1 | ✅ Yapıldı |
| K6 | Y | Mesaj, onay ve girdi pencereleri Windows varsayılanı; "başarılı" için kutu | Ortak kısa bildirim, onay ve girdi penceresi | 1 | ✅ Yapıldı |
| K7 | Y | Hatalı alan işaretlenmiyor | Kırmızı çerçeve, altında açıklama, odak | 1 | ✅ Yapıldı |
| K8 | Y | Açılır listede, onay kutusunda ve fotoğraf listesinde Windows mavisi | Temaya uygun çizim | 1 | ✅ Yapıldı |
| K9 | Y | Geliştirici dili: "HasarKarsilanirMi", "nesne sınıfı", tarife kodları | Anlaşılır Türkçe; kod ikinci planda | 1 | ✅ Yapıldı |
| K10 | Y | Salt okunur bilgiler soluk ve okunaksız | Koyu yazı, tek "kilitli" görünüm | 1 | ✅ Yapıldı |
| K11 | Y | Boş listelerde açıklama yok | "Kayıt bulunamadı" durumu | 1 | ✅ Yapıldı |
| K12 | O | Yenilemede seçim, kaydırma ve sıralama kayboluyor; arama işaretleri siliyor | Konum korunur; işaret kayıt numarasıyla tutulur | 1 | ✅ Yapıldı |
| K13 | O | Her harfte sorgu; bağlantı yoksa donma | 300 ms gecikmeli arama | 1 | ✅ Yapıldı |
| K14 | O | Tarih, kalan gün, para biçimi ve hizası ekranlara göre değişiyor | gg.aa.yyyy, "54 gün", "21.000,00 TL", sağa hizalı | 1 | ✅ Yapıldı |
| K15 | O | Klavye: F5, Ctrl+F, Enter, Esc, Delete yok; menü klavyeyle kullanılamıyor | Ortak kısayollar, görünür odak | 1 | ✅ Yapıldı |
| K16 | O | Onayla son soru sormuyor; karar hatasında yazılan not siliniyor; yeni hasarda karar kartı boşuna duruyor | Onay sorusu, not korunur, kart gizlenir | 1 | ✅ Yapıldı |
| K17 | O | Poliçe yenileme akışı yok | "Yenile": eski poliçeden dolu yeni form | 1 | ✅ Yapıldı |
| K18 | O | Dışa aktar menüsü Windows görünümlü ve ekrandan taşıyor; sekme çevresinde gri çizgi | Temaya uygun menü, kırpma | 1 | ✅ Yapıldı |
| K19 | O | Excel, PDF ve telefon sayfaları lacivert | Yeşil palet | 1 | ✅ Yapıldı |
| K20 | O | QR ve telefon bağlama pencereleri eski düzende | Kart düzeni | 1 | Kodlandı; gerçek telefonla denenmedi |
| K21 | O | Düğme adları ve büyük/küçük harf tutarsız ("İptal" iki anlamlı) | "Yeni poliçe" biçimi; pencerede "Vazgeç" | 1 | ✅ Yapıldı |
| K22 | O | Kutu kenarı ve odak halkası zor görünüyor (kontrast 1,5:1) | Kenar `#7F918A`, odak 2 px yeşil | 1 | ✅ Yapıldı |

## 4. Eksik özellikler

| # | Önem | Özellik | Not | Tur | Durum |
|---|---|---|---|---|---|
| E1 | Y | Kayıt ol + KVKK ve sözleşme onayı | Onaylı maket: ZKayit; metinler "örnek metin" | 2 | Tamam (ekran testi geçti, 23 Ara) |
| E2 | Y | E-posta doğrulama kodu ve Şifremi unuttum | E-posta ayarı yoksa "test modu"; personelde test modunda sıfırlama kapalı | 2 | Tamam (ekran testi geçti, 23 Ara) |
| E3 | Y | Şifre değiştirme, giriş geçmişi, hesap silme isteği | Onaylı maketler: ZAyarlar, ZHesapSil; veri silinmez, yalnız işaretlenir | 2 | Tamam (ekran testi geçti, 23 Ara) |
| E4 | Y | Ödemeler ve taksit takibi | Maketi yok; tasarımda serbestlik verildi | 2 | Tamam (ekran testi geçti, 23 Ara) |
| E5 | O | Uygulama içi bildirimler (zil) | Onaylı maketler: ZBildirim, ZBildirimTum | 2 | Tamam (ekran testi geçti, 23 Ara) |
| E6 | O | Kullanıcı yönetimi (yönetici) | Maketi yok; tasarımda serbestlik verildi | 2 | Tamam (ekran testi geçti, 23 Ara) |
| E7 | O | Müşteri paneli: kendi poliçe, hasar ve ödemeleri; hasar bildirimi; prim teklifi | Maketi yok; tasarımda serbestlik verildi. Hesap, TC + poliçe no ile bağlanır | 3 | Tamam (ekran testi geçti, 23 Ara) |
| E8 | O | Otomatik testler (iş kuralları) | Testler ayrı `SigortaDB_Test` veritabanında çalışır | 3 | ✅ 567 kural denemesi, `Testler/calistir.sh` ile çalışır |

## 5. Senin kararını bekleyenler ve ertelenenler

| # | Konu | Neden bekliyor |
|---|---|---|
| B1 | **Hocanın yapay zeka şartı karşılanmıyor:** `Yz*` alanlarını dolduran kod yok, dolu değerler örnek veri. README ise özellik varmış gibi anlatıyor | Yöntem seçimi (dış servis mi, bilgisayarda çalışan model mi) ve fotoğrafın dışarı gidip gitmeyeceği senin kararın |
| B2 | Hafta 6: 20 maddelik test senaryosu, rapor, demo | Belge; biçimini senin belirlemen gerekiyor |
| B3 | Telefon bağlantısında HTTPS | Kendi sertifikamızla telefon uyarı gösterir; şimdilik HTTP |
| B4 | Yüksek ekran ölçeğinde (%125) yazıların yumuşak görünmesi | Tüm yerleşimi etkileyen riskli iş; ayrı denenmeli |
| B5 | TC'nin veritabanında şifrelenmesi | ✅ Hiro onayladı (23 Ara): AES-256, anahtar bu bilgisayarda (DPAPI), parolalı yedeği Hesap ayarları'ndan alınır |
| B6 | Bluetooth her girişte zorunlu olsun mu | Bugün yalnız QR girişinde ek kontrol |
| B7 | Koyu mod, tarih seçici ve takvimin tamamen kendi çizimimiz olması | Büyük iş, etkisi az |
| B8 | Müşteri listesinde kurgusal görünmeyen bir kayıt ve bir hasarda şaka gibi açıklama var | Sunumdan önce senin bakman gerekiyor; silinmedi |
| B9 | Commit'lerde kişisel e-posta görünüyor | GitHub'ın gizli (noreply) adresi kullanılabilir |
| B10 | Ertelenen testler: telefonla QR + Bluetooth girişi, telefondan fotoğraf, Google hesabı bağlama | Telefonun ve hesabın gerekiyor |

## 6. Otonom çalışmada seçilen varsayılanlar

Sen yokken durmamak için seçildi; hepsi sonradan değiştirilebilir.

- Prime etki eden değişiklik: yeni prim hesaplanır, eski ve yeni tutar gösterilip onay istenir.
- İptal edilen poliçe geri açılamaz; yenisi düzenlenir.
- Muafiyet altındaki hasar: engel değil, uyarı ve zorunlu not. Toplam teminat aşımı: engel.
- Aynı plaka + aynı tür + kesişen tarih: engel. Geriye dönük başlangıç ve 1 yıldan farklı süre: uyarı.
- Hasar bildirimi: poliçe bitişinden sonra en çok 10 gün.
- İşaretli satırlar yalnız dışa aktarma içindir; toplu silme yok.
- Para gösterimi "21.000,00 TL".
- Hesap kilidi: 5 hatalı denemede 15 dakika.
- Yazı tipi, renk ve tasarım: serbest (Hiro, 23 Aralık). Maketi olmayan ekranlar onay beklemeden yapılır, sonunda gösterilir.
