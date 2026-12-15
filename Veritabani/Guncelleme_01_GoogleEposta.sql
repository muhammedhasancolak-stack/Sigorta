/* =====================================================================
   GÜNCELLEME 01 – "Google ile giriş" için Kullanicilar.Eposta
   Verileri silmeden mevcut SigortaDB'ye uygulanır; tekrar çalıştırılabilir.
   (Sıfırdan kurulumda gerek yok: SigortaDB.sql bu sütunu zaten içerir.)
   ===================================================================== */
USE SigortaDB;
GO

IF COL_LENGTH(N'dbo.Kullanicilar', N'Eposta') IS NULL
    ALTER TABLE dbo.Kullanicilar ADD Eposta NVARCHAR(100) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Kullanicilar_Eposta')
    CREATE UNIQUE INDEX UX_Kullanicilar_Eposta ON dbo.Kullanicilar(Eposta) WHERE Eposta IS NOT NULL;
GO
