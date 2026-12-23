using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Policeler tablosu için listeleme, ekleme, güncelleme ve silme işlemleri.</summary>
    public class PoliceIslemleri
    {
        /// <summary>
        /// Poliçenin gösterilen durumu (SQL karşılığı <see cref="Police.GosterilenDurum"/>): bitişi geçmiş "Aktif" kayıt
        /// SuresiDoldu sayılır. Policeler tablosu sorguda "p" adıyla geçmelidir.
        /// </summary>
        internal const string DurumSql =
            "CASE WHEN p.Durum = N'Aktif' AND p.BitisTarihi < CAST(GETDATE() AS DATE) THEN N'SuresiDoldu' ELSE p.Durum END";

        private const string KayitYok = "Poliçe bulunamadı; başka bir kullanıcı silmiş olabilir. Listeyi yenileyin.";

        private const string NesneSql = @"
                SELECT p.*, m.Ad + N' ' + m.Soyad AS MusteriAdi
                FROM   Policeler p
                JOIN   Musteriler m ON m.MusteriId = p.MusteriId ";

        private readonly VeriTabani vt = new VeriTabani();

        /// <summary>Son <see cref="TumunuGetir"/> çağrısında okunamayan kayıtların açıklaması (hepsi okunduysa boş).</summary>
        public List<string> Hatalar { get; private set; } = new List<string>();

        /// <summary>
        /// Poliçeyi kapatır (iptal eder) ve bunu loglar. LogYazici IDisposable olduğu için
        /// using bloğu bitince veritabanı bağlantısı otomatik kapanır. Log bağlantısı iptalden önce açılır;
        /// buna rağmen log satırı yazılamazsa iptal geçerli kalır.
        /// </summary>
        public void IptalEt(int policeId, string neden)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente);
            if (string.IsNullOrWhiteSpace(neden))
                throw new ArgumentException("İptal nedeni yazılmalıdır.", nameof(neden));

            using (LogYazici log = new LogYazici(vt.BaglantiDizesi))
            {
                string policeNo = null;
                vt.IslemIcinde(b =>
                {
                    DataTable t = b.ExecuteQuery("SELECT p.PoliceNo, " + DurumSql + @" AS Durum
                        FROM Policeler p WITH (UPDLOCK) WHERE p.PoliceId = @id", VeriTabani.Parametre("@id", policeId));
                    if (t.Rows.Count == 0)
                        throw new InvalidOperationException(KayitYok);
                    if (t.Rows[0]["Durum"].ToString() != "Aktif")
                        throw new InvalidOperationException("Yalnızca aktif poliçeler iptal edilebilir.");

                    policeNo = t.Rows[0]["PoliceNo"].ToString();
                    b.ExecuteNonQuery("UPDATE Policeler SET Durum = N'Iptal' WHERE PoliceId = @id",
                        VeriTabani.Parametre("@id", policeId));
                });

                try
                {
                    log.Yaz("PoliceIptal", policeNo + " iptal edildi. Neden: " + neden.Trim());
                }
                catch (SqlException ex)
                {
                    LogYazici.HataYaz(ex);
                }
            }
        }

        /// <summary>
        /// Bitiş tarihi geçmiş "Aktif" poliçelerin kayıtlı durumunu SuresiDoldu yapar ve loglar; kaç poliçe
        /// kapatıldığını döndürür. Uygulama açılışında çağrılır, oturum gerekmez.
        /// </summary>
        public int SuresiDolanlariIsle()
        {
            int adet = 0;
            vt.IslemIcinde(b =>
            {
                DataTable kapananlar = b.ExecuteQuery(@"
                    UPDATE Policeler SET Durum = N'SuresiDoldu'
                    OUTPUT inserted.PoliceNo
                    WHERE  Durum = N'Aktif' AND BitisTarihi < CAST(GETDATE() AS DATE)");
                foreach (DataRow r in kapananlar.Rows)
                    b.Logla("PoliceKapandi", r["PoliceNo"] + " numaralı poliçenin süresi doldu.");
                adet = kapananlar.Rows.Count;
            });
            return adet;
        }

        /// <summary>
        /// Türe ve arama metnine (poliçe no, müşteri, plaka/adres ya da TC'nin 11 hanesi) göre poliçe listesi.
        /// </summary>
        public DataTable Listele(string tur, string arama)
        {
            return Listele(tur, arama, null, null);
        }

        /// <summary>
        /// Tür, arama metni (müşteri dahil) ve bitiş tarihi aralığına göre poliçe listesi (aşırı yüklenmiş).
        /// Tarih verilmezse o sınır uygulanmaz.
        /// </summary>
        public DataTable Listele(string tur, string arama, DateTime? bitisBaslangic, DateTime? bitisSon)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            if (bitisBaslangic.HasValue && bitisSon.HasValue && bitisSon.Value.Date < bitisBaslangic.Value.Date)
                throw new ArgumentException("Tarih aralığında bitiş tarihi başlangıçtan önce olamaz.");

            const string sql = @"
                SELECT v.PoliceId, v.PoliceNo AS [Poliçe No], v.Tur AS [Tür], v.Musteri AS [Müşteri],
                       m.TcSifreli AS [TC Kimlik No], v.SigortaKonusu AS [Sigorta Konusu],
                       v.BaslangicTarihi AS [Başlangıç], v.BitisTarihi AS [Bitiş], v.KalanGun AS [Kalan Gün],
                       v.PrimTutari AS [Prim], v.TeminatTutari AS [Teminat], " + DurumSql + @" AS Durum
                FROM   vw_PoliceListesi v
                JOIN   Policeler p  ON p.PoliceId = v.PoliceId
                JOIN   Musteriler m ON m.MusteriId = p.MusteriId
                WHERE  (@tur = N'' OR v.Tur = @tur)
                  AND  (@arama = N''
                        OR v.PoliceNo      LIKE N'%' + @arama + N'%'
                        OR v.Musteri       LIKE N'%' + @arama + N'%'
                        OR m.TcOzet        = @tam
                        OR v.SigortaKonusu LIKE N'%' + @arama + N'%'
                        OR REPLACE(p.Plaka, N' ', N'') LIKE N'%' + @plaka + N'%')
                  AND  (@bas IS NULL OR v.BitisTarihi >= @bas)
                  AND  (@son IS NULL OR v.BitisTarihi <= @son)
                ORDER BY v.BitisTarihi";

            return TcIslemleri.MaskeleSutun(vt.ExecuteQuery(sql,
                VeriTabani.Parametre("@tur", tur ?? ""),
                VeriTabani.Parametre("@arama", VeriTabani.LikeKacis(arama)),
                TcIslemleri.OzetParametresi("@tam", arama),
                VeriTabani.Parametre("@plaka", VeriTabani.LikeKacis(KaskoPolice.PlakaSade(arama))),
                VeriTabani.Parametre("@bas", bitisBaslangic.HasValue ? (object)bitisBaslangic.Value.Date : null),
                VeriTabani.Parametre("@son", bitisSon.HasValue ? (object)bitisSon.Value.Date : null)), "TC Kimlik No");
        }

        /// <summary>
        /// Tüm poliçeleri nesne olarak getirir. Liste taban sınıf tipindedir (List&lt;Police&gt;),
        /// içindeki her eleman PoliceFabrikasi ile doğru alt sınıftan üretilir. Bilgisi bozuk ya da primi
        /// hesaplanamayan kayıt atlanır ve <see cref="Hatalar"/> listesinde bildirilir.
        /// </summary>
        public List<Police> TumunuGetir()
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            DataTable t = vt.ExecuteQuery(NesneSql + "ORDER BY p.Tur, p.PoliceNo");

            List<Police> liste = new List<Police>();
            List<string> hatalar = new List<string>();
            foreach (DataRow r in t.Rows)
            {
                try
                {
                    Police p = PoliceFabrikasi.Olustur(r);
                    p.PrimHesapla();          // tarifesi eksik kayıt listeyi sonradan bozmasın
                    liste.Add(p);
                }
                catch (Exception ex) when (!(ex is SqlException))
                {
                    hatalar.Add(r["PoliceNo"] + ": " + ex.Message.Split('\r', '\n')[0]);
                }
            }
            Hatalar = hatalar;
            return liste;
        }

        public Police Getir(int policeId)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            DataTable t = vt.ExecuteQuery(NesneSql + "WHERE p.PoliceId = @id", VeriTabani.Parametre("@id", policeId));

            return t.Rows.Count == 0 ? null : PoliceFabrikasi.Olustur(t.Rows[0]);
        }

        /// <summary>
        /// Türe göre sıradaki poliçe numarası (KSK-2026-0005 gibi); yalnız ekranda ön gösterim içindir.
        /// Kesin numarayı <see cref="Ekle"/> kayıt sırasında verir.
        /// </summary>
        public string YeniPoliceNo(string tur)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            string no = null;
            vt.IslemIcinde(b => no = SiradakiNo(b, tur, ""));
            return no;
        }

        /// <summary>Bu yılın en büyük sıra numarası + 1. Sayı olarak karşılaştırılır; 9999'dan sonra 10000 gelir.</summary>
        private static string SiradakiNo(IslemBaglami b, string tur, string kilit)
        {
            // Ön ek SigortaTurleri tablosundan gelir; yeni tür eklemek için kod değişmez.
            object onEk = b.ExecuteScalar("SELECT PoliceOnEki FROM SigortaTurleri WHERE TurKodu = @tur",
                VeriTabani.Parametre("@tur", tur ?? ""));
            if (onEk == null || onEk == DBNull.Value)
                throw new ArgumentException("Bilinmeyen poliçe türü: " + tur);

            string kalip = onEk + "-" + DateTime.Today.Year + "-";
            object son = b.ExecuteScalar(
                "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(PoliceNo, LEN(@kalip) + 1, 20) AS INT)), 0) FROM Policeler " + kilit
                + " WHERE PoliceNo LIKE @kalip + N'%'",
                VeriTabani.Parametre("@kalip", kalip));
            return kalip + (Convert.ToInt32(son) + 1).ToString("0000");
        }

        /// <summary>
        /// Poliçe yazan işlemleri sıraya sokar: iki kullanıcı aynı anda kaydederse ikincisi birincinin bitmesini bekler.
        /// Böylece numara ve plaka denetimi ile kayıt arasına başka kayıt giremez.
        /// </summary>
        private static void YazmaSirasiAl(IslemBaglami b)
        {
            object sonuc = b.ExecuteScalar(@"
                DECLARE @s INT;
                EXEC @s = sp_getapplock @Resource = N'PoliceYaz', @LockMode = N'Exclusive', @LockTimeout = 15000;
                SELECT @s;");
            if (Convert.ToInt32(sonuc) < 0)
                throw new InvalidOperationException("Şu anda başka bir poliçe kaydediliyor. Biraz sonra yeniden deneyin.");
        }

        /// <summary>
        /// Yeni poliçeyi kaydeder. Poliçe numarası burada üretilir ve <see cref="Police.PoliceNo"/>'ya yazılır;
        /// aynı araca aynı türde, tarihleri kesişen ikinci poliçe açılamaz.
        /// </summary>
        public int Ekle(Police p)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente);

            decimal prim = p.PrimHesapla().Tutar;     // çok şekilli çağrı
            string no = null;
            int yeniId = 0;
            vt.IslemIcinde(b =>
            {
                YazmaSirasiAl(b);
                CakismaKontrol(b, p);
                no = SiradakiNo(b, p.Tur, "WITH (UPDLOCK, HOLDLOCK)");

                List<SqlParameter> prm = Parametreler(p, prim);
                prm.Add(VeriTabani.Parametre("@no", no));
                prm.Add(VeriTabani.Parametre("@kullanici", Oturum.KullaniciId));
                yeniId = Convert.ToInt32(b.ExecuteScalar(@"
                    INSERT INTO Policeler
                        (PoliceNo, MusteriId, KullaniciId, Tur, BaslangicTarihi, BitisTarihi, TeminatTutari, PrimTutari, Durum,
                         Plaka, MarkaModel, ModelYili, AracDegeri, HasarsizlikYili, AracTuru,
                         KonutAdresi, Metrekare, DepremBolgesi, BinaYasi, YapimYili, Il, Basamak, YapiTarzi)
                    VALUES
                        (@no, @musteri, @kullanici, @tur, @bas, @bit, @teminat, @prim, N'Aktif',
                         @plaka, @marka, @modelYili, @aracDegeri, @hasarsizlik, @aracTuru,
                         @adres, @m2, @deprem, @binaYasi, @yapimYili, @il, @basamak, @yapi);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);", prm.ToArray()));
                b.Logla("PoliceEkle", no + " (" + p.Tur + ") düzenlendi, prim " + new Prim(prim) + ".");
            });

            // Nesne ancak kayıt kesinleşince değişir
            p.PoliceId = yeniId;
            p.PoliceNo = no;
            p.Durum = "Aktif";
            p.KayitliPrim = prim;
            return yeniId;
        }

        /// <summary>
        /// Kaydedilirse poliçeye yazılacak prim: yeni poliçede ve prim bilgisi değişmişse güncel hesap,
        /// değişmemişse kayıtlı prim. Form eski ve yeni primi göstermek için kullanır; nesneyi değiştirmez.
        /// </summary>
        public decimal KaydedilecekPrim(Police p)
        {
            Police kayitli = p.PoliceId == 0 ? null : Getir(p.PoliceId);
            return kayitli != null && p.PrimBilgisiAyniMi(kayitli) ? kayitli.KayitliPrim : p.PrimHesapla().Tutar;
        }

        /// <summary>
        /// Poliçe bilgilerini günceller. Durum ve poliçe numarası değişmez; iptal edilmiş ya da süresi dolmuş poliçe
        /// güncellenemez. Prime etki eden bilgi değişmediyse kayıtlı prim (konutta teminat da) korunur.
        /// </summary>
        public void Guncelle(Police p)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente);

            vt.IslemIcinde(b =>
            {
                YazmaSirasiAl(b);
                DataTable t = b.ExecuteQuery(NesneSql.Replace("Policeler p", "Policeler p WITH (UPDLOCK)") + "WHERE p.PoliceId = @id",
                    VeriTabani.Parametre("@id", p.PoliceId));
                if (t.Rows.Count == 0)
                    throw new InvalidOperationException(KayitYok);

                Police kayitli = PoliceFabrikasi.Olustur(t.Rows[0]);
                if (kayitli.GosterilenDurum == "Iptal")
                    throw new InvalidOperationException("İptal edilmiş poliçe değiştirilemez. Gerekirse yeni poliçe düzenleyin.");
                if (kayitli.GosterilenDurum != "Aktif")
                    throw new InvalidOperationException("Süresi dolmuş poliçe değiştirilemez. Poliçeyi yenileyebilirsiniz.");
                if (kayitli.Tur != p.Tur)
                    throw new InvalidOperationException("Kayıtlı poliçenin türü değiştirilemez.");
                CakismaKontrol(b, p);
                if (p.BaslangicTarihi != kayitli.BaslangicTarihi || p.BitisTarihi != kayitli.BitisTarihi) HasarTarihiKontrol(b, p);

                if (p.PrimBilgisiAyniMi(kayitli)) p.KayitliDegerleriKoru(kayitli);
                else p.KayitliPrim = p.PrimHesapla().Tutar;

                decimal onaylanan = Convert.ToDecimal(b.ExecuteScalar(
                    "SELECT ISNULL(SUM(OnaylananTutar), 0) FROM Hasarlar WHERE PoliceId = @id AND Durum = N'Onaylandi'",
                    VeriTabani.Parametre("@id", p.PoliceId)));
                if (p.TeminatTutari < onaylanan)
                    throw new InvalidOperationException("Teminat, bu poliçede onaylanmış hasarların toplamından ("
                        + new Prim(onaylanan) + ") az olamaz.");

                List<SqlParameter> prm = Parametreler(p, p.KayitliPrim);
                prm.Add(VeriTabani.Parametre("@id", p.PoliceId));
                b.ExecuteNonQuery(@"
                    UPDATE Policeler SET
                        MusteriId = @musteri, BaslangicTarihi = @bas, BitisTarihi = @bit,
                        TeminatTutari = @teminat, PrimTutari = @prim,
                        Plaka = @plaka, MarkaModel = @marka, ModelYili = @modelYili, AracDegeri = @aracDegeri,
                        HasarsizlikYili = @hasarsizlik, AracTuru = @aracTuru,
                        KonutAdresi = @adres, Metrekare = @m2, DepremBolgesi = @deprem, BinaYasi = @binaYasi,
                        YapimYili = @yapimYili, Il = @il, Basamak = @basamak, YapiTarzi = @yapi
                    WHERE PoliceId = @id AND Tur = @tur", prm.ToArray());

                b.Logla("PoliceGuncelle", kayitli.PoliceNo + " güncellendi, prim "
                    + (kayitli.KayitliPrim == p.KayitliPrim ? "değişmedi (" + new Prim(p.KayitliPrim) + ")."
                        : new Prim(kayitli.KayitliPrim) + " → " + new Prim(p.KayitliPrim) + "."));
                p.PoliceNo = kayitli.PoliceNo;
                p.Durum = kayitli.Durum;
            });
        }

        /// <summary>Yeni tarihler, poliçenin reddedilmemiş bir hasarını süre dışında bırakıyorsa hata verir.</summary>
        private static void HasarTarihiKontrol(IslemBaglami b, Police p)
        {
            DataTable t = b.ExecuteQuery(@"
                SELECT TOP 1 HasarId, HasarTarihi FROM Hasarlar
                WHERE  PoliceId = @id AND Durum <> N'Reddedildi' AND (HasarTarihi < @bas OR HasarTarihi > @bit)
                ORDER BY HasarTarihi",
                VeriTabani.Parametre("@id", p.PoliceId), VeriTabani.Parametre("@bas", p.BaslangicTarihi),
                VeriTabani.Parametre("@bit", p.BitisTarihi));
            if (t.Rows.Count == 0) return;
            throw new InvalidOperationException("Bu tarihler kaydedilemez: poliçenin "
                + Convert.ToDateTime(t.Rows[0]["HasarTarihi"]).ToString("dd.MM.yyyy") + " tarihli hasarı (#" + t.Rows[0]["HasarId"]
                + ") poliçe süresinin dışında kalıyor.");
        }

        /// <summary>
        /// Aynı araca (plaka, boşluklara bakılmaz) ya da aynı müşterinin aynı adresteki konutuna aynı türde, tarihleri kesişen
        /// ve iptal edilmemiş başka poliçe varsa hata verir. Eski poliçenin bittiği gün başlayan yenileme çakışma sayılmaz.
        /// </summary>
        private static void CakismaKontrol(IslemBaglami b, Police p)
        {
            string plaka = Plaka(p);
            KonutPolice konut = p as KonutPolice;
            if (plaka == null && konut == null) return;

            DataTable t = b.ExecuteQuery(@"
                SELECT TOP 1 PoliceNo, BaslangicTarihi, BitisTarihi
                FROM   Policeler
                WHERE  Tur = @tur AND PoliceId <> @id AND Durum <> N'Iptal'
                  AND  (REPLACE(Plaka, N' ', N'') = @plaka
                        OR (MusteriId = @musteri AND LTRIM(RTRIM(KonutAdresi)) = @adres))
                  AND  BaslangicTarihi < @bit AND BitisTarihi > @bas
                ORDER BY BitisTarihi DESC",
                VeriTabani.Parametre("@tur", p.Tur),
                VeriTabani.Parametre("@id", p.PoliceId),
                VeriTabani.Parametre("@plaka", plaka == null ? null : KaskoPolice.PlakaSade(plaka)),
                VeriTabani.Parametre("@musteri", p.MusteriId),
                VeriTabani.Parametre("@adres", konut == null ? null : konut.KonutAdresi),   // harf büyüklüğüne veritabanı bakmaz (CI)
                VeriTabani.Parametre("@bas", p.BaslangicTarihi),
                VeriTabani.Parametre("@bit", p.BitisTarihi));
            if (t.Rows.Count == 0) return;

            DataRow r = t.Rows[0];
            throw new InvalidOperationException((konut != null ? "Bu müşterinin bu adresteki konutunun" : plaka + " plakalı aracın")
                + " bu tarihlerde zaten bir " + p.Tur.ToLowerInvariant()
                + " poliçesi var: " + r["PoliceNo"] + " (" + Convert.ToDateTime(r["BaslangicTarihi"]).ToString("dd.MM.yyyy")
                + " - " + Convert.ToDateTime(r["BitisTarihi"]).ToString("dd.MM.yyyy") + ").");
        }

        /// <summary>Araç poliçesinin plakası; araçla ilgisi olmayan türde null.</summary>
        private static string Plaka(Police p)
        {
            KaskoPolice kasko = p as KaskoPolice;
            TrafikPolice trafik = p as TrafikPolice;
            return kasko != null ? kasko.Plaka : trafik != null ? trafik.Plaka : null;
        }

        /// <summary>
        /// Poliçeyi siler. Hasar veya ödeme kaydı olan poliçe silinemez (iptal edilmelidir).
        /// </summary>
        public void Sil(int policeId)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente);

            vt.IslemIcinde(b =>
            {
                object policeNo = b.ExecuteScalar("SELECT PoliceNo FROM Policeler WITH (UPDLOCK) WHERE PoliceId = @id",
                    VeriTabani.Parametre("@id", policeId));
                if (policeNo == null)
                    throw new InvalidOperationException(KayitYok);

                object bagliKayit = b.ExecuteScalar(@"
                    SELECT (SELECT COUNT(*) FROM Hasarlar WHERE PoliceId = @id)
                         + (SELECT COUNT(*) FROM Odemeler WHERE PoliceId = @id)",
                    VeriTabani.Parametre("@id", policeId));
                if (Convert.ToInt32(bagliKayit) > 0)
                    throw new InvalidOperationException(
                        "Bu poliçeye bağlı hasar veya ödeme kaydı var; silinemez. Poliçeyi iptal edebilirsiniz.");

                b.ExecuteNonQuery("DELETE FROM Policeler WHERE PoliceId = @id", VeriTabani.Parametre("@id", policeId));
                b.Logla("PoliceSil", policeNo + " silindi.");
            });
        }

        /// <summary>Ekle ve Guncelle için ortak alanlar + nesnenin gerçek türüne göre türe özel alanlar.</summary>
        private static List<SqlParameter> Parametreler(Police p, decimal prim)
        {
            List<SqlParameter> prm = new List<SqlParameter>
            {
                VeriTabani.Parametre("@musteri", p.MusteriId),
                VeriTabani.Parametre("@tur", p.Tur),
                VeriTabani.Parametre("@bas", p.BaslangicTarihi),
                VeriTabani.Parametre("@bit", p.BitisTarihi),
                VeriTabani.Parametre("@teminat", p.TeminatTutari),
                VeriTabani.Parametre("@prim", prim)
            };

            KaskoPolice kasko = p as KaskoPolice;
            TrafikPolice trafik = p as TrafikPolice;
            KonutPolice konut = p as KonutPolice;

            prm.Add(VeriTabani.Parametre("@plaka", Plaka(p)));
            prm.Add(VeriTabani.Parametre("@marka", kasko != null ? kasko.MarkaModel : null));
            prm.Add(VeriTabani.Parametre("@modelYili", kasko != null ? (object)kasko.ModelYili : null));
            prm.Add(VeriTabani.Parametre("@aracDegeri", kasko != null ? (object)kasko.AracDegeri : null));
            prm.Add(VeriTabani.Parametre("@hasarsizlik", kasko != null ? (object)kasko.HasarsizlikYili : null));
            prm.Add(VeriTabani.Parametre("@aracTuru", trafik != null ? trafik.AracTuru : null));
            prm.Add(VeriTabani.Parametre("@adres", konut != null ? konut.KonutAdresi : null));
            prm.Add(VeriTabani.Parametre("@m2", konut != null ? (object)konut.Metrekare : null));
            prm.Add(VeriTabani.Parametre("@deprem", konut != null ? (object)konut.DepremBolgesi : null));
            prm.Add(VeriTabani.Parametre("@binaYasi", konut != null ? (object)konut.BinaYasi : null));
            prm.Add(VeriTabani.Parametre("@yapimYili", konut != null ? (object)konut.YapimYili : null));
            prm.Add(VeriTabani.Parametre("@il", trafik != null ? trafik.Il : null));
            prm.Add(VeriTabani.Parametre("@basamak", trafik != null ? (object)trafik.Basamak : null));
            prm.Add(VeriTabani.Parametre("@yapi", konut != null ? konut.YapiTarzi : null));
            return prm;
        }
    }
}
