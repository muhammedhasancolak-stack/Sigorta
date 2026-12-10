# Sigorta360 – Tasarım Kuralları

> Renkler, logo ve ad geçicidir; beğenilmezse bu dosyadan değiştirilir, kod buradaki değerleri kullanır.

## Windows uygulaması (WinForms)

### Renk paleti – "Ferah turkuaz"
| Rol | Renk | Kullanım |
|---|---|---|
| Koyu ana renk | `#0B6B5D` | Logo, seçili menü yazısı, başlıklar |
| Ana renk | `#0E8A77` | Birincil butonlar, DataGridView başlığı |
| Açık vurgu | `#DDF2EC` | Seçili menü arka planı, seçili satır |
| Satır zemini | `#EAF4F1` | DataGridView alternatif satır |
| Sayfa zemini | `#F5F8F7` | Form arka planı |
| Yüzey | `#FFFFFF` | Kartlar, sol menü, giriş alanları |
| Kenarlık | `#DDE7E4` | Ayırıcı çizgiler |
| Metin | `#12302B` / ikincil `#3E5A55` | Ana ve yardımcı yazılar |
| Durum | başarı `#2E7D32`, uyarı `#B26A00`, hata `#C62828` | Onaylandı / Beklemede / Reddedildi, hata mesajları |

### Yazı ve ikonlar
- Yazı tipi: **Segoe UI** (gövde 9–10 pt, başlık 14 pt yarı kalın).
- İkonlar: Windows 11'de hazır **Segoe Fluent Icons** fontu (indirme ve lisans gerekmez).

### Yerleşim
- Ana pencere: solda sabit menü (logo + Poliçeler, Müşteriler, Hasarlar, Raporlar), sağda içerik.
- Liste ekranları: üstte arama/filtre satırı, ortada DataGridView, sağ altta birincil buton.
- Ekle/güncelle formları ayrı pencere (hocanın şartı), alt kısımda "Kaydet" (birincil) ve "Vazgeç" (ikincil).

### Bileşenler
- **Birincil buton:** `#0E8A77` zemin, beyaz yazı, düz (flat), kenarlıksız. Ekranda tek birincil buton.
- **İkincil buton:** beyaz zemin, `#DDE7E4` kenarlık, koyu metin.
- **DataGridView:** başlık `#0E8A77` + beyaz yazı, alternatif satır `#EAF4F1`, seçili satır `#DDF2EC` + koyu metin,
  dikey çizgiler kapalı, satır yüksekliği rahat (≈28 px), para sütunları sağa hizalı ve `N2` biçimli.
- **Hata mesajları:** ne olduğunu ve ne yapılacağını söyler ("Geçersiz TC kimlik numarası. 11 haneyi kontrol edin.").

### Logo ve uygulama ikonu
- Kendi çizimimiz: kalkan şekli + "360" vurgusu, `#0B6B5D` / `#0E8A77`. SVG'den `.ico` üretilir.
- Başka bir firmanın (sigortam.net vb.) logosu, görseli veya sloganı kullanılmaz.

## Web ve mobil
- Telefon aşamasında (QR giriş, hasar fotoğrafı) bu bölüm doldurulacak; aynı palet kullanılacak.
- O aşamada hatırlatılacak araçlar: UI/UX Pro Max, impeccable, svgl (Google logosu), LottieFiles.
