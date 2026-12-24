# Sigorta360 – Yol Haritası

Gelecek sürümlerde planlanan özellikler. Ders planı (6 hafta) için: [`PLAN.md`](PLAN.md).
Yayındaki sürüm **0.9** (`main` ve `v2`): 0.7 yeni görünüm, 0.8 hocanın istekleri ve 0.9 modern görünüm tamamlandı.
`surum-1.0` branch'i **Sürüm 1.0**'dır (yerelde geliştiriliyor). Aşağıdaki 1.1–1.3 maddelerinden ✅ ile işaretli olanlar da 1.0 ile birlikte geldi.
Sıra ve kapsam değişebilir; ad, renk ve logo geçicidir.

## Sürüm 0.8 – Hocanın istekleri ✅ (tamamlandı)
- **Excel ve PDF çıktısı:** Poliçe, müşteri ve hasar listeleri ile üç rapor Excel ve PDF olarak kaydedilebilir; tek poliçe belgesi ve tek hasar dosyası PDF olarak alınabilir.
- **Bluetooth ile oturum güvenliği:** QR ile girişe ek olarak, kullanıcının kayıtlı telefonunun Bluetooth ile yakında olduğu doğrulanır (Windows 11'deki telefonla giriş gibi).

## Sürüm 0.9 – Modern SaaS görünüm ✅ (tamamlandı)
- **Yeni arayüz:** Seçilen modern SaaS tasarımı masaüstü uygulamasına uygulandı (yeşil, yalnız açık tema; koyu mod bu sürümde kapalı).
- **Butonlar:** Yumuşak (yuvarlak) köşeler ve ortalanmış metinler; Onayla yeşil, Reddet / Sil / Poliçeyi İptal Et dolu kırmızı.
- **Tablolar:** Renkli hap şeklinde durum rozetleri, ferah satırlar.
- **Kullanıcı menüsü:** Sol menünün altında avatar, ad ve rol; tıklayınca Hesap ayarları ve Oturumu kapat. Hakkında, Hesap ayarları sayfasında.
- **Pencereler:** Poliçe, müşteri ve hasar pencereleri kart düzeninde.
- **Seçerek dışa aktarma:** Listelerde, tarifelerde ve raporlarda işaretlenen satırlar Excel / PDF olarak kaydedilir; işaret yoksa listenin tümü aktarılır.

## Sürüm 1.0 – Giriş, kayıt ve hesap
- ✅ **Yeni giriş ekranı:** E-posta + şifre ile giriş; kullanıcı adı + şifre, Gmail ve telefonla QR + Bluetooth ile giriş de sürüyor.
- ✅ **Kayıt ol:** Müşteri kendi hesabını açar (masaüstünde).
- ✅ **KVKK ve sözleşme onayı:** İki zorunlu onay kutusu; işaretlenmezse kırmızı uyarı. Onay, metin sürümüyle kaydedilir (metinler örnektir).
- ✅ **E-posta doğrulama:** 6 haneli kod. E-posta ayarı girilirse Gmail ile gönderilir; girilmezse test modunda kod ekranda gösterilir.
- ✅ **Şifremi unuttum:** Kodla şifre sıfırlama (test modunda yalnız müşteri hesapları).
- ✅ **Hesap kilidi ve giriş geçmişi:** 5 hatalı girişte 15 dakika kilit; geçmiş girişler Hesap ayarları'nda görünür.
- **Kişisel verilerin korunması:** TC kimlik no ekranda ve çıktıda maskeli ✅; veritabanında şifreli (AES-256) ✅. Telefon, adres, e-posta ve fotoğraflar açık durur.
- **Profil ve hesap ayarları:** Şifre değiştirme ✅, hesap silme isteği ✅ (yalnız işaretlenir, veri silinmez; 30 gün içinde giriş yapılırsa istek iptal olur); tema seçimi (koyu mod) yapılmadı.

## Sürüm 1.1 – Müşteri paneli
- ✅ **Ayrı paneller:** Tek giriş ekranı; müşteri ve personel kendi panelini görür. Müşteri kendi poliçe, hasar ve ödemelerini görür, hasar bildirir; hesabını TC + poliçe no ile bağlar.
- ✅ **Profil tamamlama kartı:** "Hoş geldiniz" mesajı, son giriş tarihi, ilerleme halkası (ör. 3/5) ve "Bilgileri tamamla".
- ✅ **Sigorta türleri:** İkonlu kartlar; henüz hesaplanamayan türler "Yakında" etiketiyle görünür.
- **Kasko seçenekleri:** Ön teklif alma ✅; ek teminatlar ve teklif karşılaştırma yapılmadı.

## Sürüm 1.2 – Bildirimler ve ödemeler
- **Bildirimler:** Uygulama içi bildirim ✅ (yeni hasar, hasar onayı / reddi, poliçe bitişi, geciken taksit, şifre değişikliği). Teklif hazır olunca bildirim, e-posta ile bildirim ve alma türünü seçme yapılmadı.
- ✅ **Yenileme hatırlatması:** Bitişine 30, 7 ve 1 gün kalan poliçeler için uygulama içi bildirim.
- ✅ **Ödemeler:** Taksit planı, ödeme alma ve geciken taksit takibi.

## Sürüm 1.3 – Yönetim
- ✅ **Kullanıcı yönetimi:** Yönetici personel hesabı açar, rol verir, hesabı kapatır, kilidi kaldırır, şifre sıfırlar.

## Sonra (karar bekleyenler)
- **Yapay zeka özelliği** (hocanın şartı): Hasar fotoğrafı ön analizi; veritabanında alanları hazır, dolduran kod henüz yok.
- **Başka firmadan alınan poliçelerin takibi** ("Ekle" kartı).
- **Telefondan kayıt ve müşteri paneli** (mobil).
- **Veritabanı yedeği alma** düğmesi.
- **Sayfalama:** Listeler veri büyüdükçe 50/100'erli sayfalarla yüklenir (canlı kullanımda gerekecek; ayrıntı: [`PERFORMANS.md`](PERFORMANS.md)).

- **Parmak izi ile giriş**, **hasar uzmanının sahada telefon kullanması**.
- **Yeni sigorta türleri** (sağlık, DASK, seyahat…), **web ve mobil sürüm**, herkese açık yayın.
