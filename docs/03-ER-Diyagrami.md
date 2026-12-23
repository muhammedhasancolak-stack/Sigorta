# 3. ER (Varlık-İlişki) Diyagramı

> Veritabanı: **SigortaDB** (SQL Server) · Script: [`Veritabani/SigortaDB.sql`](../Veritabani/SigortaDB.sql)
> **14 tablo**, **16 yabancı anahtar (FK)** ilişkisi. `Policeler` tablosu **Tur** sütunuyla kalıtım hiyerarşisini
> (Kasko / Trafik / Konut) tek tabloda tutar (*Single Table Inheritance*).

```mermaid
erDiagram
    SigortaTurleri ||--o{ PrimTarifeleri : "tarifesi"
    SigortaTurleri ||--o{ Policeler : "türü"
    Kullanicilar ||--o{ Policeler : "düzenler"
    Kullanicilar |o--o{ Hasarlar : "değerlendirir"
    Kullanicilar |o--o{ Loglar : "işlem yapar"
    Kullanicilar |o--o{ QrOturumlari : "girişi onaylar"
    Kullanicilar ||--o{ Onaylar : "metinleri onaylar"
    Kullanicilar ||--o{ DogrulamaKodlari : "kod ister"
    Kullanicilar ||--o{ Bildirimler : "bildirim alır"
    Musteriler   |o--o| Kullanicilar : "müşteri hesabı"
    Musteriler   ||--o{ Policeler : "sahiptir"
    Policeler    ||--o{ Hasarlar : "içerir"
    Policeler    ||--o{ Odemeler : "ödenir"
    Policeler    ||--o{ TaksitPlani : "taksitlenir"
    Hasarlar     ||--o{ HasarFotograflari : "fotoğrafları"
    Hasarlar     |o--o{ QrOturumlari : "fotoğraf ekleme"

    Kullanicilar {
        int KullaniciId PK
        nvarchar KullaniciAdi UK
        varchar SifreHash "PBKDF2"
        nvarchar AdSoyad
        nvarchar Rol "Acente | HasarUzmani | Yonetici | Musteri"
        bit Aktif
        nvarchar Eposta UK "NULL olabilir"
        nvarchar BluetoothAdres "bağlı telefon"
        nvarchar BluetoothCihaz "telefonun adı"
        int MusteriId FK "müşteri hesabında, tekil"
        bit EpostaDogrulandi
        int HataliGirisSayisi
        datetime KilitBitis "geçici kilit"
        datetime SilmeIstegiTarihi "yalnız işaret"
        datetime KayitTarihi
    }

    Musteriler {
        int MusteriId PK
        nvarchar Ad
        nvarchar Soyad
        char TcKimlikNo UK "11 hane"
        nvarchar Telefon
        nvarchar Adres
        nvarchar Eposta
        date DogumTarihi
        datetime KayitTarihi
    }

    SigortaTurleri {
        nvarchar TurKodu PK "Kasko | Trafik | Konut"
        nvarchar Ad
        nvarchar PoliceOnEki UK "KSK | TRF | KNT"
        nvarchar Aciklama
        int Sira
        bit Aktif
    }

    PrimTarifeleri {
        int TarifeId PK
        nvarchar TurKodu FK
        nvarchar Parametre "ör. Basamak.4"
        decimal Deger
        nvarchar Aciklama
        nvarchar Kaynak
        datetime GuncellemeTarihi
    }

    Policeler {
        int PoliceId PK
        nvarchar PoliceNo UK
        int MusteriId FK
        int KullaniciId FK
        nvarchar Tur FK "Kasko | Trafik | Konut"
        date BaslangicTarihi
        date BitisTarihi
        decimal TeminatTutari
        decimal PrimTutari
        nvarchar Durum "Aktif | Iptal | SuresiDoldu"
        datetime OlusturmaTarihi
        nvarchar Plaka "Kasko, Trafik"
        nvarchar MarkaModel "Kasko"
        int ModelYili "Kasko"
        decimal AracDegeri "Kasko"
        int HasarsizlikYili "Kasko"
        nvarchar AracTuru "Trafik"
        nvarchar Il "Trafik"
        tinyint Basamak "Trafik 0-8"
        nvarchar KonutAdresi "Konut"
        int Metrekare "Konut"
        tinyint DepremBolgesi "Konut, DASK risk grubu 1-7"
        int BinaYasi "Konut"
        int YapimYili "Konut"
        nvarchar YapiTarzi "Konut, Betonarme | Diger"
    }

    Hasarlar {
        int HasarId PK
        int PoliceId FK
        int UzmanId FK "NULL olabilir"
        date HasarTarihi
        datetime BildirimTarihi
        nvarchar Aciklama
        decimal TalepTutari
        decimal OnaylananTutar
        nvarchar Durum "Beklemede | Onaylandi | Reddedildi"
        nvarchar YzHasarTuru "Yapay zeka (planlanan)"
        nvarchar YzSiddet "Hafif | Orta | Agir"
        decimal YzTahminiTutar "Yapay zeka (planlanan)"
        nvarchar KararNotu
        nvarchar BildirimKaynagi "Masaustu | Telefon"
    }

    HasarFotograflari {
        int FotografId PK
        int HasarId FK
        nvarchar DosyaYolu
        nvarchar Kaynak "Telefon | Masaustu"
        datetime YuklemeTarihi
        varbinary Veri "fotoğrafın kendisi"
    }

    QrOturumlari {
        char Token PK "32 karakter"
        nvarchar Amac "Giris | Fotograf"
        nvarchar Durum "Bekliyor | Onaylandi | Kullanildi | Iptal"
        int KullaniciId FK "NULL olabilir"
        int HasarId FK "NULL olabilir"
        datetime OlusturmaTarihi
        datetime SonGecerlilik
    }

    Odemeler {
        int OdemeId PK
        int PoliceId FK
        decimal Tutar
        date OdemeTarihi
        int TaksitNo
        nvarchar OdemeTuru "Nakit | KrediKarti | Havale"
    }

    TaksitPlani {
        int PlanId PK
        int PoliceId FK
        int TaksitNo "1-12"
        date VadeTarihi
        decimal Tutar
    }

    Loglar {
        int LogId PK
        datetime Tarih
        int KullaniciId FK "NULL olabilir"
        nvarchar Islem
        nvarchar Aciklama
    }

    Onaylar {
        int OnayId PK
        int KullaniciId FK
        nvarchar Tur "KVKK | Sozlesme"
        nvarchar MetinSurumu
        datetime OnayTarihi
    }

    DogrulamaKodlari {
        int KodId PK
        int KullaniciId FK
        nvarchar Amac "Kayit | SifreSifirla"
        varchar KodHash "kodun özeti"
        datetime OlusturmaTarihi
        datetime SonGecerlilik
        int Deneme
        bit Kullanildi
    }

    Bildirimler {
        int BildirimId PK
        int KullaniciId FK
        nvarchar Tur "YeniHasar | HasarKarar | PoliceBitis | Odeme | Hesap"
        nvarchar Baslik
        nvarchar Metin
        nvarchar HedefSayfa
        nvarchar Anahtar "aynı olay iki kez yazılmaz"
        bit Okundu
        datetime Tarih
    }
```

## 3.1 Tablolar

| Tablo | Açıklama | Örnek veri |
|---|---|---|
| `Kullanicilar` | Sistemi kullanan acente, hasar uzmanı, yönetici ve müşteri hesapları | 3 |
| `Musteriler` | Sigortalı kişiler | 6 |
| `SigortaTurleri` | Sigorta türleri ve poliçe no ön ekleri | 3 |
| `PrimTarifeleri` | Prim hesabında kullanılan oran, tavan prim ve katsayılar | 44 |
| `Policeler` | Kasko / Trafik / Konut poliçeleri (**Tur** sütunlu) | 10 |
| `Hasarlar` | Poliçeye bağlı hasar bildirimleri; yapay zeka alanları (`Yz*`) hazır, şimdilik yalnız örnek veriyle dolu | 4 |
| `HasarFotograflari` | Telefondan / masaüstünden yüklenen hasar fotoğrafları | 4 |
| `QrOturumlari` | Telefonla giriş ve fotoğraf ekleme için kısa süreli QR kayıtları | – |
| `Odemeler` | Alınan prim ödemeleri | 14 |
| `TaksitPlani` | Planlanan taksitler ve vadeleri | – |
| `Loglar` | İşlem kayıtları (`LogYazici` ve veritabanı işlemleri içinden) | 3 |
| `Onaylar` | KVKK ve sözleşme onayları (metin sürümüyle) | – |
| `DogrulamaKodlari` | E-posta doğrulama ve şifre sıfırlama kodlarının özeti | – |
| `Bildirimler` | Uygulama içi bildirimler (zil) | – |

## 3.2 Kısıtlar (Constraints)

- `Musteriler.TcKimlikNo` **UNIQUE**; yalnızca rakam ve ilk hanesi 0 değil (`CHECK`). 11 hane kontrolü `Musteri` sınıfındadır.
- `Kullanicilar.KullaniciAdi` **UNIQUE**; `Eposta` ve `MusteriId` doluysa tekildir (bir müşteriye en çok bir hesap).
- `Kullanicilar.Rol` yalnızca `Acente`, `HasarUzmani`, `Yonetici`, `Musteri` olabilir (`CHECK`).
- `Policeler.BitisTarihi > BaslangicTarihi` (`CHECK`).
- `Policeler.Tur`, `SigortaTurleri` tablosundan gelir (FK); üç türün zorunlu sütunları `CHECK` ile denetlenir
  (ör. Kasko → `Plaka`, `AracDegeri` ve `HasarsizlikYili` boş olamaz).
- `Policeler.DepremBolgesi` 1–7 arası (DASK risk grubu, 1 en riskli); `Basamak` 0–8 arası; `YapiTarzi` `Betonarme` veya `Diger`.
- `PrimTarifeleri` içinde aynı tür + parametre bir kez bulunur; `Deger` negatif olamaz.
- Tutar sütunları negatif olamaz; teminat, talep, ödeme ve taksit tutarı sıfırdan büyüktür.
- `Odemeler` ve `TaksitPlani`: taksit no 1–12 arası, aynı poliçede aynı taksit no bir kez.
- `Onaylar` (kullanıcı + tür + metin sürümü) ve `Bildirimler` (kullanıcı + anahtar) tekildir.
- **ON DELETE CASCADE:** `HasarFotograflari → Hasarlar`, `QrOturumlari → Hasarlar`, `TaksitPlani → Policeler`
  (hasar ya da poliçe silinince bağlı kayıtlar da silinir).
