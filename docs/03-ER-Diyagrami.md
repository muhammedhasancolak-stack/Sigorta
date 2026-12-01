# 3. ER (Varlık-İlişki) Diyagramı

> Veritabanı: **SigortaDB** (SQL Server) · Script: [`Veritabani/SigortaDB.sql`](../Veritabani/SigortaDB.sql)
> **7 tablo**, **7 yabancı anahtar (FK)** ilişkisi. `Policeler` tablosu **Tur** sütunuyla kalıtım hiyerarşisini
> (Kasko / Trafik / Konut) tek tabloda tutar (*Single Table Inheritance*).

```mermaid
erDiagram
    Kullanicilar ||--o{ Policeler : "düzenler"
    Kullanicilar ||--o{ Hasarlar : "değerlendirir"
    Kullanicilar ||--o{ Loglar : "işlem yapar"
    Musteriler   ||--o{ Policeler : "sahiptir"
    Policeler    ||--o{ Hasarlar : "içerir"
    Policeler    ||--o{ Odemeler : "ödenir"
    Hasarlar     ||--o{ HasarFotograflari : "fotoğrafları"

    Kullanicilar {
        int KullaniciId PK
        nvarchar KullaniciAdi UK
        char SifreHash
        nvarchar AdSoyad
        nvarchar Rol "Acente | HasarUzmani | Yonetici"
        bit Aktif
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

    Policeler {
        int PoliceId PK
        nvarchar PoliceNo UK
        int MusteriId FK
        int KullaniciId FK
        nvarchar Tur "Kasko | Trafik | Konut"
        date BaslangicTarihi
        date BitisTarihi
        decimal TeminatTutari
        decimal PrimTutari
        nvarchar Durum "Aktif | Iptal | SuresiDoldu"
        nvarchar Plaka "Kasko, Trafik"
        nvarchar MarkaModel "Kasko"
        int ModelYili "Kasko"
        decimal AracDegeri "Kasko"
        int HasarsizlikYili "Kasko"
        nvarchar AracTuru "Trafik"
        nvarchar KonutAdresi "Konut"
        int Metrekare "Konut"
        tinyint DepremBolgesi "Konut 1-5"
        int BinaYasi "Konut"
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
        nvarchar YzHasarTuru "Yapay zeka"
        nvarchar YzSiddet "Hafif | Orta | Agir"
        decimal YzTahminiTutar "Yapay zeka"
        nvarchar KararNotu
    }

    HasarFotograflari {
        int FotografId PK
        int HasarId FK
        nvarchar DosyaYolu
        nvarchar Kaynak "Telefon | Masaustu"
        datetime YuklemeTarihi
    }

    Odemeler {
        int OdemeId PK
        int PoliceId FK
        decimal Tutar
        date OdemeTarihi
        int TaksitNo
        nvarchar OdemeTuru "Nakit | KrediKarti | Havale"
    }

    Loglar {
        int LogId PK
        datetime Tarih
        int KullaniciId FK "NULL olabilir"
        nvarchar Islem
        nvarchar Aciklama
    }
```

## 3.1 Tablolar

| Tablo | Açıklama | Örnek veri |
|---|---|---|
| `Kullanicilar` | Sistemi kullanan acente, hasar uzmanı, yönetici | 3 |
| `Musteriler` | Sigortalı kişiler | 6 |
| `Policeler` | Kasko / Trafik / Konut poliçeleri (**Tur** sütunlu) | 10 |
| `Hasarlar` | Poliçeye bağlı hasar bildirimleri + yapay zeka sonuçları | 4 |
| `HasarFotograflari` | Telefondan / masaüstünden yüklenen hasar fotoğrafları | 4 |
| `Odemeler` | Prim ödemeleri ve taksitler | 14 |
| `Loglar` | `IDisposable` / yıkıcı ile yazılan işlem kayıtları | 3 |

## 3.2 Kısıtlar (Constraints)

- `Musteriler.TcKimlikNo` **UNIQUE**, 11 haneli ve yalnızca rakam (`CHECK`).
- `Policeler.BitisTarihi > BaslangicTarihi` (`CHECK`).
- `Policeler.Tur` yalnızca `Kasko`, `Trafik`, `Konut` olabilir; her türün zorunlu sütunları `CHECK` ile denetlenir
  (ör. Kasko → `Plaka` ve `AracDegeri` boş olamaz).
- `Konut.DepremBolgesi` 1–5 arası.
- Tutar sütunları negatif olamaz.
- `HasarFotograflari → Hasarlar` ilişkisi **ON DELETE CASCADE** (hasar silinince fotoğraf kayıtları da silinir).
