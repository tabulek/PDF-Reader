// Testy: silnik, wyszukiwanie, czytanie, druk 1:1 i zrzuty okna (poza ekranem).
// Uzycie: Testy.exe <folder z plikami testowymi> <folder na wyniki>
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CzytnikPDF
{
    static partial class Testy
    {
        static int fails;
        static string dir, outDir;

        static void Check(string name, bool ok, object got)
        {
            if (!ok) fails++;
            Console.WriteLine((ok ? "OK    " : "BLAD  ") + name + (ok && got == null ? "" : "  [" + got + "]"));
        }

        static string P(string n) { return Path.Combine(dir, n); }

        static void Wait(int ms)
        {
            DispatcherFrame f = new DispatcherFrame();
            DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            t.Tick += delegate { t.Stop(); f.Continue = false; };
            t.Start();
            Dispatcher.PushFrame(f);
        }

        static bool WaitFor(Func<bool> c, int ms)
        {
            DateTime end = DateTime.Now.AddMilliseconds(ms);
            while (!c()) { if (DateTime.Now > end) return false; Wait(20); }
            return true;
        }

        static void Shot(Window w, string name)
        {
            FrameworkElement r = (FrameworkElement)w.Content;
            RenderTargetBitmap b = new RenderTargetBitmap((int)(r.ActualWidth + r.Margin.Left + r.Margin.Right), (int)(r.ActualHeight + r.Margin.Top + r.Margin.Bottom), 96, 96, PixelFormats.Pbgra32);
            b.Render(r);
            PngBitmapEncoder e = new PngBitmapEncoder();
            e.Frames.Add(BitmapFrame.Create(b));
            using (FileStream s = File.Create(Path.Combine(outDir, name + ".png"))) e.Save(s);
        }

        static object Call(object o, string m, params object[] a)
        {
            foreach (MethodInfo mi in o.GetType().GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
                if (mi.Name == m && mi.GetParameters().Length == a.Length) return mi.Invoke(o, a);
            throw new MissingMethodException(m);
        }
        static T Get<T>(object o, string f) { return (T)o.GetType().GetField(f, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(o); }

        static string Fail(Action a) { try { a(); return "bez bledu"; } catch (Exception e) { return e.GetType().Name; } }

        [STAThread]
        static int Main(string[] a)
        {
            dir = a[0]; outDir = a[1];
            Directory.CreateDirectory(outDir);
            Settings.Folder = Path.Combine(outDir, "ustawienia");
            if (Directory.Exists(Settings.Folder)) Directory.Delete(Settings.Folder, true);
            SpeechReader.Mute = true;
            Settings.Language = "pl"; // pozostale testy porownuja polskie teksty
            string part = a.Length > 2 ? a[2] : "";
            if (part == "" || part == "silnik") Engine();
            if (part == "" || part == "edycja") Edycja();
            if (part == "" || part == "druk") Print1to1();
            if (part == "" || part == "okno") Ui(true);
            else if (part == "karty") Ui(false);
            else if (part == "edytor") Edytor();
            else if (part == "jezyk") Jezyk();
            Console.WriteLine((part == "" ? "" : part + ": ") + (fails == 0 ? "WSZYSTKO OK" : "BLEDOW: " + fails));
            return fails;
        }

        static void Engine()
        {
            using (PdfDoc d = PdfDoc.Open(P("tekst.pdf"), null))
            {
                Check("liczba stron", d.PageCount == 12, d.PageCount);
                Check("polski tekst", d.GetInfo(0).Text.Contains("Zażółć gęślą jaźń"), null);
                Check("tytul z metadanych", d.GetMeta("Title") == "Dokument próbny", d.GetMeta("Title"));
                List<OutlineItem> o = d.GetOutline();
                Check("spis tresci", o.Count == 4 && o[0].Children.Count == 2 && o[1].Page == 3, o.Count);
                Check("szukanie bez wielkosci liter", MainWindow.FindOnPage(d, 3, "ZAŻÓŁĆ").Count == 5, MainWindow.FindOnPage(d, 3, "ZAŻÓŁĆ").Count);
                Check("szukanie przez koniec wiersza", MainWindow.FindOnPage(d, 0, "zaznaczanie, wyszukiwanie oraz czytanie").Count == 5, MainWindow.FindOnPage(d, 0, "zaznaczanie, wyszukiwanie oraz czytanie").Count);
                Check("przeniesienie wyrazu", MainWindow.FindOnPage(d, 0, "przeniesienie").Count == 1, null);
                bool go = false, web = false;
                foreach (LinkInfo l in d.GetInfo(0).Links) { if (l.Page == 4) go = true; if (l.Uri == "https://example.com/strona") web = true; }
                Check("odnosniki", go && web, null);
                PageInfo pi = d.GetInfo(0);
                Box b = pi.RangeBoxes(0, 8)[0];
                Check("polozenie naglowka", b.L > 55 && b.L < 65 && b.B > 85 && b.B < 105, b.L + "," + b.T + "," + b.B);
            }
            Check("haslo: brak", Fail(delegate { PdfDoc.Open(P("haslo.pdf"), null); }) == "PdfPasswordException", null);
            Check("haslo: zle", Fail(delegate { PdfDoc.Open(P("haslo.pdf"), "x"); }) == "PdfPasswordException", null);
            using (PdfDoc d = PdfDoc.Open(P("haslo.pdf"), "żółw1")) Check("haslo: dobre, prawa", d.CanPrint && !d.CanCopy, d.CanPrint + "/" + d.CanCopy);
            Check("uszkodzony", Fail(delegate { PdfDoc.Open(P("uszkodzony.pdf"), null); }) == "PdfOpenException", null);
            Check("pusty", Fail(delegate { PdfDoc.Open(P("pusty.pdf"), null); }) == "PdfOpenException", null);
            using (PdfDoc d = PdfDoc.Open(P("mieszany.pdf"), null))
            {
                Check("obrocona strona pozioma", d.PageSizes[1].Width > d.PageSizes[1].Height, d.PageSizes[1]);
                // Ramki tekstu musza lezec na ciemnych pikselach obrazu - takze po obrocie i przycieciu.
                for (int p = 0; p < 3; p++) Check("ramka tekstu na obrazie, strona " + (p + 1), InkInBox(d, p), null);
            }
            using (PdfDoc d = PdfDoc.Open(P("formularz.pdf"), null))
                Check("pole formularza narysowane", Dark(d.Render(0, 595, 842, new Int32Rect(60, 60, 240, 30), 0, false)) > 50, null);
            Check("zakres stron", string.Join(",", Printing.ParseRange("1-3, 5", 6)) == "0,1,2,4" && Printing.ParseRange("7", 6) == null && Printing.ParseRange("a", 6) == null, null);
            Check("jezyk", SpeechReader.DetectLanguage("To jest tekst, który się czyta") == "pl" && SpeechReader.DetectLanguage("This is the text of a book") == "en", null);
        }

        static int Dark(BitmapSource b)
        {
            byte[] d = new byte[b.PixelWidth * b.PixelHeight * 4];
            b.CopyPixels(d, b.PixelWidth * 4, 0);
            int n = 0;
            for (int i = 0; i < d.Length; i += 4) if (d[i] < 128) n++;
            return n;
        }

        static bool InkInBox(PdfDoc d, int p)
        {
            Size s = d.PageSizes[p];
            BitmapSource all = d.Render(p, (int)s.Width, (int)s.Height, new Int32Rect(0, 0, (int)s.Width, (int)s.Height), 0, false);
            PageInfo i = d.GetInfo(p);
            int inside = 0;
            foreach (Box b in i.Boxes)
            {
                if (b.Empty) continue;
                Int32Rect r = new Int32Rect((int)b.L, (int)b.T, Math.Max(1, (int)(b.R - b.L)), Math.Max(1, (int)(b.B - b.T)));
                inside += Dark(new CroppedBitmap(all, r));
            }
            return Dark(all) > 0 && inside > Dark(all) * 0.75;
        }

        static void Print1to1()
        {
            foreach (bool real in new[] { true, false })
            {
                string file = Path.Combine(outDir, real ? "druk_1do1.pdf" : "druk_dopasuj.pdf");
                if (File.Exists(file)) File.Delete(file);
                using (PdfDoc d = PdfDoc.Open(P("wymiar_100mm.pdf"), null))
                {
                    PrintOptions o = new PrintOptions();
                    o.Printer = new System.Drawing.Printing.PrinterSettings { PrinterName = "Microsoft Print to PDF", PrintToFile = true, PrintFileName = file };
                    if (!o.Printer.IsValid) { Console.WriteLine("POMINIETO druk: brak Microsoft Print to PDF"); return; }
                    o.Page = new System.Drawing.Printing.PageSettings(o.Printer);
                    foreach (System.Drawing.Printing.PaperSize ps in o.Printer.PaperSizes) if (ps.Kind == System.Drawing.Printing.PaperKind.A4) o.Page.PaperSize = ps;
                    o.Pages = new List<int> { 0 }; o.RealSize = real; o.Dpi = 600;
                    Printing.Run(d, o, delegate { }).Wait();
                }
                for (int i = 0; i < 50 && (!File.Exists(file) || new FileInfo(file).Length == 0); i++) Thread.Sleep(200);
                Thread.Sleep(500);
                using (PdfDoc r = PdfDoc.Open(file, null))
                {
                    const int K = 10; // piksele na mm
                    int w = (int)(r.PageSizes[0].Width / 72 * 25.4 * K), h = (int)(r.PageSizes[0].Height / 72 * 25.4 * K);
                    BitmapSource b = r.Render(0, w, h, new Int32Rect(0, 0, w, h), 0, false);
                    byte[] px = new byte[w * h * 4]; b.CopyPixels(px, w * 4, 0);
                    int l = w, t = h, rr = 0, bb = 0;
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (px[(y * w + x) * 4] < 160) { l = Math.Min(l, x); rr = Math.Max(rr, x); t = Math.Min(t, y); bb = Math.Max(bb, y); }
                    double mw = (rr - l) / (double)K, mh = (bb - t) / (double)K;
                    Check(real ? "druk 1:1 kwadrat 100 mm" : "druk dopasowany", real ? Math.Abs(mw - 100) < 0.4 && Math.Abs(mh - 100) < 0.4 : mw > 90 && mw < 105, mw + " x " + mh + " mm, od lewej " + l / (double)K + ", od gory " + t / (double)K);
                }
            }
        }

        /// okno = wyszukiwanie, powiekszanie, czytanie; w przeciwnym razie praca na wielu kartach
        static void Ui(bool okno)
        {
            Application app = App.CreateApplication();
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            Exception crash = null;
            app.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e) { crash = e.Exception; e.Handled = true; Console.WriteLine(e.Exception); };
            Settings.Theme = "jasny"; App.ApplyTheme();
            MainWindow m = new MainWindow();
            Window w = m.W;
            w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = -4000; w.Top = 0; w.ShowInTaskbar = false; w.ShowActivated = false;
            w.Width = 1180; w.Height = 860;
            w.Show();
            Wait(300); Shot(w, "01_start");

            ListBox tabs = Get<ListBox>(m, "tabList");
            TextBlock find = Get<TextBlock>(m, "lFind");
            m.Open(P("tekst.pdf"), null);
            Check("otwarcie karty", WaitFor(delegate { return tabs.Items.Count == 1; }, 5000), null);
            Wait(1200); Shot(w, "02_dokument");
            DocTab t = (DocTab)tabs.SelectedItem;

            SpeechReader r = Get<SpeechReader>(m, "reader");
            if (okno) {
            Get<TextBox>(m, "tFind").Text = "zażółć";
            Wait(1500);
            Check("wyszukiwanie w oknie", find.Text == "1/60", find.Text);
            Call(m, "FindStep", 1); Wait(200);
            Check("nastepne trafienie", find.Text == "2/60", find.Text);
            Shot(w, "03_szukanie");
            Get<TextBox>(m, "tFind").Text = "unikat09"; Wait(1500);
            Check("skok do trafienia", t.Canvas.CurrentPage == 8, t.Canvas.CurrentPage + " " + find.Text);
            Get<TextBox>(m, "tFind").Text = "niematakiego"; Wait(1000);
            Check("brak trafien", find.Text == "brak", find.Text);
            Get<TextBox>(m, "tFind").Text = ""; Wait(500);

            t.Canvas.GoToPage(11, -1); Wait(200);
            Check("ostatnia strona", t.Canvas.CurrentPage == 11 && Get<TextBox>(m, "tPage").Text == "12", Get<TextBox>(m, "tPage").Text);
            t.Canvas.GoToPage(5, -1); double before = t.Canvas.OffsetY;
            t.Canvas.SetZoom(3, new Point(200, 200)); t.Canvas.SetZoom(1, new Point(200, 200)); t.Canvas.SetZoom(3, null); Wait(700);
            Check("powiekszenie zostaje na stronie", t.Canvas.CurrentPage == 5, t.Canvas.CurrentPage);
            Shot(w, "04_zoom300");
            t.Canvas.SetFit(FitMode.Page); Wait(500);
            Check("cala strona", t.Canvas.CurrentPage == 5, t.Canvas.CurrentPage + " zoom " + t.Canvas.Zoom);
            t.Canvas.Rotate(1); Wait(700); Shot(w, "05_obrot");
            Get<TextBox>(m, "tFind").Text = "unikat06"; Wait(1000); Shot(w, "05b_obrot_szukanie");
            Get<TextBox>(m, "tFind").Text = ""; Wait(400);
            t.Canvas.Rotate(-1);
            t.Canvas.SetFit(FitMode.Width);

            t.Canvas.SelectAll(); int p1, i1, p2, i2;
            t.Canvas.GetSelection(out p1, out i1, out p2, out i2);
            string txt = PdfCanvas.CollectText(t.Doc, p1, i1, p2, i2);
            Check("tekst calego dokumentu", txt.Contains("unikat01") && txt.Contains("unikat12") && txt.Contains("przeniesienie"), txt.Length);
            t.Canvas.ClearSelection();

            // czytanie: podswietlane slowa musza sie zgadzac z tekstem, a po stronie 1 przychodzi strona 2
            t.Canvas.GoToPage(0, -1);
            int events = 0, maxPage = -1; List<string> words = new List<string>();
            r.Highlight += delegate(int p, List<Box> b) { if (p < 0) return; events++; maxPage = Math.Max(maxPage, p); if (words.Count < 6) words.Add(BoxText(t.Doc.GetInfo(p), b)); };
            Call(m, "ToggleRead");
            WaitFor(delegate { return events > 5; }, 8000);
            Shot(w, "06_czytanie");
            Check("czytanie: pierwsze slowa", words.Count > 3 && words[0] == "Rozdział" && words[1] == "1" && words[2] == "Zażółć", string.Join("|", words));
            Check("czytanie: przejscie na nastepna strone", WaitFor(delegate { return maxPage >= 1; }, 60000), "strona " + (maxPage + 1));
            r.TogglePause(); Wait(200); Check("pauza", r.Paused, null);
            r.Stop(); Wait(100); Check("stop", !r.Active, null);
            events = 0; Call(m, "ToggleRead"); Check("ponowny start po pauzie", WaitFor(delegate { return events > 2; }, 8000), events);
            r.Stop();

            Call(m, "ToggleNight"); Settings.Theme = "ciemny"; Call(m, "ThemeChanged"); Wait(800);
            Get<System.Windows.Controls.Primitives.ToggleButton>(m, "sOutline").RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            Wait(300); Shot(w, "07_noc_spis");
            Call(m, "ToggleNight"); Settings.Theme = "jasny"; Call(m, "ThemeChanged");
            Get<System.Windows.Controls.Primitives.ToggleButton>(m, "sThumbs").RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));

            Check("brak nieobsluzonych wyjatkow", crash == null, crash);
            w.Close(); return; }

            m.Open(P("rysunek_A0.pdf"), null); WaitFor(delegate { return tabs.Items.Count == 2; }, 5000); Wait(1000);
            Shot(w, "08_A0");
            DocTab a0 = (DocTab)tabs.SelectedItem;
            Get<TextBox>(m, "tFind").Text = "detal"; Wait(800);
            a0.Canvas.SetZoom(10, null); Wait(300); Call(m, "SelectMatch", a0, 0); Wait(1500); Shot(w, "09_A0_zoom1000");

            m.Open(P("mieszany.pdf"), null); WaitFor(delegate { return tabs.Items.Count == 3; }, 5000); Wait(800); Shot(w, "10_mieszany");

            m.Open(P("skan.pdf"), null); WaitFor(delegate { return tabs.Items.Count == 4; }, 5000); Wait(500);
            Call(m, "ToggleRead"); Wait(1000);
            Check("skan: komunikat", Get<TextBlock>(m, "toastText").Text.Contains("skan") && !r.Active, Get<TextBlock>(m, "toastText").Text);
            Shot(w, "11_skan");

            m.Open(P("dlugi.pdf"), null); WaitFor(delegate { return tabs.Items.Count == 5; }, 8000); Wait(500);
            DocTab lng = (DocTab)tabs.SelectedItem;
            for (int i = 0; i < 1500; i += 25) { lng.Canvas.GoToPage(i, -1); Wait(5); }
            lng.Canvas.GoToPage(1400, -1); Wait(4000); Shot(w, "12_dlugi");
            DateTime st = DateTime.Now;
            Get<TextBox>(m, "tFind").Text = "page 1499"; WaitFor(delegate { return find.Text == "1/1"; }, 20000);
            Check("szukanie w 1500 stronach", find.Text == "1/1", find.Text + " " + (int)(DateTime.Now - st).TotalMilliseconds + " ms");

            // ten sam plik drugi raz -> przelaczenie karty; zmiana pliku na dysku -> przeladowanie
            m.Open(P("tekst.pdf"), null); Wait(300);
            Check("ten sam plik nie dubluje karty", tabs.Items.Count == 5 && tabs.SelectedItem == t, tabs.Items.Count);
            t.Canvas.GoToPage(7, -1); Wait(200);
            File.SetLastWriteTimeUtc(P("tekst.pdf"), DateTime.UtcNow);
            Call(m, "CheckChanged"); Wait(1500);
            DocTab t2 = (DocTab)tabs.SelectedItem;
            Check("przeladowanie po zmianie na dysku", t2 != t && t2.FilePath == t.FilePath && t2.Canvas.CurrentPage == 7, t2.Canvas.CurrentPage);
            using (FileStream fs = new FileStream(P("tekst.pdf"), FileMode.Open, System.IO.FileAccess.ReadWrite, FileShare.None)) Check("plik nie jest blokowany", true, null);

            m.Open(P("zażółć gęślą – kopia (1).pdf"), null);
            Check("polska nazwa pliku", WaitFor(delegate { return tabs.Items.Count == 6; }, 5000), null);

            while (tabs.Items.Count > 0) { Call(m, "CloseTab", tabs.Items[0]); Wait(30); }
            Wait(300); Shot(w, "13_start_ostatnie");
            m.Open(P("tekst.pdf"), null); WaitFor(delegate { return tabs.Items.Count == 1; }, 5000); Wait(700);
            Check("zapamietana strona", ((DocTab)tabs.SelectedItem).Canvas.CurrentPage == 7, ((DocTab)tabs.SelectedItem).Canvas.CurrentPage);

            // okno drukowania
            w.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate
            {
                Wait(700);
                foreach (Window x in app.Windows) if (x != w) { Shot(x, "14_druk"); x.Close(); }
            }));
            Printing.Ask(w, ((DocTab)tabs.SelectedItem).Doc, 0);
            Check("brak nieobsluzonych wyjatkow", crash == null, crash);
            w.Close();
            Settings.Recent.Clear(); Settings.Load();
            Check("ustawienia zapisane", Settings.Recent.Count >= 6 && Settings.Recent[0].Page == 7, Settings.Recent.Count);
        }

        static string BoxText(PageInfo i, List<Box> b)
        {
            if (b.Count == 0) return "";
            string s = "";
            for (int k = 0; k < i.Boxes.Length; k++)
            {
                if (i.Boxes[k].Empty) continue;
                double cx = (i.Boxes[k].L + i.Boxes[k].R) / 2, cy = (i.Boxes[k].T + i.Boxes[k].B) / 2;
                foreach (Box x in b) if (cx > x.L && cx < x.R && cy > x.T && cy < x.B) { s += i.Text[k]; break; }
            }
            return s.Trim();
        }
    }
}
