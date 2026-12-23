/* =====================================================================
   GÜNCELLEME 03 – Sürüm 3 (hesap, taksit, bildirim, müşteri paneli)
   Mevcut kayıtları silmez; yalnız ekler. Tekrar çalıştırılabilir.
   Veritabanı adı script içinde YOKTUR: hangi veritabanında çalıştığına dikkat edin.
     SSMS     : üstteki listeden veritabanını seçip F5
     sqlcmd   : sqlcmd ... -d SigortaDB -i Guncelleme_03_V3.sql
   (Sıfırdan kurulumda gerek yok: SigortaDB.sql bunları zaten içerir.)
   ===================================================================== */
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF OBJECT_ID(N'dbo.Kullanicilar', N'U') IS NULL OR OBJECT_ID(N'dbo.Policeler', N'U') IS NULL
BEGIN
    RAISERROR(N'Bu veritabanında Sigorta360 tabloları yok. Doğru veritabanını seçtiğinizden emin olun.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---------- 1) Kullanicilar: güçlü şifre özeti, kilit, müşteri bağı, silme isteği ---------- */
-- PBKDF2 özeti 64 karakterden uzundur; eski SHA-256 özetleri olduğu gibi kalır, ilk girişte dönüşür.
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Kullanicilar') AND name = N'SifreHash' AND max_length < 200)
    ALTER TABLE dbo.Kullanicilar ALTER COLUMN SifreHash VARCHAR(200) NOT NULL;
GO
IF COL_LENGTH(N'dbo.Kullanicilar', N'MusteriId') IS NULL
    ALTER TABLE dbo.Kullanicilar ADD MusteriId INT NULL CONSTRAINT FK_Kullanicilar_Musteriler REFERENCES dbo.Musteriler(MusteriId);
IF COL_LENGTH(N'dbo.Kullanicilar', N'EpostaDogrulandi') IS NULL
    ALTER TABLE dbo.Kullanicilar ADD EpostaDogrulandi BIT NOT NULL CONSTRAINT DF_Kullanicilar_EpostaDogrulandi DEFAULT (1);
IF COL_LENGTH(N'dbo.Kullanicilar', N'HataliGirisSayisi') IS NULL
    ALTER TABLE dbo.Kullanicilar ADD HataliGirisSayisi INT NOT NULL CONSTRAINT DF_Kullanicilar_HataliGiris DEFAULT (0);
IF COL_LENGTH(N'dbo.Kullanicilar', N'KilitBitis') IS NULL
    ALTER TABLE dbo.Kullanicilar ADD KilitBitis DATETIME NULL;
IF COL_LENGTH(N'dbo.Kullanicilar', N'SilmeIstegiTarihi') IS NULL
    ALTER TABLE dbo.Kullanicilar ADD SilmeIstegiTarihi DATETIME NULL;
IF COL_LENGTH(N'dbo.Kullanicilar', N'KayitTarihi') IS NULL
    ALTER TABLE dbo.Kullanicilar ADD KayitTarihi DATETIME NOT NULL CONSTRAINT DF_Kullanicilar_KayitTarihi DEFAULT (GETDATE());
GO
-- Bir müşteriye en çok bir hesap bağlanır
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Kullanicilar_MusteriId')
    CREATE UNIQUE INDEX UX_Kullanicilar_MusteriId ON dbo.Kullanicilar(MusteriId) WHERE MusteriId IS NOT NULL;
GO
-- Rol listesine 'Musteri' eklenir (eski üç rol aynen geçerli)
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Kullanicilar_Rol' AND definition LIKE N'%Musteri%')
BEGIN
    BEGIN TRANSACTION;
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Kullanicilar_Rol')
        ALTER TABLE dbo.Kullanicilar DROP CONSTRAINT CK_Kullanicilar_Rol;
    ALTER TABLE dbo.Kullanicilar ADD CONSTRAINT CK_Kullanicilar_Rol
        CHECK (Rol IN (N'Acente', N'HasarUzmani', N'Yonetici', N'Musteri'));
    COMMIT;
END
GO

/* ---------- 2) Onaylar: KVKK ve sözleşme onay kaydı ---------- */
IF OBJECT_ID(N'dbo.Onaylar', N'U') IS NULL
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

/* ---------- 3) DogrulamaKodlari: e-posta doğrulama ve şifre sıfırlama (kodun kendisi saklanmaz) ---------- */
IF OBJECT_ID(N'dbo.DogrulamaKodlari', N'U') IS NULL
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

/* ---------- 4) TaksitPlani: Odemeler "alınan para" olarak kalır, plan ayrı tutulur ---------- */
IF OBJECT_ID(N'dbo.TaksitPlani', N'U') IS NULL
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

/* ---------- 5) Bildirimler: uygulama içi bildirim (zil) ---------- */
IF OBJECT_ID(N'dbo.Bildirimler', N'U') IS NULL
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

/* ---------- 6) Policeler.YapimYili: bina yaşı yıl değiştikçe kaymasın ---------- */
IF COL_LENGTH(N'dbo.Policeler', N'YapimYili') IS NULL
    ALTER TABLE dbo.Policeler ADD YapimYili INT NULL;
GO
UPDATE dbo.Policeler SET YapimYili = YEAR(OlusturmaTarihi) - BinaYasi
WHERE  Tur = N'Konut' AND YapimYili IS NULL AND BinaYasi IS NOT NULL;
GO

/* ---------- 7) Kodda sabit duran iki değer tarifeye taşınır ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.PrimTarifeleri WHERE TurKodu = N'Trafik' AND Parametre = N'Teminat')
    INSERT INTO dbo.PrimTarifeleri (TurKodu, Parametre, Deger, Aciklama, Kaynak)
    VALUES (N'Trafik', N'Teminat', 300000, N'Trafik poliçesi varsayılan teminatı (TL)', N'Uygulama varsayılanı; güncel yasal değer doğrulanmalı');
IF NOT EXISTS (SELECT 1 FROM dbo.PrimTarifeleri WHERE TurKodu = N'Konut' AND Parametre = N'MuafiyetOrani')
    INSERT INTO dbo.PrimTarifeleri (TurKodu, Parametre, Deger, Aciklama, Kaynak)
    VALUES (N'Konut', N'MuafiyetOrani', 0.02, N'Teminatın %2''si altındaki hasar karşılanmaz', N'DASK tarifesi');
GO

/* ---------- 8) Sık sorgulanan sütunlara indeks ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Policeler_MusteriId')
    CREATE INDEX IX_Policeler_MusteriId ON dbo.Policeler(MusteriId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Policeler_Bitis')
    CREATE INDEX IX_Policeler_Bitis ON dbo.Policeler(BitisTarihi, Durum);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Hasarlar_PoliceId')
    CREATE INDEX IX_Hasarlar_PoliceId ON dbo.Hasarlar(PoliceId, Durum);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HasarFotograflari_HasarId')
    CREATE INDEX IX_HasarFotograflari_HasarId ON dbo.HasarFotograflari(HasarId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Loglar_Kullanici')
    CREATE INDEX IX_Loglar_Kullanici ON dbo.Loglar(KullaniciId, Tarih);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DogrulamaKodlari_Kullanici')
    CREATE INDEX IX_DogrulamaKodlari_Kullanici ON dbo.DogrulamaKodlari(KullaniciId, Amac, Kullanildi);
GO

/* ---------- 9) TC kimlik no şifreli saklanır ---------- */
-- Burada yalnız sütunlar hazırlanır; açık TC'leri uygulama ilk açılışta şifreler (anahtar SQL Server'da değildir).
IF COL_LENGTH(N'dbo.Musteriler', N'TcSifreli') IS NULL
    ALTER TABLE dbo.Musteriler ADD TcSifreli VARBINARY(100) NULL;
IF COL_LENGTH(N'dbo.Musteriler', N'TcOzet') IS NULL
    ALTER TABLE dbo.Musteriler ADD TcOzet BINARY(32) NULL;
GO
IF EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'UQ_Musteriler_Tc')
    ALTER TABLE dbo.Musteriler DROP CONSTRAINT UQ_Musteriler_Tc;
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Musteriler') AND name = N'TcKimlikNo' AND is_nullable = 0)
    ALTER TABLE dbo.Musteriler ALTER COLUMN TcKimlikNo CHAR(11) NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Musteriler_TcOzet')
    CREATE UNIQUE INDEX UX_Musteriler_TcOzet ON dbo.Musteriler(TcOzet) WHERE TcOzet IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Musteriler_TcVar')
    ALTER TABLE dbo.Musteriler ADD CONSTRAINT CK_Musteriler_TcVar
        CHECK (TcKimlikNo IS NOT NULL OR (TcSifreli IS NOT NULL AND TcOzet IS NOT NULL));
GO
-- Poliçe listesi görünümünden TC çıkarılır
ALTER VIEW dbo.vw_PoliceListesi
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

PRINT N'Güncelleme 03 (v3) tamamlandı: ' + DB_NAME();
GO
SET NOEXEC OFF;
GO
