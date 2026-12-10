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
