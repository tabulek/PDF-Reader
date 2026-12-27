// Testy edycji przez okno programu: te same funkcje, ktore wywoluje mysz i klawiatura.
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CzytnikPDF
{
    static partial class Testy
    {
        static void Drag(PdfCanvas c, params Point[] p)
        {
            Call(c, "EditDown", p[0], 1);
            if (c.Tool == Tool.Select) Wait(150); // na wskazanie elementu; przy rysowaniu czekanie wpuszcza polozenie prawdziwej myszy
            object pen = Get<object>(c, "drawing");
            if (pen != null)
            {
                // Przechwycenie myszy zglasza od razu polozenie prawdziwego kursora, ktory w tescie jest gdzie indziej niz p[0].
                List<Point> l = (List<Point>)pen.GetType().GetField("Points").GetValue(pen);
                int page;
                c.Center(out page);
                Point real = System.Windows.Input.Mouse.GetPosition(c), a = c.ToScreen(page, new Point(0, 0)), b = c.ToScreen(page, new Point(t0(c, page).Width, t0(c, page).Height));
                real = new Point(Math.Max(a.X, Math.Min(b.X, real.X)), Math.Max(a.Y, Math.Min(b.Y, real.Y)));
                if (l.Count > 1) Check("dodatkowy punkt to prawdziwy kursor", l.Count == 2 && (c.ToScreen(page, l[1]) - real).Length < 60, c.ToScreen(page, l[1]) + " / " + real);
                if (l.Count > 1) l.RemoveRange(1, l.Count - 1);
            }
            for (int i = 1; i < p.Length; i++) Call(c, "EditMove", p[i]);
            Call(c, "EditUp", p[p.Length - 1]);
        }

        static Size t0(PdfCanvas c, int page) { return Get<Size[]>(c, "sizes")[page]; }

        static Point Scr(DocTab t, int page, string text) { return t.Canvas.ToScreen(page, At(t.Doc, page, text)); }

        static bool Idle(DocTab t) { Wait(30); bool ok = WaitFor(delegate { return !t.Busy; }, 8000); Wait(120); return ok; }

        static TextBox InlineBox(MainWindow m)
        {
            object i = Get<object>(m, "inline");
            return i == null ? null : Get<TextBox>(i, "Box");
        }

        static DocTab OpenTab(MainWindow m, ListBox tabs, string file)
        {
            int n = tabs.Items.Count;
            m.Open(file, null);
            WaitFor(delegate { return tabs.Items.Count == n + 1; }, 5000);
            Wait(900);
            return (DocTab)tabs.SelectedItem;
        }

        static void Edytor()
        {
            Application app = App.CreateApplication();
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            Exception crash = null;
            app.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e) { crash = e.Exception; e.Handled = true; Console.WriteLine(e.Exception); };
            Settings.Theme = "jasny"; App.ApplyTheme();
            MainWindow m = new MainWindow();
            Window w = m.W;
            w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = -4000; w.Top = 0; w.ShowInTaskbar = false; w.ShowActivated = false;
            w.Width = 1180; w.Height = 860; w.Show();
            ListBox tabs = Get<ListBox>(m, "tabList"), thumbs = Get<ListBox>(m, "thumbs");
            TextBlock toast = Get<TextBlock>(m, "toastText");
            string file = P("tekst.pdf");
            byte[] orig = File.ReadAllBytes(file);
            DocTab t = OpenTab(m, tabs, file);
            PdfCanvas c = t.Canvas;

            Call(m, "ToggleEdit"); Wait(300);
            Check("pasek edycji", ((UIElement)w.FindName("editBar")).IsVisible && c.Tool == Tool.Select, null);

            // poprawienie istniejacego tekstu dwuklikiem
            Point pt = Scr(t, 0, "Rozdział 1");
            Call(c, "EditDown", pt, 1); Wait(200); Call(c, "EditUp", pt); Wait(200);
            Check("klikniecie zaznacza tekst", c.Sel != null && c.Sel.Text == "Rozdział 1", c.Sel == null ? "nic" : c.Sel.Text);
            Shot(w, "20_zaznaczony_tekst");
            Call(c, "EditDown", pt, 2); Call(c, "EditUp", pt); Wait(400);
            Check("dwuklik otwiera pole", InlineBox(m) != null && InlineBox(m).Text == "Rozdział 1", null);
            if (InlineBox(m) != null) InlineBox(m).Text = "Rozdział 7 – źródła";
            Wait(100); Shot(w, "21_poprawianie");
            Call(m, "CommitInline"); Idle(t);
            Check("poprawiony naglowek", t.Doc.GetInfo(0).Text.Contains("Rozdział 7 – źródła") && t.Dirty && t.Title.StartsWith("●"), t.Title);

            // nowy tekst
            Call(m, "SetTool", Tool.Text); Wait(100);
            Call(c, "EditDown", c.ToScreen(0, new Point(100, 450)), 1); Wait(400);
            Check("pole nowego tekstu", InlineBox(m) != null, null);
            InlineBox(m).Text = "Dopisana uwaga\nw dwóch wierszach";
            ((ComboBox)w.FindName("eSize")).SelectedItem = "18"; ((ComboBox)w.FindName("eFont")).SelectedItem = "Times New Roman"; Wait(150);
            Shot(w, "22_nowy_tekst");
            TextBox ib = InlineBox(m);
            Check("pole miesci sie w oknie", ib.TranslatePoint(new Point(0, ib.ActualHeight), c).Y <= c.ActualHeight, null);
            Call(m, "CommitInline"); Idle(t); Wait(300);
            Shot(w, "23_po_dopisaniu");
            ObjInfo o = t.Doc.Hit(0, At(t.Doc, 0, "Dopisana"), 1);
            Check("dopisany tekst", o != null && o.Text == "Dopisana uwaga\nw dwóch wierszach" && o.Style.Size == 18 && o.Style.Font == "Times New Roman" && Math.Abs(o.Area.L - 100) < 3 && o.Area.T > 435 && o.Area.T < 455, o == null ? "nic" : o.Area.L + "," + o.Area.T);
            Call(c, "EditDown", c.ToScreen(0, new Point(100, 550)), 1); Wait(300);
            InlineBox(m).Text = "日本";
            Call(m, "CommitInline"); Wait(200);
            Check("nieznany znak nie kasuje wpisanego tekstu", InlineBox(m) != null && toast.Text.Contains("nie ma znaku"), toast.Text);
            Call(m, "Escape"); Wait(100);
            Check("Esc zamyka pole", InlineBox(m) == null, null);

            // przenoszenie, skalowanie, kolor, usuwanie
            Call(m, "SetTool", Tool.Select);
            pt = Scr(t, 0, "Dopisana");
            Drag(c, pt, pt + new Vector(20, 10), pt + new Vector(100, 60)); Idle(t);
            Check("przeciagniecie", c.Sel != null && Math.Abs(c.Sel.Area.L - o.Area.L - 100 / c.Scale) < 1.5 && Math.Abs(c.Sel.Area.T - o.Area.T - 60 / c.Scale) < 1.5, c.Sel == null ? "nic" : c.Sel.Area.L + " z " + o.Area.L);
            if (c.Sel != null)
            {
                double w0 = c.Sel.Area.R - c.Sel.Area.L;
                Rect r = c.ToScreen(0, c.Sel.Area);
                Drag(c, r.BottomRight, r.BottomRight + new Vector(r.Width / 2, 5)); Idle(t);
                Check("skalowanie za naroznik", c.Sel != null && Math.Abs((c.Sel.Area.R - c.Sel.Area.L) / w0 - 1.5) < 0.03 && c.Sel.Style.Size == 27, c.Sel == null ? "nic" : c.Sel.Style.Size + "");
                Call(m, "PickColor", Color.FromRgb(200, 0, 0)); Idle(t);
                Check("kolor zaznaczonego tekstu", c.Sel != null && c.Sel.Color == Color.FromRgb(200, 0, 0), null);
                Wait(300); Shot(w, "24_przeniesiony");
                float before = c.Sel.Area.L;
                Call(c, "Nudge", System.Windows.Input.Key.Right, 10.0); Idle(t);
                Check("strzalka przesuwa", c.Sel != null && Math.Abs(c.Sel.Area.L - before - 10) < 0.6, null);
                ((Action)Call(m, "DeleteKey"))(); Idle(t);
                Check("usuniecie elementu", !t.Doc.GetInfo(0).Text.Contains("Dopisana") && c.Sel == null, null);
            }

            // rysowanie i zakreslanie
            int undo = t.Undo.Count;
            foreach (Tool k in new[] { Tool.Rect, Tool.Arrow, Tool.Line, Tool.Cover })
            {
                Call(m, "SetTool", k);
                double y = 480 + 45 * (int)(k - Tool.Rect);
                Drag(c, c.ToScreen(0, new Point(80, y)), c.ToScreen(0, new Point(200, y + 15)), c.ToScreen(0, new Point(260, y + 30))); Idle(t);
            }
            Call(m, "SetTool", Tool.Pen);
            List<Point> wave = new List<Point>();
            for (int i = 0; i <= 60; i++) wave.Add(c.ToScreen(0, new Point(320 + i * 3, 520 + 25 * Math.Sin(i / 5.0))));
            Drag(c, wave.ToArray()); Idle(t);
            Check("rysunki", t.Undo.Count == undo + 5, t.Undo.Count - undo);
            Box pen = t.Doc.Last(0).Area;
            Check("rysunek odreczny bez obcych punktow", pen.L > 315 && pen.R < 505 && pen.T > 490 && pen.B < 550, pen.L + "-" + pen.R + ", " + pen.T + "-" + pen.B);
            Call(m, "SetTool", Tool.Highlight);
            PageInfo pi = t.Doc.GetInfo(0);
            int q = pi.Text.IndexOf("zaznaczanie");
            SetSel(c, 0, q, 0, q + 60);
            Call(c, "MarkupDone"); Idle(t); Wait(300);
            Check("zakreslenie zaznaczenia", t.Doc.Hit(0, At(t.Doc, 0, "zaznaczanie"), 1).Annot && !c.HasSelection, null);
            Shot(w, "25_rysunki");
            Call(m, "SetTool", Tool.Select); Wait(100); Call(m, "ToggleNight"); Settings.Theme = "ciemny"; Call(m, "ThemeChanged"); Wait(600); Shot(w, "26_noc");
            Call(m, "ToggleNight"); Settings.Theme = "jasny"; Call(m, "ThemeChanged");

            // cofanie do poczatku i z powrotem
            int steps = t.Undo.Count;
            string last = t.Doc.GetInfo(0).Text;
            for (int i = 0; i < steps; i++) { Call(m, "Step", true); Idle(t); }
            Check("cofniecie wszystkiego", !t.Dirty && t.Undo.Count == 0 && t.Doc.GetInfo(0).Text.Contains("Rozdział 1") && Same(t.Doc.OriginalBytes(), orig) && !t.Title.StartsWith("●"), steps + " krokow");
            for (int i = 0; i < steps; i++) { Call(m, "Step", false); Idle(t); }
            Check("ponowienie wszystkiego", t.Dirty && t.Doc.GetInfo(0).Text == last, null);

            // strony
            thumbs.SelectedItems.Clear(); thumbs.SelectedItems.Add(t.Thumbs[2]); thumbs.SelectedItems.Add(t.Thumbs[3]); Wait(100);
            Check("zaznaczone strony", string.Join(",", (List<int>)Call(m, "TargetPages", t)) == "2,3", null);
            Call(m, "MovePages", t, new List<int> { 2, 3 }, 0); Idle(t); Wait(500);
            Check("przeniesienie zaznaczonych stron", t.Doc.GetInfo(0).Text.Contains("unikat03") && t.Doc.GetInfo(2).Text.Contains("unikat01") && c.CurrentPage == 0 && thumbs.SelectedItems.Count == 2, thumbs.SelectedItems.Count);
            Call(m, "TurnPages", t, new List<int> { 0 }, 1); Idle(t);
            Call(m, "DeletePages", t, new List<int> { 1 }); Idle(t); Wait(700);
            Check("strony w oknie", t.Thumbs.Count == 11 && t.Doc.PageCount == 11 && Get<TextBlock>(m, "lPages").Text == "z 11", Get<TextBlock>(m, "lPages").Text);
            t.Thumbs[1].Mark = -1; Wait(50); Shot(w, "27_strony"); t.Thumbs[1].Mark = 0;
            string one = t.Doc.GetInfo(1).Text;
            t.Canvas.GoToPage(1, -1); Wait(200);
            DropOn(thumbs, t, 0, -1); Idle(t); Wait(300);
            Check("przeciagniecie miniatury", t.Doc.GetInfo(0).Text == one && c.CurrentPage == 0, null);
            Call(m, "Step", true); Idle(t); Wait(200);
            Call(m, "InsertFile", t, P("mieszany.pdf"), 11); WaitFor(delegate { return t.Doc.PageCount == 14; }, 5000); Idle(t);
            Check("wstawienie pliku", t.Thumbs.Count == 14 && c.CurrentPage == 11, t.Thumbs.Count);

            // skroty klawiszowe
            Press(m, System.Windows.Input.Key.Z, 2); Idle(t);
            Check("Ctrl+Z", t.Doc.PageCount == 11, t.Doc.PageCount);
            Press(m, System.Windows.Input.Key.Z, 6); Idle(t);
            Check("Ctrl+Shift+Z", t.Doc.PageCount == 14, t.Doc.PageCount);
            Press(m, System.Windows.Input.Key.Z, 2); Idle(t); Press(m, System.Windows.Input.Key.Y, 2); Idle(t);
            Check("Ctrl+Y", t.Doc.PageCount == 14, t.Doc.PageCount);
            Check("przy pisaniu klawisze naleza do pola", Call(m, "KeyAction", System.Windows.Input.Key.Z, (System.Windows.Input.ModifierKeys)2, true) == null
                && Call(m, "KeyAction", System.Windows.Input.Key.Delete, (System.Windows.Input.ModifierKeys)0, true) == null, null);
            Press(m, System.Windows.Input.Key.E, 2); Wait(100);
            Check("Ctrl+E wylacza", c.Tool == Tool.Read, c.Tool);
            Press(m, System.Windows.Input.Key.E, 2); Wait(100);
            Check("Ctrl+E wlacza", c.Tool == Tool.Select, c.Tool);

            // zapis
            Press(m, System.Windows.Input.Key.S, 2); Idle(t);
            Check("zapis", !t.Dirty && !Same(File.ReadAllBytes(file), orig), toast.Text);
            Call(m, "CheckChanged"); Wait(500);
            Check("wlasny zapis nie przeladowuje karty", tabs.SelectedItem == t, null);
            using (PdfDoc d = PdfDoc.Open(file, null)) Check("zapisany plik", d.PageCount == 14 && d.GetInfo(1).Text.Contains("Rozdział 7 – źródła") && d.PageSizes[0].Width == 842, d.PageCount);
            Call(m, "Step", true); Idle(t);
            Check("cofniecie po zapisie = niezapisane zmiany", t.Dirty && t.Doc.PageCount == 11, null);
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddMinutes(1));
            Call(m, "CheckChanged"); Wait(500);
            Check("zmiana na dysku nie kasuje edycji", tabs.SelectedItem == t && t.Dirty && t.DiskChanged && toast.Text.Contains("inny program"), toast.Text);

            // formularz wypelnia sie bez wlaczania edycji
            Call(m, "SetTool", Tool.Read);
            DocTab f = OpenTab(m, tabs, P("formularz.pdf"));
            PageInfo fi = f.Doc.GetInfo(0);
            Point fp = f.Canvas.ToScreen(0, new Point((fi.Fields[0].Area.L + fi.Fields[0].Area.R) / 2, (fi.Fields[0].Area.T + fi.Fields[0].Area.B) / 2));
            Call(f.Canvas, "EditDown", fp, 1); Call(f.Canvas, "EditUp", fp); Wait(300);
            Check("klikniecie pola formularza", InlineBox(m) != null && InlineBox(m).Text == "WPISANE POLE", null);
            Shot(w, "28_formularz_pole");
            if (InlineBox(m) != null) InlineBox(m).Text = "Grażyna";
            Call(m, "NextField", Get<object>(m, "inline"), 1); Idle(f); Wait(400);
            Check("Tab przechodzi do nastepnego pola", InlineBox(m) != null && f.Doc.GetInfo(0).Fields[0].Value == "Grażyna", f.Doc.GetInfo(0).Fields[0].Value);
            Call(m, "CancelInline");
            fp = f.Canvas.ToScreen(0, new Point((fi.Fields[1].Area.L + fi.Fields[1].Area.R) / 2, (fi.Fields[1].Area.T + fi.Fields[1].Area.B) / 2));
            Call(f.Canvas, "EditDown", fp, 1); Call(f.Canvas, "EditUp", fp); Idle(f); Wait(300);
            Check("pole wyboru", f.Doc.GetInfo(0).Fields[1].Checked, null);
            Shot(w, "29_formularz");

            // skan: zakreslanie prostokatem; chroniony plik: odmowa
            DocTab s2 = OpenTab(m, tabs, P("skan.pdf"));
            Call(m, "SetTool", Tool.Highlight);
            Drag(s2.Canvas, s2.Canvas.ToScreen(0, new Point(60, 120)), s2.Canvas.ToScreen(0, new Point(300, 140))); Idle(s2); Wait(300);
            Check("zakreslenie na skanie", s2.Doc.Hit(0, new Point(100, 130), 1).Annot, null);
            Call(m, "SetTool", Tool.Select);
            string img = P("podpis.png");
            Call(m, "InsertImage", s2, new Func<ImageData>(delegate { return ImageData.FromFile(img); })); Idle(s2); Wait(400);
            Check("wstawiony obraz jest zaznaczony", s2.Canvas.Sel != null && s2.Canvas.Sel.Kind == "obraz", s2.Canvas.Sel == null ? "nic" : s2.Canvas.Sel.Kind);
            Shot(w, "30_skan_obraz");
            w.Width = 900; Call(m, "SetTool", Tool.Text); Wait(400); Shot(w, "31_waskie_okno");
            foreach (string n in new[] { "bSide", "tFind", "eBold", "ePages", "eUndo", "eRedo", "eSave" })
            {
                FrameworkElement b = (FrameworkElement)w.FindName(n);
                FrameworkElement root = (FrameworkElement)w.Content;
                Rect r = b.TransformToAncestor(root).TransformBounds(new Rect(b.RenderSize));
                Rect clip = LayoutInformation.GetLayoutClip(b) == null ? Rect.Empty : LayoutInformation.GetLayoutClip(b).Bounds;
                Check("900 px: " + n, r.Left >= 0 && r.Right <= root.ActualWidth && clip.IsEmpty, r);
            }
            w.Width = 1180;

            // zamykanie z niezapisanymi zmianami
            int asked = 0;
            m.AskSave = delegate { asked++; return MessageBoxResult.Cancel; };
            Call(m, "CloseTab", f); Wait(200);
            Check("anulowanie zostawia karte", asked == 1 && tabs.Items.Contains(f), asked);
            w.Close(); Wait(300);
            Check("anulowanie zostawia okno", w.IsVisible && asked == 2, asked);
            m.AskSave = delegate { asked++; return MessageBoxResult.Yes; };
            Call(m, "CloseTab", f); WaitFor(delegate { return !tabs.Items.Contains(f); }, 4000);
            using (PdfDoc d = PdfDoc.Open(P("formularz.pdf"), null)) Check("zapis przy zamykaniu", d.GetInfo(0).Fields[0].Value == "Grażyna", null);
            bool closed = false; w.Closed += delegate { closed = true; };
            m.AskSave = delegate { asked++; return MessageBoxResult.No; };
            w.Close(); WaitFor(delegate { return closed; }, 4000);
            Check("zamkniecie bez zapisu", closed && asked == 5, asked);
            using (PdfDoc d = PdfDoc.Open(file, null)) Check("odrzucone zmiany nie trafily do pliku", d.PageCount == 14, d.PageCount);
            Check("brak nieobsluzonych wyjatkow", crash == null, crash);
        }

        /// Upuszcza zaznaczone strony na miniature; side: -1 gorna polowa, 1 dolna.
        static void DropOn(ListBox thumbs, DocTab t, int target, int side)
        {
            ListBoxItem li = (ListBoxItem)thumbs.ItemContainerGenerator.ContainerFromIndex(target);
            Point p = new Point(li.ActualWidth / 2, side < 0 ? 10 : li.ActualHeight - 10);
            foreach (RoutedEvent ev in new[] { DragDrop.DragOverEvent, DragDrop.DropEvent })
            {
                DragEventArgs a = (DragEventArgs)Activator.CreateInstance(typeof(DragEventArgs), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null,
                    new object[] { new DataObject("CzytnikPDF.Strony", t), DragDropKeyStates.None, DragDropEffects.Move, li, p }, null);
                a.RoutedEvent = ev;
                li.RaiseEvent(a);
            }
        }

        static void Press(MainWindow m, System.Windows.Input.Key k, int mod)
        {
            Action a = (Action)Call(m, "KeyAction", k, (System.Windows.Input.ModifierKeys)mod, false);
            Check("klawisz " + k + "/" + mod + " ma polecenie", a != null, null);
            if (a != null) a();
        }

        static void SetSel(PdfCanvas c, int p1, int i1, int p2, int i2)
        {
            foreach (KeyValuePair<string, int> kv in new Dictionary<string, int> { { "aPage", p1 }, { "aIdx", i1 }, { "fPage", p2 }, { "fIdx", i2 } })
                typeof(PdfCanvas).GetField(kv.Key, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(c, kv.Value);
        }
    }
}
