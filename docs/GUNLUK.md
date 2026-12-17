# Aktivite Günlüğü

Projede yapılan her anlamlı adım buraya eklenir (en yeni en altta).

| Tarih | Yapılan | Nerede / Not |
|---|---|---|
| 01 Ara | Hafta 1: analiz, sınıf diyagramı, ER, SQL scripti, proje iskeleti | `main` (v1) |
| 08 Ara | Hafta 2: `VeriTabani`, `Musteri` kurucuları, müşteri ve poliçe CRUD ekranları | `main` (v1) |
| 08 Ara | Hafta 3: `Police` kalıtım hiyerarşisi, çok şekilli `PrimHesapla()` | `main` (v1) |
| 09–10 Ara | v2 planlaması: kapsam, takvim, telefon senaryoları, tasarım yönü kararları | Claude Code sohbeti |
| 10 Ara | Kurulum kontrolü: Git, .NET 10 SDK, VS 2026 (WinForms), SQL Server Express hazır; SSMS 22 kuruldu | Bilgisayar |
| 10 Ara | Repo bilgisayara indirildi, v1 incelendi ve hatasız derlendi | `Desktop\sigortam\Sigorta` |
| 10 Ara | `v2` branch'i açıldı | git |
| 10 Ara | `SigortaDB` oluşturuldu (7 tablo, örnek veriler); uygulamanın bağlantısı test edildi, uygulama açıldı | `Veritabani/SigortaDB.sql` |
| 10 Ara | Hocanın planı ve görselleri repoya taşındı | `docs/hoca/` |
| 10 Ara | Proje kuralları, plan, tasarım ve bu günlük oluşturuldu | `CLAUDE.md`, `docs/PLAN.md`, `docs/DESIGN.md`, `docs/GUNLUK.md` |
| 10 Ara | `v2` branch'i GitHub'a gönderildi (push) | `origin/v2` |
| 10 Ara | Hafta 4: `Prim` değer sınıfı (`+`, `-`, `*`, `<`, `>`, `<=`, `>=`, `==`, `!=`, iki kurucu, negatif tutar engeli) | `Models/Prim.cs` |
| 10 Ara | `PrimHesapla()` artık `Prim` döndürüyor; `HasarKarsilanirMi(Prim)` teminatla `<=` / `>=` ile karşılaştırıyor; prim listesindeki toplamlar `+` ile | `Models/*Police.cs`, `Forms/PrimListesiForm.cs` |
| 10 Ara | Test: operatörler ve 3 poliçe türünün primi örnek verilerle doğrulandı (21.000 / 6.000 / 1.966,50 TL) | PowerShell testi |
| 10 Ara | `Prim` commit'i GitHub'a gönderildi | `origin/v2` |
| 15 Ara | Hafta 4: `LogYazici` (`IDisposable` + yıkıcı `~LogYazici`), poliçe iptalinde `using` ile log | `Data/LogYazici.cs`, `PoliceIslemleri.IptalEt`, Poliçe listesi → "Poliçeyi İptal Et" |
| 15 Ara | Hafta 4: `Hasar` sınıfı (iki kurucu, doğrulama, `Onayla`/`Reddet`), hasar listesi ve bildirim/fotoğraf/karar ekranı | `Models/Hasar.cs`, `Data/HasarIslemleri.cs`, `Forms/HasarListeForm`, `Forms/HasarDetayForm` |
| 15 Ara | Giriş ekranı (SHA-256), oturum, rol bazlı menü, "Oturumu Kapat"; giriş/çıkış loglanıyor | `Forms/GirisForm`, `Models/Kullanici.cs`, `Data/KullaniciIslemleri.cs`, `Program.cs` |
| 15 Ara | Turkuaz tema tüm formlara uygulandı | `Forms/Tema.cs` |
| 15 Ara | Test: 31 uçtan uca test geçti (giriş, hasar bildirimi/karar, iptal, fotoğraf, yıkıcı); ekran görüntüleri kontrol edildi; veritabanı demo verisine sıfırlandı | C# test programı |
| 15 Ara | Hafta 4 commit'i GitHub'a gönderildi | `origin/v2` |
| 15 Ara | Hafta 5: Raporlar ekranı – müşteri bazlı prim (Prim `+` ile), bitişi yaklaşan poliçeler, hasar oranı | `Data/RaporIslemleri.cs`, `Forms/RaporForm` |
| 15 Ara | Hafta 5: poliçe listesine bitiş tarihi aralığı filtresi (aşırı yüklenmiş `Listele`) | `Forms/PoliceListeForm`, `Data/PoliceIslemleri.cs` |
| 15 Ara | Test: rapor tutarları elle hesapla karşılaştırıldı (Kasko hasar oranı %64,1, genel %52,5), filtreler ve doğrulamalar denendi; ekranlar kontrol edildi | C# test programı |
| 15 Ara | README güncellendi: Hafta 4–5 bölümleri, kullanıcı/rol tablosu, klasör yapısı | `README.md` |
| 15 Ara | Hafta 5 commit'i GitHub'a gönderildi | `origin/v2` |
| 15 Ara | `v2`, `main`'e fast-forward ile merge edildi ve push edildi; GitHub ana sayfası güncel README'yi gösteriyor | `main` = `v2` (`02b26fa`) |
| 15 Ara | Sunum için Release derlemesi ve masaüstü kısayolu oluşturuldu | `Masaüstü\Sigorta360\`, `Masaüstü\Sigorta360.lnk` |
| 15 Ara | `gmail-giris` branch'i açıldı | git |
| 15 Ara | Google ile giriş (OAuth 2.0, loopback + PKCE): giriş ekranında "Google ile giriş yap", Dosya → "Google Hesabımı Bağla"; giriş ve bağlama loglanıyor | `Data/GoogleGiris.cs`, `KullaniciIslemleri`, `GirisForm`, `AnaForm` |
| 15 Ara | Veritabanı: `Kullanicilar.Eposta` (filtreli benzersiz indeks); mevcut veritabanına veri silmeden uygulandı | `Veritabani/SigortaDB.sql`, `Veritabani/Guncelleme_01_GoogleEposta.sql` |
| 15 Ara | Gizli Google ayarları ayrı dosyada (`GoogleGiris.config`, .gitignore'da); kurulum rehberi yazıldı | `GoogleGiris.ornek.config`, `docs/GOOGLE_GIRIS.md` |
| 15 Ara | Test: 13 test geçti (belirteç doğrulama, hesap bağlama, bağlı hesapla giriş); gerçek Google girişi Client ID bekliyor | C# test programı |
| 15 Ara | `piyasa-degerleri` branch'i açıldı (`gmail-giris` üzerine) | git |
| 15 Ara | Piyasa değerleri araştırıldı (SEDDK Aralık 2026 trafik tavanları ve basamakları, DASK 2026 birim bedel/binde oranları, kasko oran ve hasarsızlık indirimleri) | Kaynaklar `PrimTarifeleri.Kaynak` sütununda |
| 15 Ara | Veritabanı: `SigortaTurleri` (genişletilebilir türler, poliçe no ön eki) ve `PrimTarifeleri` (42 değer); `Policeler`'e Il, Basamak, YapiTarzi; risk grubu 1-7 | `Veritabani/SigortaDB.sql` |
| 15 Ara | Prim hesapları tarifeye bağlandı: Kasko (oran + hasarsızlık kademesi), Trafik (tavan × il × basamak, yeni aşırı yüklenmiş kurucu), Konut (DASK bedeli = teminat, binde oran, 2000 öncesi sürprim) | `Models/Tarife.cs`, `*Police.cs`, `PoliceFabrikasi` |
| 15 Ara | Poliçe ekranına il, basamak, yapı tarzı; türler ve seçenekler tablolardan doluyor; yönetici için Tarifeler ekranı | `PoliceDetayForm`, `PoliceListeForm`, `Forms/TarifeForm` |
| 15 Ara | Örnek veriler yeni tarifeyle yeniden hesaplandı (primler = ödemeler); test: 25 test geçti, 10 poliçenin kod primi kayıtlı primle aynı; veritabanı sıfırlandı | `SigortaDB.sql`, C# test programı |
| 15 Ara | `gmail-giris` ve `piyasa-degerleri`, `v2` ve `main`'e fast-forward ile merge edildi ve GitHub'a gönderildi | `main` = `v2` |
| 15 Ara | Masaüstü kısayolunun sürümü yeni veritabanı yapısıyla uyumlu olacak şekilde yeniden derlendi (Sürüm 0.6) | `Masaüstü\Sigorta360\` |
| 15 Ara | Google Cloud kurulumu (tarayıcıdan birlikte): `sigorta360` projesi, OAuth onay ekranı (harici, test modu, test kullanıcısı eklendi), masaüstü Client ID; bilgiler `GoogleGiris.config`'te (git dışı) | Google Cloud Console |
| 15 Ara | Gerçek Google ile giriş denendi: bağlı olmayan hesap reddedildi, Dosya → "Google Hesabımı Bağla" sonrası şifresiz giriş çalıştı | Masaüstü sürümü |
| 15 Ara | Google ile giriş `v2`'de GitHub'a gönderildi; `telefon` branch'i açıldı | git |
| 15 Ara | Veritabanı: `QrOturumlari` (tek kullanımlık QR anahtarları), `HasarFotograflari.Veri` (fotoğraf veritabanında), `Hasarlar.BildirimKaynagi` | `Veritabani/SigortaDB.sql` |
| 15 Ara | Telefon sunucusu (ASP.NET Core, .NET 10): müşterinin hasar bildirimi (TC + poliçe no, kamera), QR giriş onayı, QR ile fotoğraf ekleme; QRCoder ile QR üretimi | `SigortaPoliceYonetimi.Mobil/` |
| 15 Ara | Masaüstü: QR penceresi (giriş / fotoğraf / hasar bildirimi), giriş ekranına "Telefonla QR ile giriş", hasar ekranlarına telefon düğmeleri; sunucu kapalıysa otomatik başlatma | `Forms/QrForm`, `Data/QrIslemleri.cs`, `Data/MobilBaglanti.cs` |
| 15 Ara | Test: 19 uçtan uca test geçti (QR onay/tek kullanım/süre/iptal, telefondan fotoğraf, hatalı dosya ve TC); telefon sayfaları mobil görünümde kontrol edildi; masaüstü kısayolu ve Mobil sunucusu yayınlandı | C# test programı, curl |
| 15 Ara | Gerçek telefonla (Galaxy A56) denendi: müşterinin hasar bildirimi fotoğrafla masaüstüne "Telefon" kaynağıyla düştü, QR ile giriş çalıştı | Masaüstü kısayolu + Mobil sunucu |
| 15 Ara | `telefon`, `v2` ve `main`'e merge edildi ve GitHub'a gönderildi | `main` = `v2` (`6b5066c`) |
| 15 Ara | Ara sunum için Claude Doc hazırlandı: proje özeti ve durum, ne yaptık, ne kullandık (mimari çizimi), 5 dk demo senaryosu, olası sorular | [Sigorta360 – Proje Sunum Notu](https://claude.ai/artifact/PNVCKE9BB1Yf7DWuKBorcz) |
| 17 Ara | Durum değerlendirmesi: Hafta 6 maddeleri ve gerçek yapay zeka özelliği eksik; okul ağında telefon bağlantısı ve iPhone denenmedi | Sohbet |
| 17 Ara | Görünüm seçenekleri sunuldu, Hiro seçti: sol menü + özet ekranı, kurumsal lacivert, açık/koyu tema, logo/ikon, yeni giriş ekranı, renkli durum etiketleri, buton ikonları; `gorunum` branch'i açıldı | git |
| 17 Ara | Tema yeniden yazıldı: lacivert açık/koyu palet (seçim saklanır), Segoe Fluent buton ikonları, "Durum" sütunu renkli etiket, koyu modda açılır liste ve sekme çizimi | `Forms/Tema.cs` |
| 17 Ara | Logo (kalkan + 360° halka) kodla çizildi, `Sigorta360.ico` (16–256 px) üretilip exe ikonu yapıldı | `Forms/Logo.cs`, `Sigorta360.ico` |
| 17 Ara | Ana pencere: üst menü yerine rol bazlı sol menü, listeler sağ alana gömülü (dar ekranda kaydırma çubuğu), ilk açılışta tam ekran; açık/koyu geçişinde pencere tekrar giriş istemeden yenilenir | `Forms/AnaForm`, `Program.cs` |
| 17 Ara | Özet ekranı: 4 sayı kartı, rol bazlı hızlı işlemler, bitişi yaklaşan poliçeler ve bekleyen hasarlar | `Forms/OzetPaneli.cs`, `RaporIslemleri.Ozet()` |
| 17 Ara | Giriş ekranı iki sütunlu oldu (logo alanı + giriş, "veya" ayıracı); telefon sayfaları laciverte geçti, telefon koyu moddaysa koyu görünüyor | `Forms/GirisForm`, `Mobil/wwwroot/stil.css` |
| 17 Ara | Kontrol: tüm ana ekranlar açık ve koyu modda, 1536×816 ve dar pencerede ekran görüntüsüyle incelendi; telefon sayfaları mobil boyutta iki modda kontrol edildi | C# ekran görüntüsü programı, tarayıcı |
| 17 Ara | Masaüstü kopyası (`Desktop\Sigorta360`) yeni görünüme güncellendi: Release exe + telefon sunucusu yeniden yayınlandı (sağlık kontrolü ve lacivert stil doğrulandı), kısayol ikonu yenilendi | Masaüstü kısayolu |
| 17 Ara | Hiro yeni görünümü yeterli bulmadı, modern SaaS görünüm istedi. Hoca hazır WinForms arayüz kütüphanesine izin verdi (listeler DataGridView kalmalı); Guna UI2 ücretli olduğu için elendi, ReaLTaiizor / Siticone aday | Sohbet |
| 17 Ara | SaaS görünüm seçenekleri canvas'ı hazırlandı: A zümrüt (Hiro'nun örneği), B lacivert (Poliçe Yönetimi tasarım sistemi), C açık indigo; seçim bekliyor | [Görünüm seçenekleri](https://claude.ai/artifact/E5Jaotkqv4nXFoavaMZxEo) |
| 17 Ara | Hocanın yeni istekleri, Hiro'nun ek özellik listesi ve Claude önerileri birlikte netleştirildi; sürümlere ayrılmış yol haritası yazıldı, README'ye özeti eklendi | `docs/YOL_HARITASI.md`, `README.md` |
| 17 Ara | Yol haritası `v2` ve `main`'e merge edilip GitHub'a gönderildi | `main` = `v2` (`c48fdb8`) |
| 17 Ara | Çalışma düzeni: küçük işler Sonnet alt ajan (1 adet), asıl iş Opus 5.5, planlama ve kontrol Fable 5.2 danışman | Claude Code ayarı |
| 17 Ara | Ajan kayıt dosyası açıldı: alt ajan ve danışman çağrıları tarih-saat, görev, işlemler, sonuç ve kontrolle kaydedilecek; kural CLAUDE.md'ye eklendi | `docs/AJAN_LOG.md`, `CLAUDE.md` |
| 17 Ara | `gorunum` (0.7) `v2`'ye merge edildi (GUNLUK çakışması tarih sırasıyla birleştirildi); 0.8 için `disari-aktarma` branch'i açıldı | `v2` (`4b9a415`) |
| 17 Ara | Excel/PDF kütüphaneleri NuGet'te doğrulanıp eklendi: ClosedXML 0.105.1 (MIT), PDFsharp-MigraDoc-GDI 6.2.4 (MIT; 6.5+ AGPL olduğu için sürüm sabitlendi), SixLabors.Fonts 1.0.0 (Apache-2.0) | `SigortaPoliceYonetimi.csproj` (PackageReference) |
| 17 Ara | Ortak "Dışa aktar" butonu (Excel / PDF menüsü): ekrandaki tablo görünen sütunları ve gösterilen değerleriyle aktarılır; Excel'de sayı/tarih hesaplanabilir, PDF yatay A4, başlık her sayfada tekrar eder, sayfa numaralı. Poliçeler, Müşteriler, Hasarlar, Prim listesi, Tarifeler ve 3 rapor | `Forms/DisariAktarma.cs`, liste formları, `RaporForm.AktifRapor()` |
| 17 Ara | Kontrol: 6 ekranın 9 tablosu (rapor ekranında seçili müşterinin poliçeleri dahil) dolu veriyle Excel ve PDF'e yazıldı, Excel geri okunup Türkçe karakter/durum/sayı biçimi, PDF metni ve görüntüsü incelendi; ekranlar 1150×700 ve 1536×816'da açık/koyu kontrol edildi. Kaydet penceresi ve menü elle denenmedi | test programı (scratchpad) |
| 17 Ara | Danışman kontrolü sonrası düzeltme: müşteri raporunun ikinci tablosu müşteri adıyla başlıklanıyor, Excel'de saatli tarihler saatiyle yazılıyor | `RaporForm.cs`, `DisariAktarma.cs` |
| 17 Ara | İş sırası Fable danışmanla çıkarıldı (dışa aktarma kapanışı → tek belge PDF → Bluetooth → YZ yeri → Hafta 6 → 0.9 görünüm → 1.0–1.3); her adım ayrı branch'te, tek tek ilerlenecek. Çalışma ayarı: Opus 5.5, orta (medium) | Sohbet, `docs/AJAN_LOG.md` |
| 17 Ara | Hiro dışa aktarmayı denedi, çalıştı; `disari-aktarma` `v2`'ye merge edildi (GitHub'a gönderilmedi) | `v2` |
| 17 Ara | `belge-pdf` branch'i: tek poliçe belgesi (temel bilgiler, sigortalı – TC maskeli, türe özel bilgiler, Sigortalı/Acente imza alanı) ve tek hasar dosyası (hasar bilgileri, poliçe özeti ve teminat kontrolü, fotoğraflar küçültülmüş 2'li ızgarada, Hasar uzmanı imza alanı) PDF olarak; "PDF olarak kaydet" butonu poliçe düzenle ve hasar inceleme pencerelerinde. Türe özel alanlar `Police.TureOzelBilgiler()` virtual metoduyla (alt sınıflar override). Başlıkta şimdilik yazı; logo tasarım bitince eklenecek | `Forms/BelgePdf.cs`, `Models/*Police.cs`, `HasarIslemleri.BelgeBilgisi/FotografBaytlari` |
| 17 Ara | Kontrol: 3 türden poliçe belgesi ve 3 hasar dosyası (fotoğrafsız, telefondan gelen gerçek fotoğraflı, 3 deneme fotoğraflı) test programıyla üretilip incelendi; pencerelerde buton yeri açık/koyu kontrol edildi. Butona tıklayıp kaydetme elle denenmedi. Not: örnek verideki masaüstü fotoğraflarının dosyaları `bin\Debug\Fotograflar`'da yok, belgede atlanıyor | test programı (scratchpad) |
| 17 Ara | Danışman kontrolü sonrası: teminat satırı "(bugünkü poliçe durumuyla)" diye adlandırıldı; dosyası bulunamayan fotoğraflar için "kayıtlı ama dosyası bulunamadı" yazılıyor. 3 türün poliçe belgesi ve 4 hasar dosyası (fotoğrafsız, dosyası eksik, telefondan gelen, 3 deneme fotoğraflı) yeniden üretilip tek tek okundu | `Forms/BelgePdf.cs`, `Forms/HasarDetayForm.cs` |
| 17 Ara | Hiro'nun denemesinden düzeltme: hasar penceresinde "PDF olarak kaydet" butonunu geniş "Durum" yazısının beyaz zemini örtüyordu (yazı kutusu kısaltıldı, buton öne alındı); dosyası bulunamayan fotoğrafta önizleme boş kalmak yerine "Fotoğraf dosyası bu bilgisayarda bulunamadı" yazıyor. Not: Hasar #1'in fotoğrafları örnek veride yalnızca kayıt olarak var, dosyaları hiç yoktu (branch ile ilgisi yok) | `Forms/BelgePdf.cs`, `Forms/HasarDetayForm.cs` |
| 17 Ara | Masaüstü kopyası (`Desktop\Sigorta360`) `belge-pdf` sürümüne güncellendi: Release exe, yeni exe.config (kütüphane yönlendirmeleri; bağlantı ayarı aynı) ve 29 kütüphane DLL'i kopyalandı; `GoogleGiris.config` ve `Mobil\` dokunulmadı. Kopyadaki dosyalarla 7 belge PDF'i üretilerek denendi | Masaüstü kısayolu |
| 17 Ara | Hiro belge PDF'lerini kısayoldan denedi (fotoğraf belgede çıktı); `belge-pdf` `v2`'ye merge edildi, 0.8'in Excel/PDF kısmı bitti (GitHub'a gönderilmedi) | `v2` |
| 17 Ara | `bluetooth` branch'i açıldı; 32feet.NET (`InTheHand.Net.Bluetooth` 4.2.5, MIT, .NET Framework 4.6.2+) eklendi | `SigortaPoliceYonetimi.csproj` |
| 17 Ara | Bluetooth denemesi (Galaxy A56 eşleştirildi): telefonda olmayan uydurma bir servise bağlanma denemesi telefon yakındayken 0,05–0,7 sn'de "servis yok" (10049), Bluetooth kapalıyken ~12,8 sn sonra "yanıt yok" (10060) döndü (sessiz yöntemin kapalı denemesinde ilk sonuç 10060, sonraki ikisi telefon tekrar açılırken 10049) → yakınlık ayırt edilebiliyor, sessiz yöntemde telefonda bildirim çıkmadı. Gerçek servislere (Handsfree/OBEX) bağlanma telefona bildirim düşürdüğü için kullanılmayacak | deneme programı (scratchpad) |
| 18 Ara | QR + Bluetooth ile giriş: QR telefonda onaylandıktan sonra kullanıcının bağlı telefonu Bluetooth ile en çok 10 sn aranır; bulunamazsa oturum kapatılır ve giriş reddedilir, bağlı telefon yoksa uyarıyla geçilir (sonuç loglanır). Sol menüye "Telefonumu bağla" (eşleşmiş cihaz listesi, bağla / yakınlığı dene / kaldır) eklendi; 1.0'da Profil > Hesap ayarlarına taşınacak | `Data/BluetoothYakinlik.cs`, `Forms/TelefonBaglaForm.cs`, `Forms/GirisForm.cs`, `Forms/AnaForm.cs` |
| 18 Ara | Veritabanı: `Kullanicilar.BluetoothAdres` ve `BluetoothCihaz` sütunları (yerel SigortaDB'ye güncelleme scriptiyle uygulandı) | `Veritabani/Guncelleme_02_Bluetooth.sql`, `SigortaDB.sql` |
| 18 Ara | Kontrol: telefon bağlama/okuma/kaldırma ve yakınlık kontrolü test programıyla gerçek telefonla denendi (Bluetooth kapalıyken 10 sn sonra "bulunamadı", açıkken ~4 sn'de "yakında"); pencere ve sol menü 1150×700'de kontrol edildi. QR + Bluetooth girişinin tamamı henüz elle denenmedi | test programı (scratchpad) |
| 18 Ara | Masaüstü kopyası `bluetooth` sürümüne güncellendi (Release exe + `InTheHand.Net.Bluetooth.dll`; config aynı; `GoogleGiris.config` ve `Mobil\` dokunulmadı) | Masaüstü kısayolu |
| 18 Ara | Hiro QR + Bluetooth girişini üç durumda denedi (telefon yakında → giriş, Bluetooth kapalı → red, bağlı telefon yok → uyarıyla giriş), üçü de çalıştı. Sürüm 0.8 olarak kapatıldı: durum çubuğu, README (sürüm, ek geliştirmeler, yol haritası, güncelleme scriptleri) ve yol haritası güncellendi | `README.md`, `docs/YOL_HARITASI.md`, `AnaForm.cs` |
| 18 Ara | `bluetooth` `v2`'ye merge edildi; Sürüm 0.8 `v2`'de tamam (GitHub'a gönderilmedi) | `v2` |
| 18 Ara | Sürüm 0.8 GitHub'a gönderildi: `main` = `v2` | `main` = `v2` (`22e3a46`) |
| 18 Ara | 0.9 görünüm başladı: `gorunum-saas` branch'i açıldı; seçimler A Zümrüt, yalnız açık tema, küçük Hesap ayarları sayfası, zil sadece ikon, önce maket. Canvas'a "A Zümrüt maketi" sayfası eklendi: ana pencere (avatar menüsü açık), Poliçeler listesi, Hesap ayarları, Poliçe düzenle penceresi, Giriş, Bileşenler (buton, rozet, giriş kutusu); demo verisiyle | [Görünüm canvas'ı](https://claude.ai/artifact/E5Jaotkqv4nXFoavaMZxEo#page-maket) |
| 18 Ara | Maket revizyonu (Hiro'nun 6 maddesi): grafik kartı içerik kadar, kartlarla arası açıldı, halka grafikte imleçle etiket; hesap menüsü koyu profil kartının içinde açılıyor; zil sarı + kırmızı sayı, tıklayınca son 3 bildirim ve kaydırmalı "Tüm bildirimler" penceresi; Hasar bildir'de sarı uyarı ikonu; listelerde ızgara içinde seçim kutucukları ve "seçilenler / tümü" dışa aktarma menüsü; "Bağlı değil" yumuşak kırmızı; alt durum çubuğu kaldırıldı. Bildirim paneli ve seçerek dışa aktarma kodlamada eklenecek | [Görünüm canvas'ı](https://claude.ai/artifact/E5Jaotkqv4nXFoavaMZxEo#page-maket) |
| 18 Ara | Maket revizyonu 2: hesap menüsünde yalnız Hesap ayarları ve Oturumu kapat (Hakkında ayarlar sayfasında); Dışa aktar menüsü seçime göre tek başlık (Seçilenler (n) / Seçilenler – tümü / Listedekilerin tümü) + Excel/PDF; Hesap ayarları ortalandı, genişletildi, "Hesabımı sil" eklendi; Hesabı sil onay penceresi (30 gün uyarısı, onay kutusu); Giriş'e Şifremi unuttum ve Kayıt ol linki; yeni Kayıt ol ekranı (KVKK Aydınlatma Metni ve Kullanıcı Sözleşmesi zorunlu kutucuklar, işaretlenmezse kırmızı uyarı). Kayıt/KVKK/Hesap silme kodlaması 1.0'da | [Görünüm canvas'ı](https://claude.ai/artifact/E5Jaotkqv4nXFoavaMZxEo#page-maket) |
| 18 Ara | 0.9 kodlama adım 0–1: önizleme galerisi kuruldu (ekran görüntüleri `bin/onizleme/index.html`, Görünüm 0 = 0.8 hali); Tema.cs Zümrüt paletine geçti (menü #0B4F3C, ana #0E7C5A, tehlike #C4321F, sarı #C98A00), koyu mod kapatıldı ve düğmesi gizlendi | `Forms/Tema.cs`, `Forms/AnaForm.cs` |
| 18 Ara | Performans ve bellek bulguları raporu açıldı (çift tamponlama, Raporlar'daki yazı tipi israfı, bağlantılar temiz, sayfalama sonra); plan güncellendi: düzeltmeler 0.9 adım 2–4'te, genel tarama kapanışta. Sayfalama yol haritasının "Sonra" bölümüne eklendi | `docs/PERFORMANS.md`, `docs/YOL_HARITASI.md` |
| 18 Ara | 0.9 adım 2: yuvarlak butonlar (kendi çizimimiz, Paint): köşe 8 px (ekran ölçeğiyle büyür), yazı ve ikon ortalı; birincil ve Onayla dolu yeşil, Sil/Reddet/İptal dolu kırmızı, ikincil beyaz + gri çerçeve; üzerine gelme, basılma, klavye odağı ve devre dışı halleri; Hasar bildir'de sarı ikon; butonlarda çift tamponlama. Dışa aktar ve PDF butonları da aynı kuralla çiziliyor | `Forms/Tema.cs` |
