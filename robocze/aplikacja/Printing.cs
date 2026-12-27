// Drukowanie: okno wyboru i wysylanie stron. Tryb 1:1 zachowuje wymiary z dokumentu.
using System;
using System.Collections.Generic;
using System.Drawing.Printing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using G = System.Drawing;

namespace CzytnikPDF
{
    class PrintOptions
    {
        public PrinterSettings Printer;
        public PageSettings Page;
        public List<int> Pages;
        public bool RealSize, Gray;
        public int Dpi = 300;
    }

    static class Printing
    {
        [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool OpenPrinter(string name, out IntPtr handle, IntPtr defaults);
        [DllImport("winspool.drv")] static extern bool ClosePrinter(IntPtr handle);
        [DllImport("winspool.drv", CharSet = CharSet.Unicode)]
        static extern int DocumentProperties(IntPtr hwnd, IntPtr printer, string device, IntPtr devOut, IntPtr devIn, int mode);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr h);
        [DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr h);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalFree(IntPtr h);

        /// Okno ustawien sterownika drukarki.
        static void ShowDriverDialog(IntPtr owner, PrinterSettings ps, PageSettings page)
        {
            IntPtr printer;
            if (!OpenPrinter(ps.PrinterName, out printer, IntPtr.Zero)) return;
            IntPtr hIn = ps.GetHdevmode(page), outMem = IntPtr.Zero;
            try
            {
                IntPtr pIn = GlobalLock(hIn);
                int size = DocumentProperties(owner, printer, ps.PrinterName, IntPtr.Zero, IntPtr.Zero, 0);
                if (size > 0)
                {
                    outMem = Marshal.AllocHGlobal(size);
                    const int In = 8, Prompt = 4, Out = 2;
                    if (DocumentProperties(owner, printer, ps.PrinterName, outMem, pIn, In | Prompt | Out) == 1)
                    {
                        // SetHdevmode oczekuje uchwytu; AllocHGlobal zwraca pamiec stala, ktora jest zarazem uchwytem.
                        ps.SetHdevmode(outMem);
                        page.SetHdevmode(outMem);
                    }
                }
                GlobalUnlock(hIn);
            }
            finally
            {
                if (outMem != IntPtr.Zero) Marshal.FreeHGlobal(outMem);
                GlobalFree(hIn);
                ClosePrinter(printer);
            }
        }

        public static List<int> ParseRange(string text, int count)
        {
            List<int> list = new List<int>();
            foreach (string raw in text.Split(',', ';'))
            {
                string p = raw.Trim();
                if (p.Length == 0) continue;
                int a, b;
                int dash = p.IndexOf('-');
                if (dash < 0)
                {
                    if (!int.TryParse(p, out a)) return null;
                    b = a;
                }
                else
                {
                    string l = p.Substring(0, dash).Trim(), r = p.Substring(dash + 1).Trim();
                    a = 1; b = count;
                    if (l.Length > 0 && !int.TryParse(l, out a)) return null;
                    if (r.Length > 0 && !int.TryParse(r, out b)) return null;
                }
                if (a < 1 || b > count || a > b) return null;
                for (int i = a; i <= b; i++) list.Add(i - 1);
            }
            return list.Count == 0 ? null : list;
        }

        public static PrintOptions Ask(Window owner, PdfDoc doc, int currentPage)
        {
            Window w = (Window)App.LoadXaml("Print.xaml");
            w.Owner = owner;
            w.SourceInitialized += delegate { App.DarkTitle(w); };
            ComboBox printer = (ComboBox)w.FindName("printer"), duplex = (ComboBox)w.FindName("duplex"),
                color = (ComboBox)w.FindName("color"), quality = (ComboBox)w.FindName("quality");
            RadioButton cur = (RadioButton)w.FindName("cur"), range = (RadioButton)w.FindName("range"), real = (RadioButton)w.FindName("real");
            TextBox rangeText = (TextBox)w.FindName("rangeText"), copies = (TextBox)w.FindName("copies");
            TextBlock err = (TextBlock)w.FindName("err");
            Button ok = (Button)w.FindName("ok"), props = (Button)w.FindName("props");

            foreach (string s in new[] { L.T("Nie"), L.T("Długa krawędź"), L.T("Krótka krawędź") }) duplex.Items.Add(s);
            foreach (string s in new[] { L.T("Kolorowo"), L.T("Odcienie szarości") }) color.Items.Add(s);
            foreach (string s in new[] { L.T("Normalna (300 dpi)"), L.T("Wysoka (600 dpi)") }) quality.Items.Add(s);
            color.SelectedIndex = 0; quality.SelectedIndex = 0; duplex.SelectedIndex = 0;

            PrinterSettings ps = new PrinterSettings();
            PageSettings page = new PageSettings(ps);
            string def = ps.PrinterName;
            foreach (string s in PrinterSettings.InstalledPrinters) printer.Items.Add(s);

            Action load = delegate
            {
                if (printer.SelectedItem == null) return;
                ps = new PrinterSettings { PrinterName = (string)printer.SelectedItem };
                page = new PageSettings(ps);
                duplex.IsEnabled = ps.CanDuplex;
                duplex.SelectedIndex = !ps.CanDuplex ? 0 : ps.Duplex == Duplex.Vertical ? 1 : ps.Duplex == Duplex.Horizontal ? 2 : 0;
                color.IsEnabled = ps.SupportsColor;
                color.SelectedIndex = ps.SupportsColor ? 0 : 1;
            };
            printer.SelectionChanged += delegate { load(); };
            printer.SelectedItem = def;
            if (printer.SelectedItem == null && printer.Items.Count > 0) printer.SelectedIndex = 0;
            if (printer.Items.Count == 0)
            {
                ok.IsEnabled = props.IsEnabled = false;
                err.Text = L.T("Nie znaleziono żadnej drukarki."); err.Visibility = Visibility.Visible;
            }
            rangeText.GotKeyboardFocus += delegate { range.IsChecked = true; };
            props.Click += delegate
            {
                ShowDriverDialog(new WindowInteropHelper(w).Handle, ps, page);
                copies.Text = ps.Copies.ToString();
                if (ps.CanDuplex) duplex.SelectedIndex = ps.Duplex == Duplex.Vertical ? 1 : ps.Duplex == Duplex.Horizontal ? 2 : 0;
                if (ps.SupportsColor) color.SelectedIndex = page.Color ? 0 : 1;
            };

            PrintOptions result = null;
            ok.Click += delegate
            {
                string problem = null;
                List<int> pages = new List<int>();
                int n;
                if (cur.IsChecked == true) pages.Add(currentPage);
                else if (range.IsChecked == true)
                {
                    pages = ParseRange(rangeText.Text, doc.PageCount);
                    if (pages == null) problem = L.F("Podaj strony od 1 do {0}, na przykład 1-3, 5.", doc.PageCount);
                }
                else for (int i = 0; i < doc.PageCount; i++) pages.Add(i);
                if (!int.TryParse(copies.Text, out n) || n < 1 || n > 999) problem = L.T("Liczba kopii musi być od 1 do 999.");
                if (problem != null) { err.Text = problem; err.Visibility = Visibility.Visible; return; }

                ps.Copies = (short)n;
                if (n > 1) ps.Collate = true;
                if (ps.CanDuplex) ps.Duplex = duplex.SelectedIndex == 1 ? Duplex.Vertical : duplex.SelectedIndex == 2 ? Duplex.Horizontal : Duplex.Simplex;
                page.Color = color.SelectedIndex == 0;
                result = new PrintOptions();
                result.Printer = ps; result.Page = page; result.Pages = pages;
                result.RealSize = real.IsChecked == true;
                result.Gray = color.SelectedIndex == 1;
                result.Dpi = quality.SelectedIndex == 1 ? 600 : 300;
                w.DialogResult = true;
            };
            w.ShowDialog();
            return result;
        }

        /// Drukuje poza watkiem interfejsu. "progress" dostaje numer kolejnej strony (od 1).
        public static Task Run(PdfDoc doc, PrintOptions o, Action<int> progress)
        {
            return Task.Run(delegate
            {
                using (PrintDocument pd = new PrintDocument())
                {
                    pd.PrinterSettings = o.Printer;
                    pd.DefaultPageSettings = o.Page;
                    pd.DocumentName = System.IO.Path.GetFileName(doc.FilePath);
                    pd.PrintController = new StandardPrintController();
                    int i = 0;
                    pd.QueryPageSettings += delegate(object s, QueryPageSettingsEventArgs e)
                    {
                        Size z = doc.PageSizes[o.Pages[i]];
                        e.PageSettings.Landscape = z.Width > z.Height;
                    };
                    pd.PrintPage += delegate(object s, PrintPageEventArgs e)
                    {
                        progress(i + 1);
                        DrawPage(doc, o, o.Pages[i], e);
                        i++;
                        e.HasMorePages = i < o.Pages.Count;
                    };
                    pd.Print();
                }
            });
        }

        static void DrawPage(PdfDoc doc, PrintOptions o, int index, PrintPageEventArgs e)
        {
            // Jednostka rysowania: 1/100 cala. Poczatek ukladu lezy w rogu obszaru zadruku, nie kartki.
            Size z = doc.PageSizes[index];
            double w = z.Width / 72 * 100, h = z.Height / 72 * 100;
            double hx = e.PageSettings.HardMarginX, hy = e.PageSettings.HardMarginY;
            G.RectangleF area = e.Graphics.VisibleClipBounds;
            double x, y;
            if (o.RealSize)
            {
                x = (e.PageBounds.Width - w) / 2 - hx;
                y = (e.PageBounds.Height - h) / 2 - hy;
            }
            else
            {
                double k = Math.Min(area.Width / w, area.Height / h);
                w *= k; h *= k;
                x = area.X + (area.Width - w) / 2;
                y = area.Y + (area.Height - h) / 2;
            }
            double dpi = o.Dpi;
            double pixels = w / 100 * dpi * h / 100 * dpi;
            const double Max = 60e6;
            if (pixels > Max) dpi *= Math.Sqrt(Max / pixels);
            int pw = Math.Max(1, (int)Math.Round(w / 100 * dpi)), ph = Math.Max(1, (int)Math.Round(h / 100 * dpi));
            using (G.Bitmap b = doc.RenderForPrint(index, pw, ph, 0, o.Gray))
            {
                e.Graphics.InterpolationMode = G.Drawing2D.InterpolationMode.HighQualityBicubic;
                e.Graphics.PixelOffsetMode = G.Drawing2D.PixelOffsetMode.Half;
                e.Graphics.DrawImage(b, new G.RectangleF((float)x, (float)y, (float)w, (float)h));
            }
        }
    }
}
