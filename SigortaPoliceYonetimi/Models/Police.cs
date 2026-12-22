using System;
using System.Collections.Generic;

namespace SigortaPoliceYonetimi.Models
{
    /// <summary>
    /// Tüm poliçe türlerinin TABAN sınıfı.
    /// Ortak alanları tutar; türe göre değişen davranışlar virtual metotlarla
    /// tanımlanır ve alt sınıflarda override edilir (çok şekillilik).
    /// </summary>
    public abstract class Police
    {
        private string policeNo;
        private int musteriId;
        private decimal teminatTutari;

        public int PoliceId { get; set; }
        public string MusteriAdi { get; set; }          // listelerde göstermek için
        public decimal KayitliPrim { get; set; }        // veritabanında kayıtlı prim
        public string Durum { get; set; }
        public DateTime BaslangicTarihi { get; private set; }
        public DateTime BitisTarihi { get; private set; }

        /// <summary>Poliçenin türü (Kasko / Trafik / Konut). Her alt sınıf kendisi söyler.</summary>
        public abstract string Tur { get; }

        public string PoliceNo
        {
            get { return policeNo; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Poliçe numarası boş olamaz.", nameof(PoliceNo));
                policeNo = value.Trim();
            }
        }

        public int MusteriId
        {
            get { return musteriId; }
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Poliçe için bir müşteri seçilmelidir.", nameof(MusteriId));
                musteriId = value;
            }
        }

        public decimal TeminatTutari
        {
            get { return teminatTutari; }
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Teminat tutarı sıfırdan büyük olmalıdır.", nameof(TeminatTutari));
                teminatTutari = value;
            }
        }

        /// <summary>Tüm poliçelerde ortak olan zorunlu alanları kontrol eden kurucu.</summary>
        protected Police(string policeNo, int musteriId, DateTime baslangic, DateTime bitis, decimal teminatTutari)
        {
            PoliceNo = policeNo;
            MusteriId = musteriId;
            TeminatTutari = teminatTutari;
            TarihleriAyarla(baslangic, bitis);
            Durum = "Aktif";
        }

        public void TarihleriAyarla(DateTime baslangic, DateTime bitis)
        {
            if (bitis.Date <= baslangic.Date)
                throw new ArgumentException("Bitiş tarihi başlangıç tarihinden sonra olmalıdır.", nameof(bitis));
            BaslangicTarihi = baslangic.Date;
            BitisTarihi = bitis.Date;
        }

        /// <summary>Ekranda gösterilen durum: bitiş tarihi geçmiş "Aktif" poliçe "SuresiDoldu" sayılır.</summary>
        public string GosterilenDurum
        {
            get { return Durum == "Aktif" && BitisTarihi < DateTime.Today ? "SuresiDoldu" : Durum; }
        }

        /// <summary>Primi etkileyen bilgiler (tarih hariç) diğer poliçeyle aynı mı? Aynıysa kayıtlı prim korunur.</summary>
        public virtual bool PrimBilgisiAyniMi(Police diger) { return false; }

        /// <summary>
        /// Poliçe primini hesaplar. Taban sınıfta genel bir oran (teminatın binde 5'i) kullanılır;
        /// her poliçe türü kendi kuralıyla override eder.
        /// </summary>
        public virtual Prim PrimHesapla()
        {
            return Teminat * 0.005m;
        }

        /// <summary>Teminat tutarı; operatörlerle kullanılabilsin diye Prim değer sınıfı olarak.</summary>
        public Prim Teminat
        {
            get { return new Prim(TeminatTutari); }
        }

        /// <summary>
        /// Bildirilen hasar tutarının bu poliçe tarafından karşılanıp karşılanmayacağını söyler.
        /// Varsayılan kural: poliçe geçerli olmalı ve tutar teminatı aşmamalı.
        /// </summary>
        public virtual bool HasarKarsilanirMi(Prim hasarTutari)
        {
            return GecerliMi() && hasarTutari > Prim.Sifir && hasarTutari <= Teminat;   // Prim operatörleri
        }

        /// <summary>
        /// Belgede (PDF) gösterilecek türe özel bilgiler: başlık–değer çiftleri.
        /// Taban sınıfta boştur; her alt sınıf kendi alanlarını ekler (çok şekillilik).
        /// </summary>
        public virtual List<KeyValuePair<string, string>> TureOzelBilgiler()
        {
            return new List<KeyValuePair<string, string>>();
        }

        /// <summary>Poliçenin özet bilgisini metin olarak döndürür. Alt sınıflar türe özel bilgileri ekler.</summary>
        public virtual string BilgiYaz()
        {
            return string.Format("{0} [{1}] {2:dd.MM.yyyy} - {3:dd.MM.yyyy}, teminat {4:N0} TL",
                PoliceNo, Tur, BaslangicTarihi, BitisTarihi, TeminatTutari);
        }

        /// <summary>Poliçe aktif ve bugün tarih aralığındaysa geçerlidir.</summary>
        public bool GecerliMi()
        {
            DateTime bugun = DateTime.Today;
            return Durum == "Aktif" && bugun >= BaslangicTarihi && bugun <= BitisTarihi;
        }

        public override string ToString()
        {
            return BilgiYaz();
        }
    }
}
