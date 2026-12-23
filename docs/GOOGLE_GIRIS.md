# Google ile Giriş – Kurulum

Uygulama, Google'ın masaüstü uygulamaları için önerdiği yöntemi kullanır: tarayıcıda Google girişi açılır,
giriş bitince Google bilgisayardaki `http://127.0.0.1:PORT/` adresine döner ve uygulama Gmail adresini alır
(OAuth 2.0 + PKCE). Şifre uygulamaya hiç gelmez.

## 1. Google Cloud'da istemci kimliği oluşturma (bir kez)

1. https://console.cloud.google.com adresinde yeni bir proje aç (ör. `Sigorta360`).
2. **APIs & Services → OAuth consent screen**: uygulama adı `Sigorta360`, kullanıcı türü **External**,
   kapsam olarak yalnızca `openid` ve `email`. Test aşamasında **Test users** listesine kendi Gmail adresini ekle.
3. **APIs & Services → Credentials → Create credentials → OAuth client ID**, tür: **Desktop app**.
4. Çıkan **Client ID** ve **Client Secret** değerlerini not et.

## 2. Uygulamaya tanıtma

1. `SigortaPoliceYonetimi/GoogleGiris.ornek.config` dosyasını aynı klasöre `GoogleGiris.config` adıyla kopyala.
2. İçindeki `GoogleClientId` ve `GoogleClientSecret` değerlerini kendi değerlerinle değiştir.
3. Projeyi derle; dosya otomatik olarak uygulama klasörüne kopyalanır.

`GoogleGiris.config` `.gitignore` içindedir, GitHub'a gönderilmez.

## 3. Kullanma

1. Kullanıcı adı ve şifreyle giriş yap → sol alttaki hesap kartı → **Hesap ayarları** → Google hesabı → **Bağla** → tarayıcıda Gmail hesabını seç.
2. Sonraki girişlerde giriş ekranındaki **Google ile giriş yap** düğmesi yeterli.

Bir Google hesabı yalnızca bir kullanıcıya bağlanabilir. Bağlı olmayan hesapla girilemez.

## Mevcut veritabanı için

Eski `SigortaDB` kullanılıyorsa `Veritabani/Guncelleme_01_GoogleEposta.sql` bir kez çalıştırılır
(veriler silinmez). Sıfırdan kurulumda `SigortaDB.sql` yeterlidir.
