/* =====================================================================
   GÜNCELLEME 02 – "QR + Bluetooth ile giriş" için Kullanicilar.BluetoothAdres / BluetoothCihaz
   Verileri silmeden mevcut SigortaDB'ye uygulanır; tekrar çalıştırılabilir.
   (Sıfırdan kurulumda gerek yok: SigortaDB.sql bu sütunları zaten içerir.)
   ===================================================================== */
USE SigortaDB;
GO

IF COL_LENGTH(N'dbo.Kullanicilar', N'BluetoothAdres') IS NULL
    ALTER TABLE dbo.Kullanicilar ADD BluetoothAdres NVARCHAR(17) NULL;
GO

IF COL_LENGTH(N'dbo.Kullanicilar', N'BluetoothCihaz') IS NULL
    ALTER TABLE dbo.Kullanicilar ADD BluetoothCihaz NVARCHAR(100) NULL;
GO
