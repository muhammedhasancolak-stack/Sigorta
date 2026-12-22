using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using ClosedXML.Excel;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using SigortaPoliceYonetimi.Models;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>Dışa aktarılacak bir tablo: başlığı ve ekrandaki DataGridView'i.</summary>
    public class AktarilacakTablo
    {
        public string Baslik { get; private set; }
        public DataGridView Tablo { get; private set; }

        public AktarilacakTablo(string baslik, DataGridView tablo)
        {
            if (string.IsNullOrWhiteSpace(baslik)) throw new ArgumentException("Tablo başlığı boş olamaz.");
            if (tablo == null) throw new ArgumentException("Tablo verilmedi.");
            Baslik = baslik;
            Tablo = tablo;
        }
    }

    /// <summary>
    /// Ekrandaki listeleri Excel (.xlsx, ClosedXML) ve PDF (PDFsharp/MigraDoc) olarak kaydeder.
    /// Ekranda ne görünüyorsa o aktarılır: görünen sütunlar, sütun sırası ve gösterilen değerler
    /// (ör. durum "İptal", "Süresi doldu"). Formlara tek satırla "Dışa aktar" butonu ekler.
    /// </summary>
    public static class DisariAktarma
    {
        private static readonly CultureInfo Tr = new CultureInfo("tr-TR");

        /// <summary>
        /// Panele "Dışa aktar" butonu ekler; tıklanınca Excel / PDF seçimi açılır.
        /// Paneldeki sağa yaslı butonlar artık <see cref="SagaYasliDiz"/> ile merkezî olarak dizilir:
        /// "Dışa aktar" en sağda, diğerleri onun solunda; gizli butonlar boşluk bırakmaz.
        /// </summary>
        /// <param name="panel">Butonun ekleneceği alt panel.</param>
        /// <param name="dosyaAdi">Önerilen dosya adı (uzantısız), ör. "Policeler".</param>
        /// <param name="tablolar">Tıklama anında aktarılacak tabloları veren metot.</param>
        public static Button ButonEkle(Control panel, string dosyaAdi, Func<IList<AktarilacakTablo>> tablolar)
        {
            return ButonEkle(panel, () => dosyaAdi, tablolar);
        }

        /// <summary>
        /// Dosya adı duruma göre değişen sayfalar için (ör. raporlarda açık sekme): <paramref name="dosyaAdi"/> kaydederken sorulur.
        /// </summary>
        public static Button ButonEkle(Control panel, Func<string> dosyaAdi, Func<IList<AktarilacakTablo>> tablolar)
        {
            Button sagdaki = panel.Controls.OfType<Button>()
                .Where(b => (b.Anchor & AnchorStyles.Right) != 0)
                .OrderByDescending(b => b.Right).FirstOrDefault();

            var buton = new Button
            {
                Name = "btnDisariAktar",
                Text = "Dışa aktar",
                Size = new Size(124, sagdaki != null ? sagdaki.Height : 28),
                // Komşu butonla aynı çizgide (önceden Top verilmediği için 0'da kalıp ~8 px yukarıda duruyordu)
                Top = sagdaki != null ? sagdaki.Top : Math.Max(0, (panel.ClientSize.Height - 28) / 2),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            var menu = new DisariAktarMenusu(buton, () => SecimOzeti(tablolar()));
            menu.Secildi += satir =>
            {
                if (satir == DisariAktarMenusu.Temizle)
                {
                    foreach (AktarilacakTablo t in tablolar())
                    {
                        SatirSecimi sec = SatirSecimi.Bul(t.Tablo);
                        if (sec != null) sec.Temizle();
                    }
                }
                else Kaydet(buton, dosyaAdi(), tablolar(), satir == DisariAktarMenusu.Excel);
            };
            // Menü hiçbir kontrolün içinde olmadığı için formla birlikte kapanmaz; butonla birlikte elle kapatılır
            buton.Disposed += (s, e) => menu.Dispose();

            panel.Controls.Add(buton);
            Tema.ButonBoya(buton);
            SagaYasliDiz(panel, buton, sagdaki != null ? panel.ClientSize.Width - sagdaki.Right : 12);
            return buton;
        }

        /// <summary>Menüde yazılacak sayılar: aktarılacak işaretli satır ve arama yüzünden ekranda olmayan işaretliler.</summary>
        private static KeyValuePair<int, int> SecimOzeti(IList<AktarilacakTablo> tablolar)
        {
            int gorunen = 0, gizli = 0;
            foreach (AktarilacakTablo t in tablolar)
            {
                SatirSecimi sec = SatirSecimi.Bul(t.Tablo);
                if (sec == null) continue;
                int g = sec.GorunenSeciliSayisi;
                gorunen += g;
                gizli += sec.SeciliSayisi - g;
            }
            return new KeyValuePair<int, int>(gorunen, gizli);
        }

        /// <summary>
        /// Paneldeki sağa yaslı (Anchor = Right) butonları sağdan sola, aralarında 8 px boşlukla dizer.
        /// <paramref name="enSagdaki"/> her zaman en sağda durur; diğerleri tasarımcıdaki sıralarını korur.
        /// <paramref name="enSagdaki"/> komşusuyla aynı Top ve yükseklikte tutulur.
        /// Gizlenen buton yer kaplamaz. Panel her yerleşimde (boyut değişimi, buton gizlenmesi/gösterilmesi,
        /// panelin görünür olması) yeniden dizildiği için konum, gösterimden önce hesaplanan genişliğe takılı kalmaz.
        /// </summary>
        /// <param name="panel">Butonların bulunduğu panel.</param>
        /// <param name="enSagdaki">En sağda duracak buton (ör. "Dışa aktar").</param>
        /// <param name="sagBosluk">Panelin sağ kenarı ile en sağdaki buton arasındaki boşluk (tasarımcıdan alınır).</param>
        public static void SagaYasliDiz(Control panel, Button enSagdaki, int sagBosluk)
        {
            const int bosluk = 8;
            // Tasarımcıdaki ilk konum: sıralama bununla yapılır (dizdikçe değişen Left'e güvenilmez)
            var ilkKonum = new Dictionary<Control, int>();
            bool diziliyor = false;

            Action diz = () =>
            {
                if (diziliyor || panel.IsDisposed) return;
                diziliyor = true;
                try
                {
                    List<Button> butonlar = panel.Controls.OfType<Button>()
                        .Where(b => b != enSagdaki && (b.Anchor & AnchorStyles.Right) != 0).ToList();
                    foreach (Button b in butonlar)
                        if (!ilkKonum.ContainsKey(b)) ilkKonum[b] = b.Left;

                    var sira = new List<Button> { enSagdaki };
                    sira.AddRange(butonlar.OrderByDescending(b => ilkKonum[b]));

                    // En sağdaki, en yakın komşusuyla (gizli olsa da tasarımcı konumu geçerli) aynı Top ve yükseklikte
                    if (sira.Count > 1)
                    {
                        Button komsu = sira[1];
                        if (enSagdaki.Top != komsu.Top || enSagdaki.Height != komsu.Height)
                            enSagdaki.SetBounds(enSagdaki.Left, komsu.Top, enSagdaki.Width, komsu.Height);
                    }

                    int sag = panel.ClientSize.Width - sagBosluk;
                    foreach (Button b in sira)
                    {
                        if (!GorunurOlacak(b)) continue;
                        if (b.Left != sag - b.Width) b.Left = sag - b.Width;
                        sag -= b.Width + bosluk;
                    }
                }
                finally { diziliyor = false; }
            };

            panel.Layout += (s, e) => diz();
            panel.VisibleChanged += (s, e) => diz();
            foreach (Button b in panel.Controls.OfType<Button>())
                b.VisibleChanged += (s, e) => panel.PerformLayout();
            diz();
        }

        private static readonly System.Reflection.MethodInfo DurumOku = typeof(Control).GetMethod("GetState",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance, null, new[] { typeof(int) }, null);

        /// <summary>
        /// Kontrolün kendi Visible ayarı. Form gösterilmeden önce <see cref="Control.Visible"/> üst kontrol görünmediği
        /// için her çocukta false döner; bu yüzden kontrolün kendi bayrağı (STATE_VISIBLE = 0x2) yansıma ile okunur.
        /// </summary>
        private static bool GorunurOlacak(Control c)
        {
            if (DurumOku == null) return c.Visible;
            return (bool)DurumOku.Invoke(c, new object[] { 0x2 });
        }

        /// <summary>Kayıt yeri sorar, dosyayı üretir ve açmayı önerir. Hataları kullanıcıya Türkçe gösterir.</summary>
        public static void Kaydet(string dosyaAdi, IList<AktarilacakTablo> tablolar, bool excel)
        {
            Kaydet(null, dosyaAdi, tablolar, excel);
        }

        private static void Kaydet(Control sahip, string dosyaAdi, IList<AktarilacakTablo> tablolar, bool excel)
        {
            if (tablolar == null || tablolar.Count == 0 || tablolar.All(t => SatirSecimi.SatirSayisi(t.Tablo) == 0))
            {
                Mesaj.Bilgi(sahip, "Listede aktarılacak kayıt yok.");
                return;
            }

            DosyaKaydet(sahip, excel ? "Excel dosyası (*.xlsx)|*.xlsx" : "PDF dosyası (*.pdf)|*.pdf",
                dosyaAdi + "_" + DateTime.Now.ToString("yyyy-MM-dd"),
                yol => { if (excel) ExcelYaz(yol, tablolar); else PdfYaz(yol, tablolar); });
        }

        /// <summary>
        /// Ortak kaydetme akışı: kayıt yerini sorar, dosyayı <paramref name="yaz"/> ile üretir,
        /// hataları Türkçe gösterir ve dosyayı açmayı önerir. Tek belge PDF'leri de bunu kullanır.
        /// </summary>
        public static void DosyaKaydet(string filtre, string onerilenAd, Action<string> yaz)
        {
            DosyaKaydet(null, filtre, onerilenAd, yaz);
        }

        private static void DosyaKaydet(Control sahip, string filtre, string onerilenAd, Action<string> yaz)
        {
            using (var dialog = new SaveFileDialog())
            {
                dialog.Filter = filtre;
                dialog.FileName = onerilenAd;
                if (dialog.ShowDialog() != DialogResult.OK) return;

                try
                {
                    Cursor.Current = Cursors.WaitCursor;
                    yaz(dialog.FileName);
                }
                catch (IOException)
                {
                    Mesaj.Uyari(sahip, "Dosya kaydedilemedi", "Dosya başka bir programda açık olabilir. Kapatıp yeniden deneyin.");
                    return;
                }
                catch (UnauthorizedAccessException)
                {
                    Mesaj.Uyari(sahip, "Dosya kaydedilemedi", "Bu klasöre kaydetme izniniz yok. Başka bir klasör seçin (ör. Belgeler).");
                    return;
                }
                catch (Exception ex)
                {
                    Mesaj.Hata(sahip, "Dosya oluşturulamadı", ex.Message);
                    return;
                }
                finally
                {
                    Cursor.Current = Cursors.Default;
                }

                string yol = dialog.FileName;
                Mesaj.Bilgi(sahip, "Kaydedildi: " + Path.GetFileName(yol), "Aç", () => DosyaAc(yol));
            }
        }

        /// <summary>Kaydedilen dosyayı kendi programında açar; açılamazsa ne yapılacağını söyler.</summary>
        private static void DosyaAc(string yol)
        {
            if (!File.Exists(yol))
            {
                Mesaj.Uyari(null, "Dosya bulunamadı", "Dosya taşınmış ya da silinmiş olabilir:\n" + yol);
                return;
            }
            try { using (Process.Start(yol)) { } }
            catch (System.ComponentModel.Win32Exception)
            {
                Mesaj.Uyari(null, "Dosya açılamadı", "Bu bilgisayarda " + Path.GetExtension(yol)
                    + " dosyalarını açacak bir program bulunamadı ya da program açılmadı. Dosya kaydedildi:\n" + yol);
            }
        }

        // ---------------- Ortak: ekrandaki tabloyu okuma ----------------

        /// <summary>Görünen sütunlar, ekrandaki sıralarıyla (DisplayIndex).</summary>
        private static List<DataGridViewColumn> Sutunlar(DataGridView tablo)
        {
            return tablo.Columns.Cast<DataGridViewColumn>()
                .Where(c => c.Visible && c.Name != SatirSecimi.SutunAdi).OrderBy(c => c.DisplayIndex).ToList();
        }

        /// <summary>Hücrenin ekranda görünen metni (CellFormatting sonrası değer).</summary>
        private static string GorunenMetin(DataGridViewCell hucre)
        {
            object v = hucre.FormattedValue;
            string metin = v == null ? "" : Convert.ToString(v, Tr);
            return TcSutunu(hucre.OwningColumn) ? Musteri.TcMaskele(metin) : metin;   // zaten maskeliyse sonuç değişmez
        }

        /// <summary>TC kimlik numarası sütunu mu? ("TC Kimlik No", "TcKimlikNo"…) Çıktıda her zaman maskelenir.</summary>
        private static bool TcSutunu(DataGridViewColumn c)
        {
            foreach (string ad in new[] { c.Name, c.HeaderText, c.DataPropertyName })
            {
                string sade = (ad ?? "").Replace(" ", "").ToUpperInvariant().Replace("İ", "I");
                if (sade.StartsWith("TCKIMLIK") || sade == "TC" || sade == "TCNO") return true;
            }
            return false;
        }

        private static bool SayiMi(object v)
        {
            return v is decimal || v is double || v is float || v is int || v is long || v is short || v is byte;
        }

        // ---------------- Excel ----------------

        /// <summary>Her tablo için bir sayfa: başlık, tarih, koyu başlık satırı, filtre ve sabit başlık.</summary>
        public static void ExcelYaz(string yol, IList<AktarilacakTablo> tablolar)
        {
            using (var kitap = new XLWorkbook())
            {
                var kullanilanAdlar = new HashSet<string>();
                foreach (AktarilacakTablo t in tablolar)
                {
                    // Boş tablo için sayfa açılmaz (hepsi boşsa en azından başlıklar yazılır)
                    if (SatirSecimi.SatirSayisi(t.Tablo) == 0 && tablolar.Any(x => SatirSecimi.SatirSayisi(x.Tablo) > 0)) continue;
                    IXLWorksheet sayfa = kitap.Worksheets.Add(SayfaAdi(t.Baslik, kullanilanAdlar));
                    List<DataGridViewColumn> sutunlar = Sutunlar(t.Tablo);

                    sayfa.Cell(1, 1).Value = "Sigorta360 – " + t.Baslik;
                    sayfa.Cell(1, 1).Style.Font.Bold = true;
                    sayfa.Cell(1, 1).Style.Font.FontSize = 14;
                    sayfa.Cell(2, 1).Value = "Oluşturulma: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm", Tr);
                    sayfa.Cell(2, 1).Style.Font.FontColor = XLColor.FromHtml("#4B5B55");

                    const int baslikSatiri = 4;
                    for (int i = 0; i < sutunlar.Count; i++)
                        sayfa.Cell(baslikSatiri, i + 1).Value = sutunlar[i].HeaderText;

                    int r = baslikSatiri + 1;
                    foreach (DataGridViewRow satir in SatirSecimi.AktarilacakSatirlar(t.Tablo))
                    {
                        if (satir.IsNewRow) continue;
                        for (int i = 0; i < sutunlar.Count; i++)
                            HucreYaz(sayfa.Cell(r, i + 1), satir.Cells[sutunlar[i].Index], sutunlar[i]);
                        r++;
                    }

                    if (sutunlar.Count > 0)
                    {
                        IXLRange baslik = sayfa.Range(baslikSatiri, 1, baslikSatiri, sutunlar.Count);
                        baslik.Style.Font.Bold = true;
                        baslik.Style.Font.FontColor = XLColor.White;
                        baslik.Style.Fill.BackgroundColor = XLColor.FromHtml("#0B4F3C");
                        sayfa.Range(baslikSatiri, 1, Math.Max(r - 1, baslikSatiri), sutunlar.Count).SetAutoFilter();
                        sayfa.SheetView.FreezeRows(baslikSatiri);
                        sayfa.Columns(1, sutunlar.Count).AdjustToContents(baslikSatiri, r);
                    }
                }
                kitap.SaveAs(yol);
            }
        }

        /// <summary>
        /// Sayı ve tarihler Excel'de hesaplanabilsin diye gerçek değer olarak yazılır; ekranda farklı bir
        /// metin gösteriliyorsa (ör. "Süresi doldu (3 gün önce)") o metin yazılır.
        /// </summary>
        private static void HucreYaz(IXLCell hucre, DataGridViewCell kaynak, DataGridViewColumn sutun)
        {
            object deger = kaynak.Value;
            string metin = GorunenMetin(kaynak);
            decimal sayi;
            DateTime tarih;

            if (deger == null || deger == DBNull.Value) { hucre.Value = metin; return; }

            if (SayiMi(deger) && decimal.TryParse(metin, NumberStyles.Any, Tr, out sayi))
            {
                hucre.Value = Convert.ToDouble(deger, Tr);
                hucre.Style.NumberFormat.Format = ExcelSayiBicimi(sutun.DefaultCellStyle.Format);
            }
            else if (deger is DateTime && DateTime.TryParse(metin, Tr, DateTimeStyles.None, out tarih))
            {
                hucre.Value = (DateTime)deger;
                hucre.Style.NumberFormat.Format = ((DateTime)deger).TimeOfDay == TimeSpan.Zero ? "dd.mm.yyyy" : "dd.mm.yyyy hh:mm";
            }
            else
            {
                hucre.Value = metin;
            }
        }

        /// <summary>.NET biçimini ("N2", "N0", "N1") Excel biçimine çevirir.</summary>
        private static string ExcelSayiBicimi(string netBicimi)
        {
            switch (netBicimi)
            {
                case "N0": return "#,##0";
                case "N1": return "#,##0.0";
                case "N2": return "#,##0.00";
                default: return "General";
            }
        }

        /// <summary>Excel sayfa adı: en çok 31 karakter, yasak karakterler yok, tekrar etmez.</summary>
        private static string SayfaAdi(string baslik, HashSet<string> kullanilan)
        {
            string ad = new string(baslik.Where(c => "[]:*?/\\".IndexOf(c) < 0).ToArray()).Trim();
            if (ad.Length > 28) ad = ad.Substring(0, 28);
            string sonuc = ad;
            for (int i = 2; kullanilan.Contains(sonuc.ToLower(Tr)); i++) sonuc = ad + " " + i;
            kullanilan.Add(sonuc.ToLower(Tr));
            return sonuc;
        }

        // ---------------- PDF ----------------

        /// <summary>Yatay A4 PDF: üst bilgi, her tablo için başlık ve tablo, altta sayfa numarası.</summary>
        public static void PdfYaz(string yol, IList<AktarilacakTablo> tablolar)
        {
            var belge = new Document();
            belge.Info.Title = "Sigorta360 – " + tablolar[0].Baslik;
            belge.Info.Author = "Sigorta360";

            Style normal = belge.Styles[StyleNames.Normal];
            normal.Font.Name = "Segoe UI";
            normal.Font.Size = 8;

            Section bolum = belge.AddSection();
            bolum.PageSetup = belge.DefaultPageSetup.Clone();
            // Yatay A4: genişlik ve yükseklik doğrudan verilir (yalnızca Orientation ayarı sayfayı çevirmedi)
            bolum.PageSetup.PageWidth = Unit.FromCentimeter(29.7);
            bolum.PageSetup.PageHeight = Unit.FromCentimeter(21);
            bolum.PageSetup.LeftMargin = bolum.PageSetup.RightMargin = Unit.FromCentimeter(1.5);
            bolum.PageSetup.TopMargin = Unit.FromCentimeter(2.5);
            bolum.PageSetup.BottomMargin = Unit.FromCentimeter(1.8);

            BelgePdf.UstBilgi(bolum);

            Paragraph alt = bolum.Footers.Primary.AddParagraph();
            alt.Format.Alignment = ParagraphAlignment.Center;
            alt.Format.Font.Color = BelgePdf.Gri;
            alt.AddText("Sayfa ");
            alt.AddPageField();
            alt.AddText(" / ");
            alt.AddNumPagesField();

            // Yatay A4 (29,7 cm) eksi kenar boşlukları
            double kullanilabilir = 29.7 - 3.0;

            bool ilk = true;
            foreach (AktarilacakTablo t in tablolar)
            {
                if (SatirSecimi.SatirSayisi(t.Tablo) == 0) continue;
                Paragraph baslik = bolum.AddParagraph(t.Baslik);
                baslik.Format.Font.Size = 14;
                baslik.Format.Font.Bold = true;
                baslik.Format.Font.Color = BelgePdf.KoyuYesil;
                baslik.Format.SpaceBefore = ilk ? 0 : Unit.FromCentimeter(0.6);
                baslik.Format.SpaceAfter = Unit.FromCentimeter(0.3);
                ilk = false;

                PdfTablosu(bolum, t.Tablo, kullanilabilir);
            }

            var cizici = new PdfDocumentRenderer { Document = belge };
            cizici.RenderDocument();
            using (var pdf = cizici.PdfDocument) pdf.Save(yol);
        }

        private static void PdfTablosu(Section bolum, DataGridView kaynak, double genislikCm)
        {
            List<DataGridViewColumn> sutunlar = Sutunlar(kaynak);
            if (sutunlar.Count == 0) return;

            Table tablo = bolum.AddTable();
            tablo.Borders.Color = BelgePdf.Cizgi;
            tablo.Borders.Width = 0.5;
            tablo.TopPadding = tablo.BottomPadding = Unit.FromPoint(3);
            tablo.LeftPadding = tablo.RightPadding = Unit.FromPoint(4);

            // Sütun genişlikleri içerikteki en uzun yazıya göre (uzun metin sütunu en çok 7 cm),
            // sonra sayfa genişliğine oranlanır.
            double[] istenen = sutunlar.Select(c => IcerikGenisligiCm(kaynak, c)).ToArray();
            double toplam = istenen.Sum();
            for (int i = 0; i < sutunlar.Count; i++)
            {
                DataGridViewColumn c = sutunlar[i];
                Column sutun = tablo.AddColumn(Unit.FromCentimeter(genislikCm * istenen[i] / toplam));
                bool sayisal = SayiMi(c.ValueType == null ? null : TipOrnegi(c.ValueType));
                sutun.Format.Alignment = sayisal ? ParagraphAlignment.Right : ParagraphAlignment.Left;
            }

            Row baslik = tablo.AddRow();
            baslik.HeadingFormat = true; // her sayfada tekrar eder
            baslik.Shading.Color = BelgePdf.KoyuYesil;
            baslik.Format.Font.Color = Colors.White;
            baslik.Format.Font.Bold = true;
            for (int i = 0; i < sutunlar.Count; i++) baslik.Cells[i].AddParagraph(sutunlar[i].HeaderText);

            int n = 0;
            foreach (DataGridViewRow satir in SatirSecimi.AktarilacakSatirlar(kaynak))
            {
                if (satir.IsNewRow) continue;
                Row r = tablo.AddRow();
                if (n++ % 2 == 1) r.Shading.Color = BelgePdf.AcikZemin;
                for (int i = 0; i < sutunlar.Count; i++)
                    r.Cells[i].AddParagraph(GorunenMetin(satir.Cells[sutunlar[i].Index]));
            }

            Paragraph sayi = bolum.AddParagraph(n + " kayıt");
            sayi.Format.SpaceBefore = Unit.FromPoint(4);
            sayi.Format.Font.Color = BelgePdf.Gri;
        }

        /// <summary>Sütundaki en uzun yazının (başlık dahil) PDF yazı tipindeki genişliği, cm.</summary>
        private static double IcerikGenisligiCm(DataGridView kaynak, DataGridViewColumn sutun)
        {
            using (var yazi = new System.Drawing.Font("Segoe UI", 8F))
            using (var kalin = new System.Drawing.Font("Segoe UI", 8F, FontStyle.Bold))
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                double enUzun = g.MeasureString(sutun.HeaderText, kalin).Width;
                foreach (DataGridViewRow satir in SatirSecimi.AktarilacakSatirlar(kaynak))
                {
                    if (satir.IsNewRow) continue;
                    enUzun = Math.Max(enUzun, g.MeasureString(GorunenMetin(satir.Cells[sutun.Index]), yazi).Width);
                }
                double cm = enUzun / g.DpiX * 2.54 + 0.45;   // + hücre iç boşluğu
                return Math.Min(Math.Max(cm, 1.0), 7.0);
            }
        }

        /// <summary>Sütun tipinin sayısal olup olmadığını anlamak için o tipten örnek değer.</summary>
        private static object TipOrnegi(Type tip)
        {
            Type t = Nullable.GetUnderlyingType(tip) ?? tip;
            return t.IsValueType ? Activator.CreateInstance(t) : null;
        }
    }

    /// <summary>
    /// "Dışa aktar" düğmesinin menüsü: hesap menüsüyle aynı görünümde beyaz panel. Düğmenin üstünde, sağ kenarına hizalı
    /// açılır (altta yer kalmadığı için). Fareyle ya da ↑/↓ + Enter ile seçilir, Esc ile kapanır.
    /// </summary>
    internal sealed class DisariAktarMenusu : IDisposable
    {
        public const int Excel = 0, Pdf = 1, Temizle = 2;

        /// <summary>Seçilen satır: <see cref="Excel"/>, <see cref="Pdf"/> ya da <see cref="Temizle"/>.</summary>
        public event Action<int> Secildi;

        private readonly Button buton;
        private readonly ToolStripDropDown acilir;
        private readonly MenuPaneli panel;
        private readonly Func<KeyValuePair<int, int>> ozet;
        private bool acik, butonKapatti;

        /// <param name="ozet">Menü açılırken okunur: (aktarılacak işaretli sayısı, ekranda olmayan işaretli sayısı).</param>
        public DisariAktarMenusu(Button buton, Func<KeyValuePair<int, int>> ozet)
        {
            this.buton = buton;
            this.ozet = ozet;
            panel = new MenuPaneli();
            panel.Secildi += satir =>
            {
                acilir.Close(ToolStripDropDownCloseReason.ItemClicked);
                if (Secildi != null) Secildi(satir);
            };
            var kap = new ToolStripControlHost(panel) { AutoSize = false, Margin = Padding.Empty, Padding = Padding.Empty };
            acilir = new ToolStripDropDown
            {
                AutoClose = true, DropShadowEnabled = false, Padding = Padding.Empty, Margin = Padding.Empty,
                Renderer = new SadeCizici()
            };
            acilir.Items.Add(kap);
            acilir.Opened += (s, e) => { acik = true; panel.Focus(); };
            acilir.Closing += (s, e) =>
            {
                // Menü açıkken düğmeye basılınca menü kapanır; ardından gelen tıklama onu yeniden açmasın
                if (e.CloseReason == ToolStripDropDownCloseReason.AppClicked)
                    butonKapatti = buton.ClientRectangle.Contains(buton.PointToClient(Cursor.Position));
            };
            acilir.Closed += (s, e) => acik = false;
            buton.Click += (s, e) => { if (butonKapatti) butonKapatti = false; else if (!acik) Ac(); };
            buton.MouseLeave += (s, e) => butonKapatti = false;
            buton.AccessibleRole = AccessibleRole.ButtonMenu;
        }

        private void Ac()
        {
            KeyValuePair<int, int> n = ozet();
            panel.Hazirla(n.Key, n.Value);
            ((ToolStripControlHost)acilir.Items[0]).Size = panel.Size;
            int y = -(panel.Height + 6);
            if (buton.PointToScreen(new Point(0, y)).Y < Screen.FromControl(buton).WorkingArea.Top) y = buton.Height + 6;
            acilir.Show(buton, new Point(buton.Width - panel.Width, y));
        }

        public void Dispose() { acilir.Dispose(); }   // içindeki paneli de kapatır

        private class SadeCizici : ToolStripRenderer
        {
            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                using (var b = new SolidBrush(Tema.Yuzey)) e.Graphics.FillRectangle(b, e.AffectedBounds);
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) { /* çerçeveyi panel çizer */ }
        }

        /// <summary>Menünün içi: isteğe bağlı bilgi yazısı, Excel ve PDF satırları, işaret varsa "Seçimi temizle".</summary>
        internal class MenuPaneli : Control
        {
            public event Action<int> Secildi;

            private const int Gen = 270, Dolgu = 6, SatirY = 42, AyiriciY = 9, KutuBoyu = 28, IkonBoyu = 16;
            private static readonly string[] Yazilar = { "Excel olarak kaydet (.xlsx)", "PDF olarak kaydet (.pdf)", "Seçimi temizle" };
            private static readonly char[] Ikonlar = { Tema.Ikon.Liste, Tema.Ikon.Belge, Tema.Ikon.Vazgec };

            private string baslik = "", not = "";
            private int baslikBoyu, notBoyu, satirSayisi = 2, uzerindeki = -1;

            public MenuPaneli()
            {
                Cursor = Cursors.Hand;
                TabStop = true;
                Font = Tema.Yazi;
                AccessibleRole = AccessibleRole.MenuPopup;
                AccessibleName = "Dışa aktar";
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            }

            /// <summary>Yazıları ve boyu açılıştaki işaret sayısına göre hazırlar.</summary>
            public void Hazirla(int gorunen, int gizli)
            {
                uzerindeki = -1;
                baslik = gorunen > 0 ? "Seçilenler (" + gorunen + ")" : "";
                not = gizli == 0 ? "" : gizli + " işaretli kayıt bu aramada görünmüyor, dosyaya eklenmez."
                    + (gorunen == 0 ? " Listedeki tüm kayıtlar kaydedilir." : "");
                satirSayisi = gorunen + gizli > 0 ? 3 : 2;
                baslikBoyu = baslik.Length == 0 ? 0 : 28;
                notBoyu = not.Length == 0 ? 0 : TextRenderer.MeasureText(not, Font, new Size(Gen - 32, 0), NotBicimi).Height + 10;
                Size = new Size(Gen, 2 * Dolgu + baslikBoyu + notBoyu + satirSayisi * SatirY + (satirSayisi == 3 ? AyiriciY : 0));
                Invalidate();
            }

            private const TextFormatFlags NotBicimi = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;

            private Rectangle SatirAlani(int i)
            {
                return new Rectangle(Dolgu, Dolgu + baslikBoyu + notBoyu + i * SatirY + (i == Temizle ? AyiriciY : 0), Width - 2 * Dolgu, SatirY);
            }

            private int Bolge(Point p)
            {
                for (int i = 0; i < satirSayisi; i++) if (SatirAlani(i).Contains(p)) return i;
                return -1;
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                int b = Bolge(e.Location);
                if (b != uzerindeki) { uzerindeki = b; Invalidate(); }
                base.OnMouseMove(e);
            }

            protected override void OnMouseLeave(EventArgs e) { uzerindeki = -1; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                int b = Bolge(e.Location);
                if (e.Button == MouseButtons.Left && b >= 0 && Secildi != null) Secildi(b);
            }

            protected override bool IsInputKey(Keys tus)
            {
                return tus == Keys.Up || tus == Keys.Down || tus == Keys.Enter || base.IsInputKey(tus);
            }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up)
                {
                    int adim = e.KeyCode == Keys.Down ? 1 : -1;
                    uzerindeki = uzerindeki < 0 ? (adim > 0 ? 0 : satirSayisi - 1) : (uzerindeki + adim + satirSayisi) % satirSayisi;
                    Invalidate();
                    e.Handled = true;
                }
                else if ((e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) && uzerindeki >= 0)
                {
                    e.Handled = true;
                    if (Secildi != null) Secildi(uzerindeki);
                }
                base.OnKeyDown(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Tema.Yuzey);
                GraphicsState durum = g.Save();
                try
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (GraphicsPath yol = Tema.YuvarlakYol(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 10f))
                    using (var p = new Pen(Tema.KutuKenari)) g.DrawPath(p, yol);
                    for (int i = 0; i < satirSayisi; i++)
                    {
                        Rectangle r = SatirAlani(i);
                        if (uzerindeki == i)
                            using (GraphicsPath yol = Tema.YuvarlakYol(r, 8f))
                            using (var b = new SolidBrush(Tema.HesapMenuUzerinde)) g.FillPath(b, yol);
                        using (GraphicsPath yol = Tema.YuvarlakYol(KutuAlani(r), 7f))
                        using (var b = new SolidBrush(i == Temizle ? Tema.SatirZemini : Tema.HesapMenuIkonZemini)) g.FillPath(b, yol);
                    }
                }
                finally { g.Restore(durum); }

                if (baslik.Length > 0)
                    TextRenderer.DrawText(g, baslik, Tema.KalinYazi, new Rectangle(16, Dolgu, Width - 32, baslikBoyu), Tema.KoyuAna,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
                if (not.Length > 0)
                    TextRenderer.DrawText(g, not, Font, new Rectangle(16, Dolgu + baslikBoyu + 4, Width - 32, notBoyu - 4), Tema.IkincilMetin, NotBicimi);
                if (satirSayisi == 3)
                {
                    int y = SatirAlani(Temizle).Top - AyiriciY / 2 - 1;
                    using (var p = new Pen(Tema.HesapMenuAyirici)) g.DrawLine(p, 16, y, Width - 17, y);
                }
                for (int i = 0; i < satirSayisi; i++)
                {
                    Rectangle r = SatirAlani(i), kutu = KutuAlani(r);
                    using (Bitmap ik = Tema.IkonResmi(Ikonlar[i], i == Temizle ? Tema.IkincilMetin : Tema.HesapMenuIkon, IkonBoyu))
                        g.DrawImage(ik, kutu.X + (KutuBoyu - IkonBoyu) / 2, kutu.Y + (KutuBoyu - IkonBoyu) / 2);
                    TextRenderer.DrawText(g, Yazilar[i], Font, new Rectangle(kutu.Right + 10, r.Y, r.Right - kutu.Right - 14, r.Height), Tema.Metin,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }

            private static Rectangle KutuAlani(Rectangle satir)
            {
                return new Rectangle(satir.X + 10, satir.Y + (SatirY - KutuBoyu) / 2, KutuBoyu, KutuBoyu);
            }
        }
    }
}
