/* =====================================================================
   SİGORTA POLİÇE YÖNETİMİ – VERİTABANI SCRIPTİ
   Ders   : Nesne Yönelimli Programlama
   Öğrenci: Muhammet Hasan Ali ÇOLAK · 363425016
   Hafta 1: Tablolar, ilişkiler (PK/FK), kısıtlar ve örnek veriler

   Çalıştırma: SQL Server Management Studio (SSMS) veya Visual Studio
   "SQL Server Object Explorer" içinde bu dosyayı açıp tamamını çalıştırın (F5).
   Script tekrar çalıştırılabilir: tablolar varsa silinip yeniden oluşturulur.

   Not: Örnek verilerdeki kişiler ve TC kimlik numaraları KURGUSALDIR
        (TC numaraları yalnızca algoritma kontrolünden geçecek şekilde üretilmiştir).
   ===================================================================== */

IF DB_ID(N'SigortaDB') IS NULL
    CREATE DATABASE SigortaDB COLLATE Turkish_CI_AS;
GO

USE SigortaDB;
GO

/* ---------- Varsa eski tabloları sil (FK sırasına göre) ---------- */
IF OBJECT_ID(N'dbo.vw_PoliceListesi', N'V') IS NOT NULL DROP VIEW dbo.vw_PoliceListesi;
IF OBJECT_ID(N'dbo.Loglar',            N'U') IS NOT NULL DROP TABLE dbo.Loglar;
IF OBJECT_ID(N'dbo.HasarFotograflari', N'U') IS NOT NULL DROP TABLE dbo.HasarFotograflari;
IF OBJECT_ID(N'dbo.Hasarlar',          N'U') IS NOT NULL DROP TABLE dbo.Hasarlar;
IF OBJECT_ID(N'dbo.Odemeler',          N'U') IS NOT NULL DROP TABLE dbo.Odemeler;
IF OBJECT_ID(N'dbo.Policeler',         N'U') IS NOT NULL DROP TABLE dbo.Policeler;
IF OBJECT_ID(N'dbo.Musteriler',        N'U') IS NOT NULL DROP TABLE dbo.Musteriler;
IF OBJECT_ID(N'dbo.Kullanicilar',      N'U') IS NOT NULL DROP TABLE dbo.Kullanicilar;
GO

/* =====================================================================
   1) KULLANICILAR  (Acente, Hasar Uzmanı, Yönetici)
   ===================================================================== */
CREATE TABLE dbo.Kullanicilar
(
    KullaniciId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Kullanicilar PRIMARY KEY,
    KullaniciAdi  NVARCHAR(30)  NOT NULL CONSTRAINT UQ_Kullanicilar_KullaniciAdi UNIQUE,
    SifreHash     CHAR(64)      NOT NULL,            -- SHA-256 (hex)
    AdSoyad       NVARCHAR(80)  NOT NULL,
    Rol           NVARCHAR(20)  NOT NULL
        CONSTRAINT CK_Kullanicilar_Rol CHECK (Rol IN (N'Acente', N'HasarUzmani', N'Yonetici')),
    Aktif         BIT           NOT NULL CONSTRAINT DF_Kullanicilar_Aktif DEFAULT (1),
    Eposta        NVARCHAR(100) NULL               -- "Google ile giriş" için bağlanan Gmail adresi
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
    TcKimlikNo   CHAR(11)      NOT NULL CONSTRAINT UQ_Musteriler_Tc UNIQUE,
    Telefon      NVARCHAR(15)  NULL,
    Adres        NVARCHAR(250) NULL,
    Eposta       NVARCHAR(100) NULL,
    DogumTarihi  DATE          NULL,
    KayitTarihi  DATETIME      NOT NULL CONSTRAINT DF_Musteriler_KayitTarihi DEFAULT (GETDATE()),
    CONSTRAINT CK_Musteriler_Tc CHECK (TcKimlikNo NOT LIKE '%[^0-9]%' AND LEFT(TcKimlikNo, 1) <> '0')
);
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
    DepremBolgesi    TINYINT       NULL,
    BinaYasi         INT           NULL,

    CONSTRAINT FK_Policeler_Musteriler   FOREIGN KEY (MusteriId)   REFERENCES dbo.Musteriler(MusteriId),
    CONSTRAINT FK_Policeler_Kullanicilar FOREIGN KEY (KullaniciId) REFERENCES dbo.Kullanicilar(KullaniciId),

    CONSTRAINT CK_Policeler_Tur    CHECK (Tur IN (N'Kasko', N'Trafik', N'Konut')),
    CONSTRAINT CK_Policeler_Durum  CHECK (Durum IN (N'Aktif', N'Iptal', N'SuresiDoldu')),
    CONSTRAINT CK_Policeler_Tarih  CHECK (BitisTarihi > BaslangicTarihi),
    CONSTRAINT CK_Policeler_Tutar  CHECK (PrimTutari >= 0 AND TeminatTutari > 0),
    CONSTRAINT CK_Policeler_Deprem CHECK (DepremBolgesi IS NULL OR DepremBolgesi BETWEEN 1 AND 5),
    CONSTRAINT CK_Policeler_AracTuru CHECK (AracTuru IS NULL OR AracTuru IN (N'Otomobil', N'Kamyonet', N'Motosiklet', N'Kamyon')),
    -- Her poliçe türünün zorunlu alanları
    CONSTRAINT CK_Policeler_ZorunluAlanlar CHECK (
           (Tur = N'Kasko'  AND Plaka IS NOT NULL AND AracDegeri IS NOT NULL AND HasarsizlikYili IS NOT NULL)
        OR (Tur = N'Trafik' AND Plaka IS NOT NULL AND AracTuru IS NOT NULL)
        OR (Tur = N'Konut'  AND KonutAdresi IS NOT NULL AND Metrekare IS NOT NULL AND Metrekare > 0 AND DepremBolgesi IS NOT NULL)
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

    CONSTRAINT FK_Hasarlar_Policeler    FOREIGN KEY (PoliceId) REFERENCES dbo.Policeler(PoliceId),
    CONSTRAINT FK_Hasarlar_Kullanicilar FOREIGN KEY (UzmanId)  REFERENCES dbo.Kullanicilar(KullaniciId),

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

    CONSTRAINT FK_HasarFotograflari_Hasarlar FOREIGN KEY (HasarId)
        REFERENCES dbo.Hasarlar(HasarId) ON DELETE CASCADE,
    CONSTRAINT CK_HasarFotograflari_Kaynak CHECK (Kaynak IN (N'Telefon', N'Masaustu'))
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
   Prim tutarları docs/02-Sinif-Diyagrami.md içindeki kurallara göre hesaplanmıştır:
     Kasko : AracDegeri x %2,5, her hasarsız yıl %10 indirim (en fazla %50)
     Trafik: Otomobil 4.500, Kamyonet 6.000, Motosiklet 2.500, Kamyon 9.000
     Konut : m2 x 12 x deprem katsayısı (1:1,50 2:1,35 3:1,20 4:1,10 5:1,00), bina yaşı 20+ ise %15 ek */
SET IDENTITY_INSERT dbo.Policeler ON;

INSERT INTO dbo.Policeler
(PoliceId, PoliceNo, MusteriId, KullaniciId, Tur, BaslangicTarihi, BitisTarihi, TeminatTutari, PrimTutari, Durum,
 Plaka, MarkaModel, ModelYili, AracDegeri, HasarsizlikYili, AracTuru, KonutAdresi, Metrekare, DepremBolgesi, BinaYasi)
VALUES
-- 1 Kasko: 1.200.000 x %2,5 = 30.000 -> 3 yıl hasarsız %30 indirim = 21.000
(1,  N'KSK-2026-0001', 1, 1, N'Kasko',  '2026-02-15', '2027-02-15', 1200000, 21000.00, N'Aktif',
 N'34 ABC 123', N'Toyota Corolla 1.5', 2022, 1200000, 3, NULL, NULL, NULL, NULL, NULL),
-- 2 Trafik: Otomobil = 4.500
(2,  N'TRF-2026-0001', 1, 1, N'Trafik', '2026-02-15', '2027-02-15',  300000,  4500.00, N'Aktif',
 N'34 ABC 123', NULL, NULL, NULL, NULL, N'Otomobil', NULL, NULL, NULL, NULL),
-- 3 Konut: 120 x 12 x 1,10 = 1.584
(3,  N'KNT-2026-0001', 2, 1, N'Konut',  '2026-05-01', '2027-05-01', 2500000,  1584.00, N'Aktif',
 NULL, NULL, NULL, NULL, NULL, NULL, N'Kızılay Mah. Atatürk Blv. No:45 D:7, Çankaya / Ankara', 120, 4, 10),
-- 4 Kasko: 750.000 x %2,5 = 18.750 -> hasarsızlık yok
(4,  N'KSK-2026-0002', 3, 1, N'Kasko',  '2026-03-10', '2027-03-10',  750000, 18750.00, N'Aktif',
 N'35 KYA 35', N'Renault Clio 1.0', 2020, 750000, 0, NULL, NULL, NULL, NULL, NULL),
-- 5 Konut: 95 x 12 x 1,50 = 1.710 -> bina 25 yaşında %15 ek = 1.966,50  (bitişi yaklaşıyor)
(5,  N'KNT-2025-0002', 3, 1, N'Konut',  '2025-12-20', '2026-12-20', 1800000,  1966.50, N'Aktif',
 NULL, NULL, NULL, NULL, NULL, NULL, N'Kazımdirik Mah. 372. Sk. No:8 D:3, Bornova / İzmir', 95, 1, 25),
-- 6 Trafik: Kamyonet = 6.000  (bitişi yaklaşıyor)
(6,  N'TRF-2025-0002', 4, 1, N'Trafik', '2025-12-10', '2026-12-10',  300000,  6000.00, N'Aktif',
 N'16 ZS 160', NULL, NULL, NULL, NULL, N'Kamyonet', NULL, NULL, NULL, NULL),
-- 7 Kasko: 2.400.000 x %2,5 = 60.000 -> 6 yıl hasarsız, en fazla %50 = 30.000
(7,  N'KSK-2026-0003', 5, 1, N'Kasko',  '2026-06-01', '2027-06-01', 2400000, 30000.00, N'Aktif',
 N'07 CAN 07', N'BMW 320i', 2023, 2400000, 6, NULL, NULL, NULL, NULL, NULL),
-- 8 Konut: 150 x 12 x 1,20 = 2.160
(8,  N'KNT-2026-0003', 5, 1, N'Konut',  '2026-04-15', '2027-04-15', 3000000,  2160.00, N'Aktif',
 NULL, NULL, NULL, NULL, NULL, NULL, N'Lara Mah. Tekelioğlu Cad. No:77 D:12, Muratpaşa / Antalya', 150, 3, 5),
-- 9 Trafik: Motosiklet = 2.500  (süresi dolmuş)
(9,  N'TRF-2025-0001', 6, 1, N'Trafik', '2025-09-01', '2026-09-01',  300000,  2500.00, N'SuresiDoldu',
 N'41 EA 410', NULL, NULL, NULL, NULL, N'Motosiklet', NULL, NULL, NULL, NULL),
-- 10 Kasko: 680.000 x %2,5 = 17.000 -> 1 yıl hasarsız %10 indirim = 15.300
(10, N'KSK-2026-0004', 6, 1, N'Kasko',  '2026-07-20', '2027-07-20',  680000, 15300.00, N'Aktif',
 N'41 EAR 41', N'Fiat Egea 1.4', 2021, 680000, 1, NULL, NULL, NULL, NULL, NULL);

SET IDENTITY_INSERT dbo.Policeler OFF;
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
(2,   4500.00, '2026-02-15', 1, N'KrediKarti'),
(3,   1584.00, '2026-05-01', 1, N'Havale'),
(4,   6250.00, '2026-03-10', 1, N'KrediKarti'),
(4,   6250.00, '2026-04-10', 2, N'KrediKarti'),
(4,   6250.00, '2026-05-10', 3, N'KrediKarti'),
(5,   1966.50, '2025-12-20', 1, N'Nakit'),
(6,   3000.00, '2025-12-10', 1, N'Nakit'),
(6,   3000.00, '2026-01-10', 2, N'Nakit'),
(7,  15000.00, '2026-06-01', 1, N'Havale'),
(7,  15000.00, '2026-07-01', 2, N'Havale'),
(8,   2160.00, '2026-04-15', 1, N'KrediKarti'),
(9,   2500.00, '2025-09-01', 1, N'Nakit'),
(10, 15300.00, '2026-07-20', 1, N'KrediKarti');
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
        m.TcKimlikNo,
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
