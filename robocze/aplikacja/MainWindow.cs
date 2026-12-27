// Okno glowne: karty, pasek narzedzi, panel boczny, wyszukiwanie.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace CzytnikPDF
{
    /// Miniatura rysuje sie dopiero, gdy lista poprosi o obraz.
    class ThumbItem : INotifyPropertyChanged
    {
        const int MaxKept = 200;
        readonly DocTab tab;
        readonly int page;
        BitmapSource image;
        bool requested, stale;

        public ThumbItem(DocTab t, int p)
        {
            tab = t; page = p;
            Size s = t.Doc.PageSizes[p];
            double k = Math.Min(140 / s.Width, 190 / s.Height);
            W = Math.Max(4, Math.Round(s.Width * k)); H = Math.Max(4, Math.Round(s.Height * k));
        }
        public double W { get; private set; }
        public double H { get; private set; }
        public string Number { get { return (page + 1).ToString(); } }
        public BitmapSource Image
        {
            get
            {
                if ((image == null || stale) && !requested && !tab.Closed)
                {
                    requested = true; stale = false;
                    int w = (int)(W * 1.5), h = (int)(H * 1.5);
                    Job j = new Job();
                    j.Key = "t" + page;
                    j.Run = delegate
                    {
                        BitmapSource b = tab.Doc.Render(page, w, h, new Int32Rect(0, 0, w, h), 0, false);
                        tab.View.Dispatcher.BeginInvoke(new Action(delegate { Got(b); }));
                    };
                    tab.Worker.AddLow(j);
                    // Zadanie moglo wypasc z kolejki przy szybkim przewijaniu - pozwol poprosic jeszcze raz.
                    DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
                    t.Tick += delegate { t.Stop(); if (image == null && requested) { requested = false; Notify(); } };
                    t.Start();
                }
                return image;
            }
        }
        void Got(BitmapSource b)
        {
            if (b == null) return;
            image = b; requested = false;
            tab.KeptThumbs.Enqueue(this);
            if (tab.KeptThumbs.Count > MaxKept) tab.KeptThumbs.Dequeue().image = null;
            Notify();
        }
        void Notify() { Raise("Image"); }
        void Raise(string p) { if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(p)); }

        /// Strona sie zmienila; stary obraz zostaje do czasu narysowania nowego.
        public void Refresh() { stale = true; requested = false; Notify(); }

        int mark;
        public Visibility MarkTop { get { return mark < 0 ? Visibility.Visible : Visibility.Hidden; } }
        public Visibility MarkBottom { get { return mark > 0 ? Visibility.Visible : Visibility.Hidden; } }
        /// Kreska pokazujaca, gdzie trafia przeciagane strony: -1 nad, 1 pod, 0 brak.
        public int Mark { set { if (mark == value) return; mark = value; Raise("MarkTop"); Raise("MarkBottom"); } }
        public event PropertyChangedEventHandler PropertyChanged;
    }

    partial class DocTab : INotifyPropertyChanged
    {
        public string FilePath { get; set; }
        public string Title { get { return (Dirty ? "● " : "") + Path.GetFileName(FilePath); } }
        public event PropertyChangedEventHandler PropertyChanged;
        public void TitleChanged() { if (PropertyChanged != null) { PropertyChanged(this, new PropertyChangedEventArgs("Title")); PropertyChanged(this, new PropertyChangedEventArgs("FilePath")); } }
        public PdfDoc Doc;
        public RenderWorker Worker;
        public PdfView View;
        public PdfCanvas Canvas { get { return View.Canvas; } }
        public List<ThumbItem> Thumbs = new List<ThumbItem>();
        public Queue<ThumbItem> KeptThumbs = new Queue<ThumbItem>();
        public List<OutlineItem> Outline;
        public DateTime Written;
        public string Password;
        public bool Closed;
        public int Printing;

        public string Query = "";
        public List<SearchMatch> Matches = new List<SearchMatch>();
        public int MatchIndex = -1;
        public bool Searching, SearchTruncated;
        public int SearchId;

        public void Close()
        {
            Closed = true;
            SearchId++;
            Worker.Stop();
            Canvas.Close();
            // Zwolnienie czeka na koniec trwajacego rysowania, wiec poza watkiem interfejsu.
            PdfDoc d = Doc;
            Task.Run(delegate { d.Dispose(); });
        }
    }

    partial class MainWindow
    {
        public readonly Window W;
        readonly ObservableCollection<DocTab> tabs = new ObservableCollection<DocTab>();
        readonly SpeechReader reader = new SpeechReader();
        DocTab readTab;
        readonly HashSet<string> opening = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        readonly ListBox tabList, thumbs, recent;
        readonly TreeView outline;
        readonly ContentControl host;
        readonly TextBox tPage, tFind;
        readonly TextBlock lPages, lFind, toastText, rInfo, rRate, noOutline;
        readonly Button bZoom, rPause;
        readonly ToggleButton bSide, bFitW, bFitP, bNight, bRead, sThumbs, sOutline;
        readonly ComboBox rVoice;
        readonly FrameworkElement start, side, toast, readBar, toolbar, tabBar;
        readonly DispatcherTimer toastTimer = new DispatcherTimer(), findTimer = new DispatcherTimer();
        bool syncing, showOutline, full;
        WindowState beforeFull;

        T F<T>(string name) where T : class { return (T)W.FindName(name); }

        public MainWindow()
        {
            W = (Window)App.LoadXaml("Main.xaml");
            tabList = F<ListBox>("tabs"); thumbs = F<ListBox>("thumbs"); recent = F<ListBox>("recent");
            outline = F<TreeView>("outline"); host = F<ContentControl>("host");
            tPage = F<TextBox>("tPage"); tFind = F<TextBox>("tFind");
            lPages = F<TextBlock>("lPages"); lFind = F<TextBlock>("lFind"); toastText = F<TextBlock>("toastText");
            rInfo = F<TextBlock>("rInfo"); rRate = F<TextBlock>("rRate"); noOutline = F<TextBlock>("noOutline");
            bZoom = F<Button>("bZoom"); rPause = F<Button>("rPause");
            bSide = F<ToggleButton>("bSide"); bFitW = F<ToggleButton>("bFitW"); bFitP = F<ToggleButton>("bFitP");
            bNight = F<ToggleButton>("bNight"); bRead = F<ToggleButton>("bRead");
            sThumbs = F<ToggleButton>("sThumbs"); sOutline = F<ToggleButton>("sOutline");
            rVoice = F<ComboBox>("rVoice");
            start = F<FrameworkElement>("start"); side = F<FrameworkElement>("side"); toast = F<FrameworkElement>("toast");
            readBar = F<FrameworkElement>("readBar"); toolbar = F<FrameworkElement>("toolbar"); tabBar = F<FrameworkElement>("tabBar");

            W.Width = Math.Min(Settings.Width, SystemParameters.WorkArea.Width);
            W.Height = Math.Min(Settings.Height, SystemParameters.WorkArea.Height);
            W.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            if (Settings.Maximized) W.WindowState = WindowState.Maximized;
            using (Stream s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
                if (s != null) W.Icon = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);

            tabList.ItemsSource = tabs;
            Wire();
            WireEdit();
            ShowStart();
            SyncAll();
        }

        DocTab Cur { get { return tabList.SelectedItem as DocTab; } }

        void Click(string name, Action a) { F<ButtonBase>(name).Click += delegate { a(); }; }

        void OnDoc(Action<DocTab> a) { DocTab t = Cur; if (t != null) a(t); }

        void Wire()
        {
            Click("bOpen", OpenDialog); Click("sOpen", OpenDialog);
            Click("sDefault", OpenDefaultApps);
            Click("bPrint", Print);
            Click("bPrev", delegate { OnDoc(delegate(DocTab t) { t.Canvas.GoToPage(t.Canvas.CurrentPage - 1, -1); }); });
            Click("bNext", delegate { OnDoc(delegate(DocTab t) { t.Canvas.GoToPage(t.Canvas.CurrentPage + 1, -1); }); });
            Click("bOut", delegate { ZoomStep(-1); }); Click("bIn", delegate { ZoomStep(1); });
            Click("bFitW", delegate { SetFit(FitMode.Width); }); Click("bFitP", delegate { SetFit(FitMode.Page); });
            Click("bRot", delegate { OnDoc(delegate(DocTab t) { t.Canvas.Rotate(1); }); });
            Click("bNight", ToggleNight);
            Click("bRead", ToggleRead);
            Click("bSide", ToggleSide);
            Click("bFindNext", delegate { FindStep(1); }); Click("bFindPrev", delegate { FindStep(-1); });
            Click("sThumbs", delegate { showOutline = false; SyncSide(); });
            Click("sOutline", delegate { showOutline = true; SyncSide(); });
            Click("bZoom", ZoomMenu); Click("bMenu", MainMenu);
            Click("rPause", reader.TogglePause); Click("rStop", reader.Stop);
            Click("rSlow", delegate { SetRate(-1); }); Click("rFast", delegate { SetRate(1); });

            tabList.SelectionChanged += delegate { TabChanged(); };
            tabList.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(delegate(object s, RoutedEventArgs e)
            {
                DocTab t = ((FrameworkElement)e.OriginalSource).DataContext as DocTab;
                if (t != null) CloseTab(t);
            }));
            tabList.PreviewMouseDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ChangedButton != MouseButton.Middle) return;
                FrameworkElement fe = e.OriginalSource as FrameworkElement;
                DocTab t = fe == null ? null : fe.DataContext as DocTab;
                if (t != null) { e.Handled = true; CloseTab(t); }
            };

            thumbs.SelectionChanged += delegate
            {
                if (!syncing && thumbs.SelectedItems.Count == 1) OnDoc(delegate(DocTab t) { t.Canvas.GoToPage(thumbs.SelectedIndex, -1); });
            };
            outline.SelectedItemChanged += delegate
            {
                OutlineItem o = outline.SelectedItem as OutlineItem;
                if (o != null && o.Page >= 0) OnDoc(delegate(DocTab t) { t.Canvas.GoToPage(o.Page, o.Y); });
            };
            recent.PreviewMouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                FrameworkElement fe = e.OriginalSource as FrameworkElement;
                RecentFile r = fe == null ? null : fe.DataContext as RecentFile;
                if (r != null) Open(r.FilePath, null);
            };
            recent.KeyDown += delegate(object s, KeyEventArgs e)
            {
                RecentFile r = recent.SelectedItem as RecentFile;
                if (e.Key == Key.Enter && r != null) { e.Handled = true; Open(r.FilePath, null); }
            };

            tPage.GotKeyboardFocus += delegate { tPage.Dispatcher.BeginInvoke(new Action(tPage.SelectAll)); };
            tPage.LostKeyboardFocus += delegate { SyncView(); };
            tPage.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key != Key.Enter) return;
                e.Handled = true;
                int n;
                DocTab t = Cur;
                if (t == null) return;
                if (int.TryParse(tPage.Text.Trim(), out n) && n >= 1 && n <= t.Doc.PageCount)
                {
                    t.Canvas.GoToPage(n - 1, -1);
                    t.Canvas.Focus();
                }
                else { Toast(L.F("Podaj numer strony od 1 do {0}.", t.Doc.PageCount)); tPage.SelectAll(); }
            };

            findTimer.Interval = TimeSpan.FromMilliseconds(300);
            findTimer.Tick += delegate { findTimer.Stop(); OnDoc(delegate(DocTab t) { if (t.Query != tFind.Text) Find(t, tFind.Text); }); };
            tFind.TextChanged += delegate { if (syncing) return; findTimer.Stop(); findTimer.Start(); };
            tFind.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key != Key.Enter) return;
                e.Handled = true;
                DocTab t = Cur;
                if (t == null) return;
                findTimer.Stop();
                if (t.Query != tFind.Text) Find(t, tFind.Text);
                else FindStep((Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? -1 : 1);
            };

            toastTimer.Tick += delegate { toastTimer.Stop(); toast.Visibility = Visibility.Collapsed; };

            W.PreviewKeyDown += OnKey;
            W.DragOver += delegate(object s, DragEventArgs e)
            {
                e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
                e.Handled = true;
            };
            W.Drop += delegate(object s, DragEventArgs e)
            {
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files == null) return;
                W.Activate();
                foreach (string f in files) Open(f, null);
            };
            W.SourceInitialized += delegate { App.DarkTitle(W); };
            W.Activated += delegate { CheckChanged(); };
            SystemEvents.UserPreferenceChanged += delegate { W.Dispatcher.BeginInvoke(new Action(ThemeChanged)); };
            W.Closing += delegate(object s, CancelEventArgs e)
            {
                if (HasUnsaved()) { e.Cancel = true; SaveAllThenClose(); return; }
                foreach (DocTab t in tabs)
                    if (t.Printing > 0)
                    {
                        if (MessageBox.Show(W, L.T("Trwa przygotowywanie wydruku. Zamknięcie programu go przerwie. Zamknąć?"), App.Name,
                            MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) { e.Cancel = true; return; }
                        break;
                    }
                foreach (DocTab t in tabs) Remember(t);
                if (!full) Settings.Maximized = W.WindowState == WindowState.Maximized;
                if (W.WindowState == WindowState.Normal && !full) { Settings.Width = W.Width; Settings.Height = W.Height; }
                Settings.Save();
                reader.Dispose();
            };

            reader.Rate = Settings.Rate; reader.VoiceName = Settings.Voice;
            reader.StateChanged += SyncRead;
            reader.Highlight += delegate(int p, List<Box> b)
            {
                if (readTab != null && !readTab.Closed) readTab.Canvas.SetSpeech(p, b);
            };
            reader.Finished += delegate(bool any)
            {
                Toast(any ? L.T("Koniec czytania.") : L.T("Tu nie ma tekstu do przeczytania. Strony są prawdopodobnie skanem."));
            };
            rVoice.SelectionChanged += delegate
            {
                if (syncing || rVoice.SelectedIndex < 0) return;
                Settings.Voice = reader.VoiceName = rVoice.SelectedIndex == 0 ? "" : SpeechReader.Voices()[rVoice.SelectedIndex - 1].Name;
                reader.Restart();
            };
        }

        void ThemeChanged()
        {
            bool was = App.Dark;
            App.ApplyTheme();
            if (was == App.Dark) return;
            App.DarkTitle(W);
            foreach (DocTab t in tabs) t.Canvas.InvalidateVisual();
        }

        public void Activate()
        {
            if (W.WindowState == WindowState.Minimized) W.WindowState = WindowState.Normal;
            W.Activate();
            W.Topmost = true; W.Topmost = false;
        }

        // ---------- klawiatura ----------

        void OnKey(object s, KeyEventArgs e)
        {
            Action a = KeyAction(e.Key == Key.System ? e.SystemKey : e.Key, Keyboard.Modifiers, Keyboard.FocusedElement is TextBox);
            if (a == null) return;
            e.Handled = true;
            a();
        }

        /// Polecenie przypisane do klawiszy albo null. "typing": kursor jest w polu tekstowym, ktore samo obsluguje m.in. Ctrl+Z i Delete.
        Action KeyAction(Key k, ModifierKeys mod, bool typing)
        {
            bool ctrl = mod == ModifierKeys.Control, cs = mod == (ModifierKeys.Control | ModifierKeys.Shift);
            bool none = mod == ModifierKeys.None, shift = mod == ModifierKeys.Shift;
            Action a = null;
            if (ctrl)
                switch (k)
                {
                    case Key.O: a = OpenDialog; break;
                    case Key.P: a = Print; break;
                    case Key.F: a = delegate { tFind.Focus(); tFind.SelectAll(); }; break;
                    case Key.G: a = delegate { tPage.Focus(); }; break;
                    case Key.W: case Key.F4: a = delegate { OnDoc(CloseTab); }; break;
                    case Key.Tab: a = delegate { NextTab(1); }; break;
                    case Key.D: a = ToggleNight; break;
                    case Key.R: a = delegate { OnDoc(delegate(DocTab t) { t.Canvas.Rotate(1); }); }; break;
                    case Key.S: a = SaveNow; break;
                    case Key.E: a = ToggleEdit; break;
                    case Key.Z: if (!typing) a = delegate { Step(true); }; break;
                    case Key.Y: if (!typing) a = delegate { Step(false); }; break;
                    case Key.V: if (!typing && tool != Tool.Read) a = Paste; break;
                    case Key.OemPlus: case Key.Add: a = delegate { ZoomStep(1); }; break;
                    case Key.OemMinus: case Key.Subtract: a = delegate { ZoomStep(-1); }; break;
                    case Key.D0: case Key.NumPad0: a = delegate { SetZoom(1); }; break;
                    case Key.D1: case Key.NumPad1: a = delegate { SetFit(FitMode.Width); }; break;
                    case Key.D2: case Key.NumPad2: a = delegate { SetFit(FitMode.Page); }; break;
                    case Key.C: if (!typing) a = Copy; break;
                    case Key.A: if (!typing) a = delegate { OnDoc(delegate(DocTab t) { t.Canvas.SelectAll(); }); }; break;
                }
            else if (cs && k == Key.Tab) a = delegate { NextTab(-1); };
            else if (cs && k == Key.S) a = SaveAs;
            else if (cs && k == Key.Z && !typing) a = delegate { Step(false); };
            else if (cs && k == Key.R) a = delegate { OnDoc(delegate(DocTab t) { t.Canvas.Rotate(-1); }); };
            else if (shift && k == Key.F3) a = delegate { FindStep(-1); };
            else if (none)
                switch (k)
                {
                    case Key.F3: a = delegate { FindStep(1); }; break;
                    case Key.F4: a = ToggleSide; break;
                    case Key.F5: a = delegate { if (reader.Active) reader.TogglePause(); else ToggleRead(); }; break;
                    case Key.F11: a = ToggleFull; break;
                    case Key.Escape: a = Escape; break;
                    case Key.Delete: if (!typing) a = DeleteKey(); break;
                }
            return a;
        }

        void Escape()
        {
            if (inline != null) CancelInline();
            else if (full) ToggleFull();
            else if (reader.Active) reader.Stop();
            else if (EscapeEdit()) { }
            else OnDoc(delegate(DocTab t)
            {
                if (tFind.Text.Length > 0) { tFind.Text = ""; findTimer.Stop(); Find(t, ""); }
                t.Canvas.ClearSelection();
                t.Canvas.Focus();
            });
        }

        void NextTab(int d)
        {
            if (tabs.Count > 1) tabList.SelectedIndex = (tabList.SelectedIndex + d + tabs.Count) % tabs.Count;
        }

        void ToggleFull()
        {
            full = !full;
            if (full)
            {
                beforeFull = W.WindowState;
                W.WindowState = WindowState.Normal;
                W.WindowStyle = WindowStyle.None;
                W.WindowState = WindowState.Maximized;
                Toast(L.T("Pełny ekran. Naciśnij Esc, aby wrócić."));
            }
            else
            {
                W.WindowState = WindowState.Normal;
                W.WindowStyle = WindowStyle.SingleBorderWindow;
                W.WindowState = beforeFull;
            }
            SyncAll();
        }

        // ---------- otwieranie i zamykanie ----------

        /// Argumenty: pliki oraz /glos (czytaj na glos) i /drukuj (okno drukowania).
        public void Execute(string[] args)
        {
            bool voice = false, print = false;
            List<string> files = new List<string>();
            foreach (string a in args)
            {
                if (a.Equals("/glos", StringComparison.OrdinalIgnoreCase)) voice = true;
                else if (a.Equals("/drukuj", StringComparison.OrdinalIgnoreCase)) print = true;
                else if (!a.StartsWith("/")) files.Add(a);
            }
            Action then = null;
            if (voice) then = delegate { if (reader.Active) reader.Stop(); ToggleRead(); };
            else if (print) then = Print;
            foreach (string f in files) Open(f, then);
        }

        void OpenDialog()
        {
            OpenFileDialog d = new OpenFileDialog();
            d.Filter = L.T("Dokumenty PDF (*.pdf)|*.pdf|Wszystkie pliki (*.*)|*.*");
            d.Multiselect = true;
            if (Settings.LastFolder.Length > 0 && Directory.Exists(Settings.LastFolder)) d.InitialDirectory = Settings.LastFolder;
            if (d.ShowDialog(W) != true) return;
            Settings.LastFolder = Path.GetDirectoryName(d.FileName);
            foreach (string f in d.FileNames) Open(f, null);
        }

        DocTab FindTab(string path)
        {
            foreach (DocTab t in tabs) if (string.Equals(t.FilePath, path, StringComparison.OrdinalIgnoreCase)) return t;
            return null;
        }

        public async void Open(string path, Action then)
        {
            try { path = Path.GetFullPath(path); } catch (Exception) { }
            DocTab have = FindTab(path);
            if (have != null)
            {
                tabList.SelectedItem = have;
                if (then != null) then();
                return;
            }
            if (!opening.Add(path)) return;
            try
            {
                DocTab t = await LoadTab(path, null);
                if (t == null) return;
                RecentFile r = Settings.Find(path);
                if (r != null) Restore(t, r.Page, r.Zoom, r.Fit);
                tabs.Add(t);
                tabList.SelectedItem = t;
                Remember(t);
                Settings.Save();
                try { System.Windows.Shell.JumpList.AddToRecentCategory(path); } catch (Exception) { }
                if (then != null) await W.Dispatcher.BeginInvoke(DispatcherPriority.Background, then);
            }
            finally { opening.Remove(path); }
        }

        class Loaded { public PdfDoc Doc; public DateTime Written; public string Password; }

        /// Otwiera plik, w razie potrzeby pyta o haslo; null, gdy sie nie udalo (uzytkownik juz to wie).
        async Task<Loaded> LoadDoc(string path, string password)
        {
            PdfDoc doc = null;
            DateTime written = DateTime.MinValue;
            bool asked = false;
            while (doc == null)
            {
                string error = null;
                bool needPassword = false;
                try
                {
                    string pw = password;
                    doc = await Task.Run(delegate { written = File.GetLastWriteTimeUtc(path); return PdfDoc.Open(path, pw); });
                }
                catch (PdfPasswordException) { needPassword = true; }
                catch (PdfOpenException ex) { error = ex.Message; }
                catch (FileNotFoundException) { error = L.T("Nie ma takiego pliku. Mógł zostać przeniesiony lub usunięty."); }
                catch (DirectoryNotFoundException) { error = L.T("Nie ma takiego folderu. Plik mógł zostać przeniesiony."); }
                catch (UnauthorizedAccessException) { error = L.T("Brak dostępu do tego pliku."); }
                catch (IOException ex) { error = ex.Message; }
                catch (ArgumentException) { error = L.T("Nieprawidłowa nazwa pliku."); }
                catch (NotSupportedException) { error = L.T("Nieprawidłowa nazwa pliku."); }
                if (error != null)
                {
                    MessageBox.Show(W, L.T("Nie można otworzyć pliku:\n") + path + "\n\n" + error, App.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return null;
                }
                if (needPassword)
                {
                    password = App.AskPassword(W, Path.GetFileName(path), asked);
                    asked = true;
                    if (password == null) return null;
                }
            }
            return new Loaded { Doc = doc, Written = written, Password = password };
        }

        async Task<DocTab> LoadTab(string path, string password)
        {
            Loaded l = await LoadDoc(path, password);
            if (l == null) return null;
            PdfDoc doc = l.Doc;
            DocTab t = new DocTab();
            t.FilePath = path; t.Doc = doc; t.Written = l.Written; t.Password = l.Password;
            t.Worker = new RenderWorker();
            t.View = new PdfView(doc, t.Worker);
            t.Canvas.Night = Settings.Night;
            for (int i = 0; i < doc.PageCount; i++) t.Thumbs.Add(new ThumbItem(t, i));
            t.Canvas.ViewChanged += delegate { if (Cur == t) SyncView(); };
            t.Canvas.LinkClicked += delegate(LinkInfo k) { FollowLink(t, k); };
            WireCanvas(t);
            t.Canvas.ContextMenu = new ContextMenu();
            t.Canvas.ContextMenuOpening += delegate { FillContext(t); };
            LoadOutline(t);
            return t;
        }

        void Restore(DocTab t, int page, double zoom, FitMode fit)
        {
            if (fit == FitMode.None) t.Canvas.SetZoom(zoom, null); else t.Canvas.SetFit(fit);
            WhenShown(t, delegate { if (page > 0) t.Canvas.GoToPage(page, -1); });
        }

        /// Raz, gdy widok pierwszy raz pojawi sie w oknie i zna swoj rozmiar.
        static void WhenShown(DocTab t, Action a)
        {
            RoutedEventHandler h = null;
            h = delegate
            {
                t.View.Loaded -= h;
                t.Canvas.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, a);
            };
            t.View.Loaded += h;
        }

        async void LoadOutline(DocTab t)
        {
            List<OutlineItem> o = await Task.Run(delegate { return t.Doc.GetOutline(); });
            t.Outline = o;
            if (Cur == t) SyncSide();
        }

        void Remember(DocTab t)
        {
            RecentFile r = new RecentFile { FilePath = t.FilePath, Page = t.Canvas.CurrentPage, Zoom = t.Canvas.Zoom, Fit = t.Canvas.Fit };
            Settings.Remember(r);
        }

        async void CloseTab(DocTab t)
        {
            if (t.Printing > 0) { Toast(L.T("Poczekaj, aż skończy się przygotowywanie wydruku.")); return; }
            if (!await ConfirmClose(t) || !tabs.Contains(t)) return;
            if (readTab == t) { reader.Stop(); readTab = null; }
            Remember(t);
            int i = tabs.IndexOf(t);
            bool sel = Cur == t;
            tabs.Remove(t);
            if (sel && tabs.Count > 0) tabList.SelectedIndex = Math.Min(i, tabs.Count - 1);
            t.Close();
            Settings.Save();
            if (tabs.Count == 0) TabChanged();
        }

        /// Plik zmieniony na dysku (np. ponowny eksport z programu CAD) wczytuje sie sam w tym samym miejscu.
        async void CheckChanged()
        {
            DocTab t = Cur;
            if (t == null || t.Printing > 0 || t.Busy || !opening.Add(t.FilePath)) return;
            try
            {
                DateTime w;
                try { if (!File.Exists(t.FilePath)) return; w = File.GetLastWriteTimeUtc(t.FilePath); } catch (Exception) { return; }
                if (w == t.Written) return;
                t.Written = w;
                if (t.Dirty)
                {
                    t.DiskChanged = true;
                    Toast(L.T("Ten plik zmienił inny program. Twoje niezapisane zmiany zostają w tym oknie."));
                    return;
                }
                PdfDoc probe;
                // Plik moze byc jeszcze w trakcie zapisu; stary widok zostaje do nastepnej aktywacji okna.
                try { probe = await Task.Run(delegate { return PdfDoc.Open(t.FilePath, t.Password); }); }
                catch (Exception) { t.Written = DateTime.MinValue; return; }
                probe.Dispose();
                DocTab n = await LoadTab(t.FilePath, t.Password);
                int i = tabs.IndexOf(t);
                if (n == null) return;
                if (i < 0 || t.Dirty) { n.Close(); return; }
                if (readTab == t) { reader.Stop(); readTab = null; }
                double y = t.Canvas.OffsetY, x = t.Canvas.OffsetX;
                Restore(n, 0, t.Canvas.Zoom, t.Canvas.Fit);
                n.Canvas.Rotate(t.Canvas.Rotation);
                WhenShown(n, delegate { n.Canvas.ScrollTo(x, y); });
                bool sel = Cur == t;
                tabs[i] = n;
                if (sel) tabList.SelectedIndex = i;
                t.Close();
                Toast(L.T("Plik zmienił się na dysku. Wczytano nową wersję."));
            }
            finally { opening.Remove(t.FilePath); }
        }

        // ---------- odswiezanie interfejsu ----------

        void TabChanged()
        {
            var _ = CommitInline();
            DocTab t = Cur;
            host.Content = t == null ? null : t.View;
            ApplyTool();
            if (t == null) ShowStart();
            syncing = true;
            tFind.Text = t == null ? "" : t.Query;
            syncing = false;
            SyncAll();
            if (t != null) W.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate { t.Canvas.Focus(); }));
        }

        void ShowStart()
        {
            List<RecentFile> l = Settings.Recent.FindAll(delegate(RecentFile r) { return true; });
            if (l.Count > 6) l.RemoveRange(6, l.Count - 6);
            recent.ItemsSource = l;
            F<TextBlock>("recentHead").Visibility = l.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        static Visibility Vis(bool b) { return b ? Visibility.Visible : Visibility.Collapsed; }

        void SyncAll()
        {
            DocTab t = Cur;
            bool on = t != null;
            W.Title = on ? t.Title + " – " + App.Name : App.Name;
            start.Visibility = Vis(!on);
            tabBar.Visibility = Vis(on && !full);
            toolbar.Visibility = Vis(!full);
            foreach (string n in new[] { "bPrint", "bPrev", "bNext", "tPage", "bOut", "bZoom", "bIn", "bFitW", "bFitP", "bRot", "bRead", "tFind", "bFindNext", "bFindPrev", "bSide", "bEdit" })
                F<UIElement>(n).IsEnabled = on;
            bNight.IsChecked = Settings.Night;
            syncing = true;
            thumbs.ItemsSource = on ? t.Thumbs : null;
            syncing = false;
            SyncSide(); SyncView(); SyncFind(); SyncRead(); SyncEdit();
        }

        void SyncSide()
        {
            DocTab t = Cur;
            bSide.IsChecked = Settings.Side;
            side.Visibility = Vis(t != null && Settings.Side && !full);
            sThumbs.IsChecked = !showOutline; sOutline.IsChecked = showOutline;
            thumbs.Visibility = Vis(!showOutline);
            bool has = t != null && t.Outline != null && t.Outline.Count > 0;
            outline.Visibility = Vis(showOutline && has);
            noOutline.Visibility = Vis(showOutline && !has && t != null && t.Outline != null);
            List<OutlineItem> src = has ? t.Outline : null;
            if (outline.ItemsSource != src) outline.ItemsSource = src;
        }

        void SyncView()
        {
            DocTab t = Cur;
            if (t == null) { tPage.Text = ""; lPages.Text = ""; bZoom.Content = "100%"; bFitW.IsChecked = bFitP.IsChecked = false; return; }
            PdfCanvas c = t.Canvas;
            if (!tPage.IsKeyboardFocused) tPage.Text = (c.CurrentPage + 1).ToString();
            lPages.Text = L.F("z {0}", t.Doc.PageCount);
            bZoom.Content = Math.Round(c.Zoom * 100) + "%";
            bFitW.IsChecked = c.Fit == FitMode.Width; bFitP.IsChecked = c.Fit == FitMode.Page;
            if (thumbs.ItemsSource == t.Thumbs && thumbs.SelectedItems.Count <= 1 && thumbs.SelectedIndex != c.CurrentPage && c.CurrentPage < t.Thumbs.Count)
            {
                syncing = true;
                thumbs.SelectedIndex = c.CurrentPage;
                if (thumbs.IsVisible) thumbs.ScrollIntoView(thumbs.SelectedItem);
                syncing = false;
            }
        }

        void Toast(string text)
        {
            toastText.Text = text;
            toast.Visibility = Visibility.Visible;
            toastTimer.Stop();
            toastTimer.Interval = TimeSpan.FromSeconds(4);
            toastTimer.Start();
        }

        // ---------- polecenia widoku ----------

        static readonly double[] Steps = { 0.1, 0.25, 0.33, 0.5, 0.67, 0.75, 0.9, 1, 1.1, 1.25, 1.5, 1.75, 2, 2.5, 3, 4, 5, 6, 8, 10, 12, 16 };

        void ZoomStep(int dir)
        {
            OnDoc(delegate(DocTab t)
            {
                double z = t.Canvas.Zoom, n = z;
                if (dir > 0) { foreach (double s in Steps) if (s > z * 1.01) { n = s; break; } }
                else for (int i = Steps.Length - 1; i >= 0; i--) if (Steps[i] < z * 0.99) { n = Steps[i]; break; }
                t.Canvas.SetZoom(n, null);
            });
        }

        void SetZoom(double z) { OnDoc(delegate(DocTab t) { t.Canvas.SetZoom(z, null); }); }
        void SetFit(FitMode m) { OnDoc(delegate(DocTab t) { t.Canvas.SetFit(m); SyncView(); }); }

        void ToggleNight()
        {
            Settings.Night = !Settings.Night;
            bNight.IsChecked = Settings.Night;
            foreach (DocTab t in tabs) t.Canvas.Night = Settings.Night;
        }

        void ToggleSide() { Settings.Side = !Settings.Side; SyncSide(); }

        void FollowLink(DocTab t, LinkInfo l)
        {
            if (l.Uri == null) { t.Canvas.GoToPage(l.Page, l.Y); return; }
            Uri u;
            if (!Uri.TryCreate(l.Uri, UriKind.Absolute, out u) || (u.Scheme != "http" && u.Scheme != "https" && u.Scheme != "mailto"))
            {
                Toast(L.T("Ten odnośnik nie prowadzi do strony internetowej, więc nie został otwarty."));
                return;
            }
            if (MessageBox.Show(W, L.T("Otworzyć ten odnośnik?\n\n") + u.AbsoluteUri, App.Name, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            Shell(u.AbsoluteUri);
        }

        void Shell(string target)
        {
            try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); }
            catch (Exception ex) { Toast(L.T("Nie udało się otworzyć: ") + ex.Message); }
        }

        void OpenDefaultApps() { Shell("ms-settings:defaultapps?registeredAppUser=" + Uri.EscapeDataString(App.Name)); }

        // ---------- menu ----------

        static MenuItem Item(string text, string keys, bool enabled, Action a)
        {
            MenuItem m = new MenuItem { Header = text, InputGestureText = keys, IsEnabled = enabled };
            m.Click += delegate { a(); };
            return m;
        }

        static void Popup(ContextMenu m, UIElement at)
        {
            m.PlacementTarget = at; m.Placement = PlacementMode.Bottom; m.IsOpen = true;
        }

        void ZoomMenu()
        {
            ContextMenu m = new ContextMenu();
            DocTab t = Cur;
            foreach (double z in new[] { 0.5, 0.75, 1, 1.25, 1.5, 2, 3, 4, 8, 16 })
            {
                double v = z;
                MenuItem it = Item(Math.Round(z * 100) + "%", z == 1 ? "Ctrl+0" : "", true, delegate { SetZoom(v); });
                it.IsChecked = t != null && Math.Abs(t.Canvas.Zoom - z) < 0.005;
                m.Items.Add(it);
            }
            Popup(m, bZoom);
        }

        void MainMenu()
        {
            ContextMenu m = new ContextMenu();
            bool on = Cur != null;
            m.Items.Add(Item(L.T("Zapisz zmiany"), "Ctrl+S", on && Cur.Dirty, SaveNow));
            m.Items.Add(Item(L.T("Zapisz jako…"), "Ctrl+Shift+S", on, SaveAs));
            m.Items.Add(Item(L.T("Zapisz tekst do pliku…"), "", on, SaveText));
            m.Items.Add(Item(L.T("Pokaż w folderze"), "", on, delegate { OnDoc(delegate(DocTab t) { Process.Start("explorer.exe", "/select,\"" + t.FilePath + "\""); }); }));
            m.Items.Add(Item(L.T("Właściwości dokumentu"), "", on, ShowProperties));
            m.Items.Add(new Separator());
            m.Items.Add(Item(L.T("Obróć w lewo"), "Ctrl+Shift+R", on, delegate { OnDoc(delegate(DocTab t) { t.Canvas.Rotate(-1); }); }));
            m.Items.Add(Item(L.T("Pełny ekran"), "F11", on, ToggleFull));
            m.Items.Add(new Separator());
            foreach (string[] o in new[] { new[] { "system", L.T("Wygląd: jak w Windows") }, new[] { "jasny", L.T("Wygląd: jasny") }, new[] { "ciemny", L.T("Wygląd: ciemny") } })
            {
                string key = o[0];
                MenuItem it = Item(o[1], "", true, delegate { Settings.Theme = key; ThemeChanged(); });
                it.IsChecked = Settings.Theme == key;
                m.Items.Add(it);
            }
            m.Items.Add(new Separator());
            // Nazwy zawsze we wlasnym jezyku, zeby kazdy znalazl swoj.
            foreach (string[] o in new[] { new[] { "pl", "Język: polski" }, new[] { "en", "Language: English" } })
            {
                string code = o[0];
                MenuItem it = Item(o[1], "", true, delegate { SetLanguage(code); });
                it.IsChecked = L.Code == code;
                m.Items.Add(it);
            }
            m.Items.Add(new Separator());
            m.Items.Add(Item(L.T("Ustaw jako domyślny czytnik"), "", true, OpenDefaultApps));
            m.Items.Add(Item(L.T("Wyczyść listę ostatnich plików"), "", Settings.Recent.Count > 0, delegate { Settings.Recent.Clear(); Settings.Save(); ShowStart(); }));
            m.Items.Add(Item(L.T("O programie"), "", true, About));
            Popup(m, F<UIElement>("bMenu"));
        }

        void SetLanguage(string code)
        {
            Settings.Language = code;
            Settings.Save();
            L.Apply(code);
            toast.Visibility = Visibility.Collapsed;
            rVoice.Items.Clear(); // pierwsza pozycja jest tlumaczona; lista wypelni sie ponownie w SyncRead
            SyncAll();
        }

        void FillContext(DocTab t)
        {
            ContextMenu m = t.Canvas.ContextMenu;
            m.Items.Clear();
            bool sel = t.Canvas.HasSelection;
            m.Items.Add(Item(L.T("Kopiuj"), "Ctrl+C", sel, Copy));
            m.Items.Add(Item(L.T("Zaznacz wszystko"), "Ctrl+A", true, t.Canvas.SelectAll));
            FillEditContext(t, m);
            m.Items.Add(new Separator());
            m.Items.Add(Item(sel ? L.T("Czytaj zaznaczenie na głos") : L.T("Czytaj na głos od tej strony"), sel ? "" : "F5", true, delegate { reader.Stop(); ToggleRead(); }));
            m.Items.Add(Item(L.T("Drukuj…"), "Ctrl+P", true, Print));
        }

        void About()
        {
            List<KeyValuePair<string, string>> r = new List<KeyValuePair<string, string>>();
            r.Add(new KeyValuePair<string, string>(L.T("Program"), App.Name));
            r.Add(new KeyValuePair<string, string>(L.T("Wersja"), System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3)));
            r.Add(new KeyValuePair<string, string>(L.T("Silnik PDF"), L.T("PDFium (licencje: BSD 3-Clause i Apache 2.0)")));
            App.ShowInfo(W, L.T("O programie"), r);
        }

        async void ShowProperties()
        {
            DocTab t = Cur;
            if (t == null) return;
            string[] tags = { "Title", "Author", "Subject", "Keywords", "Creator", "Producer", "CreationDate", "ModDate" };
            string[] names = { L.T("Tytuł"), L.T("Autor"), L.T("Temat"), L.T("Słowa kluczowe"), L.T("Program"), L.T("Utworzył PDF"), L.T("Utworzono"), L.T("Zmieniono") };
            string[] vals = new string[tags.Length];
            await Task.Run(delegate { for (int i = 0; i < tags.Length; i++) vals[i] = t.Doc.GetMeta(tags[i]); });
            List<KeyValuePair<string, string>> rows = new List<KeyValuePair<string, string>>();
            rows.Add(new KeyValuePair<string, string>(L.T("Plik"), t.FilePath));
            try { rows.Add(new KeyValuePair<string, string>(L.T("Rozmiar pliku"), FileSize(new FileInfo(t.FilePath).Length))); } catch (IOException) { }
            rows.Add(new KeyValuePair<string, string>(L.T("Liczba stron"), t.Doc.PageCount.ToString()));
            Size s = t.Doc.PageSizes[t.Canvas.CurrentPage];
            rows.Add(new KeyValuePair<string, string>(L.T("Wymiary tej strony"),
                (s.Width / 72 * 25.4).ToString("0.#") + " × " + (s.Height / 72 * 25.4).ToString("0.#") + " mm"));
            for (int i = 0; i < tags.Length; i++)
                if (vals[i].Trim().Length > 0) rows.Add(new KeyValuePair<string, string>(names[i], i >= 6 ? PdfDate(vals[i]) : vals[i].Trim()));
            App.ShowInfo(W, L.T("Właściwości dokumentu"), rows);
        }

        static string FileSize(long b)
        {
            if (b < 1024) return b + " B";
            if (b < 1024 * 1024) return (b / 1024.0).ToString("0.#") + " KB";
            return (b / 1048576.0).ToString("0.#") + " MB";
        }

        static string PdfDate(string s)
        {
            DateTime d;
            string x = s.StartsWith("D:") ? s.Substring(2) : s;
            if (x.Length >= 14 && DateTime.TryParseExact(x.Substring(0, 14), "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                return d.ToString("d MMMM yyyy, HH:mm", L.Culture);
            return s;
        }

        // ---------- kopiowanie i zapis ----------

        async void Copy()
        {
            DocTab t = Cur;
            int p1, i1, p2, i2;
            if (t == null || !t.Canvas.GetSelection(out p1, out i1, out p2, out i2)) return;
            if (!t.Doc.CanCopy) { Toast(L.T("Autor tego dokumentu zablokował kopiowanie tekstu.")); return; }
            string s = await Task.Run(delegate { return PdfCanvas.CollectText(t.Doc, p1, i1, p2, i2); });
            if (s.Trim().Length == 0) { Toast(L.T("Zaznaczenie nie zawiera tekstu.")); return; }
            try { Clipboard.SetDataObject(s, true); }
            catch (Exception) { Toast(L.T("Schowek jest zajęty przez inny program. Spróbuj ponownie.")); return; }
            if (p2 > p1) Toast(L.F("Skopiowano tekst z {0} stron.", p2 - p1 + 1));
        }

        async void SaveText()
        {
            DocTab t = Cur;
            if (t == null) return;
            if (!t.Doc.CanCopy) { Toast(L.T("Autor tego dokumentu zablokował kopiowanie tekstu.")); return; }
            SaveFileDialog d = new SaveFileDialog { Filter = L.T("Plik tekstowy (*.txt)|*.txt"), FileName = Path.GetFileNameWithoutExtension(t.FilePath) + ".txt" };
            if (d.ShowDialog(W) != true) return;
            Toast(L.T("Zapisywanie tekstu…"));
            try
            {
                bool any = await Task.Run(delegate
                {
                    string s = PdfCanvas.CollectText(t.Doc, 0, 0, t.Doc.PageCount - 1, int.MaxValue);
                    if (s.Trim().Length == 0) return false;
                    File.WriteAllText(d.FileName, s, new UTF8Encoding(true));
                    return true;
                });
                Toast(any ? L.T("Zapisano: ") + Path.GetFileName(d.FileName) : L.T("Ten dokument nie zawiera tekstu. Strony są prawdopodobnie skanem."));
            }
            catch (Exception ex) { MessageBox.Show(W, L.T("Nie udało się zapisać tekstu.\n") + ex.Message, App.Name, MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        // ---------- drukowanie ----------

        async void Print()
        {
            DocTab t = Cur;
            if (t == null) return;
            await CommitInline();
            if (t.Busy || t.Closed) return;
            if (!t.Doc.CanPrint) { Toast(L.T("Autor tego dokumentu zablokował drukowanie.")); return; }
            PrintOptions o = Printing.Ask(W, t.Doc, t.Canvas.CurrentPage);
            if (o == null) return;
            t.Printing++;
            try
            {
                int n = o.Pages.Count;
                await Printing.Run(t.Doc, o, delegate(int i)
                {
                    W.Dispatcher.BeginInvoke(new Action(delegate { Toast(L.F("Przygotowywanie wydruku: strona {0} z {1}", i, n)); }));
                });
                Toast(L.T("Wysłano do drukarki."));
            }
            catch (Exception ex)
            {
                MessageBox.Show(W, L.T("Nie udało się wydrukować.\n") + ex.Message, App.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally { t.Printing--; }
        }

        // ---------- szukanie ----------

        const int MaxMatches = 5000;

        async void Find(DocTab t, string query, bool stay = false)
        {
            int id = ++t.SearchId;
            t.Query = query;
            t.Matches = new List<SearchMatch>();
            t.MatchIndex = -1; t.SearchTruncated = false;
            t.Canvas.Matches = new Dictionary<int, List<SearchMatch>>();
            t.Canvas.CurrentMatch = null;
            t.Canvas.InvalidateVisual();
            string q = System.Text.RegularExpressions.Regex.Replace(query, @"\s+", " ").Trim();
            t.Searching = q.Length > 0;
            if (Cur == t) SyncFind();
            if (q.Length == 0) return;

            int startPage = t.Canvas.CurrentPage;
            for (int p = 0; p < t.Doc.PageCount; p++)
            {
                int page = p;
                List<SearchMatch> found = await Task.Run(delegate { return FindOnPage(t.Doc, page, q); });
                if (id != t.SearchId) return;
                if (found.Count > 0)
                {
                    t.Matches.AddRange(found);
                    t.Canvas.Matches[page] = found;
                    // Pierwsze trafienie od miejsca, w ktorym uzytkownik czyta.
                    if (!stay && t.MatchIndex < 0 && page >= startPage) SelectMatch(t, t.Matches.Count - found.Count);
                    t.Canvas.InvalidateVisual();
                }
                if (t.Matches.Count >= MaxMatches) { t.SearchTruncated = true; break; }
                if (Cur == t && (found.Count > 0 || p % 20 == 0)) SyncFind();
            }
            t.Searching = false;
            if (!stay && t.MatchIndex < 0 && t.Matches.Count > 0) SelectMatch(t, 0);
            if (Cur == t) SyncFind();
        }

        internal static List<SearchMatch> FindOnPage(PdfDoc doc, int page, string q)
        {
            List<SearchMatch> l = new List<SearchMatch>();
            PageInfo info = doc.GetInfo(page);
            string text = info.Norm;
            for (int i = text.IndexOf(q, StringComparison.OrdinalIgnoreCase); i >= 0; i = text.IndexOf(q, i + q.Length, StringComparison.OrdinalIgnoreCase))
            {
                SearchMatch m = new SearchMatch();
                m.Page = page;
                m.Boxes = info.RangeBoxes(info.ToText(i), info.ToText(i + q.Length - 1) + 1);
                l.Add(m);
            }
            return l;
        }

        void SelectMatch(DocTab t, int i)
        {
            t.MatchIndex = i;
            SearchMatch m = t.Matches[i];
            t.Canvas.CurrentMatch = m;
            if (m.Boxes.Count > 0) t.Canvas.EnsureVisible(m.Page, m.Boxes[0]);
            t.Canvas.InvalidateVisual();
        }

        void FindStep(int d)
        {
            DocTab t = Cur;
            if (t == null || t.Matches.Count == 0) return;
            int at = t.MatchIndex < 0 && d > 0 ? -1 : Math.Max(0, t.MatchIndex);
            SelectMatch(t, (at + d + t.Matches.Count) % t.Matches.Count);
            SyncFind();
        }

        void SyncFind()
        {
            DocTab t = Cur;
            string s = "";
            if (t != null && t.Query.Trim().Length > 0)
            {
                if (t.Matches.Count > 0) s = Math.Max(1, t.MatchIndex + 1) + "/" + t.Matches.Count + (t.SearchTruncated ? "+" : t.Searching ? "…" : "");
                else s = t.Searching ? L.T("szukam…") : L.T("brak");
            }
            lFind.Text = s;
            bool any = t != null && t.Matches.Count > 0;
            F<UIElement>("bFindNext").IsEnabled = F<UIElement>("bFindPrev").IsEnabled = any;
        }

        // ---------- czytanie na glos ----------

        void ToggleRead()
        {
            if (reader.Active) { reader.Stop(); return; }
            DocTab t = Cur;
            if (t == null) { SyncRead(); return; }
            if (SpeechReader.Voices().Count == 0)
            {
                Toast(L.T("W Windows nie ma zainstalowanego głosu. Dodasz go w: Ustawienia > Czas i język > Mowa."));
                SyncRead();
                return;
            }
            readTab = t;
            int p1, i1, p2, i2;
            bool sel = t.Canvas.GetSelection(out p1, out i1, out p2, out i2);
            try
            {
                if (sel) { t.Canvas.ClearSelection(); reader.Start(t.Doc, p1, i1, p2, i2); }
                else reader.Start(t.Doc, t.Canvas.CurrentPage, 0, t.Doc.PageCount - 1, int.MaxValue);
            }
            catch (Exception ex)
            {
                reader.Stop();
                Toast(L.T("Nie można czytać na głos: ") + ex.Message);
            }
        }

        void SetRate(int d)
        {
            int r = Math.Max(-10, Math.Min(10, reader.Rate + d));
            if (r == reader.Rate) return;
            reader.Rate = Settings.Rate = r;
            SyncRead();
            reader.Restart();
        }

        void SyncRead()
        {
            bRead.IsChecked = reader.Active;
            readBar.Visibility = Vis(reader.Active && !full);
            if (!reader.Active) return;
            if (rVoice.Items.Count == 0)
            {
                syncing = true;
                rVoice.Items.Add(L.T("Automatyczny (wg języka)"));
                int sel = 0;
                foreach (VoiceInfo2 v in VoiceInfo2.All())
                {
                    rVoice.Items.Add(v.Label);
                    if (v.Name == Settings.Voice) sel = rVoice.Items.Count - 1;
                }
                rVoice.SelectedIndex = sel;
                syncing = false;
            }
            rPause.Content = reader.Paused ? "\uE768" : "\uE769";
            rRate.Text = (reader.Rate > 0 ? "+" : "") + reader.Rate;
            rInfo.Text = (reader.Paused ? L.T("Wstrzymano na stronie ") : L.T("Czytam stronę ")) + (reader.Page + 1);
        }
    }

    class VoiceInfo2
    {
        public string Name, Label;
        public static List<VoiceInfo2> All()
        {
            List<VoiceInfo2> l = new List<VoiceInfo2>();
            foreach (System.Speech.Synthesis.VoiceInfo v in SpeechReader.Voices())
                l.Add(new VoiceInfo2 { Name = v.Name, Label = v.Name.Replace("Microsoft ", "").Replace(" Desktop", "") + " – " + v.Culture.NativeName });
            return l;
        }
    }
}
