# Sigorta360 – Tasarım Kuralları

> Renkler, logo ve ad geçicidir; beğenilmezse bu dosyadan değiştirilir, kod buradaki değerleri kullanır.

## Windows uygulaması (WinForms)

### Renk paleti – "Kurumsal lacivert" (açık ve koyu mod)
Kullanıcı sol menüden açık/koyu modu değiştirir; seçim bilgisayarda saklanır (`%LOCALAPPDATA%\Sigorta360\tema.txt`).
Renkler yalnızca `Forms/Tema.cs` içinde tanımlıdır.

| Rol | Açık | Koyu | Kullanım |
|---|---|---|---|
| Koyu ana renk | `#0C2D57` | `#8AB4F0` | Başlıklar, vurgulu yazı |
| Ana renk | `#1F5FAF` | `#3B7DD8` | Birincil butonlar, DataGridView başlığı (koyuda `#1E2D47`) |
| Açık vurgu | `#E3EDF9` | `#22385C` | Seçili satır, buton üzerine gelince |
| Satır zemini | `#F3F7FC` | `#1A2436` | DataGridView alternatif satır, salt okunur kutu |
| Sayfa zemini | `#F5F7FA` | `#0F1623` | Form arka planı |
| Yüzey | `#FFFFFF` | `#172033` | Kartlar, giriş kutuları, tablolar |
| Kenarlık | `#DDE3EC` | `#2B3850` | Ayırıcı çizgiler |
| Metin / ikincil | `#14213D` / `#4A5873` | `#E6ECF5` / `#9AA8BF` | Ana ve yardımcı yazılar |
| Sol menü | `#0C2D57` (seçili `#1A4377`) | `#0B1220` (seçili `#1B2A45`) | Sol menü ve giriş ekranının logo alanı; seçili öğede `#5B9BF0` çizgi |
| Durum | `#1E7B34` / `#A15C00` / `#C62828` | `#5CC27A` / `#E7A940` / `#F07070` | Başarı / uyarı / hata (açık zeminli etiket olarak) |

### Yazı ve ikonlar
- Yazı tipi: **Segoe UI** (gövde 9–10 pt, başlık 14–17 pt yarı kalın).
- İkonlar: Windows 11'de hazır **Segoe Fluent Icons** fontu (Windows 10'da Segoe MDL2 Assets); indirme ve lisans gerekmez.
  Buton ikonları buton adına göre otomatik konur (`Tema.ButonIkonlari`); buton dar kalırsa ikon eklenmez.

### Yerleşim
- Ana pencere: solda sabit lacivert menü (logo, rol bazlı ekranlar; altta kullanıcı, tema, Google, hakkında, oturumu kapat),
  sağda sayfa başlığı ve seçilen ekran. İlk açılışta tam ekran ve **Özet** ekranı.
- Özet: karşılama, 4 sayı kartı (aktif poliçe, bekleyen hasar, aktif poliçe primi, 30 günde bitecek), rol bazlı hızlı işlemler,
  bitişi yaklaşan poliçeler ve bekleyen hasarlar listesi.
- Liste ekranları sağ alana gömülür; alan dar kalırsa butonlar üst üste binmez, yatay kaydırma çubuğu çıkar.
- Ekle/güncelle formları her zaman ayrı pencere (hocanın şartı), alt kısımda "Kaydet" (birincil) ve "Vazgeç" (ikincil).
- Giriş ekranı: solda logo alanı, sağda kullanıcı adı/şifre, "veya" ayıracı, Google ve QR ile giriş.

### Bileşenler
- **Birincil buton:** ana renk zemin, beyaz yazı, düz (flat), kenarlıksız. Ekranda tek birincil buton.
- **İkincil buton:** yüzey zemin, kenarlık rengi çerçeve, normal metin. **Tehlikeli** (Sil, Reddet, İptal): kırmızı yazı ve çerçeve.
- **DataGridView:** ana renk başlık, alternatif satır, seçili satır açık vurgu, dikey çizgiler kapalı, satır yüksekliği ≈30 px,
  para sütunları sağa hizalı ve `N2` biçimli.
- **Durum etiketi:** "Durum" sütunu kendiliğinden renklenir: Aktif / Onaylandı yeşil, Beklemede turuncu,
  İptal / Reddedildi / Süresi doldu kırmızı. Kod değerleri ekranda düzgün Türkçe yazılır (`Iptal` → İptal).
- **Koyu modda** açılır listeler ve sekmeler elle çizilir (Windows bunları beyaz çiziyor).
- **Hata mesajları:** ne olduğunu ve ne yapılacağını söyler ("Geçersiz TC kimlik numarası. 11 haneyi kontrol edin.").

### Logo ve uygulama ikonu
- Kendi çizimimiz: lacivert kalkan + etrafında dönen ok halkası (360°) + "360" yazısı (`Forms/Logo.cs`, kodla çizilir).
- Uygulama ikonu `Sigorta360.ico` aynı çizimden üretildi (16–256 px); exe, görev çubuğu ve tüm pencerelerde görünür.
- Başka bir firmanın (sigortam.net vb.) logosu, görseli veya sloganı kullanılmaz.

## Web ve mobil (telefon sayfaları)
- Aynı lacivert palet (`SigortaPoliceYonetimi.Mobil/wwwroot/stil.css`); telefon koyu moddaysa sayfalar da koyu görünür
  (`prefers-color-scheme`).
- O aşamada hatırlatılacak araçlar: UI/UX Pro Max, impeccable, svgl (Google logosu), LottieFiles.
