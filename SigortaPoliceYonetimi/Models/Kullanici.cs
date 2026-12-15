using System;

namespace SigortaPoliceYonetimi.Models
{
    /// <summary>Uygulama kullanıcısının rolü. Veritabanındaki Rol sütunuyla aynı adlar.</summary>
    public enum KullaniciRolu
    {
        Acente,
        HasarUzmani,
        Yonetici
    }

    /// <summary>Sisteme giriş yapan kullanıcı (acente, hasar uzmanı veya yönetici).</summary>
    public class Kullanici
    {
        public int KullaniciId { get; private set; }
        public string KullaniciAdi { get; private set; }
        public string AdSoyad { get; private set; }
        public KullaniciRolu Rol { get; private set; }

        public Kullanici(int kullaniciId, string kullaniciAdi, string adSoyad, string rol)
        {
            if (kullaniciId <= 0)
                throw new ArgumentException("Geçersiz kullanıcı numarası.", nameof(kullaniciId));
            if (string.IsNullOrWhiteSpace(kullaniciAdi))
                throw new ArgumentException("Kullanıcı adı boş olamaz.", nameof(kullaniciAdi));

            KullaniciRolu r;
            if (!Enum.TryParse(rol, out r))
                throw new ArgumentException("Bilinmeyen rol: " + rol, nameof(rol));

            KullaniciId = kullaniciId;
            KullaniciAdi = kullaniciAdi;
            AdSoyad = adSoyad;
            Rol = r;
        }

        /// <summary>Kullanıcının rolü verilen rollerden biri mi? Yönetici her şeye yetkilidir.</summary>
        public bool Yetkili(params KullaniciRolu[] roller)
        {
            if (Rol == KullaniciRolu.Yonetici) return true;
            return Array.IndexOf(roller, Rol) >= 0;
        }

        /// <summary>Rolün ekranda görünen adı.</summary>
        public string RolAdi
        {
            get
            {
                switch (Rol)
                {
                    case KullaniciRolu.HasarUzmani: return "Hasar Uzmanı";
                    case KullaniciRolu.Yonetici: return "Yönetici";
                    default: return "Acente";
                }
            }
        }

        public override string ToString()
        {
            return AdSoyad + " (" + RolAdi + ")";
        }
    }

    /// <summary>Açık oturumu (giriş yapan kullanıcıyı) uygulama boyunca tutar.</summary>
    public static class Oturum
    {
        public static Kullanici Aktif { get; private set; }

        /// <summary>Giriş yapılmamışsa null (loglarda kullanıcı boş kalır).</summary>
        public static int? KullaniciId
        {
            get { return Aktif == null ? (int?)null : Aktif.KullaniciId; }
        }

        public static void Ac(Kullanici kullanici)
        {
            if (kullanici == null) throw new ArgumentNullException(nameof(kullanici));
            Aktif = kullanici;
        }

        public static void Kapat()
        {
            Aktif = null;
        }

        /// <summary>Oturumdaki kullanıcı verilen rollerden birine sahip mi?</summary>
        public static bool Yetkili(params KullaniciRolu[] roller)
        {
            return Aktif != null && Aktif.Yetkili(roller);
        }
    }
}
