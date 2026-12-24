using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Detay pencerelerinde kaydedilmemiş değişikliği izler; pencere kapanırken bir kez sorar.
    /// Kullanım: alanlar dolduktan sonra <c>izleyici = DegisiklikIzleyici.Baslat(this);</c>, kayıttan sonra <c>izleyici.Temizle();</c>
    /// Alanların o anki değerleri saklanır ve kapanışta karşılaştırılır; değer eski hâline getirildiyse soru çıkmaz.
    /// </summary>
    public class DegisiklikIzleyici
    {
        private readonly Form form;
        private readonly Dictionary<Control, string> temizDegerler = new Dictionary<Control, string>();

        /// <summary>Son temiz durumdan beri bir alan değişti mi?</summary>
        public bool Degisti
        {
            get
            {
                foreach (KeyValuePair<Control, string> k in temizDegerler)
                    if (!k.Key.IsDisposed && !SaltOkunur(k.Key) && Deger(k.Key) != k.Value) return true;
                return false;
            }
        }

        private DegisiklikIzleyici(Form form)
        {
            if (form == null) throw new ArgumentException("Pencere verilmedi.");
            this.form = form;
            Izle(form);
            // Veriye bağlı açılır listeler ilk değerini pencere gösterilirken alır; o ana kadar kullanıcı bir şey değiştiremez
            form.Shown += (s, e) => Temizle();
            form.FormClosing += Kapaniyor;
        }

        public static DegisiklikIzleyici Baslat(Form form) { return new DegisiklikIzleyici(form); }

        /// <summary>Kayıt yapıldıktan ya da alanlar yeniden yüklendikten sonra çağrılır; kapanışta soru çıkmaz.</summary>
        public void Temizle()
        {
            foreach (Control c in new List<Control>(temizDegerler.Keys))
                if (c.IsDisposed) temizDegerler.Remove(c); else temizDegerler[c] = Deger(c);
        }

        private static bool AlanMi(Control c)
        {
            return c is TextBoxBase || c is ComboBox || c is NumericUpDown || c is DateTimePicker || c is CheckBox || c is RadioButton;
        }

        /// <summary>Hesaplanan, kullanıcının yazamadığı alanlar değişiklik sayılmaz.</summary>
        private static bool SaltOkunur(Control c)
        {
            TextBoxBase t = c as TextBoxBase;
            return (t != null && t.ReadOnly) || KutuCercevesi.KilitliMi(c);
        }

        private static string Deger(Control c)
        {
            DateTimePicker d = c as DateTimePicker;
            if (d != null) return d.Checked + "|" + d.Value.ToString("s");
            CheckBox k = c as CheckBox;
            if (k != null) return k.CheckState.ToString();
            RadioButton r = c as RadioButton;
            return r != null ? r.Checked.ToString() : c.Text;
        }

        /// <summary>Alanı ya da kapsayıcının içindekileri izlemeye alır; sonradan eklenen kontroller de izlenir.</summary>
        private void Izle(Control c)
        {
            if (AlanMi(c))
            {
                if (!temizDegerler.ContainsKey(c)) temizDegerler[c] = Deger(c);
                return;   // sayı kutusunun içindeki parçalara inilmez
            }
            if (c is DataGridView) return;
            foreach (Control ic in c.Controls) Izle(ic);
            c.ControlAdded -= KontrolEklendi;
            c.ControlAdded += KontrolEklendi;
        }

        private void KontrolEklendi(object sender, ControlEventArgs e)
        {
            // Yeni kontrolün ilk değeri çoğu kez eklendikten hemen sonra verilir: o işlem bitince saklanır
            if (form.IsHandleCreated && !form.IsDisposed) form.BeginInvoke(new Action(() => { if (!e.Control.IsDisposed) Izle(e.Control); }));
            else Izle(e.Control);
        }

        private void Kapaniyor(object sender, FormClosingEventArgs e)
        {
            if (e.Cancel || form.DialogResult == DialogResult.OK) return;
            if (e.CloseReason == CloseReason.WindowsShutDown || e.CloseReason == CloseReason.TaskManagerClosing
                || e.CloseReason == CloseReason.ApplicationExitCall) return;
            if (!Degisti) return;
            e.Cancel = !Mesaj.Onay(form, "Kaydedilmemiş değişiklikler",
                "Yaptığınız değişiklikler kaydedilmedi. Pencereyi kapatırsanız bu değişiklikler kaybolur.", "Kaydetmeden kapat", tehlikeli: true);
        }
    }
}
