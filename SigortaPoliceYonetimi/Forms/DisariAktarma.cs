using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using ClosedXML.Excel;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using Renk = MigraDoc.DocumentObjectModel.Color;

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

            var menu = new ContextMenuStrip();
            System.Drawing.Font kalin;
            using (System.Drawing.Font menuYazisi = SystemFonts.MenuFont)   // her okunuşta yeni nesne döner
                kalin = new System.Drawing.Font(menuYazisi, FontStyle.Bold);
            var seciliBaslik = new ToolStripLabel { Font = kalin, ForeColor = Tema.Metin };
            var temizle = new ToolStripMenuItem("Seçimi temizle", null, (s, e) =>
            {
                foreach (AktarilacakTablo t in tablolar())
                {
                    SatirSecimi sec = SatirSecimi.Bul(t.Tablo);
                    if (sec != null) sec.Temizle();
                }
            });
            var ayirici = new ToolStripSeparator();
            menu.Items.Add(seciliBaslik);
            menu.Items.Add("Excel olarak kaydet (.xlsx)", null, (s, e) => Kaydet(dosyaAdi, tablolar(), true));
            menu.Items.Add("PDF olarak kaydet (.pdf)", null, (s, e) => Kaydet(dosyaAdi, tablolar(), false));
            menu.Items.Add(ayirici);
            menu.Items.Add(temizle);
            // Satır seçimi varsa menünün başında "Seçilenler (n)" yazar; yalnızca işaretli satırlar aktarılır
            menu.Opening += (s, e) =>
            {
                int n = tablolar().Sum(t => { SatirSecimi sec = SatirSecimi.Bul(t.Tablo); return sec == null ? 0 : sec.SeciliSayisi; });
                seciliBaslik.Text = "Seçilenler (" + n + ")";
                seciliBaslik.Visible = ayirici.Visible = temizle.Visible = n > 0;
            };
            buton.Click += (s, e) => menu.Show(buton, new Point(0, buton.Height));
            // Menü hiçbir kontrolün içinde olmadığı için formla birlikte kapanmaz; butonla birlikte elle kapatılır
            buton.Disposed += (s, e) => { menu.Dispose(); kalin.Dispose(); };

            panel.Controls.Add(buton);
            Tema.ButonBoya(buton);
            SagaYasliDiz(panel, buton, sagdaki != null ? panel.ClientSize.Width - sagdaki.Right : 12);
            return buton;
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
            if (tablolar == null || tablolar.Count == 0 || tablolar.All(t => SatirSecimi.SatirSayisi(t.Tablo) == 0))
            {
                MessageBox.Show("Aktarılacak kayıt yok.", "Dışa aktar", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DosyaKaydet(excel ? "Excel dosyası (*.xlsx)|*.xlsx" : "PDF dosyası (*.pdf)|*.pdf",
                dosyaAdi + "_" + DateTime.Now.ToString("yyyy-MM-dd"),
                yol => { if (excel) ExcelYaz(yol, tablolar); else PdfYaz(yol, tablolar); });
        }

        /// <summary>
        /// Ortak kaydetme akışı: kayıt yerini sorar, dosyayı <paramref name="yaz"/> ile üretir,
        /// hataları Türkçe gösterir ve dosyayı açmayı önerir. Tek belge PDF'leri de bunu kullanır.
        /// </summary>
        public static void DosyaKaydet(string filtre, string onerilenAd, Action<string> yaz)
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
                    MessageBox.Show("Dosya kaydedilemedi. Dosya başka bir programda açıksa kapatıp tekrar deneyin.",
                        "Dışa aktar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Dosya oluşturulurken hata oluştu: " + ex.Message,
                        "Dışa aktar", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                finally
                {
                    Cursor.Current = Cursors.Default;
                }

                if (MessageBox.Show("Dosya kaydedildi:\n" + dialog.FileName + "\n\nŞimdi açılsın mı?", "Dışa aktar",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    Process.Start(dialog.FileName);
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
            return v == null ? "" : Convert.ToString(v, Tr);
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
                    sayfa.Cell(2, 1).Style.Font.FontColor = XLColor.FromHtml("#4A5873");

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
                        baslik.Style.Fill.BackgroundColor = XLColor.FromHtml("#0C2D57");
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
            bolum.PageSetup.TopMargin = Unit.FromCentimeter(2);
            bolum.PageSetup.BottomMargin = Unit.FromCentimeter(1.8);

            Paragraph ust = bolum.Headers.Primary.AddParagraph();
            ust.AddFormattedText("Sigorta360", TextFormat.Bold);
            ust.AddText("   ·   " + DateTime.Now.ToString("dd.MM.yyyy HH:mm", Tr));
            ust.Format.Font.Color = new Renk(0x4A, 0x58, 0x73);

            Paragraph alt = bolum.Footers.Primary.AddParagraph();
            alt.Format.Alignment = ParagraphAlignment.Center;
            alt.Format.Font.Color = new Renk(0x4A, 0x58, 0x73);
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
                baslik.Format.Font.Color = new Renk(0x0C, 0x2D, 0x57);
                baslik.Format.SpaceBefore = ilk ? 0 : Unit.FromCentimeter(0.6);
                baslik.Format.SpaceAfter = Unit.FromCentimeter(0.3);
                ilk = false;

                PdfTablosu(bolum, t.Tablo, kullanilabilir);
            }

            var cizici = new PdfDocumentRenderer { Document = belge };
            cizici.RenderDocument();
            cizici.PdfDocument.Save(yol);
        }

        private static void PdfTablosu(Section bolum, DataGridView kaynak, double genislikCm)
        {
            List<DataGridViewColumn> sutunlar = Sutunlar(kaynak);
            if (sutunlar.Count == 0) return;

            Table tablo = bolum.AddTable();
            tablo.Borders.Color = new Renk(0xDD, 0xE3, 0xEC);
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
            baslik.Shading.Color = new Renk(0x0C, 0x2D, 0x57);
            baslik.Format.Font.Color = Colors.White;
            baslik.Format.Font.Bold = true;
            for (int i = 0; i < sutunlar.Count; i++) baslik.Cells[i].AddParagraph(sutunlar[i].HeaderText);

            int n = 0;
            foreach (DataGridViewRow satir in SatirSecimi.AktarilacakSatirlar(kaynak))
            {
                if (satir.IsNewRow) continue;
                Row r = tablo.AddRow();
                if (n++ % 2 == 1) r.Shading.Color = new Renk(0xF3, 0xF7, 0xFC);
                for (int i = 0; i < sutunlar.Count; i++)
                    r.Cells[i].AddParagraph(GorunenMetin(satir.Cells[sutunlar[i].Index]));
            }

            Paragraph sayi = bolum.AddParagraph(n + " kayıt");
            sayi.Format.SpaceBefore = Unit.FromPoint(4);
            sayi.Format.Font.Color = new Renk(0x4A, 0x58, 0x73);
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
}
