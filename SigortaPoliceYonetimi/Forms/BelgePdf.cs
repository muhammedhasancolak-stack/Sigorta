using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using SigortaPoliceYonetimi.Models;
using Renk = MigraDoc.DocumentObjectModel.Color;

namespace SigortaPoliceYonetimi.Forms
{
    /// <summary>
    /// Tek kayıt belgeleri: poliçe belgesi ve hasar dosyası (dikey A4 PDF).
    /// Renkler ve logolu üst bilgi, liste çıktılarıyla (<see cref="DisariAktarma"/>) ortaktır.
    /// </summary>
    public static class BelgePdf
    {
        private static readonly CultureInfo Tr = new CultureInfo("tr-TR");
        internal static readonly Renk KoyuYesil = new Renk(0x0B, 0x4F, 0x3C);
        internal static readonly Renk Gri = new Renk(0x4B, 0x5B, 0x55);
        internal static readonly Renk Cizgi = new Renk(0xE3, 0xE8, 0xE6);
        internal static readonly Renk AcikZemin = new Renk(0xF3, 0xF6, 0xF5);

        private const double SayfaGenisligiCm = 21.0 - 4.0;   // A4 eksi 2'şer cm kenar boşluğu

        /// <summary>
        /// Verilen butonun soluna "PDF olarak kaydet" butonu ekler (aynı üst kontrol, aynı satır).
        /// </summary>
        public static System.Windows.Forms.Button ButonEkle(System.Windows.Forms.Control sagindaki, Action tikla)
        {
            var b = new System.Windows.Forms.Button
            {
                Name = "btnPdf",
                Text = "PDF olarak kaydet",
                Size = new Size(150, sagindaki.Height),
                Anchor = sagindaki.Anchor
            };
            b.Location = new Point(sagindaki.Left - b.Width - 6, sagindaki.Top);
            b.Click += (s, e) => tikla();
            sagindaki.Parent.Controls.Add(b);
            b.BringToFront();   // geniş durum yazısı (ör. lblDurumBilgi) butonun üstüne binmesin
            // Aynı satırdaki geniş yazıların (ör. "Durum: Onaylandı") kutusu butonun altına uzanıyorsa kısaltılır;
            // yoksa yazının beyaz zemini butonu örtebiliyor.
            foreach (System.Windows.Forms.Control k in sagindaki.Parent.Controls)
                if (k is System.Windows.Forms.Label l && l.Bounds.IntersectsWith(b.Bounds) && l.Left < b.Left)
                {
                    l.AutoSize = false;
                    l.Width = b.Left - l.Left - 6;
                }
            Tema.ButonBoya(b);
            return b;
        }

        // ---------------- Poliçe belgesi ----------------

        /// <summary>Poliçe belgesi: temel bilgiler, sigortalı, türe özel bilgiler, prim ve imza alanı.</summary>
        public static void PoliceBelgesi(string yol, Police p, Musteri m)
        {
            if (p == null) throw new ArgumentException("Poliçe bulunamadı.");
            if (m == null) throw new ArgumentException("Poliçenin müşterisi bulunamadı.");

            Document belge = YeniBelge("Poliçe Belgesi – " + p.PoliceNo);
            Section bolum = belge.LastSection;
            Baslik(bolum, "Poliçe Belgesi", p.PoliceNo + "  ·  " + p.Tur + " sigortası");

            BolumBasligi(bolum, "Poliçe bilgileri");
            BilgiTablosu(bolum, new List<KeyValuePair<string, string>>
            {
                Cift("Poliçe no", p.PoliceNo),
                Cift("Sigorta türü", p.Tur),
                Cift("Başlangıç", p.BaslangicTarihi.ToString("dd.MM.yyyy", Tr)),
                Cift("Bitiş", p.BitisTarihi.ToString("dd.MM.yyyy", Tr)),
                Cift("Durum", Tema.DurumAdi(p.GosterilenDurum)),
                Cift("Teminat", Para(p.TeminatTutari)),
                Cift("Prim", Para(p.KayitliPrim))
            });

            BolumBasligi(bolum, "Sigortalı bilgileri");
            BilgiTablosu(bolum, new List<KeyValuePair<string, string>>
            {
                Cift("Ad soyad", m.Ad + " " + m.Soyad),
                Cift("TC kimlik no", TcMaskele(m.TcKimlikNo)),
                Cift("Telefon", m.Telefon),
                Cift("E-posta", m.Eposta),
                Cift("Adres", m.Adres)
            });

            BolumBasligi(bolum, p.Tur + " bilgileri");
            BilgiTablosu(bolum, p.TureOzelBilgiler());   // çok şekilli: her tür kendi alanlarını verir

            ImzaAlani(bolum, "Sigortalı", "Acente");
            Kaydet(belge, yol);
        }

        // ---------------- Hasar dosyası ----------------

        /// <summary>Hasar dosyası: hasar bilgileri, poliçe özeti, fotoğraflar ve uzman imza alanı.</summary>
        public static void HasarDosyasi(string yol, Hasar h, Musteri m, DataRow ek, IList<byte[]> fotograflar, int kayitliFotograf)
        {
            if (h == null) throw new ArgumentException("Hasar bulunamadı.");
            Police p = h.Police;

            Document belge = YeniBelge("Hasar Dosyası #" + h.HasarId);
            Section bolum = belge.LastSection;
            Baslik(bolum, "Hasar Dosyası #" + h.HasarId, p.PoliceNo + "  ·  " + p.Tur + " sigortası");

            string uzman = ek != null && ek["Uzman"] != DBNull.Value ? ek["Uzman"].ToString() : "-";
            BolumBasligi(bolum, "Hasar bilgileri");
            BilgiTablosu(bolum, new List<KeyValuePair<string, string>>
            {
                Cift("Poliçe no", p.PoliceNo),
                Cift("Sigortalı", m != null ? m.Ad + " " + m.Soyad : "-"),
                Cift("Hasar tarihi", h.HasarTarihi.ToString("dd.MM.yyyy", Tr)),
                Cift("Bildirim", ek != null ? Convert.ToDateTime(ek["BildirimTarihi"]).ToString("dd.MM.yyyy HH:mm", Tr)
                                              + " (" + ek["Kaynak"] + ")" : "-"),
                Cift("Talep edilen", Para(h.TalepTutari.Tutar)),
                Cift("Onaylanan", h.OnaylananTutar != null ? Para(h.OnaylananTutar.Tutar) : "-"),
                Cift("Durum", Hasar.DurumAdi(h.Durum)),
                Cift("Hasar uzmanı", uzman),
                Cift("Karar notu", string.IsNullOrWhiteSpace(h.KararNotu) ? "-" : h.KararNotu),
                Cift("Açıklama", h.Aciklama)
            });

            BolumBasligi(bolum, "Poliçe özeti");
            BilgiTablosu(bolum, new List<KeyValuePair<string, string>>
            {
                Cift("Sigorta türü", p.Tur),
                Cift("Poliçe dönemi", p.BaslangicTarihi.ToString("dd.MM.yyyy", Tr) + " – " + p.BitisTarihi.ToString("dd.MM.yyyy", Tr)),
                Cift("Teminat", Para(p.TeminatTutari)),
                // Türün kendi kuralıyla (Konut'ta muafiyet dahil) ve hasarın olduğu tarihe göre
                Cift("Poliçe kapsamında mı?", h.KapsamDisiNedeni == null ? "Evet" : "Hayır: " + h.KapsamDisiNedeni)
            });

            BolumBasligi(bolum, "Fotoğraflar (" + kayitliFotograf + ")");
            Fotograflar(bolum, fotograflar, kayitliFotograf);

            ImzaAlani(bolum, "Hasar uzmanı");
            Kaydet(belge, yol);
        }

        // ---------------- Ortak parçalar ----------------

        private static Document YeniBelge(string baslik)
        {
            var belge = new Document();
            belge.Info.Title = baslik;
            belge.Info.Author = "Sigorta360";

            Style normal = belge.Styles[StyleNames.Normal];
            normal.Font.Name = "Segoe UI";
            normal.Font.Size = 9.5;

            Section bolum = belge.AddSection();
            bolum.PageSetup = belge.DefaultPageSetup.Clone();
            bolum.PageSetup.PageWidth = Unit.FromCentimeter(21);
            bolum.PageSetup.PageHeight = Unit.FromCentimeter(29.7);
            bolum.PageSetup.LeftMargin = bolum.PageSetup.RightMargin = Unit.FromCentimeter(2);
            bolum.PageSetup.TopMargin = Unit.FromCentimeter(2.7);
            bolum.PageSetup.BottomMargin = Unit.FromCentimeter(2);

            UstBilgi(bolum);

            Paragraph alt = bolum.Footers.Primary.AddParagraph();
            alt.Format.Alignment = ParagraphAlignment.Center;
            alt.Format.Font.Color = Gri;
            alt.Format.Font.Size = 8;
            alt.AddText("Sayfa ");
            alt.AddPageField();
            alt.AddText(" / ");
            alt.AddNumPagesField();
            return belge;
        }

        /// <summary>Her sayfanın üst bilgisi: logo, uygulama adı ve oluşturulma zamanı.</summary>
        internal static void UstBilgi(Section bolum)
        {
            bolum.PageSetup.HeaderDistance = Unit.FromCentimeter(1);
            Table t = bolum.Headers.Primary.AddTable();
            t.Borders.Visible = false;
            t.LeftPadding = 0;
            t.AddColumn(Unit.FromCentimeter(1.2));
            t.AddColumn(Unit.FromCentimeter(10));
            Row r = t.AddRow();
            r.VerticalAlignment = VerticalAlignment.Center;
            MigraDoc.DocumentObjectModel.Shapes.Image logo = r.Cells[0].AddImage(LogoVerisi());
            logo.LockAspectRatio = true;
            logo.Width = Unit.FromCentimeter(0.9);
            Paragraph ust = r.Cells[1].AddParagraph();
            FormattedText ad = ust.AddFormattedText("Sigorta360", TextFormat.Bold);
            ad.Font.Size = 11;
            ad.Font.Color = KoyuYesil;
            ust.AddText("   ·   " + DateTime.Now.ToString("dd.MM.yyyy HH:mm", Tr));
            ust.Format.Font.Color = Gri;
            ust.Format.Font.Size = 8;
        }

        /// <summary>Logo (<see cref="Logo.Ciz"/>), MigraDoc'un "base64:" biçiminde PNG olarak.</summary>
        private static string LogoVerisi()
        {
            using (Bitmap resim = Logo.Ciz(160))
            using (var bellek = new MemoryStream())
            {
                resim.Save(bellek, ImageFormat.Png);
                return "base64:" + Convert.ToBase64String(bellek.ToArray());
            }
        }

        private static void Baslik(Section bolum, string baslik, string altBaslik)
        {
            Paragraph b = bolum.AddParagraph(baslik);
            b.Format.Font.Size = 18;
            b.Format.Font.Bold = true;
            b.Format.Font.Color = KoyuYesil;

            Paragraph a = bolum.AddParagraph(altBaslik);
            a.Format.Font.Color = Gri;
            a.Format.SpaceAfter = Unit.FromCentimeter(0.3);
            a.Format.Borders.Bottom.Color = KoyuYesil;
            a.Format.Borders.Bottom.Width = 1.5;
            a.Format.Borders.DistanceFromBottom = Unit.FromPoint(6);
        }

        private static void BolumBasligi(Section bolum, string metin)
        {
            Paragraph p = bolum.AddParagraph(metin);
            p.Format.Font.Size = 11;
            p.Format.Font.Bold = true;
            p.Format.Font.Color = KoyuYesil;
            p.Format.SpaceBefore = Unit.FromCentimeter(0.6);
            p.Format.SpaceAfter = Unit.FromCentimeter(0.2);
            p.Format.KeepWithNext = true;
        }

        /// <summary>İki sütunlu başlık–değer tablosu (solda gri başlık, sağda değer).</summary>
        private static void BilgiTablosu(Section bolum, IList<KeyValuePair<string, string>> satirlar)
        {
            Table t = bolum.AddTable();
            t.Borders.Color = Cizgi;
            t.Borders.Width = 0.5;
            t.TopPadding = t.BottomPadding = Unit.FromPoint(4);
            t.LeftPadding = t.RightPadding = Unit.FromPoint(6);
            t.AddColumn(Unit.FromCentimeter(5));
            t.AddColumn(Unit.FromCentimeter(SayfaGenisligiCm - 5));

            foreach (KeyValuePair<string, string> s in satirlar)
            {
                Row r = t.AddRow();
                r.Cells[0].Shading.Color = AcikZemin;
                r.Cells[0].Format.Font.Color = Gri;
                r.Cells[0].AddParagraph(s.Key);
                r.Cells[1].AddParagraph(string.IsNullOrWhiteSpace(s.Value) ? "-" : s.Value);
            }
        }

        /// <summary>Fotoğraflar iki sütunlu ızgarada, küçültülmüş olarak.</summary>
        private static void Fotograflar(Section bolum, IList<byte[]> fotograflar, int kayitliFotograf)
        {
            if (fotograflar == null || fotograflar.Count == 0)
            {
                Paragraph yok = bolum.AddParagraph(kayitliFotograf == 0 ? "Bu hasara fotoğraf eklenmemiş."
                    : kayitliFotograf + " fotoğraf kayıtlı ama dosyaları bu bilgisayarda bulunamadı.");
                yok.Format.Font.Color = Gri;
                return;
            }

            const double hucreCm = 8.2;
            Table t = bolum.AddTable();
            t.Borders.Visible = false;
            t.LeftPadding = t.RightPadding = Unit.FromPoint(3);   // fotoğraflar arası boşluk
            t.AddColumn(Unit.FromCentimeter(SayfaGenisligiCm / 2));
            t.AddColumn(Unit.FromCentimeter(SayfaGenisligiCm / 2));

            Row satir = null;
            int eklenen = 0;
            foreach (byte[] veri in fotograflar)
            {
                string kucuk = Kucult(veri);
                if (kucuk == null) continue;   // bozuk / okunamayan resim atlanır
                if (eklenen % 2 == 0)
                {
                    satir = t.AddRow();
                    satir.TopPadding = satir.BottomPadding = Unit.FromPoint(4);
                }
                MigraDoc.DocumentObjectModel.Shapes.Image resim = satir.Cells[eklenen % 2].AddImage(kucuk);
                resim.LockAspectRatio = true;
                resim.Width = Unit.FromCentimeter(hucreCm);
                eklenen++;
            }
        }

        /// <summary>Fotoğrafı en çok 1000 piksele küçültür ve JPEG olarak MigraDoc'un "base64:" biçimine çevirir.</summary>
        private static string Kucult(byte[] veri)
        {
            try
            {
                using (var giris = new MemoryStream(veri))
                using (Image orijinal = Image.FromStream(giris))
                {
                    double oran = Math.Min(1.0, 1000.0 / Math.Max(orijinal.Width, orijinal.Height));
                    int g = Math.Max(1, (int)(orijinal.Width * oran)), y = Math.Max(1, (int)(orijinal.Height * oran));
                    using (var kucuk = new Bitmap(g, y))
                    using (Graphics c = Graphics.FromImage(kucuk))
                    using (var cikis = new MemoryStream())
                    {
                        c.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        c.DrawImage(orijinal, 0, 0, g, y);
                        kucuk.Save(cikis, ImageFormat.Jpeg);
                        return "base64:" + Convert.ToBase64String(cikis.ToArray());
                    }
                }
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        /// <summary>Altta yan yana imza kutuları (ad soyad, imza, tarih).</summary>
        private static void ImzaAlani(Section bolum, params string[] kimler)
        {
            Paragraph bosluk = bolum.AddParagraph();
            bosluk.Format.SpaceBefore = Unit.FromCentimeter(1);

            Table t = bolum.AddTable();
            t.Borders.Visible = false;
            t.KeepTogether = true;
            t.RightPadding = Unit.FromCentimeter(0.6);   // kutular arasında boşluk
            double genislik = SayfaGenisligiCm / Math.Max(kimler.Length, 2);
            foreach (string _ in kimler) t.AddColumn(Unit.FromCentimeter(genislik));

            Row r = t.AddRow();
            r.KeepWith = 0;
            for (int i = 0; i < kimler.Length; i++)
            {
                Cell c = r.Cells[i];
                Paragraph kim = c.AddParagraph(kimler[i]);
                kim.Format.Font.Bold = true;
                kim.Format.Font.Color = KoyuYesil;
                foreach (string alan in new[] { "Ad soyad:", "İmza:", "Tarih:" })
                {
                    Paragraph satir = c.AddParagraph(alan);
                    satir.Format.Font.Color = Gri;
                    satir.Format.SpaceBefore = Unit.FromCentimeter(0.7);
                    satir.Format.Borders.Bottom.Color = Cizgi;
                    satir.Format.Borders.Bottom.Width = 0.75;
                }
            }
        }

        private static void Kaydet(Document belge, string yol)
        {
            var cizici = new PdfDocumentRenderer { Document = belge };
            cizici.RenderDocument();
            using (var pdf = cizici.PdfDocument) pdf.Save(yol);
        }

        // ---------------- Küçük yardımcılar ----------------

        private static KeyValuePair<string, string> Cift(string baslik, string deger)
        {
            return new KeyValuePair<string, string>(baslik, deger);
        }

        private static string Para(decimal tutar)
        {
            return tutar.ToString("N2", Tr) + " TL";
        }

        /// <summary>TC kimlik no belgede maskeli (<see cref="Musteri.TcMaskele"/>).</summary>
        public static string TcMaskele(string tc) { return Musteri.TcMaskele(tc); }
    }
}
