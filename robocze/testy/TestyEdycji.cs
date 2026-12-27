// Testy silnika edycji. Zapisane pliki trafiaja do folderu wynikow i sprawdza je jeszcze sprawdz_edycje.py.
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CzytnikPDF
{
    static partial class Testy
    {
        static string O(string n) { return Path.Combine(outDir, n + ".pdf"); }

        static Point At(PdfDoc d, int page, string text)
        {
            PageInfo i = d.GetInfo(page);
            int p = i.Text.IndexOf(text, StringComparison.Ordinal);
            if (p < 0) return new Point(-1, -1);
            Box b = i.RangeBoxes(p, p + text.Length)[0];
            return new Point((b.L + b.R) / 2, (b.T + b.B) / 2);
        }

        static Color Px(PdfDoc d, int page, double x, double y)
        {
            Size s = d.PageSizes[page];
            BitmapSource b = d.Render(page, (int)s.Width, (int)s.Height, new Int32Rect((int)x, (int)y, 1, 1), 0, false);
            byte[] c = new byte[4]; b.CopyPixels(c, 4, 0);
            return Color.FromRgb(c[2], c[1], c[0]);
        }

        static string Err(Action a) { try { a(); return ""; } catch (Exception e) { return e.GetType().Name + ": " + e.Message; } }

        static void Edycja()
        {
            using (PdfDoc d = PdfDoc.Open(P("mieszany.pdf"), null))
            {
                // Tekst ma stac prosto i w tym samym miejscu na stronie zwyklej, obroconej i przycietej, takze w obroconym widoku.
                for (int p = 0; p < 3; p++)
                {
                    d.AddText(p, new TextStyle { Size = 14, Color = Colors.Red }, "Zażółć gęślą\n\ntrzeci wiersz", new Point(30, 40), 0);
                    PageInfo i = d.GetInfo(p);
                    int at = i.Text.IndexOf("Zażółć gęślą");
                    Box b = at < 0 ? new Box() : i.RangeBoxes(at, at + 12)[0];
                    Check("nowy tekst na stronie " + (p + 1), at >= 0 && Math.Abs(b.L - 30) < 2 && b.T > 37 && b.T < 45 && b.R - b.L > 60 && b.B - b.T < 25, b.L + "," + b.T + "," + b.R + "," + b.B);
                    ObjInfo o = d.Hit(p, new Point(b.L + 10, (b.T + b.B) / 2), 2);
                    Check("wskazanie calego dopisku", o != null && o.Own && o.Text == "Zażółć gęślą\n\ntrzeci wiersz" && o.Index.Length == 2 && o.Style.Size == 14 && o.Color == Colors.Red, o == null ? "nic" : o.Text + " " + o.Style.Size);
                    d.ReplaceText(o, "Poprawione\nŁódź", new TextStyle { Size = 14, Font = "Times New Roman", Bold = true, Color = Colors.Blue }, true);
                    i = d.GetInfo(p); at = i.Text.IndexOf("Poprawione");
                    Box c = at < 0 ? new Box() : i.RangeBoxes(at, at + 10)[0];
                    Check("poprawiony dopisek zostaje w miejscu", at >= 0 && !i.Text.Contains("Zażółć") && i.Text.Contains("Łódź") && Math.Abs(c.L - 30) < 2 && Math.Abs(c.T - b.T) < 4, c.L + "," + c.T);
                    o = d.Hit(p, new Point(c.L + 10, (c.T + c.B) / 2), 2);
                    d.Transform(o, new Rect(o.Area.L + 20, o.Area.T + 30, (o.Area.R - o.Area.L) * 2, (o.Area.B - o.Area.T) * 2));
                    ObjInfo o2 = d.Hit(p, new Point(o.Area.L + 40, o.Area.T + 40), 2);
                    Check("przeniesienie i powiekszenie", o2 != null && o2.Text == "Poprawione\nŁódź" && Math.Abs(o2.Area.L - o.Area.L - 20) < 1 && Math.Abs(o2.Area.T - o.Area.T - 30) < 1 && Math.Abs(o2.Style.Size - 28) < 0.2, o2 == null ? "nic" : o2.Area.L + "," + o2.Area.T + " " + o2.Style.Size);
                }
                for (int r = 1; r < 4; r++)
                {
                    d.AddText(0, new TextStyle { Size = 12 }, "Widok" + r, new Point(300, 300 + r * 90), r);
                    PageInfo i = d.GetInfo(0); int at = i.Text.IndexOf("Widok" + r);
                    Box a0 = at < 0 ? new Box() : i.Boxes[at], a5 = at < 0 ? new Box() : i.Boxes[at + 5];
                    double dx = (a5.L + a5.R - a0.L - a0.R) / 2, dy = (a5.T + a5.B - a0.T - a0.B) / 2;
                    Check("tekst w widoku obroconym " + r * 90, r == 1 ? dy < -20 && Math.Abs(dx) < 3 : r == 2 ? dx < -20 && Math.Abs(dy) < 3 : dy > 20 && Math.Abs(dx) < 3, dx + "," + dy);
                }
                d.SaveTo(O("1_tekst"));
            }

            using (PdfDoc d = PdfDoc.Open(P("trudny.pdf"), null))
            {
                ObjInfo o = d.Hit(0, At(d, 0, "wynosi"), 1);
                Check("wiersz ze slow", o != null && o.Text == "Cena netto wynosi 1500 zł" && o.Index.Length == 5, o == null ? "nic" : o.Text + " " + o.Index.Length);
                d.ReplaceText(o, "Cena netto wynosi 1050 zł", o.Style, false);
                o = d.Hit(0, At(d, 0, "1050"), 1);
                Check("poprawka oryginalna czcionka", o != null && !o.Own && o.Text == "Cena netto wynosi 1050 zł", o == null ? "nic" : o.Own + " " + o.Text);
                o = d.Hit(0, At(d, 0, "Standard"), 1);
                d.ReplaceText(o, "Zmieniona żółta linia", o.Style, false);
                o = d.Hit(0, At(d, 0, "Zmieniona"), 1);
                Check("brakujace znaki: czcionka zastepcza", o != null && o.Own && o.Text == "Zmieniona żółta linia" && o.Style.Font == "Arial" && o.Style.Size == 14, o == null ? "nic" : o.Text + " " + o.Style.Font + o.Style.Size);
                d.Delete(d.Hit(0, At(d, 0, "TAJNE123"), 1));
                Check("usuniety tekst", !d.GetInfo(0).Text.Contains("TAJNE"), null);

                Check("ramka: srodek nie lapie", d.Hit(0, new Point(400, 470), 2) == null, null);
                o = d.Hit(0, new Point(300, 470), 2);
                Check("ramka: linia lapie", o != null && o.Kind == "kształt" && o.Color == Colors.Red, o == null ? "nic" : o.Kind);
                d.SetColor(o, Color.FromRgb(0, 128, 0));
                Check("zmiana koloru ramki", Px(d, 0, 300, 470).G > 90 && Px(d, 0, 300, 470).R < 120, Px(d, 0, 300, 470));
                o = d.Hit(0, new Point(150, 470), 2);
                Check("obraz", o != null && o.Kind == "obraz", o == null ? "nic" : o.Kind);
                d.Transform(o, new Rect(60, 560, 100, 70));
                Check("obraz przeniesiony", Px(d, 0, 200, 420) == Colors.White && d.Hit(0, new Point(100, 600), 1).Kind == "obraz", null);

                byte[] before = d.Snapshot();
                o = d.Hit(0, At(d, 0, "Obok"), 1);
                Color sh = Px(d, 0, 380, 842 - 130);
                string e = Err(delegate { d.Delete(o); });
                Console.WriteLine("      strona z cieniowaniem: " + (e == "" ? "zmiana przyjeta" : e));
                if (e != "") d.Restore(before);
                Check("cieniowanie i wyciecie nienaruszone", Px(d, 0, 380, 842 - 130) == sh && Px(d, 0, 140, 842 - 130).G > 120 && Px(d, 0, 95, 842 - 95) == Colors.White, Px(d, 0, 380, 842 - 130) + " " + sh);
                d.SaveTo(O("2_trudny"));
            }

            using (PdfDoc d = PdfDoc.Open(P("tekst.pdf"), null))
            {
                byte[] orig = d.OriginalBytes();
                Check("stan poczatkowy = plik", orig.Length == new FileInfo(P("tekst.pdf")).Length, null);
                PageInfo i = d.GetInfo(0);
                int at = i.Text.IndexOf("zwykły");
                List<Box> bx = i.RangeBoxes(at, at + 6);
                d.AddMarkup(0, PdfDoc.Highlight, bx, Color.FromRgb(255, 230, 0));
                Color c = Px(d, 0, bx[0].L + 1, bx[0].T + 1.5);
                Check("zakreslenie widoczne", c.R > 200 && c.B < 120, c);
                d.AddMarkup(0, PdfDoc.Underline, i.RangeBoxes(at + 7, at + 13), Colors.Red);
                d.AddMarkup(0, PdfDoc.StrikeOut, i.RangeBoxes(at + 15, at + 20), Colors.Red);
                ObjInfo o = d.Hit(0, new Point(bx[0].L + 5, bx[0].T + 5), 1);
                Check("wskazanie zakreslenia", o != null && o.Annot && o.Kind == "zakreślenie", o == null ? "nic" : o.Kind);
                d.AddPath(0, new List<List<Point>> { new List<Point> { new Point(100, 750), new Point(200, 760), new Point(300, 740) } }, false, Colors.Blue, 3, null);
                Check("rysunek", Px(d, 0, 200, 759).B > 200 && Px(d, 0, 200, 759).R < 60, Px(d, 0, 200, 759));
                d.AddPath(0, new List<List<Point>> { new List<Point> { new Point(55, 688), new Point(200, 688), new Point(200, 706), new Point(55, 706) } }, true, null, 1, Colors.White);
                d.AddImage(0, ImageData.FromFile(P("podpis.png")), new Point(400, 700), 120, 60, 0);
                Check("obraz z przezroczystoscia", Px(d, 0, 405, 705) == Colors.White && Px(d, 0, 460, 730).B > 150 && Px(d, 0, 460, 730).R < 60, Px(d, 0, 405, 705) + " " + Px(d, 0, 460, 730));
                o = d.Hit(0, new Point(405, 705), 0);
                d.Transform(o, new Rect(400, 640, 60, 30));
                Check("przezroczysty obraz da sie przeniesc", o.Kind == "obraz" && Px(d, 0, 460, 730) == Colors.White && Px(d, 0, 430, 655).B > 150, o.Kind);
                ImageData jpg = ImageData.FromFile(P("foto.jpg"));
                d.AddImage(1, jpg, new Point(400, 700), 60, 85, 1);
                Check("obraz JPEG bez przeliczania", jpg.Jpeg != null && d.Hit(1, new Point(420, 680), 0) != null, null);
                d.SaveTo(O("3_rysunki"));
                d.Restore(orig);
                Check("cofniecie do poczatku", d.GetInfo(0).Text.Contains("zwykły") && d.Hit(0, new Point(bx[0].L + 5, bx[0].T + 5), 1).Annot == false, null);

                d.DeletePages(new[] { 1, 3 });
                Check("usuniecie stron", d.PageCount == 10 && d.GetInfo(1).Text.Contains("unikat03") && d.GetInfo(2).Text.Contains("unikat05"), d.PageCount);
                List<OutlineItem> ol = d.GetOutline();
                Check("spis po usunieciu stron", ol.Count == 4 && ol[2].Page == 4, ol.Count + " " + ol[2].Page);
                d.MovePages(new[] { 0, 1 }, 5);
                Check("przeniesienie stron w dol", d.GetInfo(0).Text.Contains("unikat05") && d.GetInfo(3).Text.Contains("unikat01") && d.GetInfo(4).Text.Contains("unikat03") && PdfDoc.MoveTarget(new[] { 0, 1 }, 5) == 3, null);
                d.MovePages(new[] { 9 }, 0);
                Check("przeniesienie strony na poczatek", d.GetInfo(0).Text.Contains("unikat12"), null);
                d.RotatePages(new[] { 0 }, 1);
                Check("obrot strony", d.PageSizes[0].Width == 842, d.PageSizes[0]);
                d.InsertBlank(1, new Size(595, 842));
                using (PdfDoc x = PdfDoc.Open(P("mieszany.pdf"), null)) d.InsertFrom(x, 2);
                Check("wstawienie stron", d.PageCount == 14 && d.GetInfo(1).Text.Trim() == "" && d.GetInfo(2).Text.Contains("PIERWSZA") && d.GetInfo(4).Text.Contains("PRZYCIETA") && d.PageSizes[4].Width == 400, d.PageCount);
                d.ExtractPages(new[] { 0, 2 }, O("5_wyciag"));
                d.SaveTo(O("4_strony"));
                Check("ochrona ostatniej strony", Err(delegate { d.DeletePages(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13 }); }).StartsWith("EditException"), null);
            }

            using (PdfDoc d = PdfDoc.Open(P("formularz.pdf"), null))
            {
                Check("pola formularza", d.GetInfo(0).Fields.Count == 4 && d.GetInfo(0).Fields[0].Name == "imie" && d.GetInfo(0).Fields[2].Options.Count == 3, d.GetInfo(0).Fields.Count);
                d.SetField(0, d.GetInfo(0).Fields[0], "Łucja Żółć", 0);
                d.SetField(0, d.GetInfo(0).Fields[1], null, 0);
                d.SetField(0, d.GetInfo(0).Fields[2], null, 2);
                d.SetField(0, d.GetInfo(0).Fields[3], "wiersz 1\r\nwiersz 2", 0);
                List<FieldInfo> f = d.GetInfo(0).Fields;
                Check("wypelnione pola", f[0].Value == "Łucja Żółć" && f[1].Checked && f[2].Value == "Łódź" && f[3].Value.Contains("wiersz 2"), f[0].Value + "|" + f[1].Checked + "|" + f[2].Value + "|" + f[3].Value);
                d.SaveTo(O("6_formularz"));
                Save(d, 0, "6_formularz");
            }

            using (PdfDoc d = PdfDoc.Open(P("haslo.pdf"), "żółw1"))
            {
                Check("prawa: zmiany zablokowane", !d.CanModify && !d.CanAnnotate && !d.CanFill && !d.CanAssemble, null);
            }
            using (PdfDoc d = PdfDoc.Open(P("haslo.pdf"), "wlasciciel"))
            {
                Check("prawa wlasciciela", d.CanModify && d.CanAnnotate, null);
                d.AddText(0, new TextStyle(), "Dopisek w szyfrowanym", new Point(300, 760), 0);
                byte[] s = d.Snapshot(); d.Restore(s);
                d.SaveTo(O("7_haslo"));
            }
            Check("zapisany plik nadal ma haslo", Fail(delegate { PdfDoc.Open(O("7_haslo"), null); }) == "PdfPasswordException", null);

            string ro = O("8_zablokowany"); File.Copy(P("tekst.pdf"), ro, true);
            byte[] was = File.ReadAllBytes(ro);
            using (PdfDoc d = PdfDoc.Open(ro, null))
            using (FileStream fs = new FileStream(ro, FileMode.Open, System.IO.FileAccess.Read, FileShare.Read))
            {
                d.DeletePages(new[] { 0 });
                string e = Err(delegate { d.SaveTo(ro); });
                Check("zapis do zajetego pliku zglasza blad", e != "", e);
            }
            Check("nieudany zapis nie psuje oryginalu", Same(was, File.ReadAllBytes(ro)) && Directory.GetFiles(outDir, "*.tmp").Length == 0, null);
            foreach (string n in new[] { "1_tekst", "2_trudny", "3_rysunki" })
                using (PdfDoc d = PdfDoc.Open(O(n), null)) for (int p = 0; p < Math.Min(3, d.PageCount); p++) Save(d, p, n);
        }

        static bool Same(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        static void Save(PdfDoc d, int page, string name)
        {
            int w = (int)(d.PageSizes[page].Width * 1.3), h = (int)(d.PageSizes[page].Height * 1.3);
            PngBitmapEncoder e = new PngBitmapEncoder();
            e.Frames.Add(BitmapFrame.Create(d.Render(page, w, h, new Int32Rect(0, 0, w, h), 0, false)));
            using (FileStream s = File.Create(Path.Combine(outDir, name + "_s" + (page + 1) + ".png"))) e.Save(s);
        }
    }
}
