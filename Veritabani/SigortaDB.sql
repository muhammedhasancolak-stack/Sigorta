/* =====================================================================
   SİGORTA POLİÇE YÖNETİMİ – VERİTABANI SCRIPTİ
   Ders   : Nesne Yönelimli Programlama
   Öğrenci: Muhammet Hasan Ali ÇOLAK · 363425016
   Hafta 1: Tablolar, ilişkiler (PK/FK), kısıtlar ve örnek veriler

   Çalıştırma: SQL Server Management Studio (SSMS) veya Visual Studio
   "SQL Server Object Explorer" içinde bu dosyayı açıp tamamını çalıştırın (F5).
   DİKKAT: Bu script tabloları SİLİP yeniden kurar. Veritabanında kayıt varsa kendini durdurur;
   verileri silip sıfırdan kurmak istiyorsanız aşağıdaki "SifirdanKur" satırını açın.
   Verileri koruyarak yükseltmek için Guncelleme_01, 02, 03 scriptlerini kullanın.

   Not: Örnek verilerdeki kişiler ve TC kimlik numaraları KURGUSALDIR
        (TC numaraları yalnızca algoritma kontrolünden geçecek şekilde üretilmiştir).
   ===================================================================== */

IF DB_ID(N'SigortaDB') IS NULL
    CREATE DATABASE SigortaDB COLLATE Turkish_CI_AS;
GO

USE SigortaDB;
GO

/* ---------- Güvenlik: dolu veritabanında yanlışlıkla çalışmasın ---------- */
-- Tüm verileri silip sıfırdan kurmak için alttaki satırın başındaki -- işaretini kaldırın:
-- EXEC sp_set_session_context N'SifirdanKur', 1;
SET QUOTED_IDENTIFIER ON;
IF OBJECT_ID(N'dbo.Policeler', N'U') IS NOT NULL AND ISNULL(CONVERT(INT, SESSION_CONTEXT(N'SifirdanKur')), 0) <> 1
BEGIN
    RAISERROR(N'SigortaDB zaten kurulu; veriler silinmesin diye script durduruldu. Sıfırdan kurmak için scriptteki SifirdanKur satırını açın.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---------- Varsa eski tabloları sil (FK sırasına göre) ---------- */
IF OBJECT_ID(N'dbo.vw_PoliceListesi', N'V') IS NOT NULL DROP VIEW dbo.vw_PoliceListesi;
IF OBJECT_ID(N'dbo.Bildirimler',       N'U') IS NOT NULL DROP TABLE dbo.Bildirimler;
IF OBJECT_ID(N'dbo.TaksitPlani',       N'U') IS NOT NULL DROP TABLE dbo.TaksitPlani;
IF OBJECT_ID(N'dbo.DogrulamaKodlari',  N'U') IS NOT NULL DROP TABLE dbo.DogrulamaKodlari;
IF OBJECT_ID(N'dbo.Onaylar',           N'U') IS NOT NULL DROP TABLE dbo.Onaylar;
IF OBJECT_ID(N'dbo.QrOturumlari',      N'U') IS NOT NULL DROP TABLE dbo.QrOturumlari;
IF OBJECT_ID(N'dbo.Loglar',            N'U') IS NOT NULL DROP TABLE dbo.Loglar;
IF OBJECT_ID(N'dbo.HasarFotograflari', N'U') IS NOT NULL DROP TABLE dbo.HasarFotograflari;
IF OBJECT_ID(N'dbo.Hasarlar',          N'U') IS NOT NULL DROP TABLE dbo.Hasarlar;
IF OBJECT_ID(N'dbo.Odemeler',          N'U') IS NOT NULL DROP TABLE dbo.Odemeler;
IF OBJECT_ID(N'dbo.Policeler',         N'U') IS NOT NULL DROP TABLE dbo.Policeler;
IF OBJECT_ID(N'dbo.Kullanicilar',      N'U') IS NOT NULL DROP TABLE dbo.Kullanicilar;
IF OBJECT_ID(N'dbo.Musteriler',        N'U') IS NOT NULL DROP TABLE dbo.Musteriler;
IF OBJECT_ID(N'dbo.PrimTarifeleri',    N'U') IS NOT NULL DROP TABLE dbo.PrimTarifeleri;
IF OBJECT_ID(N'dbo.SigortaTurleri',    N'U') IS NOT NULL DROP TABLE dbo.SigortaTurleri;
GO

/* =====================================================================
   1) KULLANICILAR  (Acente, Hasar Uzmanı, Yönetici)
   ===================================================================== */
CREATE TABLE dbo.Kullanicilar
(
    KullaniciId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Kullanicilar PRIMARY KEY,
    KullaniciAdi  NVARCHAR(30)  NOT NULL CONSTRAINT UQ_Kullanicilar_KullaniciAdi UNIQUE,
    SifreHash     VARCHAR(200)  NOT NULL,            -- PBKDF2 (örnek kullanıcılarda SHA-256; ilk girişte dönüşür)
    AdSoyad       NVARCHAR(80)  NOT NULL,
    Rol           NVARCHAR(20)  NOT NULL
        CONSTRAINT CK_Kullanicilar_Rol CHECK (Rol IN (N'Acente', N'HasarUzmani', N'Yonetici', N'Musteri')),
    Aktif         BIT           NOT NULL CONSTRAINT DF_Kullanicilar_Aktif DEFAULT (1),
    Eposta        NVARCHAR(100) NULL,              -- "Google ile giriş" için bağlanan Gmail adresi
    BluetoothAdres NVARCHAR(17) NULL,              -- "Telefonumu bağla": eşleşmiş telefonun Bluetooth adresi
    BluetoothCihaz NVARCHAR(100) NULL,              -- telefonun Windows'taki adı (yalnızca gösterim için)
    MusteriId     INT           NULL,              -- müşteri hesabının bağlı olduğu müşteri kaydı
    EpostaDogrulandi  BIT       NOT NULL CONSTRAINT DF_Kullanicilar_EpostaDogrulandi DEFAULT (1),
    HataliGirisSayisi INT       NOT NULL CONSTRAINT DF_Kullanicilar_HataliGiris DEFAULT (0),
    KilitBitis    DATETIME      NULL,              -- art arda hatalı girişte geçici kilit
    SilmeIstegiTarihi DATETIME  NULL,              -- "Hesabımı sil" isteği (veri silinmez)
    KayitTarihi   DATETIME      NOT NULL CONSTRAINT DF_Kullanicilar_KayitTarihi DEFAULT (GETDATE())
);
GO

-- Aynı Google hesabı iki kullanıcıya bağlanamaz (boş değerler serbest)
CREATE UNIQUE INDEX UX_Kullanicilar_Eposta ON dbo.Kullanicilar(Eposta) WHERE Eposta IS NOT NULL;
GO

/* =====================================================================
   2) MUSTERILER
   ===================================================================== */
CREATE TABLE dbo.Musteriler
(
    MusteriId    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Musteriler PRIMARY KEY,
    Ad           NVARCHAR(50)  NOT NULL,
    Soyad        NVARCHAR(50)  NOT NULL,
    TcKimlikNo   CHAR(11)      NULL,       -- yalnız ilk kayıt için; uygulama ilk açılışta şifreler ve boşaltır
    Telefon      NVARCHAR(15)  NULL,
    Adres        NVARCHAR(250) NULL,
    Eposta       NVARCHAR(100) NULL,
    DogumTarihi  DATE          NULL,
    KayitTarihi  DATETIME      NOT NULL CONSTRAINT DF_Musteriler_KayitTarihi DEFAULT (GETDATE()),
    TcSifreli    VARBINARY(100) NULL,      -- AES-256; anahtar veritabanında değil, uygulamanın çalıştığı bilgisayarda
    TcOzet       BINARY(32)     NULL,      -- anahtarlı özet (HMAC-SHA256): arama ve tekrar denetimi
    CONSTRAINT CK_Musteriler_Tc CHECK (TcKimlikNo NOT LIKE '%[^0-9]%' AND LEFT(TcKimlikNo, 1) <> '0'),
    CONSTRAINT CK_Musteriler_TcVar CHECK (TcKimlikNo IS NOT NULL OR (TcSifreli IS NOT NULL AND TcOzet IS NOT NULL))
);
GO
CREATE UNIQUE INDEX UX_Musteriler_TcOzet ON dbo.Musteriler(TcOzet) WHERE TcOzet IS NOT NULL;
GO

/* =====================================================================
   2a) SIGORTA TURLERI  – yeni tür eklemek için koda dokunmadan satır eklenir
   ===================================================================== */
CREATE TABLE dbo.SigortaTurleri
(
    TurKodu      NVARCHAR(10)  NOT NULL CONSTRAINT PK_SigortaTurleri PRIMARY KEY,
    Ad           NVARCHAR(50)  NOT NULL,
    PoliceOnEki  NVARCHAR(5)   NOT NULL CONSTRAINT UQ_SigortaTurleri_OnEk UNIQUE,
    Aciklama     NVARCHAR(250) NULL,
    Sira         INT           NOT NULL CONSTRAINT DF_SigortaTurleri_Sira DEFAULT (0),
    Aktif        BIT           NOT NULL CONSTRAINT DF_SigortaTurleri_Aktif DEFAULT (1)
);
GO

/* =====================================================================
   2b) PRIM TARIFELERI  – piyasa değerleri (aylık güncellenir, kod değişmez)
   ===================================================================== */
CREATE TABLE dbo.PrimTarifeleri
(
    TarifeId          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PrimTarifeleri PRIMARY KEY,
    TurKodu           NVARCHAR(10)  NOT NULL,
    Parametre         NVARCHAR(60)  NOT NULL,
    Deger             DECIMAL(18,6) NOT NULL,
    Aciklama          NVARCHAR(250) NULL,
    Kaynak            NVARCHAR(250) NULL,
    GuncellemeTarihi  DATETIME      NOT NULL CONSTRAINT DF_PrimTarifeleri_Tarih DEFAULT (GETDATE()),

    CONSTRAINT FK_PrimTarifeleri_SigortaTurleri FOREIGN KEY (TurKodu) REFERENCES dbo.SigortaTurleri(TurKodu),
    CONSTRAINT UQ_PrimTarifeleri UNIQUE (TurKodu, Parametre),
    CONSTRAINT CK_PrimTarifeleri_Deger CHECK (Deger >= 0)
);
GO

/* ---- Sigorta türleri ---- */
INSERT INTO dbo.SigortaTurleri (TurKodu, Ad, PoliceOnEki, Aciklama, Sira) VALUES
(N'Kasko',  N'Kasko Sigortası',          N'KSK', N'Aracın kendi hasarları; araç değerine göre prim', 1),
(N'Trafik', N'Zorunlu Trafik Sigortası', N'TRF', N'Karşı tarafa verilen zararlar; SEDDK azami prim tarifesi', 2),
(N'Konut',  N'Konut (Deprem) Sigortası', N'KNT', N'DASK tarifesine göre deprem teminatı', 3);
GO

/* ---- Prim tarifeleri (Aralık 2026) ----
   Kaynaklar haber/karşılaştırma siteleridir; resmi SEDDK ve DASK tablolarıyla doğrulanmalıdır.
   Değerler Tarifeler ekranından (yönetici) güncellenebilir. */
INSERT INTO dbo.PrimTarifeleri (TurKodu, Parametre, Deger, Aciklama, Kaynak) VALUES
-- Kasko: araç değeri × oran × (1 - hasarsızlık indirimi)
(N'Kasko', N'TemelOran',     0.035, N'Araç değerinin %3,5''i (piyasa bandı %2,8 - %4,5)', N'supersigortam.com, 2026'),
(N'Kasko', N'Hasarsizlik.1', 0.30,  N'1 yıl hasarsız: %30 indirim', N'allianz.com.tr, 2026'),
(N'Kasko', N'Hasarsizlik.2', 0.40,  N'2 yıl hasarsız: %40 indirim', N'allianz.com.tr, 2026'),
(N'Kasko', N'Hasarsizlik.3', 0.50,  N'3 yıl hasarsız: %50 indirim', N'allianz.com.tr, 2026'),
(N'Kasko', N'Hasarsizlik.4', 0.55,  N'4 yıl hasarsız: %55 indirim', N'sigortatahmin.com, 2026'),
(N'Kasko', N'Hasarsizlik.5', 0.60,  N'5 yıl ve üzeri hasarsız: %60 indirim', N'sigortatahmin.com, 2026'),
-- Trafik: 4. basamak tavan prim × il katsayısı × basamak katsayısı
(N'Trafik', N'Tavan.Otomobil',   20092, N'Otomobil, 4. basamak azami prim (İstanbul)', N'SEDDK 2026/31 genelgesi, paradefter.com'),
(N'Trafik', N'Tavan.Kamyonet',   26266, N'Kamyonet, 4. basamak azami prim', N'SEDDK 2026/31, haber siteleri'),
(N'Trafik', N'Tavan.Motosiklet',  8191, N'Motosiklet, 4. basamak azami prim', N'SEDDK 2026/31, haber siteleri'),
(N'Trafik', N'Tavan.Kamyon',     53986, N'Kamyon, 4. basamak azami prim', N'SEDDK 2026/31, haber siteleri'),
(N'Trafik', N'Il.İstanbul', 1.0000, N'İstanbul (taban)', N'Otomobil 4. basamak: 20.092 TL'),
(N'Trafik', N'Il.Ankara',   0.9717, N'Ankara: 19.523 / 20.092', N'Otomobil 4. basamak: 19.523 TL'),
(N'Trafik', N'Il.İzmir',    0.9434, N'İzmir: 18.954 / 20.092', N'Otomobil 4. basamak: 18.954 TL'),
(N'Trafik', N'Il.Diğer',    0.9056, N'Diğer iller (Yozgat örneği): 18.196 / 20.092', N'Otomobil 4. basamak: ~18.196 TL'),
(N'Trafik', N'Basamak.0', 3.00, N'0. basamak: %200 artırım', N'SEDDK basamak tablosu'),
(N'Trafik', N'Basamak.1', 2.35, N'1. basamak: %135 artırım', N'SEDDK basamak tablosu'),
(N'Trafik', N'Basamak.2', 1.90, N'2. basamak: %90 artırım', N'SEDDK basamak tablosu'),
(N'Trafik', N'Basamak.3', 1.45, N'3. basamak: %45 artırım', N'SEDDK basamak tablosu'),
(N'Trafik', N'Basamak.4', 1.00, N'4. basamak: başlangıç', N'SEDDK basamak tablosu'),
(N'Trafik', N'Basamak.5', 0.95, N'5. basamak: %5 indirim', N'SEDDK basamak tablosu'),
(N'Trafik', N'Basamak.6', 0.80, N'6. basamak: %20 indirim', N'SEDDK basamak tablosu'),
(N'Trafik', N'Basamak.7', 0.60, N'7. basamak: %40 indirim', N'SEDDK basamak tablosu'),
(N'Trafik', N'Basamak.8', 0.50, N'8. basamak: %50 indirim', N'SEDDK basamak tablosu'),
-- Konut (DASK): sigorta bedeli = m² × birim bedel (azami teminatı aşamaz); prim = bedel × binde oran
(N'Konut', N'BirimBedel.Betonarme', 12288,   N'Betonarme / çelik karkas m² birim bedeli', N'DASK Kasım 2026 tarifesi'),
(N'Konut', N'BirimBedel.Diger',      8192,   N'Diğer yapılar (yığma vb.) m² birim bedeli', N'DASK Kasım 2026 tarifesi'),
(N'Konut', N'AzamiTeminat',       2605100,   N'DASK azami teminat', N'DASK Kasım 2026 tarifesi'),
(N'Konut', N'MuafiyetOrani',        0.02,   N'Teminatın %2''si altındaki hasar karşılanmaz', N'DASK tarifesi'),
(N'Trafik', N'Teminat',           300000,   N'Trafik poliçesi varsayılan teminatı (TL)', N'Uygulama varsayılanı; güncel yasal değer doğrulanmalı'),
(N'Konut', N'EskiBinaYili',          2000,   N'Bu yıldan önce yapılan binalara sürprim', N'DASK tarifesi'),
(N'Konut', N'EskiBinaSurprim',       0.10,   N'2000 öncesi binalara %10 sürprim', N'DASK tarifesi'),
(N'Konut', N'Binde.Betonarme.1', 2.82, N'Betonarme, 1. risk grubu (binde)', N'DASK 2026 tarifesi'),
(N'Konut', N'Binde.Betonarme.2', 2.51, N'Betonarme, 2. risk grubu (binde)', N'DASK 2026 tarifesi'),
(N'Konut', N'Binde.Betonarme.3', 2.13, N'Betonarme, 3. risk grubu (binde)', N'DASK 2026 tarifesi'),
(N'Konut', N'Binde.Betonarme.4', 2.00, N'Betonarme, 4. risk grubu (binde)', N'DASK 2026 tarifesi'),
(N'Konut', N'Binde.Betonarme.5', 1.50, N'Betonarme, 5. risk grubu (binde)', N'DASK 2026 tarifesi'),
(N'Konut', N'Binde.Betonarme.6', 1.07, N'Betonarme, 6. risk grubu (binde)', N'DASK 2026 tarifesi'),
(N'Konut', N'Binde.Betonarme.7', 0.73, N'Betonarme, 7. risk grubu (binde)', N'DASK 2026 tarifesi'),
(N'Konut', N'Binde.Diger.1', 4.96, N'Diğer yapı, 1. risk grubu (binde)', N'DASK 2026 tarifesi'),
(N'Konut', N'Binde.Diger.2', 4.25, N'Diğer yapı, 2. risk grubu (binde)', N'DASK 2026 tarifesi'),
(N'Konut', N'Binde.Diger.3', 3.73, N'Diğer yapı, 3. risk grubu (binde)', N'DASK 2026 tarifesi'),
(N'Konut', N'Binde.Diger.4', 3.49, N'Diğer yapı, 4. risk grubu (binde)', N'DASK 2026 tarifesi'),
(N'Konut', N'Binde.Diger.5', 2.79, N'Diğer yapı, 5. risk grubu (binde)', N'DASK 2026 tarifesi'),
(N'Konut', N'Binde.Diger.6', 1.86, N'Diğer yapı, 6. risk grubu (binde)', N'DASK 2026 tarifesi'),
(N'Konut', N'Binde.Diger.7', 1.09, N'Diğer yapı, 7. risk grubu (binde)', N'DASK 2026 tarifesi');
GO

/* =====================================================================
   3) POLICELER  – Tur sütunu ile tek tabloda kalıtım (Kasko/Trafik/Konut)
   ===================================================================== */
CREATE TABLE dbo.Policeler
(
    PoliceId         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Policeler PRIMARY KEY,
    PoliceNo         NVARCHAR(20)  NOT NULL CONSTRAINT UQ_Policeler_PoliceNo UNIQUE,
    MusteriId        INT           NOT NULL,
    KullaniciId      INT           NOT NULL,          -- poliçeyi düzenleyen acente
    Tur              NVARCHAR(10)  NOT NULL,
    BaslangicTarihi  DATE          NOT NULL,
    BitisTarihi      DATE          NOT NULL,
    TeminatTutari    DECIMAL(14,2) NOT NULL,
    PrimTutari       DECIMAL(12,2) NOT NULL,
    Durum            NVARCHAR(15)  NOT NULL CONSTRAINT DF_Policeler_Durum DEFAULT (N'Aktif'),
    OlusturmaTarihi  DATETIME      NOT NULL CONSTRAINT DF_Policeler_Olusturma DEFAULT (GETDATE()),

    -- Kasko + Trafik ortak
    Plaka            NVARCHAR(12)  NULL,
    -- Kasko'ya özel
    MarkaModel       NVARCHAR(60)  NULL,
    ModelYili        INT           NULL,
    AracDegeri       DECIMAL(14,2) NULL,
    HasarsizlikYili  INT           NULL,
    -- Trafik'e özel
    AracTuru         NVARCHAR(20)  NULL,
    -- Konut'a özel
    KonutAdresi      NVARCHAR(250) NULL,
    Metrekare        INT           NULL,
    DepremBolgesi    TINYINT       NULL,              -- DASK risk grubu 1 (en riskli) - 7
    BinaYasi         INT           NULL,
    YapimYili        INT           NULL,              -- binanın yapım yılı (yaş yıl değiştikçe kaymasın)
    YapiTarzi        NVARCHAR(10)  NULL,              -- Betonarme / Diger (yığma vb.)
    -- Trafik'e özel (SEDDK tarifesi)
    Il               NVARCHAR(30)  NULL,
    Basamak          TINYINT       NULL,              -- hasarsızlık basamağı 0-8

    CONSTRAINT FK_Policeler_Musteriler   FOREIGN KEY (MusteriId)   REFERENCES dbo.Musteriler(MusteriId),
    CONSTRAINT FK_Policeler_Kullanicilar FOREIGN KEY (KullaniciId) REFERENCES dbo.Kullanicilar(KullaniciId),
    -- Tür artık sabit liste değil, SigortaTurleri tablosundan gelir (yeni tür eklenebilir)
    CONSTRAINT FK_Policeler_SigortaTurleri FOREIGN KEY (Tur) REFERENCES dbo.SigortaTurleri(TurKodu),

    CONSTRAINT CK_Policeler_Durum  CHECK (Durum IN (N'Aktif', N'Iptal', N'SuresiDoldu')),
    CONSTRAINT CK_Policeler_Tarih  CHECK (BitisTarihi > BaslangicTarihi),
    CONSTRAINT CK_Policeler_Tutar  CHECK (PrimTutari >= 0 AND TeminatTutari > 0),
    CONSTRAINT CK_Policeler_Deprem CHECK (DepremBolgesi IS NULL OR DepremBolgesi BETWEEN 1 AND 7),
    CONSTRAINT CK_Policeler_Basamak CHECK (Basamak IS NULL OR Basamak BETWEEN 0 AND 8),
    CONSTRAINT CK_Policeler_YapiTarzi CHECK (YapiTarzi IS NULL OR YapiTarzi IN (N'Betonarme', N'Diger')),
    -- Her poliçe türünün zorunlu alanları (yeni eklenen türler kendi kurallarını sınıfında denetler)
    CONSTRAINT CK_Policeler_ZorunluAlanlar CHECK (
           (Tur = N'Kasko'  AND Plaka IS NOT NULL AND AracDegeri IS NOT NULL AND HasarsizlikYili IS NOT NULL)
        OR (Tur = N'Trafik' AND Plaka IS NOT NULL AND AracTuru IS NOT NULL AND Il IS NOT NULL AND Basamak IS NOT NULL)
        OR (Tur = N'Konut'  AND KonutAdresi IS NOT NULL AND Metrekare IS NOT NULL AND Metrekare > 0
                            AND DepremBolgesi IS NOT NULL AND YapiTarzi IS NOT NULL)
        OR (Tur NOT IN (N'Kasko', N'Trafik', N'Konut'))
    )
);
GO

/* =====================================================================
   4) HASARLAR  – yapay zeka ön analiz sonuçları dahil
   ===================================================================== */
CREATE TABLE dbo.Hasarlar
(
    HasarId         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Hasarlar PRIMARY KEY,
    PoliceId        INT           NOT NULL,
    UzmanId         INT           NULL,               -- değerlendiren hasar uzmanı
    HasarTarihi     DATE          NOT NULL,
    BildirimTarihi  DATETIME      NOT NULL CONSTRAINT DF_Hasarlar_Bildirim DEFAULT (GETDATE()),
    Aciklama        NVARCHAR(500) NOT NULL,
    TalepTutari     DECIMAL(12,2) NOT NULL,
    OnaylananTutar  DECIMAL(12,2) NULL,
    Durum           NVARCHAR(15)  NOT NULL CONSTRAINT DF_Hasarlar_Durum DEFAULT (N'Beklemede'),
    -- Yapay zeka ön analizi
    YzHasarTuru     NVARCHAR(50)  NULL,
    YzSiddet        NVARCHAR(10)  NULL,
    YzTahminiTutar  DECIMAL(12,2) NULL,
    KararNotu       NVARCHAR(500) NULL,
    BildirimKaynagi NVARCHAR(10)  NOT NULL CONSTRAINT DF_Hasarlar_Kaynak DEFAULT (N'Masaustu'),  -- Masaustu / Telefon

    CONSTRAINT FK_Hasarlar_Policeler    FOREIGN KEY (PoliceId) REFERENCES dbo.Policeler(PoliceId),
    CONSTRAINT FK_Hasarlar_Kullanicilar FOREIGN KEY (UzmanId)  REFERENCES dbo.Kullanicilar(KullaniciId),

    CONSTRAINT CK_Hasarlar_Kaynak CHECK (BildirimKaynagi IN (N'Masaustu', N'Telefon')),
    CONSTRAINT CK_Hasarlar_Durum  CHECK (Durum IN (N'Beklemede', N'Onaylandi', N'Reddedildi')),
    CONSTRAINT CK_Hasarlar_Siddet CHECK (YzSiddet IS NULL OR YzSiddet IN (N'Hafif', N'Orta', N'Agir')),
    CONSTRAINT CK_Hasarlar_Tutar  CHECK (TalepTutari > 0 AND (OnaylananTutar IS NULL OR OnaylananTutar >= 0))
);
GO

/* =====================================================================
   5) HASAR FOTOGRAFLARI  – telefondan / masaüstünden yüklenen fotoğraflar
   ===================================================================== */
CREATE TABLE dbo.HasarFotograflari
(
    FotografId     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_HasarFotograflari PRIMARY KEY,
    HasarId        INT           NOT NULL,
    DosyaYolu      NVARCHAR(260) NOT NULL,
    Kaynak         NVARCHAR(10)  NOT NULL CONSTRAINT DF_HasarFotograflari_Kaynak DEFAULT (N'Telefon'),
    YuklemeTarihi  DATETIME      NOT NULL CONSTRAINT DF_HasarFotograflari_Tarih DEFAULT (GETDATE()),
    Veri           VARBINARY(MAX) NULL,               -- telefondan gelen fotoğrafın kendisi (masaüstü ve telefon aynı veriyi görür)

    CONSTRAINT FK_HasarFotograflari_Hasarlar FOREIGN KEY (HasarId)
        REFERENCES dbo.Hasarlar(HasarId) ON DELETE CASCADE,
    CONSTRAINT CK_HasarFotograflari_Kaynak CHECK (Kaynak IN (N'Telefon', N'Masaustu'))
);
GO

/* =====================================================================
   5a) QR OTURUMLARI  – telefonla QR okutarak giriş ve fotoğraf yükleme
   Amac: Giris (masaüstü oturumunu telefondan onayla) / Fotograf (hasara telefondan fotoğraf ekle)
   ===================================================================== */
CREATE TABLE dbo.QrOturumlari
(
    Token          CHAR(32)      NOT NULL CONSTRAINT PK_QrOturumlari PRIMARY KEY,
    Amac           NVARCHAR(10)  NOT NULL,
    Durum          NVARCHAR(12)  NOT NULL CONSTRAINT DF_QrOturumlari_Durum DEFAULT (N'Bekliyor'),
    KullaniciId    INT           NULL,               -- girişi onaylayan kullanıcı
    HasarId        INT           NULL,               -- fotoğraf eklenecek hasar
    OlusturmaTarihi DATETIME     NOT NULL CONSTRAINT DF_QrOturumlari_Tarih DEFAULT (GETDATE()),
    SonGecerlilik  DATETIME      NOT NULL,

    CONSTRAINT FK_QrOturumlari_Kullanicilar FOREIGN KEY (KullaniciId) REFERENCES dbo.Kullanicilar(KullaniciId),
    CONSTRAINT FK_QrOturumlari_Hasarlar     FOREIGN KEY (HasarId)     REFERENCES dbo.Hasarlar(HasarId) ON DELETE CASCADE,
    CONSTRAINT CK_QrOturumlari_Amac  CHECK (Amac IN (N'Giris', N'Fotograf')),
    CONSTRAINT CK_QrOturumlari_Durum CHECK (Durum IN (N'Bekliyor', N'Onaylandi', N'Kullanildi', N'Iptal'))
);
GO

/* =====================================================================
   6) ODEMELER  – prim ödemeleri / taksitler
   ===================================================================== */
CREATE TABLE dbo.Odemeler
(
    OdemeId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Odemeler PRIMARY KEY,
    PoliceId     INT           NOT NULL,
    Tutar        DECIMAL(12,2) NOT NULL,
    OdemeTarihi  DATE          NOT NULL,
    TaksitNo     INT           NOT NULL CONSTRAINT DF_Odemeler_TaksitNo DEFAULT (1),
    OdemeTuru    NVARCHAR(15)  NOT NULL,

    CONSTRAINT FK_Odemeler_Policeler FOREIGN KEY (PoliceId) REFERENCES dbo.Policeler(PoliceId),
    CONSTRAINT CK_Odemeler_Tutar     CHECK (Tutar > 0),
    CONSTRAINT CK_Odemeler_Taksit    CHECK (TaksitNo BETWEEN 1 AND 12),
    CONSTRAINT CK_Odemeler_Tur       CHECK (OdemeTuru IN (N'Nakit', N'KrediKarti', N'Havale')),
    CONSTRAINT UQ_Odemeler_Taksit    UNIQUE (PoliceId, TaksitNo)
);
GO

/* =====================================================================
   7) LOGLAR  – IDisposable / yıkıcı ile yazılan işlem kayıtları
   ===================================================================== */
CREATE TABLE dbo.Loglar
(
    LogId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Loglar PRIMARY KEY,
    Tarih        DATETIME      NOT NULL CONSTRAINT DF_Loglar_Tarih DEFAULT (GETDATE()),
    KullaniciId  INT           NULL,
    Islem        NVARCHAR(50)  NOT NULL,
    Aciklama     NVARCHAR(500) NULL,

    CONSTRAINT FK_Loglar_Kullanicilar FOREIGN KEY (KullaniciId) REFERENCES dbo.Kullanicilar(KullaniciId)
);
GO

/* =====================================================================
   8) SÜRÜM 3 TABLOLARI – onay, doğrulama kodu, taksit planı, bildirim
   ===================================================================== */
ALTER TABLE dbo.Kullanicilar ADD CONSTRAINT FK_Kullanicilar_Musteriler FOREIGN KEY (MusteriId) REFERENCES dbo.Musteriler(MusteriId);
CREATE UNIQUE INDEX UX_Kullanicilar_MusteriId ON dbo.Kullanicilar(MusteriId) WHERE MusteriId IS NOT NULL;
GO

/* ---------- Onaylar: KVKK ve sözleşme onay kaydı ---------- */
CREATE TABLE dbo.Onaylar
(
    OnayId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Onaylar PRIMARY KEY,
    KullaniciId  INT           NOT NULL CONSTRAINT FK_Onaylar_Kullanicilar REFERENCES dbo.Kullanicilar(KullaniciId),
    Tur          NVARCHAR(15)  NOT NULL CONSTRAINT CK_Onaylar_Tur CHECK (Tur IN (N'KVKK', N'Sozlesme')),
    MetinSurumu  NVARCHAR(20)  NOT NULL,
    OnayTarihi   DATETIME      NOT NULL CONSTRAINT DF_Onaylar_Tarih DEFAULT (GETDATE()),
    CONSTRAINT UQ_Onaylar UNIQUE (KullaniciId, Tur, MetinSurumu)
);
GO

/* ---------- DogrulamaKodlari: e-posta doğrulama ve şifre sıfırlama (kodun kendisi saklanmaz) ---------- */
CREATE TABLE dbo.DogrulamaKodlari
(
    KodId           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DogrulamaKodlari PRIMARY KEY,
    KullaniciId     INT           NOT NULL CONSTRAINT FK_DogrulamaKodlari_Kullanicilar REFERENCES dbo.Kullanicilar(KullaniciId),
    Amac            NVARCHAR(15)  NOT NULL CONSTRAINT CK_DogrulamaKodlari_Amac CHECK (Amac IN (N'Kayit', N'SifreSifirla')),
    KodHash         VARCHAR(200)  NOT NULL,
    OlusturmaTarihi DATETIME      NOT NULL CONSTRAINT DF_DogrulamaKodlari_Tarih DEFAULT (GETDATE()),
    SonGecerlilik   DATETIME      NOT NULL,
    Deneme          INT           NOT NULL CONSTRAINT DF_DogrulamaKodlari_Deneme DEFAULT (0),
    Kullanildi      BIT           NOT NULL CONSTRAINT DF_DogrulamaKodlari_Kullanildi DEFAULT (0)
);
GO

/* ---------- TaksitPlani: Odemeler "alınan para" olarak kalır, plan ayrı tutulur ---------- */
CREATE TABLE dbo.TaksitPlani
(
    PlanId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TaksitPlani PRIMARY KEY,
    PoliceId     INT           NOT NULL CONSTRAINT FK_TaksitPlani_Policeler REFERENCES dbo.Policeler(PoliceId) ON DELETE CASCADE,
    TaksitNo     INT           NOT NULL CONSTRAINT CK_TaksitPlani_No CHECK (TaksitNo BETWEEN 1 AND 12),
    VadeTarihi   DATE          NOT NULL,
    Tutar        DECIMAL(12,2) NOT NULL CONSTRAINT CK_TaksitPlani_Tutar CHECK (Tutar > 0),
    CONSTRAINT UQ_TaksitPlani UNIQUE (PoliceId, TaksitNo)
);
GO

/* ---------- Bildirimler: uygulama içi bildirim (zil) ---------- */
CREATE TABLE dbo.Bildirimler
(
    BildirimId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Bildirimler PRIMARY KEY,
    KullaniciId  INT           NOT NULL CONSTRAINT FK_Bildirimler_Kullanicilar REFERENCES dbo.Kullanicilar(KullaniciId),
    Tur          NVARCHAR(20)  NOT NULL,              -- YeniHasar / HasarKarar / PoliceBitis / Odeme / Hesap
    Baslik       NVARCHAR(100) NOT NULL,
    Metin        NVARCHAR(300) NOT NULL,
    HedefSayfa   NVARCHAR(30)  NULL,                  -- tıklanınca açılacak menü sayfası
    Anahtar      NVARCHAR(100) NOT NULL,              -- aynı olay iki kez yazılmasın (ör. HasarKarar:12)
    Okundu       BIT           NOT NULL CONSTRAINT DF_Bildirimler_Okundu DEFAULT (0),
    Tarih        DATETIME      NOT NULL CONSTRAINT DF_Bildirimler_Tarih DEFAULT (GETDATE()),
    CONSTRAINT UQ_Bildirimler UNIQUE (KullaniciId, Anahtar)
);
GO

/* ---------- Sık sorgulanan sütunlara indeks ---------- */
CREATE INDEX IX_Policeler_MusteriId ON dbo.Policeler(MusteriId);
CREATE INDEX IX_Policeler_Bitis ON dbo.Policeler(BitisTarihi, Durum);
CREATE INDEX IX_Hasarlar_PoliceId ON dbo.Hasarlar(PoliceId, Durum);
CREATE INDEX IX_HasarFotograflari_HasarId ON dbo.HasarFotograflari(HasarId);
CREATE INDEX IX_Loglar_Kullanici ON dbo.Loglar(KullaniciId, Tarih);
CREATE INDEX IX_DogrulamaKodlari_Kullanici ON dbo.DogrulamaKodlari(KullaniciId, Amac, Kullanildi);
GO

/* =====================================================================
   ÖRNEK VERİLER
   ===================================================================== */

/* ---- Kullanıcılar (demo şifresi hepsi için: 1234) ---- */
SET IDENTITY_INSERT dbo.Kullanicilar ON;
INSERT INTO dbo.Kullanicilar (KullaniciId, KullaniciAdi, SifreHash, AdSoyad, Rol) VALUES
(1, N'acente',  CONVERT(CHAR(64), HASHBYTES('SHA2_256', '1234'), 2), N'Selin Acar',    N'Acente'),
(2, N'uzman',   CONVERT(CHAR(64), HASHBYTES('SHA2_256', '1234'), 2), N'Murat Ekinci',  N'HasarUzmani'),
(3, N'yonetici',CONVERT(CHAR(64), HASHBYTES('SHA2_256', '1234'), 2), N'Deniz Korkmaz', N'Yonetici');
SET IDENTITY_INSERT dbo.Kullanicilar OFF;
GO

/* ---- Müşteriler (6) ---- */
SET IDENTITY_INSERT dbo.Musteriler ON;
INSERT INTO dbo.Musteriler (MusteriId, Ad, Soyad, TcKimlikNo, Telefon, Adres, Eposta, DogumTarihi, KayitTarihi) VALUES
(1, N'Ahmet',  N'Yılmaz', '12345678950', N'05321112233', N'Caferağa Mah. Moda Cad. No:12, Kadıköy / İstanbul',   N'ahmet.yilmaz@ornek.com', '1985-04-12', '20260210'),
(2, N'Ayşe',   N'Demir',  '23456789138', N'05332223344', N'Kızılay Mah. Atatürk Blv. No:45, Çankaya / Ankara',    N'ayse.demir@ornek.com',   '1990-09-03', '20260428'),
(3, N'Mehmet', N'Kaya',   '34567891238', N'05343334455', N'Kazımdirik Mah. 372. Sk. No:8, Bornova / İzmir',      N'mehmet.kaya@ornek.com',  '1978-01-25', '20251215'),
(4, N'Zeynep', N'Şahin',  '45678912316', N'05354445566', N'Görükle Mah. Kampüs Cad. No:3, Nilüfer / Bursa',      NULL,                      '1995-06-18', '20251205'),
(5, N'Can',    N'Öztürk', '56789123416', N'05365556677', N'Lara Mah. Tekelioğlu Cad. No:77, Muratpaşa / Antalya', N'can.ozturk@ornek.com',   '1982-11-30', '20260410'),
(6, N'Elif',   N'Arslan', '67891234594', N'05376667788', N'Yahyakaptan Mah. Kordon Sk. No:5, İzmit / Kocaeli',    N'elif.arslan@ornek.com',  '1998-02-14', '20250825');
SET IDENTITY_INSERT dbo.Musteriler OFF;
GO

/* ---- Poliçeler (10)  –  4 Kasko, 3 Trafik, 3 Konut ----
   Primler PrimTarifeleri'ndeki Aralık 2026 piyasa değerleriyle hesaplanmıştır (uygulamadaki hesapla aynı):
     Kasko : AracDegeri x %3,5 x (1 - hasarsızlık indirimi: 1y %30, 2y %40, 3y %50, 4y %55, 5y+ %60)
     Trafik: 4. basamak tavan prim x il katsayısı x basamak katsayısı (0: x3,00 ... 4: x1,00 ... 8: x0,50)
     Konut : teminat = m2 x DASK birim bedeli; prim = teminat x binde oran; 2000 öncesi bina %10 sürprim */
SET IDENTITY_INSERT dbo.Policeler ON;

INSERT INTO dbo.Policeler
(PoliceId, PoliceNo, MusteriId, KullaniciId, Tur, BaslangicTarihi, BitisTarihi, TeminatTutari, PrimTutari, Durum,
 Plaka, MarkaModel, ModelYili, AracDegeri, HasarsizlikYili, AracTuru, KonutAdresi, Metrekare, DepremBolgesi, BinaYasi,
 YapiTarzi, Il, Basamak)
VALUES
-- 1 Kasko: 1.200.000 x %3,5 = 42.000 -> 3 yıl hasarsız %50 indirim = 21.000
(1,  N'KSK-2026-0001', 1, 1, N'Kasko',  '2026-02-15', '2027-02-15', 1200000, 21000.00, N'Aktif',
 N'34 ABC 123', N'Toyota Corolla 1.5', 2022, 1200000, 3, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),
-- 2 Trafik: Otomobil 20.092 x İstanbul 1,00 x 6. basamak 0,80 = 16.073,60
(2,  N'TRF-2026-0001', 1, 1, N'Trafik', '2026-02-15', '2027-02-15',  300000, 16073.60, N'Aktif',
 N'34 ABC 123', NULL, NULL, NULL, NULL, N'Otomobil', NULL, NULL, NULL, NULL, NULL, N'İstanbul', 6),
-- 3 Konut: 120 m2 x 12.288 = 1.474.560 teminat; betonarme, 4. risk grubu binde 2,00 = 2.949,12
(3,  N'KNT-2026-0001', 2, 1, N'Konut',  '2026-05-01', '2027-05-01', 1474560,  2949.12, N'Aktif',
 NULL, NULL, NULL, NULL, NULL, NULL, N'Kızılay Mah. Atatürk Blv. No:45 D:7, Çankaya / Ankara', 120, 4, 10,
 N'Betonarme', NULL, NULL),
-- 4 Kasko: 750.000 x %3,5 = 26.250 -> hasarsızlık yok
(4,  N'KSK-2026-0002', 3, 1, N'Kasko',  '2026-03-10', '2027-03-10',  750000, 26250.00, N'Aktif',
 N'35 KYA 35', N'Renault Clio 1.0', 2020, 750000, 0, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),
-- 5 Konut: 95 m2 x 8.192 (yığma) = 778.240; 1. risk grubu binde 4,96 = 3.860,07; 1996 yapımı %10 sürprim = 4.246,08 (bitişi yaklaşıyor)
(5,  N'KNT-2025-0002', 3, 1, N'Konut',  '2025-12-20', '2026-12-20',  778240,  4246.08, N'Aktif',
 NULL, NULL, NULL, NULL, NULL, NULL, N'Kazımdirik Mah. 372. Sk. No:8 D:3, Bornova / İzmir', 95, 1, 30,
 N'Diger', NULL, NULL),
-- 6 Trafik: Kamyonet 26.266 x Diğer iller 0,9056 = 23.786,49 x 5. basamak 0,95 = 22.597,17 (bitişi geçti)
(6,  N'TRF-2025-0002', 4, 1, N'Trafik', '2025-12-10', '2026-12-10',  300000, 22597.17, N'Aktif',
 N'16 ZS 160', NULL, NULL, NULL, NULL, N'Kamyonet', NULL, NULL, NULL, NULL, NULL, N'Diğer', 5),
-- 7 Kasko: 2.400.000 x %3,5 = 84.000 -> 6 yıl hasarsız (5y+) %60 indirim = 33.600
(7,  N'KSK-2026-0003', 5, 1, N'Kasko',  '2026-06-01', '2027-06-01', 2400000, 33600.00, N'Aktif',
 N'07 CAN 07', N'BMW 320i', 2023, 2400000, 6, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),
-- 8 Konut: 150 m2 x 12.288 = 1.843.200; betonarme, 3. risk grubu binde 2,13 = 3.926,02
(8,  N'KNT-2026-0003', 5, 1, N'Konut',  '2026-04-15', '2027-04-15', 1843200,  3926.02, N'Aktif',
 NULL, NULL, NULL, NULL, NULL, NULL, N'Lara Mah. Tekelioğlu Cad. No:77 D:12, Muratpaşa / Antalya', 150, 3, 5,
 N'Betonarme', NULL, NULL),
-- 9 Trafik: Motosiklet 8.191 x Diğer iller 0,9056 x 4. basamak 1,00 = 7.417,77 (süresi dolmuş)
(9,  N'TRF-2025-0001', 6, 1, N'Trafik', '2025-09-01', '2026-09-01',  300000,  7417.77, N'SuresiDoldu',
 N'41 EA 410', NULL, NULL, NULL, NULL, N'Motosiklet', NULL, NULL, NULL, NULL, NULL, N'Diğer', 4),
-- 10 Kasko: 680.000 x %3,5 = 23.800 -> 1 yıl hasarsız %30 indirim = 16.660
(10, N'KSK-2026-0004', 6, 1, N'Kasko',  '2026-07-20', '2027-07-20',  680000, 16660.00, N'Aktif',
 N'41 EAR 41', N'Fiat Egea 1.4', 2021, 680000, 1, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL);

SET IDENTITY_INSERT dbo.Policeler OFF;
GO

UPDATE dbo.Policeler SET YapimYili = YEAR(OlusturmaTarihi) - BinaYasi WHERE Tur = N'Konut' AND BinaYasi IS NOT NULL;
GO

/* ---- Hasarlar (4) ---- */
SET IDENTITY_INSERT dbo.Hasarlar ON;
INSERT INTO dbo.Hasarlar
(HasarId, PoliceId, UzmanId, HasarTarihi, BildirimTarihi, Aciklama, TalepTutari, OnaylananTutar, Durum,
 YzHasarTuru, YzSiddet, YzTahminiTutar, KararNotu)
VALUES
(1, 1, 2, '2026-06-12', '2026-06-12T14:20:00', N'Kavşakta arkadan çarpma; arka tampon ve bagaj kapağı hasarlı.',
 45000, 42000, N'Onaylandi', N'Çarpma - arka tampon', N'Orta', 43500,
 N'Eksper raporu ile uyumlu, parça fiyatına göre 42.000 TL onaylandı.'),
(2, 3, NULL, '2026-08-03', '2026-08-04T09:05:00', N'Mutfakta su borusu patladı; parke ve alt kat tavanı zarar gördü.',
 28000, NULL, N'Beklemede', NULL, NULL, NULL, NULL),
(3, 4, 2, '2026-10-22', '2026-10-22T18:40:00', N'Otoyolda taş sıçraması sonucu ön cam kırıldı.',
 12500, 12500, N'Onaylandi', N'Cam kırılması', N'Hafif', 11800,
 N'Cam hasarı teminat kapsamında, tamamı onaylandı.'),
(4, 7, 2, '2026-11-25', '2026-11-26T10:15:00', N'Otoparkta sağ ön kapı ve çamurlukta derin çizik ve göçük.',
 60000, 0, N'Reddedildi', N'Çizik - yüzeysel', N'Hafif', 9500,
 N'Fotoğraflardaki hasar beyan edilen tutarla uyumsuz; yapay zeka ve eksper incelemesi sonucu reddedildi.');
SET IDENTITY_INSERT dbo.Hasarlar OFF;
GO

/* ---- Hasar Fotoğrafları ---- */
INSERT INTO dbo.HasarFotograflari (HasarId, DosyaYolu, Kaynak, YuklemeTarihi) VALUES
(1, N'Fotograflar\hasar_1_1.jpg', N'Telefon',  '2026-06-12T14:35:00'),
(1, N'Fotograflar\hasar_1_2.jpg', N'Telefon',  '2026-06-12T14:36:00'),
(3, N'Fotograflar\hasar_3_1.jpg', N'Masaustu', '2026-10-23T09:10:00'),
(4, N'Fotograflar\hasar_4_1.jpg', N'Telefon',  '2026-11-26T10:20:00');
GO

/* ---- Ödemeler (14) ---- */
INSERT INTO dbo.Odemeler (PoliceId, Tutar, OdemeTarihi, TaksitNo, OdemeTuru) VALUES
(1,  21000.00, '2026-02-15', 1, N'KrediKarti'),
(2,  16073.60, '2026-02-15', 1, N'KrediKarti'),
(3,   2949.12, '2026-05-01', 1, N'Havale'),
(4,   8750.00, '2026-03-10', 1, N'KrediKarti'),
(4,   8750.00, '2026-04-10', 2, N'KrediKarti'),
(4,   8750.00, '2026-05-10', 3, N'KrediKarti'),
(5,   4246.08, '2025-12-20', 1, N'Nakit'),
(6,  11298.58, '2025-12-10', 1, N'Nakit'),
(6,  11298.59, '2026-01-10', 2, N'Nakit'),
(7,  16800.00, '2026-06-01', 1, N'Havale'),
(7,  16800.00, '2026-07-01', 2, N'Havale'),
(8,   3926.02, '2026-04-15', 1, N'KrediKarti'),
(9,   7417.77, '2025-09-01', 1, N'Nakit'),
(10, 16660.00, '2026-07-20', 1, N'KrediKarti');
GO

/* ---- Loglar ---- */
INSERT INTO dbo.Loglar (Tarih, KullaniciId, Islem, Aciklama) VALUES
('2026-06-12T14:20:00', 1, N'HasarKaydi',   N'KSK-2026-0001 numaralı poliçeye hasar kaydı açıldı.'),
('2026-06-15T11:00:00', 2, N'HasarOnay',    N'1 numaralı hasar 42.000 TL ile onaylandı.'),
('2026-09-01T00:00:00', NULL, N'PoliceKapandi', N'TRF-2025-0001 numaralı poliçenin süresi doldu.');
GO

/* =====================================================================
   GÖRÜNÜM: DataGridView'de poliçe listesi için hazır sorgu
   ===================================================================== */
CREATE VIEW dbo.vw_PoliceListesi
AS
SELECT  p.PoliceId,
        p.PoliceNo,
        p.Tur,
        m.Ad + N' ' + m.Soyad           AS Musteri,
        p.BaslangicTarihi,
        p.BitisTarihi,
        DATEDIFF(DAY, CAST(GETDATE() AS DATE), p.BitisTarihi) AS KalanGun,
        p.PrimTutari,
        p.TeminatTutari,
        p.Durum,
        COALESCE(p.Plaka, p.KonutAdresi) AS SigortaKonusu
FROM    dbo.Policeler  p
JOIN    dbo.Musteriler m ON m.MusteriId = p.MusteriId;
GO

/* =====================================================================
   KONTROL SORGULARI
   ===================================================================== */
SELECT N'Kullanicilar' AS Tablo, COUNT(*) AS Kayit FROM dbo.Kullanicilar UNION ALL
SELECT N'Musteriler',        COUNT(*) FROM dbo.Musteriler        UNION ALL
SELECT N'Policeler',         COUNT(*) FROM dbo.Policeler         UNION ALL
SELECT N'Hasarlar',          COUNT(*) FROM dbo.Hasarlar          UNION ALL
SELECT N'HasarFotograflari', COUNT(*) FROM dbo.HasarFotograflari UNION ALL
SELECT N'Odemeler',          COUNT(*) FROM dbo.Odemeler          UNION ALL
SELECT N'Loglar',            COUNT(*) FROM dbo.Loglar;

SELECT * FROM dbo.vw_PoliceListesi ORDER BY BitisTarihi;
GO

SET NOEXEC OFF;
GO
