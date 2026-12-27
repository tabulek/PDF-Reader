// Okno glowne, czesc edycyjna: pasek narzedzi, wykonywanie zmian, cofanie, zapis, strony, formularze.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using Path = System.IO.Path;

namespace CzytnikPDF
{
    partial class DocTab
    {
        /// Stan dokumentu do cofniecia. Page = strona, ktorej dotyczyla zmiana, albo -1 dla zmian w ukladzie stron.
        public class State { public int Id, Page; public byte[] Data; public string What; }

        public readonly List<State> Undo = new List<State>(), Redo = new List<State>();
        public int StateId, SavedId, LastId;
        public bool Untouched = true, DiskChanged, SignatureOk;
        public readonly SemaphoreSlim Gate = new SemaphoreSlim(1, 1);
        public int Waiting;
        public bool Busy { get { return Waiting > 0; } }
        public bool Dirty { get { return StateId != SavedId; } }
    }

    partial class MainWindow
    {
        const long UndoBytes = 600L * 1024 * 1024;
        static readonly double[] Widths = { 0.5, 1, 2, 3, 5, 8, 12 };
        static readonly double[] Sizes = { 6, 7, 8, 9, 10, 11, 12, 14, 16, 18, 20, 24, 28, 36, 48, 72 };
        static readonly string[] Colors_ = { "#000000", "#FFFFFF", "#D01C24", "#E87400", "#FFD800", "#2E9E3F", "#0A5EA8", "#1A2FCF", "#8A2BB8", "#7A7A7A" };
        static readonly string[] ColorNames = { "Czarny", "Biały", "Czerwony", "Pomarańczowy", "Żółty", "Zielony", "Niebieski", "Atramentowy", "Fioletowy", "Szary" };

        Tool tool = Tool.Read;
        readonly Dictionary<Tool, ToggleButton> toolButtons = new Dictionary<Tool, ToggleButton>();
        readonly Dictionary<Tool, Color> colors = new Dictionary<Tool, Color>();
        readonly TextStyle style = new TextStyle();
        double inkWidth = 2;
        ComboBox eWidth, eFont, eSize;
        ToggleButton eBold, bEdit;
        Ellipse eSwatch;
        bool closing;

        static Color C(string s) { return (Color)ColorConverter.ConvertFromString(s); }

        void WireEdit()
        {
            eWidth = F<ComboBox>("eWidth"); eFont = F<ComboBox>("eFont"); eSize = F<ComboBox>("eSize");
            eBold = F<ToggleButton>("eBold"); bEdit = F<ToggleButton>("bEdit"); eSwatch = F<Ellipse>("eSwatch");
            foreach (string n in new[] { "Select", "Text", "Highlight", "Underline", "Strike", "Pen", "Rect", "Line", "Arrow", "Cover" })
            {
                Tool t = (Tool)Enum.Parse(typeof(Tool), n);
                toolButtons[t] = F<ToggleButton>("e" + n);
                Click("e" + n, delegate { SetTool(t); });
            }
            foreach (Tool t in Enum.GetValues(typeof(Tool))) colors[t] = C("#D01C24");
            colors[Tool.Text] = Colors.Black; colors[Tool.Pen] = C("#1A2FCF"); colors[Tool.Highlight] = C("#FFD800"); colors[Tool.Cover] = Colors.White;

            foreach (double w in Widths) eWidth.Items.Add(w.ToString("0.#") + " pt");
            foreach (string f in TextStyle.Fonts) eFont.Items.Add(f);
            foreach (double z in Sizes) eSize.Items.Add(z.ToString());

            Click("bEdit", ToggleEdit);
            Click("eImage", PickImage); Click("eColor", ColorMenu); Click("ePages", delegate { Popup(PagesMenu(), F<UIElement>("ePages")); });
            Click("eUndo", delegate { Step(true); }); Click("eRedo", delegate { Step(false); });
            Click("eSave", SaveNow); Click("eDelete", delegate { Action a = DeleteKey(); if (a != null) a(); });
            eWidth.SelectionChanged += delegate { if (!syncing && eWidth.SelectedIndex >= 0) { inkWidth = Widths[eWidth.SelectedIndex]; ApplyTool(); } };
            eFont.SelectionChanged += delegate { if (!syncing && eFont.SelectedIndex >= 0) StyleTo(delegate(TextStyle s) { s.Font = TextStyle.Fonts[eFont.SelectedIndex]; }); };
            eSize.SelectionChanged += delegate { double z; if (!syncing && double.TryParse(eSize.SelectedItem as string, out z)) StyleTo(delegate(TextStyle s) { s.Size = z; }); };
            eBold.Click += delegate { bool b = eBold.IsChecked == true; StyleTo(delegate(TextStyle s) { s.Bold = b; }); };
            WireThumbs();
            W.SizeChanged += delegate { FitToolbar(); };
            FitToolbar();
        }

        /// W waskim oknie lupki +/- ustepuja miejsca wyszukiwaniu; powiekszenie zostaje pod przyciskiem z procentami.
        void FitToolbar()
        {
            bool narrow = W.ActualWidth > 0 && W.ActualWidth < 1040;
            F<UIElement>("bIn").Visibility = F<UIElement>("bOut").Visibility = Vis(!narrow);
            F<FrameworkElement>("findBox").Width = narrow ? 140 : 200;
        }

        // ---------- narzedzia ----------

        void ToggleEdit() { OnDoc(delegate(DocTab t) { SetTool(tool == Tool.Read ? Tool.Select : Tool.Read); t.Canvas.Focus(); }); SyncEdit(); }

        void SetTool(Tool v)
        {
            var _ = CommitInline();
            bool changed = v != tool;
            tool = v;
            ApplyTool();
            SyncEdit();
            if (!changed) return;
            if (v == Tool.Text) Toast(L.T("Kliknij puste miejsce, żeby pisać, albo istniejący tekst, żeby go poprawić."));
            else if (v == Tool.Select) Toast(L.T("Kliknij element, żeby go przenieść lub usunąć. Dwuklik poprawia tekst."));
            else if (v == Tool.Highlight || v == Tool.Underline || v == Tool.Strike) Toast(L.T("Przeciągnij po tekście."));
            else if (v == Tool.Cover) Toast(L.T("Prostokąt tylko zakrywa treść. Żeby usunąć ją z pliku, wskaż ją i naciśnij Delete."));
        }

        void ApplyTool()
        {
            DocTab t = Cur;
            if (t == null) return;
            t.Canvas.Tool = tool;
            t.Canvas.InkColor = colors[tool];
            t.Canvas.InkWidth = inkWidth;
        }

        bool EscapeEdit()
        {
            DocTab t = Cur;
            if (t == null || tool == Tool.Read) return false;
            if (t.Canvas.Sel != null) t.Canvas.Sel = null;
            else SetTool(tool == Tool.Select ? Tool.Read : Tool.Select);
            return true;
        }

        void SyncEdit()
        {
            DocTab t = Cur;
            // Pasek zostaje takze przy zwyklym czytaniu, dopoki sa niezapisane zmiany (np. w formularzu).
            bool on = t != null && (tool != Tool.Read || t.Dirty || inline != null);
            bEdit.IsChecked = tool != Tool.Read;
            F<UIElement>("editBar").Visibility = Vis(on && !full);
            if (t != null) W.Title = t.Title + " – " + App.Name;
            if (!on) return;
            foreach (KeyValuePair<Tool, ToggleButton> b in toolButtons) b.Value.IsChecked = b.Key == tool;
            ObjInfo sel = t.Canvas.Sel;
            bool text = tool == Tool.Text || (inline != null && inline.Field == null) || (sel != null && sel.IsText);
            bool ink = tool == Tool.Pen || tool == Tool.Rect || tool == Tool.Line || tool == Tool.Arrow;
            bool canColor = text || (tool != Tool.Read && tool != Tool.Select && tool != Tool.Cover) || (sel != null && sel.Kind == "kształt");
            F<UIElement>("eColor").Visibility = Vis(canColor);
            eWidth.Visibility = Vis(ink);
            eFont.Visibility = eSize.Visibility = eBold.Visibility = Vis(text);
            F<UIElement>("eDelete").Visibility = Vis(sel != null && inline == null);
            F<UIElement>("eUndo").IsEnabled = t.Undo.Count > 0;
            F<UIElement>("eRedo").IsEnabled = t.Redo.Count > 0;
            F<UIElement>("eSave").IsEnabled = t.Dirty || inline != null;

            TextStyle s = inline != null ? inline.Style : sel != null && sel.IsText ? sel.Style : style;
            syncing = true;
            eFont.SelectedItem = s.Font;
            string z = s.Size.ToString("0.#");
            if (!eSize.Items.Contains(z))
            {
                while (eSize.Items.Count > Sizes.Length) eSize.Items.RemoveAt(Sizes.Length);
                eSize.Items.Add(z);
            }
            eSize.SelectedItem = z;
            eBold.IsChecked = s.Bold;
            eWidth.SelectedIndex = Array.IndexOf(Widths, inkWidth);
            syncing = false;
            eSwatch.Fill = new SolidColorBrush(text ? s.Color : sel != null ? sel.Color : colors[tool]);
        }

        void ColorMenu()
        {
            ContextMenu m = new ContextMenu();
            for (int i = 0; i < Colors_.Length; i++)
            {
                Color c = C(Colors_[i]);
                StackPanel p = new StackPanel { Orientation = Orientation.Horizontal };
                p.Children.Add(new Ellipse { Width = 16, Height = 16, Fill = new SolidColorBrush(c), Stroke = Brushes.Gray, StrokeThickness = 1, Margin = new Thickness(0, 0, 10, 0) });
                p.Children.Add(new TextBlock { Text = L.T(ColorNames[i]), VerticalAlignment = VerticalAlignment.Center });
                MenuItem it = new MenuItem { Header = p };
                it.Click += delegate { PickColor(c); };
                m.Items.Add(it);
            }
            Popup(m, F<UIElement>("eColor"));
        }

        void PickColor(Color c)
        {
            DocTab t = Cur;
            if (t == null) return;
            ObjInfo sel = t.Canvas.Sel;
            if (tool == Tool.Text || inline != null || (sel != null && sel.IsText)) { StyleTo(delegate(TextStyle s) { s.Color = c; }); return; }
            if (sel != null)
            {
                Change(t, "zmianę koloru", sel, delegate(PdfDoc d) { d.SetColor(sel, c); return d.Again(sel); });
                return;
            }
            colors[tool] = c;
            ApplyTool(); SyncEdit();
        }

        /// Zmiana czcionki, rozmiaru lub koloru: we wpisywanym tekscie, w zaznaczonym albo dla nastepnego.
        void StyleTo(Action<TextStyle> set)
        {
            DocTab t = Cur;
            if (t == null) return;
            set(style);
            ObjInfo sel = t.Canvas.Sel;
            if (inline != null)
            {
                if (inline.Field == null) { set(inline.Style); inline.StyleChanged = true; PlaceInline(); }
                inline.Box.Focus();
            }
            else if (sel != null && sel.IsText)
            {
                TextStyle s = sel.Style.Clone();
                set(s);
                Change(t, "zmianę wyglądu tekstu", sel, delegate(PdfDoc d) { d.ReplaceText(sel, sel.Text, s, true); return d.Last(sel.Page); });
            }
            SyncEdit();
        }

        // ---------- wykonywanie zmian ----------

        enum Need { Modify, Annotate, Fill, Assemble }

        bool Allowed(DocTab t, Need need)
        {
            string no = null;
            PdfDoc d = t.Doc;
            if (t.Printing > 0) no = L.T("Poczekaj, aż skończy się przygotowywanie wydruku.");
            else if (d.TooBigToEdit) no = L.T("Tego pliku nie można edytować, bo ma ponad 300 MB.");
            else if (need == Need.Modify ? !d.CanModify : need == Need.Annotate ? !d.CanAnnotate : need == Need.Fill ? !d.CanFill : !d.CanAssemble)
                no = L.T("Autor tego dokumentu zablokował takie zmiany.");
            if (no != null) { Toast(no); return false; }
            if (d.Signatures > 0 && !t.SignatureOk)
            {
                if (MessageBox.Show(W, L.T("Ten dokument jest podpisany cyfrowo. Zapisanie zmian unieważni podpis.\n\nCzy mimo to chcesz go zmienić?"), App.Name,
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return false;
                t.SignatureOk = true;
            }
            return true;
        }

        /// Wykonuje zmiane w tle. Przed nia zapamietuje stan, a gdy sie nie uda, przywraca go.
        async Task<bool> Edit(DocTab t, string what, int page, Need need, Action<PdfDoc> op)
        {
            if (!Allowed(t, need)) { t.Canvas.ClearGhosts(); return false; }
            t.Waiting++;
            await t.Gate.WaitAsync();
            try
            {
                if (t.Closed) return false;
                if (readTab == t && reader.Active) reader.Stop();
                DocTab.State before = new DocTab.State { Id = t.StateId, Page = page, What = what };
                string error = null;
                bool untouched = t.Untouched;
                await Task.Run(delegate
                {
                    try { before.Data = untouched ? t.Doc.OriginalBytes() : t.Doc.Snapshot(); }
                    catch (Exception ex) { error = ex.Message; return; }
                    try { op(t.Doc); }
                    catch (Exception ex) { error = ex.Message; t.Doc.Restore(before.Data); }
                });
                if (t.Closed) return false;
                if (error != null)
                {
                    t.Canvas.ClearGhosts();
                    Refresh(t, page);
                    Toast(error);
                    return false;
                }
                t.Untouched = false;
                t.Undo.Add(before);
                t.Redo.Clear();
                t.StateId = ++t.LastId;
                Trim(t);
                Refresh(t, page);
                return true;
            }
            finally { t.Gate.Release(); t.Waiting--; }
        }

        /// Zmiana zaznaczonego elementu; po niej zaznaczony zostaje ten, ktory zwroci "op".
        async void Change(DocTab t, string what, ObjInfo o, Func<PdfDoc, ObjInfo> op)
        {
            if (t.Busy) return;
            ObjInfo now = null;
            bool ok = await Edit(t, what, o.Page, o.Annot ? Need.Annotate : Need.Modify, delegate(PdfDoc d) { now = op(d); });
            if (!t.Closed) t.Canvas.Sel = ok ? now : o;
        }

        static void Trim(DocTab t)
        {
            long sum = 0;
            for (int i = t.Undo.Count - 1; i >= 0; i--)
            {
                sum += t.Undo[i].Data.LongLength;
                if ((sum > UndoBytes && i < t.Undo.Count - 1) || t.Undo.Count - i > 200) { t.Undo.RemoveRange(0, i + 1); return; }
            }
        }

        void Refresh(DocTab t, int page)
        {
            bool structure = page < 0 || t.Thumbs.Count != t.Doc.PageCount;
            t.Canvas.Sel = null;
            t.Canvas.DocumentChanged(structure ? -1 : page);
            if (structure)
            {
                t.Thumbs = new List<ThumbItem>();
                t.KeptThumbs.Clear();
                for (int i = 0; i < t.Doc.PageCount; i++) t.Thumbs.Add(new ThumbItem(t, i));
                LoadOutline(t);
            }
            else t.Thumbs[page].Refresh();
            if (t.Query.Trim().Length > 0) Find(t, t.Query, true);
            t.TitleChanged();
            if (Cur == t) { if (structure) SyncAll(); else SyncEdit(); }
        }

        async void Step(bool undo)
        {
            DocTab t = Cur;
            if (t == null) return;
            if (inline != null) { CancelInline(); return; }
            t.Waiting++;
            await t.Gate.WaitAsync();
            try
            {
                List<DocTab.State> from = undo ? t.Undo : t.Redo, to = undo ? t.Redo : t.Undo;
                if (t.Closed || from.Count == 0 || t.Printing > 0) return;
                if (readTab == t && reader.Active) reader.Stop();
                DocTab.State s = from[from.Count - 1];
                DocTab.State now = new DocTab.State { Id = t.StateId, Page = s.Page, What = s.What };
                bool untouched = t.Untouched;
                string error = null;
                await Task.Run(delegate
                {
                    try { now.Data = untouched ? t.Doc.OriginalBytes() : t.Doc.Snapshot(); t.Doc.Restore(s.Data); }
                    catch (Exception ex) { error = ex.Message; }
                });
                if (t.Closed) return;
                if (error != null) { Toast(error); return; }
                from.RemoveAt(from.Count - 1);
                to.Add(now);
                t.StateId = s.Id;
                t.Untouched = true; // dokument jest teraz wierna kopia zapamietanych bajtow
                Refresh(t, s.Page);
                if (s.Page >= 0 && s.Page != t.Canvas.CurrentPage) t.Canvas.GoToPage(s.Page, -1);
                Toast(undo ? L.F("Cofnięto {0}.", L.T(s.What)) : L.F("Ponowiono {0}.", L.T(s.What)));
            }
            finally { t.Gate.Release(); t.Waiting--; }
        }

        // ---------- zapis ----------

        async void SaveNow() { DocTab t = Cur; if (t != null) await Save(t, t.FilePath); }

        async void SaveAs()
        {
            DocTab t = Cur;
            if (t == null) return;
            await CommitInline();
            SaveFileDialog d = new SaveFileDialog { Filter = L.T("Dokument PDF (*.pdf)|*.pdf"), FileName = Path.GetFileNameWithoutExtension(t.FilePath) + L.T(" (kopia)") + ".pdf" };
            if (d.ShowDialog(W) != true) return;
            if (string.Equals(d.FileName, t.FilePath, StringComparison.OrdinalIgnoreCase)) { await Save(t, t.FilePath); return; }
            if (FindTab(d.FileName) != null) { Toast(L.T("Ten plik jest otwarty w innej karcie. Wybierz inną nazwę.")); return; }
            if (t.Dirty) { await Save(t, d.FileName); return; }
            // Bez zmian wystarczy wierna kopia pliku.
            try { File.Copy(t.FilePath, d.FileName, true); Toast(L.T("Zapisano: ") + Path.GetFileName(d.FileName)); }
            catch (Exception ex) { MessageBox.Show(W, L.T("Nie udało się zapisać kopii.\n") + ex.Message, App.Name, MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        async Task<bool> Save(DocTab t, string path)
        {
            await CommitInline();
            if (inline != null) return false;
            bool same = string.Equals(path, t.FilePath, StringComparison.OrdinalIgnoreCase);
            if (same && !t.Dirty && !t.Busy) { Toast(L.T("Nie ma nowych zmian do zapisania.")); return true; }
            t.Waiting++;
            await t.Gate.WaitAsync();
            try
            {
                if (t.Closed) return false;
                DateTime disk = DateTime.MinValue;
                try { if (File.Exists(path)) disk = File.GetLastWriteTimeUtc(path); } catch (Exception) { }
                if (same && (t.DiskChanged || (disk != DateTime.MinValue && disk != t.Written)))
                {
                    if (MessageBox.Show(W, L.T("Ten plik został w międzyczasie zmieniony przez inny program. Zapisanie zastąpi tamte zmiany Twoimi.\n\nZapisać mimo to?"), App.Name,
                        MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return false;
                }
                int id = t.StateId;
                string error = null;
                await Task.Run(delegate { try { t.Doc.SaveTo(path); } catch (Exception ex) { error = ex.Message; } });
                if (error != null)
                {
                    MessageBox.Show(W, L.F("Nie udało się zapisać pliku:\n{0}\n\n{1}\n\nTwoje zmiany są nadal w oknie. Możesz użyć „Zapisz jako” i wybrać inne miejsce.", path, error), App.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
                try { t.Written = File.GetLastWriteTimeUtc(path); } catch (Exception) { }
                t.DiskChanged = false;
                t.FilePath = path;
                t.SavedId = id;
                t.TitleChanged();
                if (Cur == t) SyncEdit();
                Remember(t);
                Settings.Save();
                Toast(L.T("Zapisano: ") + Path.GetFileName(path));
                return true;
            }
            finally { t.Gate.Release(); t.Waiting--; }
        }

        internal Func<DocTab, MessageBoxResult> AskSave;

        /// Pyta o niezapisane zmiany. Bez zmian konczy sie od razu.
        async Task<bool> ConfirmClose(DocTab t)
        {
            if (inline != null && inline.T == t) { await CommitInline(); if (inline != null) return false; }
            if (t.Busy) { await t.Gate.WaitAsync(); t.Gate.Release(); }
            if (!t.Dirty) return true;
            tabList.SelectedItem = t;
            MessageBoxResult r = AskSave != null ? AskSave(t) : MessageBox.Show(W, L.F("Zapisać zmiany w pliku „{0}”?", Path.GetFileName(t.FilePath)), App.Name, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (r == MessageBoxResult.Cancel || r == MessageBoxResult.None) return false;
            return r == MessageBoxResult.No || await Save(t, t.FilePath);
        }

        bool HasUnsaved()
        {
            if (closing) return false;
            if (inline != null) return true;
            foreach (DocTab t in tabs) if (t.Dirty || t.Busy) return true;
            return false;
        }

        bool asking;
        async void SaveAllThenClose()
        {
            if (asking) return;
            asking = true;
            try
            {
                foreach (DocTab t in new List<DocTab>(tabs)) if (!await ConfirmClose(t)) return;
                closing = true;
                await W.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(W.Close));
            }
            finally { asking = false; closing = false; }
        }

        // ---------- zdarzenia widoku ----------

        void WireCanvas(DocTab t)
        {
            PdfCanvas c = t.Canvas;
            c.ViewChanged += delegate { if (inline != null && inline.T == t) PlaceInline(); };
            c.ObjectSelected += delegate { if (Cur == t) SyncEdit(); };
            c.Pressed += delegate { hadInline = inline != null; var _ = CommitInline(); };
            c.TextPlaced += delegate(int p, Point at) { if (!hadInline) PlaceText(t, p, at); };
            c.ObjectWanted += delegate(int p, Point at, bool edit) { Pick(t, p, at, edit); };
            c.ObjectMoved += delegate(ObjInfo o, Rect to) { Change(t, "przesunięcie", o, delegate(PdfDoc d) { d.Transform(o, to); return d.Again(o); }); };
            c.FieldClicked += delegate(int p, FieldInfo f) { FillField(t, p, f); };
            c.MarkupReady += delegate(Tool k) { MarkSelection(t, k); };
            c.Drawn += delegate(Tool k, int p, List<Point> pts) { AddDrawn(t, k, p, pts); };
        }
        bool hadInline;

        /// Odczyt w tle, po wczesniejszych zmianach.
        static async Task<T> Read<T>(DocTab t, Func<PdfDoc, T> f)
        {
            await t.Gate.WaitAsync();
            try { return await Task.Run(delegate { return f(t.Doc); }); }
            finally { t.Gate.Release(); }
        }

        async void Pick(DocTab t, int page, Point at, bool edit)
        {
            double tol = 4 / t.Canvas.Scale;
            ObjInfo o = await Read(t, delegate(PdfDoc d) { return d.Hit(page, at, tol); });
            if (t.Closed || t.Canvas.Tool != Tool.Select || t.Busy) return;
            t.Canvas.Sel = o;
            if (edit && o != null && o.IsText) EditText(t, o);
        }

        async void PlaceText(DocTab t, int page, Point at)
        {
            if (!Allowed(t, Need.Modify)) return;
            ObjInfo o = await Read(t, delegate(PdfDoc d) { return d.Hit(page, at, 1); });
            if (t.Closed || Cur != t || inline != null) return;
            if (o != null && o.IsText) { EditText(t, o); return; }
            // Klikniety punkt wypada w polowie wysokosci pierwszego wiersza.
            TextStyle s = style.Clone();
            OpenInline(new Inline { T = t, Page = page, At = at, Lift = s.LineHeight / 2, Style = s }, "");
        }

        void EditText(DocTab t, ObjInfo o)
        {
            if (!Allowed(t, Need.Modify)) return;
            t.Canvas.Sel = null;
            OpenInline(new Inline { T = t, Page = o.Page, Obj = o, Style = o.Style.Clone() }, o.Text);
        }

        async void AddDrawn(DocTab t, Tool k, int page, List<Point> pts)
        {
            Color c = colors[k];
            double w = inkWidth;
            if (k == Tool.Highlight || k == Tool.Underline || k == Tool.Strike)
            {
                Box b = new Box { L = (float)Math.Min(pts[0].X, pts[1].X), R = (float)Math.Max(pts[0].X, pts[1].X), T = (float)Math.Min(pts[0].Y, pts[1].Y), B = (float)Math.Max(pts[0].Y, pts[1].Y) };
                await Edit(t, MarkName(k), page, Need.Annotate, delegate(PdfDoc d) { d.AddMarkup(page, MarkType(k), new List<Box> { b }, c); });
                return;
            }
            bool cover = k == Tool.Cover, close = cover || k == Tool.Rect;
            List<List<Point>> lines = PdfCanvas.Shape(k, pts, w);
            await Edit(t, k == Tool.Pen ? "rysunek" : k == Tool.Rect ? "ramkę" : k == Tool.Line ? "linię" : k == Tool.Arrow ? "strzałkę" : "zakrycie", page, Need.Modify,
                delegate(PdfDoc d) { d.AddPath(page, lines, close, cover ? (Color?)null : c, w, cover ? (Color?)c : null); });
        }

        static int MarkType(Tool k) { return k == Tool.Highlight ? PdfDoc.Highlight : k == Tool.Underline ? PdfDoc.Underline : PdfDoc.StrikeOut; }
        static string MarkName(Tool k) { return k == Tool.Highlight ? "zakreślenie" : k == Tool.Underline ? "podkreślenie" : "przekreślenie"; }

        async void MarkSelection(DocTab t, Tool k)
        {
            int p1, i1, p2, i2;
            if (!t.Canvas.GetSelection(out p1, out i1, out p2, out i2)) return;
            Color c = colors[k];
            bool ok = await Edit(t, MarkName(k), p1 == p2 ? p1 : -1, Need.Annotate, delegate(PdfDoc d)
            {
                for (int p = p1; p <= p2; p++)
                {
                    List<Box> b = d.GetInfo(p).RangeBoxes(p == p1 ? i1 : 0, p == p2 ? i2 : int.MaxValue);
                    if (b.Count > 0) d.AddMarkup(p, MarkType(k), b, c);
                }
            });
            if (ok) t.Canvas.ClearSelection();
        }

        Action DeleteKey()
        {
            DocTab t = Cur;
            if (t == null) return null;
            if (thumbs.IsKeyboardFocusWithin) return delegate { DeletePages(t, TargetPages(t)); };
            ObjInfo o = t.Canvas.Sel;
            if (o == null) return null;
            return delegate { Change(t, "usunięcie", o, delegate(PdfDoc d) { d.Delete(o); return null; }); };
        }

        void FillEditContext(DocTab t, ContextMenu m)
        {
            ObjInfo o = t.Canvas.Sel;
            if (t.Canvas.HasSelection)
            {
                m.Items.Add(new Separator());
                m.Items.Add(Item(L.T("Zakreśl"), "", true, delegate { MarkSelection(t, Tool.Highlight); }));
                m.Items.Add(Item(L.T("Podkreśl"), "", true, delegate { MarkSelection(t, Tool.Underline); }));
                m.Items.Add(Item(L.T("Przekreśl"), "", true, delegate { MarkSelection(t, Tool.Strike); }));
            }
            else if (o != null)
            {
                m.Items.Add(new Separator());
                if (o.IsText) m.Items.Add(Item(L.T("Popraw tekst"), "", true, delegate { EditText(t, o); }));
                m.Items.Add(Item(L.F("Usuń {0}", L.T(o.Kind)), "Delete", true, delegate { Action a = DeleteKey(); if (a != null) a(); }));
            }
            else if (tool == Tool.Read) { m.Items.Add(new Separator()); m.Items.Add(Item(L.T("Edytuj dokument"), "Ctrl+E", true, ToggleEdit)); }
        }

        // ---------- obrazy i schowek ----------

        async void PickImage()
        {
            DocTab t = Cur;
            if (t == null || !Allowed(t, Need.Modify)) return;
            await CommitInline();
            OpenFileDialog d = new OpenFileDialog { Filter = L.T("Obrazy|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|Wszystkie pliki (*.*)|*.*") };
            if (d.ShowDialog(W) != true) return;
            await InsertImage(t, delegate { return ImageData.FromFile(d.FileName); });
        }

        async Task InsertImage(DocTab t, Func<ImageData> load)
        {
            ImageData img = null;
            try { img = await Task.Run(load); }
            catch (Exception) { Toast(L.T("Nie udało się odczytać tego obrazu.")); return; }
            if (t.Closed) return;
            int page, rot = t.Canvas.Rotation;
            Point c = t.Canvas.Center(out page);
            // 96 dpi, ale nie wiecej niz polowa strony.
            Size s = t.Doc.PageSizes[page];
            if ((rot & 1) == 1) s = new Size(s.Height, s.Width);
            double w = img.Width * 0.75, h = img.Height * 0.75, k = Math.Min(1, Math.Min(s.Width / 2 / w, s.Height / 2 / h));
            w *= k; h *= k;
            // Lewy gorny rog w ukladzie patrzacego.
            Vector half = rot == 1 ? new Vector(h / 2, -w / 2) : rot == 2 ? new Vector(-w / 2, -h / 2) : rot == 3 ? new Vector(-h / 2, w / 2) : new Vector(w / 2, h / 2);
            ObjInfo o = null;
            if (!await Edit(t, "wstawienie obrazu", page, Need.Modify, delegate(PdfDoc d) { d.AddImage(page, img, c - half, w, h, rot); o = d.Last(page); })) return;
            if (Cur == t) SetTool(Tool.Select);
            t.Canvas.Sel = o;
        }

        async void Paste()
        {
            DocTab t = Cur;
            if (t == null || !Allowed(t, Need.Modify)) return;
            ImageData img = null; string text = null;
            try
            {
                if (Clipboard.ContainsImage()) { BitmapSource b = Clipboard.GetImage(); if (b != null) img = ImageData.FromBitmap(b, false); }
                else if (Clipboard.ContainsText()) text = Clipboard.GetText();
            }
            catch (Exception) { Toast(L.T("Schowek jest zajęty przez inny program. Spróbuj ponownie.")); return; }
            if (img != null) { await InsertImage(t, delegate { return img; }); return; }
            if (string.IsNullOrWhiteSpace(text)) { Toast(L.T("W schowku nie ma obrazu ani tekstu.")); return; }
            await CommitInline();
            int page;
            Point c = t.Canvas.Center(out page);
            OpenInline(new Inline { T = t, Page = page, At = c, Style = style.Clone() }, text.TrimEnd());
        }

        // ---------- strony ----------

        List<int> TargetPages(DocTab t)
        {
            List<int> l = new List<int>();
            if (thumbs.ItemsSource == t.Thumbs) foreach (object o in thumbs.SelectedItems) l.Add(t.Thumbs.IndexOf((ThumbItem)o));
            l.RemoveAll(delegate(int i) { return i < 0; });
            if (l.Count == 0) l.Add(t.Canvas.CurrentPage);
            l.Sort();
            return l;
        }

        static string PagesName(List<int> l)
        {
            if (l.Count == 1) return L.T("strona ") + (l[0] + 1);
            List<string> s = new List<string>();
            for (int i = 0; i < l.Count; i++)
            {
                int a = i;
                while (i + 1 < l.Count && l[i + 1] == l[i] + 1) i++;
                s.Add(a == i ? (l[a] + 1).ToString() : (l[a] + 1) + "–" + (l[i] + 1));
            }
            string r = string.Join(", ", s);
            return L.T("strony ") + (r.Length > 24 ? "(" + l.Count + ")" : r);
        }

        ContextMenu PagesMenu()
        {
            ContextMenu m = new ContextMenu();
            FillPagesMenu(m);
            return m;
        }

        void FillPagesMenu(ContextMenu m)
        {
            m.Items.Clear();
            DocTab t = Cur;
            if (t == null) return;
            List<int> l = TargetPages(t);
            int first = l[0], last = l[l.Count - 1], n = t.Thumbs.Count;
            string name = PagesName(l);
            MenuItem head = Item(char.ToUpper(name[0]) + name.Substring(1), "", false, delegate { });
            m.Items.Add(head);
            m.Items.Add(new Separator());
            m.Items.Add(Item(L.T("Obróć w prawo"), "", true, delegate { TurnPages(t, l, 1); }));
            m.Items.Add(Item(L.T("Obróć w lewo"), "", true, delegate { TurnPages(t, l, -1); }));
            m.Items.Add(Item(L.T("Przenieś wyżej"), "", first > 0, delegate { MovePages(t, l, first - 1); }));
            m.Items.Add(Item(L.T("Przenieś niżej"), "", last < n - 1, delegate { MovePages(t, l, last + 2); }));
            m.Items.Add(Item(L.T("Usuń z dokumentu"), "", l.Count < n, delegate { DeletePages(t, l); }));
            m.Items.Add(new Separator());
            m.Items.Add(Item(L.T("Dodaj pustą stronę niżej"), "", true, delegate { AddBlank(t, last); }));
            m.Items.Add(Item(L.T("Wstaw niżej strony z pliku PDF…"), "", true, delegate { PickInsert(t, last + 1); }));
            m.Items.Add(new Separator());
            m.Items.Add(Item(l.Count == 1 ? L.T("Zapisz tę stronę jako nowy plik…") : L.T("Zapisz te strony jako nowy plik…"), "", true, delegate { Extract(t, l); }));
        }

        void ShowPages(DocTab t, int first, int count)
        {
            if (Cur != t) return;
            t.Canvas.GoToPage(first, -1);
            if (count < 2) return;
            syncing = true;
            thumbs.SelectedItems.Clear();
            for (int i = first; i < first + count && i < t.Thumbs.Count; i++) thumbs.SelectedItems.Add(t.Thumbs[i]);
            syncing = false;
        }

        async void TurnPages(DocTab t, List<int> l, int d)
        {
            int cur = t.Canvas.CurrentPage;
            if (await Edit(t, "obrót stron", -1, Need.Assemble, delegate(PdfDoc x) { x.RotatePages(l.ToArray(), d); }))
                ShowPages(t, l.Count > 1 && l[l.Count - 1] - l[0] == l.Count - 1 ? l[0] : cur, l[l.Count - 1] - l[0] == l.Count - 1 ? l.Count : 1);
        }

        async void MovePages(DocTab t, List<int> l, int before)
        {
            int[] a = l.ToArray();
            int to = PdfDoc.MoveTarget(a, before);
            bool same = a[a.Length - 1] - a[0] == a.Length - 1 && to == a[0];
            if (!same && await Edit(t, "przeniesienie stron", -1, Need.Assemble, delegate(PdfDoc x) { x.MovePages(a, before); })) ShowPages(t, to, a.Length);
        }

        async void DeletePages(DocTab t, List<int> l)
        {
            if (l.Count >= t.Thumbs.Count) { Toast(L.T("Dokument musi mieć przynajmniej jedną stronę.")); return; }
            if (!await Edit(t, "usunięcie stron", -1, Need.Assemble, delegate(PdfDoc x) { x.DeletePages(l.ToArray()); })) return;
            ShowPages(t, Math.Min(l[0], t.Thumbs.Count - 1), 1);
            Toast(l.Count == 1 ? L.T("Usunięto stronę. Ctrl+Z cofa.") : L.F("Usunięto strony: {0}. Ctrl+Z cofa.", l.Count));
        }

        async void AddBlank(DocTab t, int after)
        {
            Size s = t.Doc.PageSizes[after];
            if (await Edit(t, "dodanie strony", -1, Need.Assemble, delegate(PdfDoc x) { x.InsertBlank(after + 1, s); })) ShowPages(t, after + 1, 1);
        }

        void PickInsert(DocTab t, int at)
        {
            OpenFileDialog d = new OpenFileDialog { Filter = L.T("Dokumenty PDF (*.pdf)|*.pdf") };
            if (d.ShowDialog(W) == true) InsertFile(t, d.FileName, at);
        }

        async void InsertFile(DocTab t, string path, int at)
        {
            if (!Allowed(t, Need.Assemble)) return;
            Loaded l = await LoadDoc(path, null);
            if (l == null) return;
            using (l.Doc)
            {
                if (!l.Doc.CanCopy && !l.Doc.CanAssemble) { Toast(L.T("Autor tamtego dokumentu zablokował kopiowanie stron.")); return; }
                int n = l.Doc.PageCount;
                if (!await Edit(t, "wstawienie stron", -1, Need.Assemble, delegate(PdfDoc x) { x.InsertFrom(l.Doc, at); })) return;
                ShowPages(t, at, n);
                Toast(L.F("Wstawiono strony: {0}.", n));
            }
        }

        async void Extract(DocTab t, List<int> l)
        {
            if (!t.Doc.CanCopy && !t.Doc.CanAssemble) { Toast(L.T("Autor tego dokumentu zablokował kopiowanie stron.")); return; }
            await CommitInline();
            SaveFileDialog d = new SaveFileDialog { Filter = L.T("Dokument PDF (*.pdf)|*.pdf"), FileName = Path.GetFileNameWithoutExtension(t.FilePath) + " – " + PagesName(l) + ".pdf" };
            if (d.ShowDialog(W) != true) return;
            if (FindTab(d.FileName) != null) { Toast(L.T("Ten plik jest otwarty. Wybierz inną nazwę.")); return; }
            try
            {
                await Read(t, delegate(PdfDoc x) { x.ExtractPages(l.ToArray(), d.FileName); return 0; });
                Toast(L.T("Zapisano: ") + Path.GetFileName(d.FileName));
            }
            catch (Exception ex) { MessageBox.Show(W, L.T("Nie udało się zapisać stron.\n") + ex.Message, App.Name, MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        // przeciaganie miniatur
        const string DragFormat = "CzytnikPDF.Strony";
        Point dragFrom; bool dragReady; ThumbItem marked, pressedThumb;

        static ThumbItem ThumbOf(object source)
        {
            DependencyObject d = source as DependencyObject;
            while (d != null && !(d is ListBoxItem)) d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
            return d == null ? null : ((ListBoxItem)d).DataContext as ThumbItem;
        }

        void WireThumbs()
        {
            thumbs.ContextMenu = new ContextMenu();
            thumbs.ContextMenuOpening += delegate { FillPagesMenu(thumbs.ContextMenu); };
            thumbs.PreviewMouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                dragFrom = e.GetPosition(thumbs);
                ThumbItem i = ThumbOf(e.OriginalSource);
                dragReady = i != null;
                pressedThumb = null;
                // Nacisniecie na jednej z kilku zaznaczonych stron nie moze od razu zdjac zaznaczenia, bo nie daloby sie ich przeciagnac.
                if (i != null && Keyboard.Modifiers == ModifierKeys.None && thumbs.SelectedItems.Count > 1 && thumbs.SelectedItems.Contains(i)) { pressedThumb = i; e.Handled = true; }
            };
            thumbs.PreviewMouseLeftButtonUp += delegate
            {
                dragReady = false;
                if (pressedThumb != null) { thumbs.SelectedItem = pressedThumb; pressedThumb = null; }
            };
            thumbs.PreviewMouseMove += delegate(object s, MouseEventArgs e)
            {
                DocTab t = Cur;
                if (!dragReady || t == null || e.LeftButton != MouseButtonState.Pressed) return;
                Vector v = e.GetPosition(thumbs) - dragFrom;
                if (Math.Abs(v.X) < 6 && Math.Abs(v.Y) < 6) return;
                dragReady = false; pressedThumb = null;
                DragDrop.DoDragDrop(thumbs, new DataObject(DragFormat, t), DragDropEffects.Move);
                MarkDrop(null, 0);
            };
            thumbs.DragOver += delegate(object s, DragEventArgs e)
            {
                if (!e.Data.GetDataPresent(DragFormat)) return;
                e.Handled = true;
                e.Effects = DragDropEffects.Move;
                Point p = e.GetPosition(thumbs);
                ScrollViewer sv = FindScroll(thumbs);
                if (sv != null) { if (p.Y < 40) sv.ScrollToVerticalOffset(sv.VerticalOffset - 20); else if (p.Y > thumbs.ActualHeight - 40) sv.ScrollToVerticalOffset(sv.VerticalOffset + 20); }
                ThumbItem i = ThumbOf(e.OriginalSource);
                if (i == null) return;
                ListBoxItem li = (ListBoxItem)thumbs.ItemContainerGenerator.ContainerFromItem(i);
                if (li != null) MarkDrop(i, e.GetPosition(li).Y < li.ActualHeight / 2 ? -1 : 1);
            };
            thumbs.DragLeave += delegate { MarkDrop(null, 0); };
            thumbs.Drop += delegate(object s, DragEventArgs e)
            {
                DocTab t = Cur;
                if (!e.Data.GetDataPresent(DragFormat) || t == null) return;
                e.Handled = true;
                int before = marked == null ? -1 : t.Thumbs.IndexOf(marked) + (markSide > 0 ? 1 : 0);
                MarkDrop(null, 0);
                if (before >= 0) MovePages(t, TargetPages(t), before);
            };
        }
        int markSide;

        void MarkDrop(ThumbItem i, int side)
        {
            if (marked != null && marked != i) marked.Mark = 0;
            marked = i; markSide = side;
            if (i != null) i.Mark = side;
        }

        static ScrollViewer FindScroll(DependencyObject d)
        {
            if (d is ScrollViewer) return (ScrollViewer)d;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) { ScrollViewer s = FindScroll(VisualTreeHelper.GetChild(d, i)); if (s != null) return s; }
            return null;
        }

        // ---------- pole wpisywania na stronie ----------

        /// Nowy tekst (At), poprawiany tekst (Obj) albo pole formularza (Field).
        class Inline
        {
            public DocTab T; public int Page; public Point At; public double Lift;
            public ObjInfo Obj; public FieldInfo Field;
            public TextStyle Style; public bool StyleChanged;
            public string Original; public TextBox Box;
        }
        Inline inline;

        void OpenInline(Inline n, string text)
        {
            if (Cur != n.T || inline != null) return;
            if (n.Original == null) n.Original = text;
            n.Box = new TextBox { Style = new Style(typeof(TextBox)), Text = text, BorderThickness = new Thickness(1), Padding = new Thickness(0), Background = Brushes.White, Foreground = Brushes.Black, CaretBrush = Brushes.Black };
            n.Box.SetResourceReference(Control.BorderBrushProperty, "Accent");
            bool many = n.Field != null ? n.Field.Multiline : n.Obj == null || n.Obj.Own;
            n.Box.AcceptsReturn = many;
            n.Box.TextWrapping = n.Field != null && many ? TextWrapping.Wrap : TextWrapping.NoWrap;
            System.Windows.Automation.AutomationProperties.SetName(n.Box, n.Field != null ? L.T("Pole formularza ") + n.Field.Name : L.T("Tekst na stronie"));
            n.Box.PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
                if (e.Key == Key.Enter && (!many || ctrl)) { e.Handled = true; var _ = CommitInline(); FocusCanvas(n.T); }
                else if (e.Key == Key.Tab && n.Field != null) { e.Handled = true; NextField(n, (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? -1 : 1); }
            };
            n.Box.TextChanged += delegate { SyncEdit(); KeepInlineVisible(); };
            toast.Visibility = Visibility.Collapsed; // moglby zaslaniac pole
            inline = n;
            n.T.View.Overlay.Children.Add(n.Box);
            PlaceInline();
            n.Box.Focus();
            if (n.Field != null) n.Box.SelectAll(); else n.Box.CaretIndex = text.Length;
            SyncEdit();
            KeepInlineVisible();
        }

        /// Przewija strone, gdy wpisywany tekst wychodzi pod dolna krawedz okna.
        void KeepInlineVisible()
        {
            Inline n = inline;
            W.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate
            {
                if (n == null || inline != n || n.Field != null) return;
                double under = System.Windows.Controls.Canvas.GetTop(n.Box) + n.Box.ActualHeight + 16 - n.T.Canvas.ActualHeight;
                if (under > 0) n.T.Canvas.ScrollDown(under);
            }));
        }

        void PlaceInline()
        {
            Inline n = inline;
            PdfCanvas c = n.T.Canvas;
            double k = c.Scale;
            TextBox b = n.Box;
            if (n.Field != null)
            {
                Rect r = c.ToScreen(n.Page, n.Field.Area);
                double h = n.Field.Area.B - n.Field.Area.T;
                b.FontFamily = new FontFamily("Arial");
                b.FontSize = Math.Max(6, (n.Field.Multiline ? Math.Min(12, h * 0.7) : Math.Min(24, h * 0.68)) * k);
                b.Width = r.Width; b.Height = r.Height;
                b.VerticalContentAlignment = n.Field.Multiline ? VerticalAlignment.Top : VerticalAlignment.Center;
                System.Windows.Controls.Canvas.SetLeft(b, r.X); System.Windows.Controls.Canvas.SetTop(b, r.Y);
                return;
            }
            b.FontFamily = new FontFamily(n.Style.Font);
            b.FontWeight = n.Style.Bold ? FontWeights.Bold : FontWeights.Normal;
            b.FontSize = Math.Max(3, n.Style.Size * k);
            Color col = n.Style.Color;
            b.Foreground = new SolidColorBrush(col);
            // Bardzo jasny tekst bylby niewidoczny na bialym polu.
            b.Background = col.R + col.G + col.B > 600 ? Brushes.DimGray : Brushes.White;
            Point p;
            if (n.Obj != null)
            {
                Rect r = c.ToScreen(n.Page, n.Obj.Area);
                // Ramka obejmuje same litery; pierwszy wiersz zaczyna sie wyzej o odstep nad literami.
                p = new Point(r.X, r.Y - n.Style.LineHeight * k * 0.2);
                b.MinWidth = r.Width + 12;
            }
            else { p = c.ToScreen(n.Page, n.At); p.Y -= n.Lift * k; b.MinWidth = 40; }
            System.Windows.Controls.Canvas.SetLeft(b, p.X - 3); System.Windows.Controls.Canvas.SetTop(b, p.Y - 1);
        }

        void CancelInline() { DocTab t = inline.T; DropInline(); FocusCanvas(t); }
        void FocusCanvas(DocTab t) { if (!t.Closed) t.Canvas.Focus(); }

        void DropInline()
        {
            Inline n = inline;
            inline = null;
            n.T.View.Overlay.Children.Remove(n.Box);
            SyncEdit();
        }

        async Task CommitInline()
        {
            Inline n = inline;
            if (n == null) return;
            string text = n.Box.Text.Replace("\r\n", "\n");
            if (n.Field != null)
            {
                DropInline();
                if (text == n.Original.Replace("\r\n", "\n").Replace("\r", "\n")) return;
                await Edit(n.T, "wypełnienie pola", n.Page, Need.Fill, delegate(PdfDoc d) { d.SetField(n.Page, n.Field, text.Replace("\n", "\r\n"), 0); });
                return;
            }
            bool blank = text.Trim().Length == 0;
            if (!blank)
            {
                // Sprawdzamy przed zamknieciem pola, zeby wpisany tekst nie przepadl.
                string miss = n.Obj == null || n.Obj.Own || n.StyleChanged ? n.Style.Missing(text) : null;
                if (miss != null) { Toast(L.F("Czcionka {0} nie ma znaku „{1}”. Usuń go albo zmień czcionkę.", n.Style.Font, miss)); return; }
            }
            DropInline();
            if (n.Obj == null)
            {
                if (blank) return;
                int rot = n.T.Canvas.Rotation;
                Point at = n.At;
                // "Lift" w gore ekranu, takze gdy widok jest obrocony.
                at += rot == 1 ? new Vector(-n.Lift, 0) : rot == 2 ? new Vector(0, n.Lift) : rot == 3 ? new Vector(n.Lift, 0) : new Vector(0, -n.Lift);
                if (!await Edit(n.T, "dopisanie tekstu", n.Page, Need.Modify, delegate(PdfDoc d) { d.AddText(n.Page, n.Style, text, at, rot); })) OpenInline(n, text);
                return;
            }
            if (text == n.Original && !n.StyleChanged) return;
            if (blank) await Edit(n.T, "usunięcie", n.Page, Need.Modify, delegate(PdfDoc d) { d.Delete(n.Obj); });
            else if (!await Edit(n.T, "poprawienie tekstu", n.Page, Need.Modify, delegate(PdfDoc d) { d.ReplaceText(n.Obj, text, n.Style, n.StyleChanged); })) OpenInline(n, text);
        }

        // ---------- formularze ----------

        async void FillField(DocTab t, int page, FieldInfo f)
        {
            if (!Allowed(t, Need.Fill)) return;
            if (f.Type == FieldInfo.TextField) { OpenInline(new Inline { T = t, Page = page, Field = f, Style = new TextStyle() }, f.Value); return; }
            if (f.Type == FieldInfo.CheckBox || f.Type == FieldInfo.Radio)
            {
                await Edit(t, "wypełnienie pola", page, Need.Fill, delegate(PdfDoc d) { d.SetField(page, f, null, 0); });
                return;
            }
            ContextMenu m = new ContextMenu();
            for (int i = 0; i < f.Options.Count; i++)
            {
                int k = i;
                MenuItem it = Item(f.Options[i].Replace("_", "__"), "", true, async delegate { await Edit(t, "wypełnienie pola", page, Need.Fill, delegate(PdfDoc d) { d.SetField(page, f, null, k); }); });
                it.IsChecked = f.Selected == i;
                m.Items.Add(it);
            }
            Rect r = t.Canvas.ToScreen(page, f.Area);
            m.PlacementTarget = t.Canvas; m.Placement = PlacementMode.Bottom; m.PlacementRectangle = r; m.IsOpen = true;
        }

        async void NextField(Inline n, int dir)
        {
            await CommitInline();
            if (n.T.Closed || Cur != n.T || inline != null) return;
            List<FieldInfo> l = await Read(n.T, delegate(PdfDoc d) { return d.GetInfo(n.Page).Fields; });
            int at = l.FindIndex(delegate(FieldInfo f) { return f.Index == n.Field.Index; });
            for (int i = at + dir; at >= 0 && i >= 0 && i < l.Count; i += dir)
                if (l[i].Fillable && l[i].Type == FieldInfo.TextField)
                {
                    n.T.Canvas.EnsureVisible(n.Page, l[i].Area);
                    OpenInline(new Inline { T = n.T, Page = n.Page, Field = l[i], Style = new TextStyle() }, l[i].Value);
                    return;
                }
            FocusCanvas(n.T);
        }
    }
}
