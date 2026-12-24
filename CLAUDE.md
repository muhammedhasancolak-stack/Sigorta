# Sigorta360 – Claude Code proje kuralları

NYP (C#) dersi final projesi: kasko, trafik ve konut poliçelerinin prim hesabını, müşteri ve hasar kayıtlarını
yöneten sigorta uygulaması. Öğrenci: Muhammet Hasan Ali ÇOLAK · 363425016. Hocanın planı: `docs/hoca/proje-plani.md`.

## Teknoloji
- C# · Windows Forms · .NET Framework 4.8 · SQL Server Express (`.\SQLEXPRESS`, veritabanı `SigortaDB`)
- Çözüm: `SigortaPoliceYonetimi.sln` → `Models/` (sınıflar), `Data/` (veri erişimi), `Forms/` (ekranlar)
- Veritabanı scripti: `Veritabani/SigortaDB.sql` (yalnız boş veritabanına kurar; dolu veritabanında kendini durdurur)
- Komut satırından SQL: `sqlcmd -S 'np:\\.\pipe\MSSQL$SQLEXPRESS\sql\query' -E -C` (yeni sqlcmd `.\SQLEXPRESS` ile bağlanamıyor)

## Hocanın asgari teknik koşulları (her değişiklikte korunmalı)
- [x] 1 taban sınıf + en az 3 türeyen sınıf; taban sınıfta en az 2 `virtual` metot (`Police` → Kasko/Trafik/Konut)
- [x] En az 2 sınıfta aşırı yüklenmiş kurucu; geçersiz veride `ArgumentException`
- [x] En az 1 sınıfta yıkıcı (`~Sinif`) veya `IDisposable` ile kaynak temizliği + log (`LogYazici`)
- [x] En az 1 değer sınıfında `+`, `-`, `==`/`!=`, `<`/`>` operatörleri (`Prim`)
- [x] SQL Server'da en az 5 tablo, en az 2 yabancı anahtar; veri erişimi ayrı sınıfta (`VeriTabani`)
- [x] Listeleme DataGridView, ekle/güncelle/sil ayrı formlar; en az bir ekranda arama/filtre
- Sayılar asgari: tablo, sınıf ve özellik sayısı ihtiyaca göre artabilir.
- Hoca ayrıca istiyor: telefonla bağlantı (QR, fotoğraf) ve en az 1 yapay zeka özelliği.

## Kod kuralları
- İsimler Türkçe ve mevcut stille uyumlu (`PrimHesapla`, `MusteriIslemleri`, `VeriTabani`); açıklamalar Türkçe `/// <summary>`.
- SQL her zaman parametreli (`VeriTabani.Parametre(...)`); form içinde SQL yazılmaz, `Data/` sınıfları kullanılır.
- Doğrulama sınıfın kurucusunda/property'sinde yapılır; formlar hatayı yakalayıp kullanıcıya Türkçe mesaj gösterir.
- Yeni sigorta türü eklemek kolay olmalı: türe özel kod alt sınıfta kalsın, `switch`'ler tek yerde toplansın.
- Piyasa değerleri (oran, tavan prim, birim bedel) koda yazılmaz; `PrimTarifeleri` tablosundan `Tarife.Deger(...)` ile okunur.
- Görünüm kuralları: `docs/DESIGN.md` (renk ve logo geçici, sonradan değişebilir).

## Çalışma kuralları
- Kapsam `docs/PLAN.md`'de. Planda olmayan özellik/bölüm eklemeden önce Hiro'ya sor.
- Her anlamlı adımdan sonra `docs/GUNLUK.md`'ye bir satır ekle (tarih, ne yapıldı, nerede).
- Alt ajan (Sonnet) ve danışman (Fable) çağrılarını `docs/AJAN_LOG.md`'ye yaz: tarih-saat, ajan/model, verilen görev, yaptığı işlemler, sonuç ve kontrol.
- Git: her yeni özellik kendi branch'inde geliştirilir, bitince `v2` ve `main`'e birleştirilir (son sürüm 1.0). Commit mesajı Türkçe ve kısa.
  Push, PR, issue gibi dışarı giden adımlardan önce onay al.
- Gerçek kişi verisi kullanma; örnek veriler kurgusal.
