using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Data
{
    /// <summary>Müşterinin hesap durumu: tamamlanan profil adımları, iletişim bilgileri ve bir önceki giriş.</summary>
    public class MusteriProfil
    {
        public const int Toplam = 5;

        public bool EpostaDogrulandi { get; internal set; }
        public bool PoliceBagli { get; internal set; }
        public string Telefon { get; internal set; }
        public string Adres { get; internal set; }
        public DateTime? DogumTarihi { get; internal set; }
        /// <summary>Bu oturumdan önceki giriş; ilk girişte null.</summary>
        public DateTime? SonGiris { get; internal set; }

        public int Tamamlanan
        {
            get
            {
                return (EpostaDogrulandi ? 1 : 0) + (PoliceBagli ? 1 : 0) + (string.IsNullOrWhiteSpace(Telefon) ? 0 : 1)
                    + (string.IsNullOrWhiteSpace(Adres) ? 0 : 1) + (DogumTarihi.HasValue ? 1 : 0);
            }
        }
    }

    /// <summary>
    /// Müşteri paneli sorguları: her sorgu yalnız oturumdaki müşterinin kaydını döndürür. Müşteri numarası dışarıdan
    /// alınmaz, her seferinde veritabanından okunur; poliçe numarasıyla gelen işlemlerde sahiplik denetlenir.
    /// </summary>
    public class MusteriPanelIslemleri
    {
        public const int EnCokFotograf = 10, EnCokBaglamaDenemesi = 5, BaglamaBeklemeDakika = 15;
        private const string BaglamaHatasi = "PoliceBaglaBasarisiz";
        private const decimal EnBuyukTutar = 9999999999.99m;   // Hasarlar.TalepTutari sütununun sınırı

        /// <summary>Kaydın olmaması ile başkasına ait olması aynı yazıyla bildirilir.</summary>
        private const string PoliceYok = "Poliçe bulunamadı. Listeyi yenileyip yeniden deneyin.";
        private const string Eslesmedi = "Bilgiler eşleşmedi. TC kimlik numaranızı ve poliçe numaranızı kontrol edin; sorun sürerse acentenize başvurun.";

        protected readonly VeriTabani vt = new VeriTabani();

        // ---------------- Oturumdaki müşteri ----------------

        private static int KullaniciNo()
        {
            if (!Oturum.MusteriMi) throw new UnauthorizedAccessException("Bu sayfa yalnız müşteri hesapları içindir.");
            return Oturum.Aktif.KullaniciId;
        }

        private const string HesapSql = "SELECT MusteriId, EpostaDogrulandi FROM Kullanicilar {0}WHERE KullaniciId = @k AND Rol = N'Musteri' AND Aktif = 1";

        /// <summary>Hesabın bağlı olduğu müşteri numarası (veritabanındaki son hâli); bağlı değilse null.</summary>
        private static int? MusteriNo(DataTable hesap)
        {
            if (hesap.Rows.Count == 0) throw new UnauthorizedAccessException("Hesabınız kapatılmış. Acentenize başvurun.");
            object no = hesap.Rows[0]["MusteriId"];
            return no == DBNull.Value ? (int?)null : Convert.ToInt32(no);
        }

        private int? MusteriNo()
        {
            return MusteriNo(vt.ExecuteQuery(string.Format(HesapSql, ""), VeriTabani.Parametre("@k", KullaniciNo())));
        }

        private int BagliMusteriNo()
        {
            int? no = MusteriNo();
            if (no == null) throw new InvalidOperationException("Önce poliçenizi hesabınıza bağlayın.");
            return no.Value;
        }

        /// <summary>Hesap bir müşteri kaydına bağlı mı?</summary>
        public bool BagliMi() { return MusteriNo() != null; }

        /// <summary>Bağlama sonrası oturumdaki müşteri numarasını veritabanıyla eşitler.</summary>
        private static void OturumuEsitle(int? musteriId)
        {
            Kullanici k = Oturum.Aktif;
            if (k.MusteriId != musteriId)
                Oturum.Ac(new Kullanici(k.KullaniciId, k.KullaniciAdi, k.AdSoyad, k.Rol.ToString(), musteriId));
        }

        // ---------------- Hesabı bağlama ----------------

        /// <summary>
        /// TC kimlik no ve poliçe no birlikte doğruysa hesabı o müşteriye bağlar. Hangisinin yanlış olduğu söylenmez.
        /// 5 hatalı denemeden sonra 15 dakika beklenir (bekleme sırasında doğru bilgi de kabul edilmez).
        /// </summary>
        public void Bagla(string tc, string policeNo)
        {
            int kullanici = KullaniciNo();
            tc = (tc ?? "").Trim();
            policeNo = (policeNo ?? "").Trim();
            if (!Musteri.TcGecerliMi(tc)) throw new ArgumentException("11 haneli TC kimlik numaranızı kontrol edin.", nameof(tc));
            if (policeNo.Length == 0) throw new ArgumentException("Poliçe numaranızı yazın.", nameof(policeNo));

            int? baglanan = null;
            int kalanDakika = 0;
            try
            {
                vt.IslemIcinde(b =>
                {
                    // Hesap satırı kilitlenir: aynı anda gelen denemeler sıraya girer, sınır aşılamaz
                    if (MusteriNo(b.ExecuteQuery(string.Format(HesapSql, "WITH (UPDLOCK, HOLDLOCK) "), VeriTabani.Parametre("@k", kullanici))) != null)
                        throw new InvalidOperationException("Hesabınız zaten poliçelerinize bağlı.");

                    kalanDakika = KalanBekleme(b, kullanici);
                    if (kalanDakika > 0) return;

                    object bulunan = b.ExecuteScalar(@"
                        SELECT m.MusteriId FROM Musteriler m
                        JOIN   Policeler p ON p.MusteriId = m.MusteriId
                        WHERE  m.TcKimlikNo = @tc AND p.PoliceNo = @no
                          AND  NOT EXISTS (SELECT 1 FROM Kullanicilar k WHERE k.MusteriId = m.MusteriId)",
                        VeriTabani.Parametre("@tc", tc), VeriTabani.Parametre("@no", policeNo));
                    if (bulunan == null)
                    {
                        // Hata burada fırlatılmaz: işlem geri alınırsa deneme sayılmamış olur
                        DogrulamaIslemleri.LogEkle(b, kullanici, BaglamaHatasi, "Poliçe bağlama denemesinde bilgiler eşleşmedi.");
                        return;
                    }
                    b.ExecuteNonQuery("UPDATE Kullanicilar SET MusteriId = @m WHERE KullaniciId = @k AND MusteriId IS NULL",
                        VeriTabani.Parametre("@m", bulunan), VeriTabani.Parametre("@k", kullanici));
                    baglanan = Convert.ToInt32(bulunan);
                    b.Logla("PoliceBagla", "Hesap " + baglanan + " numaralı müşteri kaydına bağlandı.");
                });
            }
            catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)   // aynı anda başka hesap bağlandı
            {
                throw new InvalidOperationException(Eslesmedi);
            }

            if (kalanDakika > 0)
                throw new InvalidOperationException("Çok fazla hatalı deneme yapıldı. " + kalanDakika + " dakika sonra yeniden deneyin.");
            if (baglanan == null) throw new InvalidOperationException(Eslesmedi);
            OturumuEsitle(baglanan);
        }

        /// <summary>Son 5 hatalı deneme 15 dakika içindeyse, son denemeden başlayarak kalan bekleme süresi (dakika).</summary>
        private static int KalanBekleme(IslemBaglami b, int kullanici)
        {
            DataRow r = b.ExecuteQuery(@"
                SELECT COUNT(*) AS Adet, DATEDIFF(SECOND, MIN(Tarih), MAX(Tarih)) AS Aralik, DATEDIFF(SECOND, MAX(Tarih), GETDATE()) AS Gecen
                FROM  (SELECT TOP (@sinir) Tarih FROM Loglar WHERE KullaniciId = @k AND Islem = @islem ORDER BY Tarih DESC, LogId DESC) d",
                VeriTabani.Parametre("@sinir", EnCokBaglamaDenemesi), VeriTabani.Parametre("@k", kullanici),
                VeriTabani.Parametre("@islem", BaglamaHatasi)).Rows[0];
            int sure = BaglamaBeklemeDakika * 60;
            if (Convert.ToInt32(r["Adet"]) < EnCokBaglamaDenemesi || Convert.ToInt32(r["Aralik"]) > sure) return 0;
            int kalan = sure - Convert.ToInt32(r["Gecen"]);
            return kalan <= 0 ? 0 : (kalan + 59) / 60;
        }

        // ---------------- Poliçeler ----------------

        /// <summary>
        /// Müşterinin poliçeleri. Sütunlar: PoliceId (gizli), Poliçe No, Tür, Sigorta Konusu, Başlangıç, Bitiş, Kalan Gün,
        /// Teminat, Prim, Durum.
        /// </summary>
        public DataTable Policelerim()
        {
            return vt.ExecuteQuery(@"
                SELECT p.PoliceId, p.PoliceNo AS [Poliçe No], p.Tur AS [Tür],
                       CASE WHEN p.Tur = N'Konut' THEN p.KonutAdresi
                            ELSE p.Plaka + ISNULL(N' · ' + ISNULL(p.MarkaModel, p.AracTuru), N'') END AS [Sigorta Konusu],
                       p.BaslangicTarihi AS [Başlangıç], p.BitisTarihi AS [Bitiş],
                       DATEDIFF(DAY, CAST(GETDATE() AS DATE), p.BitisTarihi) AS [Kalan Gün],
                       p.TeminatTutari AS [Teminat], p.PrimTutari AS [Prim],
                       CASE WHEN p.Durum = N'Aktif' AND p.BitisTarihi < CAST(GETDATE() AS DATE) THEN N'SuresiDoldu' ELSE p.Durum END AS [Durum]
                FROM   Policeler p
                WHERE  p.MusteriId = @m
                ORDER BY CASE WHEN p.Durum = N'Aktif' AND p.BitisTarihi >= CAST(GETDATE() AS DATE) THEN 0 ELSE 1 END, p.BitisTarihi",
                VeriTabani.Parametre("@m", MusteriNo()));
        }

        /// <summary>Müşterinin kendi poliçesi, gerçek türünde nesne olarak. Başkasının poliçesi "bulunamadı" sayılır.</summary>
        public Police PoliceBilgisi(int policeId)
        {
            return PoliceOlustur(vt.ExecuteQuery("SELECT * FROM Policeler WHERE PoliceId = @id AND MusteriId = @m",
                VeriTabani.Parametre("@id", policeId), VeriTabani.Parametre("@m", BagliMusteriNo())));
        }

        private static Police PoliceOlustur(DataTable t)
        {
            if (t.Rows.Count == 0) throw new InvalidOperationException(PoliceYok);
            return PoliceFabrikasi.Olustur(t.Rows[0]);
        }

        /// <summary>Oturumdaki müşterinin kendi kaydı (poliçe belgesi ve iletişim bilgileri için).</summary>
        public Musteri Bilgilerim()
        {
            DataTable t = vt.ExecuteQuery("SELECT * FROM Musteriler WHERE MusteriId = @m", VeriTabani.Parametre("@m", BagliMusteriNo()));
            if (t.Rows.Count == 0) throw new InvalidOperationException("Müşteri kaydınız bulunamadı. Acentenize başvurun.");
            DataRow r = t.Rows[0];
            return new Musteri(r["Ad"].ToString(), r["Soyad"].ToString(), r["TcKimlikNo"].ToString(), r["Telefon"] as string, r["Adres"] as string)
            {
                MusteriId = Convert.ToInt32(r["MusteriId"]),
                Eposta = r["Eposta"] as string,
                DogumTarihi = r["DogumTarihi"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["DogumTarihi"])
            };
        }

        // ---------------- Hasarlar ----------------

        /// <summary>
        /// Müşterinin hasarları. Sütunlar: HasarId (gizli), Poliçe No, Tür, Hasar Tarihi, Bildirim Tarihi, Talep, Onaylanan,
        /// Durum, Karar Notu, Açıklama.
        /// </summary>
        public DataTable Hasarlarim()
        {
            return vt.ExecuteQuery(@"
                SELECT h.HasarId, p.PoliceNo AS [Poliçe No], p.Tur AS [Tür], h.HasarTarihi AS [Hasar Tarihi],
                       h.BildirimTarihi AS [Bildirim Tarihi], h.TalepTutari AS [Talep], h.OnaylananTutar AS [Onaylanan],
                       h.Durum AS [Durum], h.KararNotu AS [Karar Notu], h.Aciklama AS [Açıklama]
                FROM   Hasarlar h
                JOIN   Policeler p ON p.PoliceId = h.PoliceId
                WHERE  p.MusteriId = @m
                ORDER BY h.BildirimTarihi DESC, h.HasarId DESC",
                VeriTabani.Parametre("@m", MusteriNo()));
        }

        /// <summary>
        /// Müşterinin kendi poliçesine hasar bildirimi; yeni hasar numarasını döndürür. Hasar, fotoğraflar ve log tek
        /// işlemde yazılır: biri yazılamazsa hiçbiri yazılmaz.
        /// </summary>
        /// <param name="fotograflar">Dosya yolları (en çok 10 adet, her biri en çok 10 MB; JPG, PNG, WEBP). Boş olabilir.</param>
        public int HasarBildir(int policeId, DateTime tarih, decimal tutar, string aciklama, IList<string> fotograflar)
        {
            KullaniciNo();
            if (tutar <= 0) throw new ArgumentException("Talep tutarı sıfırdan büyük olmalıdır.", "talepTutari");
            if (tutar > EnBuyukTutar) throw new ArgumentException("Talep tutarı çok büyük.", "talepTutari");
            if ((aciklama ?? "").Trim().Length > 500) throw new ArgumentException("Açıklama en çok 500 karakter olabilir.", nameof(aciklama));
            List<KeyValuePair<string, byte[]>> resimler = FotograflariOku(fotograflar);

            int musteri = BagliMusteriNo(), yeniId = 0;
            vt.IslemIcinde(b =>
            {
                Police police = PoliceOlustur(b.ExecuteQuery("SELECT * FROM Policeler WITH (UPDLOCK) WHERE PoliceId = @id AND MusteriId = @m",
                    VeriTabani.Parametre("@id", policeId), VeriTabani.Parametre("@m", musteri)));
                Hasar h = new Hasar(police, tarih, new Prim(tutar), aciklama);   // kurallar sınıfta

                yeniId = Convert.ToInt32(b.ExecuteScalar(@"
                    INSERT INTO Hasarlar (PoliceId, HasarTarihi, Aciklama, TalepTutari, Durum, BildirimKaynagi)
                    VALUES (@police, @tarih, @aciklama, @talep, @durum, N'Masaustu');
                    SELECT CAST(SCOPE_IDENTITY() AS INT);",
                    VeriTabani.Parametre("@police", police.PoliceId), VeriTabani.Parametre("@tarih", h.HasarTarihi),
                    VeriTabani.Parametre("@aciklama", h.Aciklama), VeriTabani.Parametre("@talep", h.TalepTutari.Tutar),
                    VeriTabani.Parametre("@durum", h.Durum)));

                for (int i = 0; i < resimler.Count; i++)
                    b.ExecuteNonQuery("INSERT INTO HasarFotograflari (HasarId, DosyaYolu, Kaynak, Veri) VALUES (@id, @yol, N'Masaustu', @veri)",
                        VeriTabani.Parametre("@id", yeniId),
                        VeriTabani.Parametre("@yol", "Masaustu\\hasar_" + yeniId + "_" + DateTime.Now.ToString("yyyyMMddHHmmss") + "_" + (i + 1) + resimler[i].Key),
                        VeriTabani.Parametre("@veri", resimler[i].Value));

                b.Logla("HasarBildirim", "Müşteri, " + police.PoliceNo + " için hasar #" + yeniId + " bildirdi, talep " + h.TalepTutari
                    + (resimler.Count > 0 ? ", " + resimler.Count + " fotoğraf" : ""));
            });
            return yeniId;
        }

        /// <summary>Fotoğraf bildirime eklenebilir mi? Uygun değilse nedeni, uygunsa null (form dosya seçilince sorar).</summary>
        public static string FotografHatasi(string dosya)
        {
            try
            {
                string uzanti;
                FotografOku(dosya, false, out uzanti);
                return null;
            }
            catch (ArgumentException ex) { return ex.Message.Split('\r', '\n')[0]; }
        }

        private static List<KeyValuePair<string, byte[]>> FotograflariOku(IList<string> dosyalar)
        {
            List<KeyValuePair<string, byte[]>> l = new List<KeyValuePair<string, byte[]>>();
            if (dosyalar == null) return l;
            if (dosyalar.Count > EnCokFotograf)
                throw new ArgumentException("En çok " + EnCokFotograf + " fotoğraf ekleyebilirsiniz.", "fotograflar");
            foreach (string d in dosyalar)
            {
                string uzanti;
                byte[] veri = FotografOku(d, true, out uzanti);
                l.Add(new KeyValuePair<string, byte[]>(uzanti, veri));
            }
            return l;
        }

        /// <summary>Boyutu ve içeriği denetler; tür dosya adından değil ilk baytlardan anlaşılır.</summary>
        private static byte[] FotografOku(string dosya, bool tamami, out string uzanti)
        {
            string ad = "";
            try
            {
                ad = Path.GetFileName(dosya);
                using (FileStream f = new FileStream(dosya, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (f.Length > HasarIslemleri.EnBuyukFotograf)
                        throw new ArgumentException(ad + ": fotoğraf en fazla 10 MB olabilir.", "fotograflar");
                    byte[] veri = new byte[tamami ? (int)f.Length : (int)Math.Min(f.Length, 12)];
                    int okunan = 0, n;
                    while (okunan < veri.Length && (n = f.Read(veri, okunan, veri.Length - okunan)) > 0) okunan += n;
                    uzanti = okunan < veri.Length ? null : Uzanti(veri);
                    if (uzanti == null)
                        throw new ArgumentException(ad + ": yalnızca JPG, PNG veya WEBP fotoğraf eklenebilir.", "fotograflar");
                    return veri;
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException)
            {
                throw new ArgumentException(ad + ": fotoğraf açılamadı. Dosyayı kontrol edip yeniden seçin.", "fotograflar");
            }
        }

        private static string Uzanti(byte[] v)
        {
            if (v.Length < 12) return null;
            if (v[0] == 0xFF && v[1] == 0xD8 && v[2] == 0xFF) return ".jpg";
            if (BitConverter.ToString(v, 0, 8) == "89-50-4E-47-0D-0A-1A-0A") return ".png";
            if (BitConverter.ToString(v, 0, 4) == "52-49-46-46" && BitConverter.ToString(v, 8, 4) == "57-45-42-50") return ".webp";
            return null;
        }

        // ---------------- Ödemeler ----------------

        /// <summary>Müşterinin taksitleri (sütunlar: OdemeIslemleri.MusteriOdemeleri); hesap bağlı değilse boş tablo.</summary>
        public DataTable Odemelerim()
        {
            int? musteri = MusteriNo();
            OturumuEsitle(musteri);   // ödeme sorgusu oturumdaki numarayı da denetler
            return musteri == null ? new DataTable() : new OdemeIslemleri().MusteriOdemeleri(musteri.Value);
        }

        // ---------------- Profil ----------------

        /// <summary>Tamamlanan profil adımları ve son giriş.</summary>
        public MusteriProfil ProfilDurumu()
        {
            DataTable t = vt.ExecuteQuery(string.Format(HesapSql, ""), VeriTabani.Parametre("@k", KullaniciNo()));
            int? musteri = MusteriNo(t);
            MusteriProfil p = new MusteriProfil { EpostaDogrulandi = Convert.ToBoolean(t.Rows[0]["EpostaDogrulandi"]), PoliceBagli = musteri != null };
            if (musteri != null)
            {
                DataTable m = vt.ExecuteQuery("SELECT Telefon, Adres, DogumTarihi FROM Musteriler WHERE MusteriId = @m", VeriTabani.Parametre("@m", musteri));
                p.Telefon = m.Rows[0]["Telefon"] as string;
                p.Adres = m.Rows[0]["Adres"] as string;
                p.DogumTarihi = m.Rows[0]["DogumTarihi"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(m.Rows[0]["DogumTarihi"]);
            }

            // En yeni giriş kaydı bu oturumdur; bir öncekine bakılır
            object son = vt.ExecuteScalar(@"SELECT Tarih FROM Loglar WHERE KullaniciId = @k AND Islem IN (N'Giris', N'GirisGoogle', N'GirisQr')
                ORDER BY Tarih DESC, LogId DESC OFFSET 1 ROWS FETCH NEXT 1 ROWS ONLY", VeriTabani.Parametre("@k", KullaniciNo()));
            p.SonGiris = son == null ? (DateTime?)null : Convert.ToDateTime(son);
            return p;
        }

        /// <summary>Müşterinin yalnız kendi telefon, adres ve doğum tarihini günceller (ad, soyad ve TC'yi acente değiştirir).</summary>
        public void IletisimGuncelle(string telefon, string adres, DateTime? dogumTarihi)
        {
            Musteri m = Bilgilerim();
            m.Telefon = telefon;   // biçim denetimi sınıfta
            m.Adres = string.IsNullOrWhiteSpace(adres) ? null : adres.Trim();
            if (m.Adres != null && m.Adres.Length > 250) throw new ArgumentException("Adres en çok 250 karakter olabilir.", "Adres");
            if (dogumTarihi.HasValue && (dogumTarihi.Value.Date > DateTime.Today || dogumTarihi.Value.Year < 1900))
                throw new ArgumentException("Doğum tarihini kontrol edin.", "DogumTarihi");

            vt.IslemIcinde(b =>
            {
                b.ExecuteNonQuery("UPDATE Musteriler SET Telefon = @tel, Adres = @adres, DogumTarihi = @dogum WHERE MusteriId = @m",
                    VeriTabani.Parametre("@tel", m.Telefon), VeriTabani.Parametre("@adres", m.Adres),
                    VeriTabani.Parametre("@dogum", dogumTarihi.HasValue ? (object)dogumTarihi.Value.Date : null),
                    VeriTabani.Parametre("@m", m.MusteriId));
                b.Logla("MusteriGuncelle", "Müşteri kendi iletişim bilgilerini güncelledi (müşteri no " + m.MusteriId + ").");
            });
        }
    }
}
