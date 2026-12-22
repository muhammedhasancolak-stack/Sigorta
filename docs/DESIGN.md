# Sigorta360 – Tasarım Kuralları

> Renkler, logo ve ad geçicidir; beğenilmezse bu dosyadan değiştirilir, kod buradaki değerleri kullanır.

## Windows uygulaması (WinForms)

### Renk paleti – "Zümrüt" (açık mod)
0.9'da yalnız açık mod vardır. Koyu modun kodu duruyor ama kapalıdır (`Tema.Yukle`); renkleri yeni görünüme göre düzenlenmedi.
Ortak renkler `Forms/Tema.cs` içindedir; sol menünün renkleri `AnaForm.cs` (`MenuRenk`), logonun `Logo.cs`, grafiğin `OzetPaneli.cs` içinde tanımlıdır.

| Rol | Renk | Kullanım |
|---|---|---|
| Koyu ana renk | `#0B4F3C` | Kart başlıkları (pencerelerde), prim tutarı, seçili sekme yazısı |
| Ana renk | `#0E7C5A` (üzerine gelince `#0B5D46`) | Birincil butonlar, odaktaki kutu çerçevesi, işaretli seçim kutucuğu |
| Açık vurgu | `#E8F5EF` | Tabloda seçili satır, basılı ikincil buton |
| Satır zemini | `#F3F6F5` | Tablo başlığı, salt okunur kutu, üzerine gelinen ikincil buton |
| Sayfa zemini | `#F6F8F7` | Form arka planı |
| Yüzey | `#FFFFFF` | Kartlar, giriş kutuları, tablolar, üst çubuk |
| Kenarlık | `#E3E8E6` (kutu ve ikincil buton `#CBD5D1`, tablo çizgisi `#EDF1EF`) | Kart çerçevesi, ayırıcı çizgiler |
| Metin / ikincil | `#14231D` / `#4B5B55` | Ana ve yardımcı yazılar |
| Sol menü | `#0B4F3C` (seçili öğe `#FFFFFF`, ikon kutusu `#0E7C5A`) | Sol menü ve giriş ekranının logo alanı |
| Tehlike | `#C4321F` (üzerine gelince `#A82A1A`) | Sil, Reddet, Poliçeyi İptal Et butonları |
| Sarı | `#C98A00` | Zil, "Hasar bildir" uyarı ikonu |
| Durum | `#0D6B3F` / `#8F5200` / `#B42318` (zemin `#E2F4EA` / `#FDF0D9` / `#FDE7E5`) | Başarı / uyarı / hata yazıları ve rozetleri |

### Yazı ve ikonlar
- Yazı tipi: **Segoe UI** (gövde 9–10 pt, sol menü 11,25 pt, başlık 14–17 pt yarı kalın).
- İkonlar: Windows 11'de hazır **Segoe Fluent Icons** fontu (Windows 10'da Segoe MDL2 Assets); indirme ve lisans gerekmez.
  Buton ikonları buton adına göre otomatik konur (`Tema.ButonIkonlari`); buton dar kalırsa ikon eklenmez.

### Yerleşim
- Ana pencere: solda sabit yeşil menü (240 px; logo, **Genel / Kayıtlar / Finans** grupları altında rol bazlı ekranlar), sağda üst çubuk
  (sayfa başlığı ve zil; bildirimler 1.2'de) ve seçilen ekran. İlk açılışta tam ekran ve **Özet** ekranı.
- Sol menü öğesi: yuvarlak ikon kutusu ve yazı; seçili öğe beyaz zeminli. Hasarlar'ın yanında bekleyen hasar sayısı.
- Hesap kartı (sol altta): baş harfler, ad ve rol; tıklanınca üstünde beyaz menü açılır (**Hesap ayarları**, kırmızı **Oturumu kapat**).
- Hesap ayarları: alt alta kartlar, en çok 1040 px genişlikte ve ortalı (profil, giriş ve güvenlik, uygulama, hesabımı sil).
  Şifre değiştirme ve hesap silme 1.0'da.
- Özet: karşılama ve rol bazlı hızlı işlemler, 4 sayı kartı (aktif poliçe, bekleyen hasar, aktif poliçe primi, 30 günde bitecek),
  bitişi yaklaşan poliçeler ve bekleyen hasarlar listesi, sağda poliçe dağılımı halka grafiği.
- Liste ekranları sağ alana gömülür; alan dar kalırsa butonlar üst üste binmez, yatay kaydırma çubuğu çıkar.
  Alt çubukta "Dışa aktar" her zaman en sağdadır.
- Ekle/güncelle formları her zaman ayrı pencere (hocanın şartı): üstte başlık (kayıtlı poliçe ve hasarda durum rozeti), ortada bölüm kartları,
  altta buton çubuğu; poliçe ve müşteride "Kaydet" (birincil) en sağda, solunda "İptal" (ikincil).
- Giriş ekranı: solda yeşil logo alanı, sağda kullanıcı adı/şifre, "veya" ayıracı, Google ve telefonla (QR + Bluetooth) giriş.

### Bileşenler
- **Butonlar:** kendi çizimimiz; köşe 8 px, ikon ve yazı ortalı; üzerine gelme, basılma, klavye odağı ve devre dışı halleri vardır.
- **Birincil buton:** ana renk zemin, beyaz yazı (yeni kayıt, Kaydet, Giriş yap, Hasarı Bildir, Onayla, Primi Hesapla).
- **İkincil buton:** yüzey zemin, gri çerçeve, normal metin. **Tehlikeli** (Sil, Reddet, Poliçeyi İptal Et): dolu kırmızı zemin, beyaz yazı.
- **Kart:** beyaz zemin, ince çerçeve, köşe 14 px (`KartPanel`).
- **Giriş kutusu:** yuvarlak çerçeve (köşe 8 px, tek satırda 34 px, giriş ekranında 42 px); odakta yeşil, salt okunurken gri zemin (`KutuCercevesi`).
- **DataGridView:** açık gri başlık (40 px), satır yüksekliği 44 px, yalnız ince yatay çizgiler, seçili satır açık vurgu,
  para sütunları sağa hizalı ve `N2` biçimli; sıralama açık.
- **Satır seçimi:** dışa aktarılan listelerde en solda kutucuk, başlıkta tümünü seç. İşaretli satır varsa "Dışa aktar" menüsünde
  "Seçilenler (n)" yazar ve o tablodan yalnız işaretli satırlar aktarılır.
- **Durum etiketi:** "Durum" sütunu hap şeklinde rozetle çizilir: Aktif / Onaylandı yeşil, Beklemede turuncu,
  İptal / Reddedildi / Süresi doldu kırmızı. Kod değerleri ekranda düzgün Türkçe yazılır (`Iptal` → İptal).
- **Hata mesajları:** ne olduğunu ve ne yapılacağını söyler ("Geçersiz TC kimlik numarası. 11 haneyi kontrol edin.").

### Logo ve uygulama ikonu
- Kendi çizimimiz: yeşil kalkan (`#1FA37A`) + içinde dönen beyaz ok halkası (360°) (`Forms/Logo.cs`, kodla çizilir).
- Uygulama ikonu `Sigorta360.ico` aynı çizimden üretildi (16–256 px); exe, görev çubuğu ve tüm pencerelerde görünür.
- Başka bir firmanın (sigortam.net vb.) logosu, görseli veya sloganı kullanılmaz.

## Web ve mobil (telefon sayfaları)
- Hâlâ önceki lacivert palet (`SigortaPoliceYonetimi.Mobil/wwwroot/stil.css`); yeşile geçirilmedi; telefon koyu moddaysa sayfalar da koyu görünür
  (`prefers-color-scheme`).
- O aşamada hatırlatılacak araçlar: UI/UX Pro Max, impeccable, svgl (Google logosu), LottieFiles.
