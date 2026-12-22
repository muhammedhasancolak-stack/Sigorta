# Sigorta360 – Yol Haritası

Gelecek sürümlerde planlanan özellikler. Ders planı (6 hafta) için: [`PLAN.md`](PLAN.md).
Şu anki sürüm **0.9** (`main` ve `v2`): 0.7 yeni görünüm, 0.8 hocanın istekleri ve 0.9 modern görünüm tamamlandı.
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
- **Yeni giriş ekranı:** E-posta + şifre ile giriş. (Yeni düzen 0.9'da yapıldı; kullanıcı adı + şifre, Gmail ve telefonla QR + Bluetooth ile giriş çalışıyor.)
- **Kayıt ol:** Müşteri kendi hesabını açar (önce masaüstü).
- **KVKK ve sözleşme onayı:** İki zorunlu onay kutusu; işaretlenmezse kırmızı uyarı.
- **E-posta doğrulama:** Gmail ile gönderilen 6 haneli kod.
- **Şifremi unuttum:** E-postaya gelen kodla şifre sıfırlama.
- **Hesap kilidi ve giriş geçmişi:** Art arda hatalı girişte geçici kilit; geçmiş girişler profilde görünür.
- **Kişisel verilerin korunması:** TC kimlik no veritabanında şifreli, ekranda maskeli.
- **Profil ve hesap ayarları:** Şifre değiştirme, tema seçimi, hesap silme (30 gün sonra silinir uyarısıyla). (Hesap ayarları sayfası, Google hesabı ve Bluetooth telefon bağlama 0.9'da hazır.)

## Sürüm 1.1 – Müşteri paneli
- **Ayrı paneller:** Tek giriş ekranı; müşteri ve personel kendi panelini görür.
- **Profil tamamlama kartı:** "Hoş geldin" mesajı, son giriş tarihi, ilerleme halkası (ör. 3/5) ve "Bilgileri tamamla".
- **Sigorta türleri:** İkonlu kartlar; henüz hesaplanamayan türler "Yakında" etiketiyle görünür.
- **Kasko seçenekleri:** Ek teminatlar ve teklif alıp karşılaştırma.

## Sürüm 1.2 – Bildirimler ve ödemeler
- **Bildirimler:** Poliçe bitişi yaklaşınca, hasar onaylanınca / reddedilince, teklif hazır olunca, şifre değişince; e-posta ve uygulama içi bildirim, kullanıcı alma türünü seçer.
- **Yenileme hatırlatması:** Bitişine 30 gün kalan poliçeler için bildirim.
- **Ödemeler:** Taksit takibi ekranı.

## Sürüm 1.3 – Yönetim
- **Kullanıcı yönetimi:** Yönetici personel hesabı açar, rol verir, hesabı kapatır.

## Sonra (karar bekleyenler)
- **Yapay zeka özelliği** (hocanın şartı): Hasar fotoğrafı ön analizi; veritabanında alanları hazır.
- **Başka firmadan alınan poliçelerin takibi** ("Ekle" kartı).
- **Telefondan kayıt ve müşteri paneli** (mobil).
- **Veritabanı yedeği alma** düğmesi.
- **Sayfalama:** Listeler veri büyüdükçe 50/100'erli sayfalarla yüklenir (canlı kullanımda gerekecek; ayrıntı: [`PERFORMANS.md`](PERFORMANS.md)).

- **Parmak izi ile giriş**, **hasar uzmanının sahada telefon kullanması**.
- **Yeni sigorta türleri** (sağlık, DASK, seyahat…), **web ve mobil sürüm**, herkese açık yayın.
