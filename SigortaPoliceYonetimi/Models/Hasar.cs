using System;

namespace SigortaPoliceYonetimi.Models
{
    /// <summary>
    /// Bir poliçeye bağlı hasar bildirimi. Tutarlar Prim değer sınıfıyla tutulur;
    /// teminat kontrolü Prim'in karşılaştırma operatörleriyle yapılır.
    /// Akış: Beklemede → (hasar uzmanı) Onaylandi / Reddedildi.
    /// </summary>
    public class Hasar
    {
        public const string Beklemede = "Beklemede";
        public const string Onaylandi = "Onaylandi";
        public const string Reddedildi = "Reddedildi";

        public int HasarId { get; set; }
        public Police Police { get; private set; }
        public DateTime HasarTarihi { get; private set; }
        public string Aciklama { get; private set; }
        public Prim TalepTutari { get; private set; }
        public Prim OnaylananTutar { get; private set; }
        public string Durum { get; private set; }
        public string KararNotu { get; private set; }

        /// <summary>Yeni hasar bildirimi. Poliçe geçerli olmalı, tarih poliçe süresi içinde olmalı.</summary>
        public Hasar(Police police, DateTime hasarTarihi, Prim talepTutari, string aciklama)
        {
            if (police == null)
                throw new ArgumentException("Hasar için bir poliçe seçilmelidir.", nameof(police));
            if (!police.GecerliMi())
                throw new ArgumentException("Süresi dolmuş veya iptal edilmiş poliçeye hasar kaydı açılamaz.", nameof(police));
            if (hasarTarihi.Date > DateTime.Today)
                throw new ArgumentException("Hasar tarihi bugünden ileri olamaz.", nameof(hasarTarihi));
            if (hasarTarihi.Date < police.BaslangicTarihi || hasarTarihi.Date > police.BitisTarihi)
                throw new ArgumentException("Hasar tarihi poliçe süresi içinde olmalıdır ("
                    + police.BaslangicTarihi.ToString("dd.MM.yyyy") + " - " + police.BitisTarihi.ToString("dd.MM.yyyy") + ").",
                    nameof(hasarTarihi));
            if (talepTutari == null || talepTutari == Prim.Sifir)
                throw new ArgumentException("Talep tutarı sıfırdan büyük olmalıdır.", nameof(talepTutari));
            if (string.IsNullOrWhiteSpace(aciklama) || aciklama.Trim().Length < 10)
                throw new ArgumentException("Hasar açıklaması en az 10 karakter olmalıdır.", nameof(aciklama));

            Police = police;
            HasarTarihi = hasarTarihi.Date;
            TalepTutari = talepTutari;
            Aciklama = aciklama.Trim();
            Durum = Beklemede;
        }

        /// <summary>Bugün olan hasar için kısa kurucu (aşırı yüklenmiş).</summary>
        public Hasar(Police police, Prim talepTutari, string aciklama)
            : this(police, DateTime.Today, talepTutari, aciklama)
        {
        }

        /// <summary>Veritabanından okunan kayıt için (poliçe bugün geçersiz olsa bile yüklenebilmeli).</summary>
        private Hasar()
        {
        }

        internal static Hasar Yukle(int hasarId, Police police, DateTime hasarTarihi, string aciklama,
                                    Prim talep, Prim onaylanan, string durum, string kararNotu)
        {
            return new Hasar
            {
                HasarId = hasarId,
                Police = police,
                HasarTarihi = hasarTarihi,
                Aciklama = aciklama,
                TalepTutari = talep,
                OnaylananTutar = onaylanan,
                Durum = durum,
                KararNotu = kararNotu
            };
        }

        /// <summary>Talep edilen tutar poliçe teminatını aşıyor mu? (Prim &gt; operatörü)</summary>
        public bool TeminatiAsiyor
        {
            get { return TalepTutari > Police.Teminat; }
        }

        /// <summary>Poliçe türünün kuralına göre karşılanır mı? (çok şekilli HasarKarsilanirMi)</summary>
        public bool KarsilanirMi
        {
            get { return Police.HasarKarsilanirMi(TalepTutari); }
        }

        /// <summary>
        /// Hasar poliçe kuralına göre karşılanmıyorsa nedeni (ör. "Muafiyet sınırının (29.491,20 TL) altında"); karşılanıyorsa null.
        /// Hasar tarihine göre bakılır, bugüne göre değil.
        /// </summary>
        public string KapsamDisiNedeni { get { return null; } }

        /// <summary>Hasar uzmanının onayı. Onaylanan tutar talebi ve teminatı aşamaz.</summary>
        public void Onayla(Prim tutar, string not)
        {
            DurumKontrol();
            if (tutar == null || tutar == Prim.Sifir)
                throw new ArgumentException("Onaylanan tutar sıfırdan büyük olmalıdır.", nameof(tutar));
            if (tutar > TalepTutari)
                throw new ArgumentException("Onaylanan tutar talep edilen tutarı (" + TalepTutari + ") aşamaz.", nameof(tutar));
            if (tutar > Police.Teminat)
                throw new ArgumentException("Onaylanan tutar poliçe teminatını (" + Police.Teminat + ") aşamaz.", nameof(tutar));

            OnaylananTutar = tutar;
            KararNotu = string.IsNullOrWhiteSpace(not) ? null : not.Trim();
            Durum = Onaylandi;
        }

        /// <summary>Hasar uzmanının reddi. Red nedeni zorunludur.</summary>
        public void Reddet(string neden)
        {
            DurumKontrol();
            if (string.IsNullOrWhiteSpace(neden))
                throw new ArgumentException("Red nedeni yazılmalıdır.", nameof(neden));

            OnaylananTutar = Prim.Sifir;
            KararNotu = neden.Trim();
            Durum = Reddedildi;
        }

        private void DurumKontrol()
        {
            if (Durum != Beklemede)
                throw new InvalidOperationException("Bu hasar için zaten karar verilmiş (" + DurumAdi(Durum) + ").");
        }

        /// <summary>Veritabanı değerinin ekranda görünen adı.</summary>
        public static string DurumAdi(string durum)
        {
            switch (durum)
            {
                case Onaylandi: return "Onaylandı";
                case Reddedildi: return "Reddedildi";
                default: return "Beklemede";
            }
        }
    }
}
