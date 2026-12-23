# Sigorta360 – Tasarım Kuralları

> Renkler, logo ve ad geçicidir; beğenilmezse bu dosyadan değiştirilir, kod buradaki değerleri kullanır.

## Windows uygulaması (WinForms)

### Renk paleti – "Zümrüt" (açık mod)
Yalnız açık mod vardır. Koyu modun kodu duruyor ama kapalıdır (`Tema.Yukle`); renkleri yeni görünüme göre düzenlenmedi.
Ortak renkler `Forms/Tema.cs` içindedir; sol menünün renkleri `AnaForm.cs` (`MenuRenk`), logonun `Logo.cs`, grafiğin `OzetPaneli.cs` içinde tanımlıdır.

| Rol | Renk | Kullanım |
|---|---|---|
| Koyu ana renk | `#0B4F3C` | Kart başlıkları (pencerelerde), prim tutarı, seçili sekme yazısı |
| Ana renk | `#0E7C5A` (üzerine gelince `#0B5D46`) | Birincil butonlar, odaktaki kutu çerçevesi, işaretli seçim kutucuğu, seçili satırın sol şeridi |
| Açık vurgu | `#E8F5EF` | Tabloda ve açılır listede seçili satır, basılı ikincil buton |
| Satır zemini | `#F3F6F5` | Tablo başlığı, salt okunur (kilitli) kutu, üzerine gelinen ikincil buton |
| Sayfa zemini | `#F6F8F7` | Form arka planı |
| Yüzey | `#FFFFFF` | Kartlar, giriş kutuları, tablolar, üst çubuk |
| Kenarlık | `#E3E8E6` (ikincil buton, kilitli kutu ve kısa bildirim `#CBD5D1`, tablo çizgisi `#EDF1EF`) | Kart çerçevesi, ayırıcı çizgiler |
| Giriş kutusu kenarı | `#7F918A` | Giriş kutusu ve boş onay kutusu (beyaz üzerinde kontrast 3,5:1) |
| Metin / ikincil | `#14231D` / `#4B5B55` | Ana ve yardımcı yazılar |
| Sol menü | `#0B4F3C` (seçili öğe `#FFFFFF`, ikon kutusu `#0E7C5A`) | Sol menü ve giriş ekranının logo alanı |
| Tehlike | `#C4321F` (üzerine gelince `#A82A1A`) | Sil, Reddet, Poliçeyi iptal et butonları |
| Sarı | `#C98A00` | Zil, "Hasar bildir" uyarı ikonu |
| Durum | `#0D6B3F` / `#8F5200` / `#B42318` (zemin `#E2F4EA` / `#FDF0D9` / `#FDE7E5`) | Başarı / uyarı / hata yazıları ve rozetleri; hatalı kutunun çerçevesi (`#B42318`) |

### Yazı ve ikonlar
- Yazı tipi: **Segoe UI** (gövde 9–10 pt, sol menü 11,25 pt, başlık 14–17 pt yarı kalın).
- İkonlar: Windows 11'de hazır **Segoe Fluent Icons** fontu (Windows 10'da Segoe MDL2 Assets); indirme ve lisans gerekmez.
  Buton ikonları buton adına göre otomatik konur (`Tema.ButonIkonlari`); buton dar kalırsa ikon eklenmez.

### Yerleşim
- Ana pencere: solda sabit yeşil menü (240 px; logo, **Genel / Kayıtlar / Finans / Yönetim** grupları altında rol bazlı ekranlar), sağda üst çubuk
  (sayfa başlığı ve okunmamış sayısını gösteren bildirim zili) ve seçilen ekran. İlk açılışta tam ekran ve **Özet** ekranı.
  Müşteri kendi menüsünü görür: Ana sayfa, Poliçelerim, Hasarlarım, Ödemelerim.
- Zil paneli: 380 px, son 5 bildirim, altta "Tümünü gör" ve "Tümünü okundu say".
- Sol menü öğesi: yuvarlak ikon kutusu ve yazı; seçili öğe beyaz zeminli. Hasarlar'ın yanında bekleyen hasar sayısı.
- Hesap kartı (sol altta): baş harfler, ad ve rol; tıklanınca üstünde beyaz menü açılır (**Hesap ayarları**, kırmızı **Oturumu kapat**).
- Hesap ayarları: alt alta kartlar, en çok 1040 px genişlikte ve ortalı (profil, giriş ve güvenlik, uygulama, hesabımı sil).
  Şifre değiştirme, giriş geçmişi ve hesap silme isteği de bu sayfadadır.
- Özet: karşılama ve rol bazlı hızlı işlemler, 4 sayı kartı (aktif poliçe, bekleyen hasar, aktif poliçe primi, 30 günde bitecek),
  bitişi yaklaşan poliçeler ve bekleyen hasarlar listesi, sağda poliçe dağılımı halka grafiği.
- Liste ekranları sağ alana gömülür; alan dar kalırsa butonlar üst üste binmez, yatay kaydırma çubuğu çıkar.
  Alt çubukta "Dışa aktar" her zaman en sağdadır.
- Ekle/güncelle formları her zaman ayrı pencere (hocanın şartı): üstte başlık (kayıtlı poliçe ve hasarda durum rozeti), ortada bölüm kartları,
  altta buton çubuğu; poliçe ve müşteride "Kaydet" (birincil) en sağda, solunda "Vazgeç" (ikincil). "İptal" yalnız poliçe iptali için kullanılır.
- Giriş ekranı: solda yeşil logo alanı, sağda kullanıcı adı veya e-posta ile şifre, "veya" ayıracı, Google ve telefonla (QR + Bluetooth) giriş;
  "Kayıt ol" ve "Şifremi unuttum" buradan açılır.

### Bileşenler
- **Butonlar:** kendi çizimimiz; köşe 8 px, ikon ve yazı ortalı; üzerine gelme, basılma, klavye odağı ve devre dışı halleri vardır.
- **Düğme yazısı:** yalnız ilk harf büyük ("Yeni poliçe", "Hasarı bildir"; "Telefondan (QR)" gibi kısaltmalar hariç). Onay düğmesi yapılacak işi söyler
  ("Poliçeyi sil"); pencerelerde geri dönüş düğmesi "Vazgeç"tir.
- **Birincil buton:** ana renk zemin, beyaz yazı (yeni kayıt, Kaydet, Giriş yap, Hasarı bildir, Onayla, Primi hesapla).
- **İkincil buton:** yüzey zemin, gri çerçeve, normal metin. **Tehlikeli** (Sil, Reddet, Poliçeyi iptal et): dolu kırmızı zemin, beyaz yazı.
- **Odak halkası:** klavyeyle gezinirken 2 px; ikincil butonda ve onay kutusunda yeşil, dolu butonlarda içte beyaz. Giriş kutusunda odak 2 px yeşil çerçevedir.
- **Kart:** beyaz zemin, ince çerçeve, köşe 14 px (`KartPanel`).
- **Giriş kutusu:** yuvarlak çerçeve (köşe 8 px, tek satırda 34 px, giriş ekranında 42 px), kenar `#7F918A`, odakta 2 px yeşil (`KutuCercevesi`).
- **Hatalı kutu:** 1,5 px kırmızı çerçeve, altında kırmızı açıklama (yer yoksa ipucu balonu); odak ilk hatalı kutuya gider, değer değişince işaret kalkar
  (`KutuCercevesi.HataGoster`).
- **Kilitli kutu:** gri zemin (`#F3F6F5`), `#CBD5D1` çerçeve, koyu ve okunaklı yazı (`KutuCercevesi.Kilitle`).
- **Açılır liste, liste kutusu ve onay kutusu:** kendi çizimimiz; satır 28 px, seçili satır açık vurgu; onay kutusu 18 px, işaretliyken yeşil.
- **DataGridView:** açık gri başlık (40 px), satır yüksekliği 44 px, yalnız ince yatay çizgiler, para sütunları sağa hizalı ve `N2` biçimli,
  tarih gg.aa.yyyy; sıralama açık.
- **Seçili satır:** açık vurgu zemin ve solda 3 px yeşil şerit. Düğmeler (Sil, Düzenle…) bu satıra uygulanır.
- **İşaretli satır:** dışa aktarılan listelerde en solda kutucuk, başlıkta tümünü seç; işaretli satırın yalnız kutusu yeşildir, zemini değişmez.
  Ekranda işaretli satır varsa "Dışa aktar" menüsünde "Seçilenler (n)" yazar ve o tablodan yalnız işaretli satırlar aktarılır.
- **Boş durum:** kayıt yoksa tablonun ortasında ikon, kısa başlık ve ne yapılacağı ("Aramayı ya da filtreyi temizleyin.") (`ListeYardimcisi.BosDurum`).
- **Durum etiketi:** "Durum" sütunu hap şeklinde rozetle çizilir: Aktif / Onaylandı yeşil, Beklemede turuncu,
  İptal / Reddedildi / Süresi doldu kırmızı; Ödemeler'de Ödendi yeşil, Bekliyor turuncu, Gecikmiş kırmızı. Kod değerleri ekranda düzgün Türkçe yazılır (`Iptal` → İptal).
- **Mesaj pencereleri** (`Forms/Mesajlar.cs`): uyarı, hata, onay ve girdi için ortak 420 px pencere; solda renkli ikon kutusu, altta düğme çubuğu.
  Tehlikeli onayda düğme kırmızıdır ve odak "Vazgeç"te başlar.
- **Kısa bildirim:** "kaydedildi" gibi sonuçlar pencerenin sağ altında 4 sn görünür (340 px, solda 4 px yeşil şerit); işi durdurmaz, odağı almaz,
  fare üzerindeyken kapanmaz (`Mesaj.Bilgi`).
- **Hata mesajları:** ne olduğunu ve ne yapılacağını söyler ("Geçersiz TC kimlik numarası. 11 haneyi kontrol edin.").
- **Excel ve PDF çıktısı:** yeşil; Excel tablo başlığı `#0B4F3C` zemin ve beyaz yazı, PDF başlıkları `#0B4F3C` (`DisariAktarma.cs`, `BelgePdf.cs`).

### Logo ve uygulama ikonu
- Kendi çizimimiz: yeşil kalkan (`#1FA37A`) + içinde dönen beyaz ok halkası (360°) (`Forms/Logo.cs`, kodla çizilir).
- Uygulama ikonu `Sigorta360.ico` aynı çizimden üretildi (16–256 px); exe, görev çubuğu ve tüm pencerelerde görünür.
- Başka bir firmanın (sigortam.net vb.) logosu, görseli veya sloganı kullanılmaz.

## Web ve mobil (telefon sayfaları)
- Masaüstüyle aynı yeşil palet (`SigortaPoliceYonetimi.Mobil/wwwroot/stil.css`); telefon koyu moddaysa sayfalar da koyu yeşil tonlarda görünür
  (`prefers-color-scheme`).
- Kart köşesi 12 px, düğme 10 px, kutu 8 px; kutu kenarı `#7F918A`, odak yeşil.
- İleride hatırlatılacak araçlar: UI/UX Pro Max, impeccable, svgl (Google logosu), LottieFiles.
