using System;
using System.Collections.Generic;
using System.Data;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>
    /// Yönetici raporları: müşteri bazlı prim, bitişi yaklaşan poliçeler, hasar oranı.
    /// Tutar toplamları Prim değer sınıfının + ve - operatörleriyle hesaplanır.
    /// </summary>
    public class RaporIslemleri
    {
        private readonly VeriTabani vt = new VeriTabani();

        // ---------------- 1) Müşteri bazlı poliçe ve prim raporu ----------------

        /// <summary>
        /// Her müşteri için poliçe sayısı, toplam prim, ödenen ve kalan tutar.
        /// Müşterinin tüm poliçe primleri Prim + operatörüyle toplanır.
        /// </summary>
        public DataTable MusteriPrimRaporu(string arama)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            DataTable policeler = vt.ExecuteQuery(@"
                SELECT p.MusteriId, m.Ad + N' ' + m.Soyad AS Musteri, " + MusteriIslemleri.TcMaskeSql + @" AS TcKimlikNo, m.Telefon,
                       " + PoliceIslemleri.DurumSql + @" AS Durum, p.PrimTutari,
                       ISNULL((SELECT SUM(o.Tutar) FROM Odemeler o WHERE o.PoliceId = p.PoliceId), 0) AS Odenen
                FROM   Policeler p
                JOIN   Musteriler m ON m.MusteriId = p.MusteriId
                WHERE  @arama = N''
                   OR  m.Ad + N' ' + m.Soyad LIKE N'%' + @arama + N'%'
                   OR  m.TcKimlikNo = @tam
                ORDER BY m.Ad, m.Soyad",
                VeriTabani.Parametre("@arama", VeriTabani.LikeKacis(arama)),
                VeriTabani.Parametre("@tam", (arama ?? "").Trim()));

            // Müşteri numarasına göre gruplayıp Prim nesneleriyle topla
            Dictionary<int, MusteriOzeti> ozetler = new Dictionary<int, MusteriOzeti>();
            List<int> sira = new List<int>();
            foreach (DataRow r in policeler.Rows)
            {
                int id = Convert.ToInt32(r["MusteriId"]);
                MusteriOzeti o;
                if (!ozetler.TryGetValue(id, out o))
                {
                    o = new MusteriOzeti(id, r["Musteri"].ToString(), r["TcKimlikNo"].ToString(), r["Telefon"] as string);
                    ozetler.Add(id, o);
                    sira.Add(id);
                }
                o.PoliceEkle(r["Durum"].ToString(),
                    new Prim(Convert.ToDecimal(r["PrimTutari"])),
                    new Prim(Convert.ToDecimal(r["Odenen"])));
            }

            DataTable t = new DataTable();
            t.Columns.Add("MusteriId", typeof(int));
            t.Columns.Add("Müşteri");
            t.Columns.Add("TC Kimlik No");
            t.Columns.Add("Telefon");
            t.Columns.Add("Poliçe", typeof(int));
            t.Columns.Add("Aktif", typeof(int));
            t.Columns.Add("Toplam Prim", typeof(decimal));
            t.Columns.Add("Ödenen", typeof(decimal));
            t.Columns.Add("Kalan", typeof(decimal));

            foreach (int id in sira)
            {
                MusteriOzeti o = ozetler[id];
                t.Rows.Add(o.MusteriId, o.AdSoyad, o.Tc, o.Telefon, o.PoliceSayisi, o.AktifSayisi,
                    o.ToplamPrim.Tutar, o.Odenen.Tutar, o.Kalan.Tutar);
            }
            return t;
        }

        /// <summary>Seçilen müşterinin poliçeleri (rapor alt tablosu).</summary>
        public DataTable MusteriPoliceleri(int musteriId)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            return vt.ExecuteQuery(@"
                SELECT p.PoliceId, p.PoliceNo AS [Poliçe No], p.Tur AS [Tür], p.BaslangicTarihi AS [Başlangıç],
                       p.BitisTarihi AS [Bitiş], p.PrimTutari AS [Prim],
                       ISNULL((SELECT SUM(o.Tutar) FROM Odemeler o WHERE o.PoliceId = p.PoliceId), 0) AS [Ödenen],
                       (SELECT COUNT(*) FROM Hasarlar h WHERE h.PoliceId = p.PoliceId) AS [Hasar],
                       CASE " + PoliceIslemleri.DurumSql + @"
                            WHEN N'Iptal' THEN N'İptal' WHEN N'SuresiDoldu' THEN N'Süresi doldu' ELSE p.Durum END AS [Durum]
                FROM   Policeler p
                WHERE  p.MusteriId = @id
                ORDER BY p.BitisTarihi DESC",
                VeriTabani.Parametre("@id", musteriId));
        }

        // ---------------- 2) Bitişi yaklaşan poliçeler ----------------

        /// <summary>
        /// Önümüzdeki <paramref name="gun"/> gün içinde bitecek aktif poliçeler.
        /// <paramref name="dolmuslarDahil"/> true ise süresi dolmuş ve yenilenmemiş poliçeler de gelir
        /// (aynı araç ya da aynı müşterinin aynı konutu için daha geç biten poliçe varsa yenilenmiş sayılır).
        /// </summary>
        public DataTable BitisiYaklasanlar(int gun, bool dolmuslarDahil)
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            if (gun < 1 || gun > 365)
                throw new ArgumentException("Gün sayısı 1 ile 365 arasında olmalıdır.", nameof(gun));

            return vt.ExecuteQuery(@"
                SELECT v.PoliceId, v.PoliceNo AS [Poliçe No], v.Tur AS [Tür], v.Musteri AS [Müşteri], m.Telefon,
                       v.SigortaKonusu AS [Sigorta Konusu], v.BitisTarihi AS [Bitiş], v.KalanGun AS [Kalan Gün],
                       v.PrimTutari AS [Prim]
                FROM   vw_PoliceListesi v
                JOIN   Policeler p  ON p.PoliceId = v.PoliceId
                JOIN   Musteriler m ON m.MusteriId = p.MusteriId
                WHERE  p.Durum <> N'Iptal'
                  AND  v.KalanGun <= @gun
                  AND  (v.KalanGun >= 0
                        OR (@dolmus = 1 AND NOT EXISTS
                            (SELECT 1 FROM Policeler y
                             WHERE  y.Tur = p.Tur AND y.Durum <> N'Iptal' AND y.BitisTarihi > p.BitisTarihi
                               AND  (REPLACE(y.Plaka, N' ', N'') = REPLACE(p.Plaka, N' ', N'')
                                     OR (y.MusteriId = p.MusteriId AND y.KonutAdresi = p.KonutAdresi)))))
                ORDER BY v.KalanGun",
                VeriTabani.Parametre("@gun", gun),
                VeriTabani.Parametre("@dolmus", dolmuslarDahil));
        }

        // ---------------- 3) Hasar oranı raporu ----------------

        /// <summary>
        /// Poliçe türüne göre hasar oranı = onaylanan hasar tutarı / toplam prim.
        /// Son satır genel toplamdır. İptal edilen poliçeler sayıya ve prime katılmaz; ama ödenmiş hasar
        /// ödenmiş paradır, poliçesi sonradan iptal edilse de sayılır.
        /// </summary>
        public DataTable HasarOraniRaporu()
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            DataTable primler = vt.ExecuteQuery(@"
                SELECT Tur, COUNT(*) AS PoliceSayisi, SUM(PrimTutari) AS ToplamPrim
                FROM   Policeler WHERE Durum <> N'Iptal'
                GROUP BY Tur");

            DataTable hasarlar = vt.ExecuteQuery(@"
                SELECT p.Tur, COUNT(*) AS HasarSayisi,
                       SUM(CASE WHEN h.Durum = N'Onaylandi' THEN 1 ELSE 0 END) AS OnaySayisi,
                       SUM(h.TalepTutari) AS Talep,
                       SUM(CASE WHEN h.Durum = N'Onaylandi' THEN h.OnaylananTutar ELSE 0 END) AS Onaylanan
                FROM   Hasarlar h
                JOIN   Policeler p ON p.PoliceId = h.PoliceId
                WHERE  p.Durum <> N'Iptal' OR h.Durum = N'Onaylandi'
                GROUP BY p.Tur");

            // Türler tablodan: yeni tür eklenince rapor kendiliğinden gösterir (kapatılan türün eski kaydı da kaybolmaz)
            DataTable turler = vt.ExecuteQuery(@"
                SELECT TurKodu FROM SigortaTurleri s
                WHERE  Aktif = 1 OR EXISTS (SELECT 1 FROM Policeler p WHERE p.Tur = s.TurKodu)
                ORDER BY Sira, TurKodu");

            DataTable t = new DataTable();
            t.Columns.Add("Tür");
            t.Columns.Add("Poliçe", typeof(int));
            t.Columns.Add("Toplam Prim", typeof(decimal));
            t.Columns.Add("Hasar", typeof(int));
            t.Columns.Add("Onaylanan Hasar", typeof(int));
            t.Columns.Add("Talep Tutarı", typeof(decimal));
            t.Columns.Add("Ödenen Hasar", typeof(decimal));
            t.Columns.Add("Hasar Oranı (%)", typeof(decimal));

            int toplamPolice = 0, toplamHasar = 0, toplamOnay = 0;
            Prim genelPrim = Prim.Sifir, genelTalep = Prim.Sifir, genelOdenen = Prim.Sifir;

            foreach (DataRow turSatiri in turler.Rows)
            {
                string tur = turSatiri["TurKodu"].ToString();
                DataRow p = Bul(primler, tur);
                DataRow h = Bul(hasarlar, tur);

                int policeSayisi = p == null ? 0 : Convert.ToInt32(p["PoliceSayisi"]);
                Prim prim = new Prim(p == null ? 0m : Convert.ToDecimal(p["ToplamPrim"]));
                int hasarSayisi = h == null ? 0 : Convert.ToInt32(h["HasarSayisi"]);
                int onaySayisi = h == null ? 0 : Convert.ToInt32(h["OnaySayisi"]);
                Prim talep = new Prim(h == null ? 0m : Convert.ToDecimal(h["Talep"]));
                Prim odenen = new Prim(h == null ? 0m : Convert.ToDecimal(h["Onaylanan"]));

                t.Rows.Add(tur, policeSayisi, prim.Tutar, hasarSayisi, onaySayisi, talep.Tutar, odenen.Tutar, Oran(odenen, prim));

                toplamPolice += policeSayisi;
                toplamHasar += hasarSayisi;
                toplamOnay += onaySayisi;
                genelPrim = genelPrim + prim;          // Prim + operatörü
                genelTalep = genelTalep + talep;
                genelOdenen = genelOdenen + odenen;
            }

            t.Rows.Add("TOPLAM", toplamPolice, genelPrim.Tutar, toplamHasar, toplamOnay,
                genelTalep.Tutar, genelOdenen.Tutar, Oran(genelOdenen, genelPrim));
            return t;
        }

        // ---------------- 4) Ana ekran özeti ----------------

        /// <summary>
        /// Ana ekrandaki özet kartları için sayılar: süresi devam eden aktif poliçe, bekleyen hasar,
        /// aktif poliçelerin toplam primi ve 30 gün içinde bitecek poliçe sayısı.
        /// </summary>
        public DataRow Ozet()
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            DataTable t = vt.ExecuteQuery(@"
                SELECT (SELECT COUNT(*) FROM vw_PoliceListesi WHERE Durum = N'Aktif' AND KalanGun >= 0) AS AktifPolice,
                       (SELECT COUNT(*) FROM Hasarlar WHERE Durum = N'Beklemede')                     AS BekleyenHasar,
                       (SELECT ISNULL(SUM(PrimTutari), 0) FROM vw_PoliceListesi
                         WHERE Durum = N'Aktif' AND KalanGun >= 0)                                     AS ToplamPrim,
                       (SELECT COUNT(*) FROM vw_PoliceListesi
                         WHERE Durum = N'Aktif' AND KalanGun BETWEEN 0 AND 30)                         AS YaklasanPolice,
                       (SELECT COUNT(*) FROM Musteriler)                                               AS Musteri,
                       (SELECT COUNT(*) FROM Policeler)                                                AS ToplamPolice,
                       (SELECT COUNT(*) FROM Hasarlar WHERE Durum = N'Beklemede' AND BildirimKaynagi = N'Telefon') AS TelefonHasar");
            return t.Rows[0];
        }

        /// <summary>Özet ekranındaki halka grafik için sigorta türlerine göre poliçe sayısı (Tur, Adet).</summary>
        public DataTable TurDagilimi()
        {
            Oturum.YetkiIste(KullaniciRolu.Acente, KullaniciRolu.HasarUzmani);
            return vt.ExecuteQuery(@"
                SELECT Tur, COUNT(*) AS Adet FROM Policeler GROUP BY Tur ORDER BY COUNT(*) DESC, Tur");
        }

        /// <summary>Hasar oranı yüzdesi. Prim sıfırsa oran sıfırdır.</summary>
        public static decimal Oran(Prim odenenHasar, Prim toplamPrim)
        {
            if (toplamPrim == Prim.Sifir) return 0m;
            return Math.Round(odenenHasar.Tutar / toplamPrim.Tutar * 100m, 1);
        }

        private static DataRow Bul(DataTable t, string tur)
        {
            foreach (DataRow r in t.Rows)
                if (r["Tur"].ToString() == tur) return r;
            return null;
        }

        /// <summary>Bir müşterinin poliçe toplamlarını Prim nesneleriyle biriktirir.</summary>
        private class MusteriOzeti
        {
            public int MusteriId { get; private set; }
            public string AdSoyad { get; private set; }
            public string Tc { get; private set; }
            public string Telefon { get; private set; }
            public int PoliceSayisi { get; private set; }
            public int AktifSayisi { get; private set; }
            public Prim ToplamPrim { get; private set; }
            public Prim Odenen { get; private set; }

            public MusteriOzeti(int musteriId, string adSoyad, string tc, string telefon)
            {
                MusteriId = musteriId;
                AdSoyad = adSoyad;
                Tc = tc;
                Telefon = telefon;
                ToplamPrim = Prim.Sifir;
                Odenen = Prim.Sifir;
                Kalan = Prim.Sifir;
            }

            public void PoliceEkle(string durum, Prim prim, Prim odenen)
            {
                PoliceSayisi++;
                if (durum == "Aktif") AktifSayisi++;
                // İptal edilen poliçede yalnızca ödenmiş kısım prim sayılır (kalan borç doğmaz).
                ToplamPrim = ToplamPrim + (durum == "Iptal" ? odenen : prim);   // müşterinin primleri + ile toplanır
                Odenen = Odenen + odenen;
                if (durum != "Iptal" && odenen < prim) Kalan = Kalan + (prim - odenen);
            }

            /// <summary>Kalan borç poliçe poliçe toplanır: bir poliçedeki fazla ödeme başka poliçenin borcunu azaltmaz (Ödemeler sayfasıyla aynı).</summary>
            public Prim Kalan { get; private set; }
        }
    }
}
