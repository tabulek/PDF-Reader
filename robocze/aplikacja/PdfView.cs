// Widok dokumentu: ciagle przewijanie, powiekszanie, zaznaczanie tekstu, podswietlenia.
// Strony rysuje w tle RenderWorker; tutaj sa tylko gotowe obrazy.
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CzytnikPDF
{
    enum FitMode { None, Width, Page }

    /// Read = zwykle czytanie; reszta to narzedzia z paska edycji.
    enum Tool { Read, Select, Text, Highlight, Underline, Strike, Pen, Rect, Line, Arrow, Cover }

    class Job
    {
        public string Key;
        public Action Run;
    }

    /// Jeden watek roboczy na dokument. Nowa lista zadan zastepuje poprzednia, wiec przy szybkim
    /// przewijaniu nie rysujemy stron, ktore juz zniknely z ekranu.
    class RenderWorker
    {
        readonly object lk = new object();
        readonly HashSet<string> inFlight = new HashSet<string>();
        readonly LinkedList<Job> low = new LinkedList<Job>();
        List<Job> jobs = new List<Job>();
        bool stop;

        public RenderWorker()
        {
            Thread t = new Thread(Loop, 4 * 1024 * 1024);
            t.IsBackground = true;
            t.Name = "Rysowanie stron";
            t.Start();
        }

        public void SetJobs(List<Job> list)
        {
            lock (lk)
            {
                list.RemoveAll(delegate(Job j) { return inFlight.Contains(j.Key); });
                jobs = list;
                Monitor.Pulse(lk);
            }
        }

        /// Miniatury: najnowsze najpierw, zawsze po stronach glownego widoku.
        public void AddLow(Job j)
        {
            lock (lk)
            {
                low.AddFirst(j);
                while (low.Count > 60) low.RemoveLast();
                Monitor.Pulse(lk);
            }
        }

        public void Done(string key) { lock (lk) inFlight.Remove(key); }

        public void Stop() { lock (lk) { stop = true; Monitor.PulseAll(lk); } }

        void Loop()
        {
            while (true)
            {
                Job j;
                lock (lk)
                {
                    while (!stop && jobs.Count == 0 && low.Count == 0) Monitor.Wait(lk);
                    if (stop) return;
                    if (jobs.Count > 0) { j = jobs[0]; jobs.RemoveAt(0); inFlight.Add(j.Key); }
                    else { j = low.First.Value; low.RemoveFirst(); }
                }
                try { j.Run(); }
                catch (Exception) { Done(j.Key); }
            }
        }
    }

    class SearchMatch
    {
        public int Page;
        public List<Box> Boxes;
    }

    partial class PdfCanvas : FrameworkElement
    {
        class Bmp
        {
            public BitmapSource Img;
            public int FullW, FullH, Rot, Rev;
            public bool Night;
            public Int32Rect Region;
        }

        const double Gap = 12, Side = 16;
        const double PxPerPt = 96.0 / 72.0;
        const double MaxBasePixels = 12e6, ReducedBasePixels = 3e6;
        public const double MinZoom = 0.1, MaxZoom = 16;

        readonly PdfDoc doc;
        readonly RenderWorker worker;
        Size[] sizes; // wlasna kopia: edycja w tle moze juz zmieniac liczbe stron
        double[] cum;
        double maxW;
        double zoom = 1;
        FitMode fit = FitMode.Width;
        int rot;
        bool night;
        double offX, offY;
        int current;
        bool scheduled;
        bool closed;

        readonly Dictionary<int, Bmp> bases = new Dictionary<int, Bmp>();
        readonly Dictionary<int, Bmp> details = new Dictionary<int, Bmp>();
        readonly Dictionary<int, PageInfo> infos = new Dictionary<int, PageInfo>();

        // zaznaczenie: (strona, pozycja w tekscie)
        int aPage = -1, aIdx, fPage = -1, fIdx;
        bool selecting, panning;
        Point panStart; double panX, panY;
        LinkInfo pressedLink;

        public Dictionary<int, List<SearchMatch>> Matches = new Dictionary<int, List<SearchMatch>>();
        public SearchMatch CurrentMatch;
        int speechPage = -1; List<Box> speechBoxes;

        public event Action ViewChanged;
        public event Action SelectionChanged;
        public event Action<LinkInfo> LinkClicked;

        static readonly Brush SelBrush = Frozen(Color.FromArgb(90, 0, 103, 192));
        static readonly Brush MatchBrush = Frozen(Color.FromArgb(105, 255, 210, 0));
        static readonly Brush CurMatchBrush = Frozen(Color.FromArgb(150, 255, 130, 0));
        static readonly Brush SpeechBrush = Frozen(Color.FromArgb(110, 60, 200, 90));
        static readonly Brush NightPaper = Frozen(Color.FromRgb(30, 30, 30));
        static readonly Pen Border = MakePen();

        static Brush Frozen(Color c) { SolidColorBrush b = new SolidColorBrush(c); b.Freeze(); return b; }
        static Pen MakePen() { Pen p = new Pen(Frozen(Color.FromArgb(50, 0, 0, 0)), 1); p.Freeze(); return p; }

        public PdfCanvas(PdfDoc doc, RenderWorker worker)
        {
            this.doc = doc; this.worker = worker;
            Focusable = true;
            FocusVisualStyle = null;
            ClipToBounds = true;
            UseLayoutRounding = true;
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.Linear);
            sizes = doc.PageSizes;
            BuildLayout();
        }

        // ---------- uklad ----------

        public double Zoom { get { return zoom; } }
        public FitMode Fit { get { return fit; } }
        public int Rotation { get { return rot; } }
        public int CurrentPage { get { return current; } }
        public double OffsetX { get { return offX; } }
        public double OffsetY { get { return offY; } }
        double S { get { return zoom * PxPerPt; } }
        public double ExtentWidth { get { return Math.Max(ActualWidth, maxW * S + 2 * Side); } }
        public double ExtentHeight { get { return cum[sizes.Length] * S + Gap * (sizes.Length + 1); } }
        public double MaxX { get { return Math.Max(0, ExtentWidth - ActualWidth); } }
        public double MaxY { get { return Math.Max(0, ExtentHeight - ActualHeight); } }

        double PW(int i) { return (rot & 1) == 0 ? sizes[i].Width : sizes[i].Height; }
        double PH(int i) { return (rot & 1) == 0 ? sizes[i].Height : sizes[i].Width; }

        void BuildLayout()
        {
            int n = sizes.Length;
            cum = new double[n + 1];
            maxW = 1;
            for (int i = 0; i < n; i++) { cum[i + 1] = cum[i] + PH(i); maxW = Math.Max(maxW, PW(i)); }
        }

        double PageTop(int i) { return cum[i] * S + Gap * (i + 1); }

        int PageAtY(double y)
        {
            int lo = 0, hi = sizes.Length - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (PageTop(mid) <= y) lo = mid; else hi = mid - 1;
            }
            return lo;
        }

        double Dpi { get { return VisualTreeHelper.GetDpi(this).DpiScaleX; } }

        /// Prostokat strony na ekranie, wyrownany do pikseli.
        Rect PageRect(int i)
        {
            double d = Dpi;
            double w = Math.Max(1, Math.Round(PW(i) * S * d)) / d, h = Math.Max(1, Math.Round(PH(i) * S * d)) / d;
            double x = Math.Round(((ExtentWidth - w) / 2 - offX) * d) / d;
            double y = Math.Round((PageTop(i) - offY) * d) / d;
            return new Rect(x, y, w, h);
        }

        Rect ToView(int page, Rect pr, Box b)
        {
            Point p = PtToView(page, pr, b.L, b.T), q = PtToView(page, pr, b.R, b.B);
            return new Rect(p, q);
        }

        Point PtToView(int page, Rect pr, double x, double y)
        {
            double W = sizes[page].Width, H = sizes[page].Height, rx = x, ry = y;
            if (rot == 1) { rx = H - y; ry = x; }
            else if (rot == 2) { rx = W - x; ry = H - y; }
            else if (rot == 3) { rx = y; ry = W - x; }
            return new Point(pr.X + rx * S, pr.Y + ry * S);
        }

        Point ViewToPt(int page, Rect pr, Point v)
        {
            double W = sizes[page].Width, H = sizes[page].Height;
            double rx = (v.X - pr.X) / S, ry = (v.Y - pr.Y) / S;
            if (rot == 1) return new Point(ry, H - rx);
            if (rot == 2) return new Point(W - rx, H - ry);
            if (rot == 3) return new Point(W - ry, rx);
            return new Point(rx, ry);
        }

        // ---------- przewijanie i powiekszenie ----------

        public void ScrollTo(double x, double y)
        {
            SetOffset(x, y);
            UpdateCurrent();
            Changed();
        }

        void SetOffset(double x, double y)
        {
            offX = Math.Max(0, Math.Min(MaxX, x));
            offY = Math.Max(0, Math.Min(MaxY, y));
        }

        void UpdateCurrent() { current = PageAtY(offY + Math.Min(ActualHeight / 3, 300)); }

        void Changed()
        {
            InvalidateVisual();
            Schedule();
            if (ViewChanged != null) ViewChanged();
        }

        public void GoToPage(int page, double yPoints)
        {
            page = Math.Max(0, Math.Min(sizes.Length - 1, page));
            double y = PageTop(page) - Gap / 2;
            if (yPoints > 0 && rot == 0) y = PageTop(page) + yPoints * S - 24;
            // Strona, ktora miesci sie na szerokosc, ma byc widoczna w calosci takze obok szerszych stron.
            double x = PW(page) * S <= ActualWidth ? MaxX / 2 : offX;
            SetOffset(x, y);
            current = page;
            Changed();
        }

        public void SetZoom(double z, Point? anchor)
        {
            fit = FitMode.None;
            ApplyZoom(z, anchor);
        }

        public void SetFit(FitMode m)
        {
            fit = m;
            if (m != FitMode.None && ActualWidth > 0)
            {
                int page = current;
                ApplyZoom(FitZoom(), null);
                if (m == FitMode.Page) GoToPage(page, -1);
            }
        }

        double FitZoom()
        {
            // Pojedyncza ogromna strona nie powinna zmniejszac calej reszty, wiec liczy sie biezaca.
            double z = (ActualWidth - 2 * Side) / (PW(current) * PxPerPt);
            if (fit == FitMode.Page) z = Math.Min(z, (ActualHeight - Gap) / (PH(current) * PxPerPt));
            return z;
        }

        void ApplyZoom(double z, Point? anchor)
        {
            z = Math.Max(MinZoom, Math.Min(MaxZoom, z));
            if (double.IsNaN(z)) return;
            Point a = anchor ?? new Point(ActualWidth / 2, 0);
            int page = PageAtY(offY + a.Y);
            Rect pr = PageRect(page);
            double fx = (a.X - pr.X) / S, fy = (a.Y - pr.Y) / S;
            // W odstepie nad strona nie skalujemy odleglosci.
            double fixedY = 0;
            if (a.Y < pr.Y) { fixedY = pr.Y - a.Y; fy = 0; }
            zoom = z;
            double x = (ExtentWidth - PW(page) * S) / 2 + fx * S - a.X;
            double y = PageTop(page) + fy * S - fixedY - a.Y;
            SetOffset(x, y);
            UpdateCurrent();
            Changed();
        }

        public void Rotate(int delta)
        {
            int page = current;
            rot = (rot + delta + 4) & 3;
            details.Clear();
            BuildLayout();
            if (fit != FitMode.None) zoom = Math.Max(MinZoom, Math.Min(MaxZoom, FitZoom()));
            GoToPage(page, -1);
        }

        public bool Night
        {
            get { return night; }
            set { if (night == value) return; night = value; details.Clear(); Changed(); }
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo info)
        {
            base.OnRenderSizeChanged(info);
            if (ActualWidth <= 0 || ActualHeight <= 0) return;
            if (fit != FitMode.None)
            {
                int page = current;
                double z = FitZoom();
                if (Math.Abs(z - zoom) > 1e-6)
                {
                    bool first = info.PreviousSize.Width <= 0;
                    ApplyZoom(z, null);
                    if (first || fit == FitMode.Page) { GoToPage(page, -1); return; }
                    current = page;
                }
            }
            SetOffset(offX, offY);
            Changed();
        }

        protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
        {
            base.OnDpiChanged(oldDpi, newDpi);
            Changed();
        }

        /// Przewija tak, zeby fragment strony byl widoczny.
        public void EnsureVisible(int page, Box b)
        {
            Rect pr = PageRect(page);
            Rect r = ToView(page, pr, b);
            double x = offX, y = offY;
            if (r.Top < 30 || r.Bottom > ActualHeight - 60) y = offY + r.Top - ActualHeight / 3;
            if (r.Left < 10 || r.Right > ActualWidth - 10) x = offX + r.Left - ActualWidth / 3;
            if (x == offX && y == offY) return;
            SetOffset(x, y);
            current = page;
            Changed();
        }

        // ---------- kolejka rysowania ----------

        void Schedule()
        {
            if (scheduled || closed) return;
            scheduled = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate { scheduled = false; BuildJobs(); }));
        }

        void VisibleRange(out int first, out int last)
        {
            first = PageAtY(offY);
            last = PageAtY(offY + Math.Max(0, ActualHeight - 1));
        }

        void BuildJobs()
        {
            if (closed || ActualWidth <= 0 || ActualHeight <= 0) return;
            int first, last;
            VisibleRange(out first, out last);
            List<Job> jobs = new List<Job>();

            for (int i = first; i <= last; i++) AddBase(jobs, i);
            for (int i = first; i <= last; i++) AddDetail(jobs, i);
            for (int i = first; i <= last; i++) AddInfo(jobs, i);
            if (last + 1 < sizes.Length) AddBase(jobs, last + 1);
            if (first > 0) AddBase(jobs, first - 1);

            Trim(bases, first - 2, last + 2);
            Trim(details, first, last);
            Trim(infos, first - 5, last + 5);
            worker.SetJobs(jobs);
        }

        static void Trim<T>(Dictionary<int, T> d, int lo, int hi)
        {
            List<int> drop = null;
            foreach (int k in d.Keys)
                if (k < lo || k > hi) { if (drop == null) drop = new List<int>(); drop.Add(k); }
            if (drop != null) foreach (int k in drop) d.Remove(k);
        }

        void FullSize(int i, out int w, out int h)
        {
            double d = Dpi;
            w = Math.Max(1, (int)Math.Round(PW(i) * S * d));
            h = Math.Max(1, (int)Math.Round(PH(i) * S * d));
        }

        void AddBase(List<Job> jobs, int i)
        {
            int w, h;
            FullSize(i, out w, out h);
            double area = (double)w * h;
            if (area > MaxBasePixels)
            {
                double k = Math.Sqrt(ReducedBasePixels / area);
                w = Math.Max(1, (int)(w * k)); h = Math.Max(1, (int)(h * k));
            }
            Bmp old;
            if (bases.TryGetValue(i, out old) && old.FullW == w && old.FullH == h && old.Rot == rot && old.Night == night && old.Rev == RevOf(i)) return;
            jobs.Add(MakeRender(bases, "b", i, w, h, new Int32Rect(0, 0, w, h)));
        }

        void AddDetail(List<Job> jobs, int i)
        {
            int w, h;
            FullSize(i, out w, out h);
            if ((double)w * h <= MaxBasePixels) { details.Remove(i); return; }
            double d = Dpi;
            Rect pr = PageRect(i);
            Rect vis = Rect.Intersect(pr, new Rect(0, 0, ActualWidth, ActualHeight));
            if (vis.IsEmpty || vis.Width < 1 || vis.Height < 1) return;
            int l = (int)((vis.X - pr.X) * d), t = (int)((vis.Y - pr.Y) * d);
            int r = Math.Min(w, l + (int)Math.Ceiling(vis.Width * d) + 1), b = Math.Min(h, t + (int)Math.Ceiling(vis.Height * d) + 1);
            Bmp old;
            if (details.TryGetValue(i, out old) && old.FullW == w && old.FullH == h && old.Rot == rot && old.Night == night && old.Rev == RevOf(i)
                && old.Region.X <= l && old.Region.Y <= t && old.Region.X + old.Region.Width >= r && old.Region.Y + old.Region.Height >= b) return;
            const int M = 250;
            l = Math.Max(0, l - M); t = Math.Max(0, t - M); r = Math.Min(w, r + M); b = Math.Min(h, b + M);
            jobs.Add(MakeRender(details, "d", i, w, h, new Int32Rect(l, t, r - l, b - t)));
        }

        Job MakeRender(Dictionary<int, Bmp> target, string kind, int page, int w, int h, Int32Rect region)
        {
            Bmp n = new Bmp();
            n.FullW = w; n.FullH = h; n.Rot = rot; n.Night = night; n.Region = region; n.Rev = RevOf(page);
            int structure = structureRev;
            Job j = new Job();
            j.Key = kind + page + "|" + w + "|" + h + "|" + rot + "|" + night + "|" + region + "|" + n.Rev;
            j.Run = delegate
            {
                n.Img = doc.Render(page, n.FullW, n.FullH, n.Region, n.Rot, n.Night);
                Post(j.Key, delegate { if (structure == structureRev) { target[page] = n; DropGhosts(page, n.Rev); } });
            };
            return j;
        }

        void AddInfo(List<Job> jobs, int i)
        {
            if (infos.ContainsKey(i)) return;
            Job j = new Job();
            int rev = RevOf(i);
            j.Key = "i" + i + "|" + rev;
            j.Run = delegate
            {
                PageInfo info = doc.GetInfo(i);
                Post(j.Key, delegate { if (rev == RevOf(i)) infos[i] = info; });
            };
            jobs.Add(j);
        }

        void Post(string key, Action apply)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(delegate
            {
                worker.Done(key);
                if (closed) return;
                apply();
                InvalidateVisual();
                Schedule();
            }));
        }

        public void Close()
        {
            closed = true;
            bases.Clear(); details.Clear(); infos.Clear();
        }

        // ---------- rysowanie ----------

        protected override void OnRender(DrawingContext dc)
        {
            Brush bg = TryFindResource("CanvasBg") as Brush ?? Brushes.Gray;
            dc.DrawRectangle(bg, null, new Rect(0, 0, ActualWidth, ActualHeight));
            if (ActualWidth <= 0 || ActualHeight <= 0) return;
            double d = Dpi;
            int first, last;
            VisibleRange(out first, out last);
            for (int i = first; i <= last; i++)
            {
                Rect pr = PageRect(i);
                dc.DrawRectangle(null, Border, new Rect(pr.X - 0.5, pr.Y - 0.5, pr.Width + 1, pr.Height + 1));
                dc.DrawRectangle(night ? NightPaper : Brushes.White, null, pr);
                Bmp b;
                if (bases.TryGetValue(i, out b) && b.Img != null && b.Rot == rot && b.Night == night) dc.DrawImage(b.Img, pr);
                if (details.TryGetValue(i, out b) && b.Img != null && b.Rot == rot && b.Night == night)
                {
                    double kx = pr.Width / b.FullW, ky = pr.Height / b.FullH;
                    dc.DrawImage(b.Img, new Rect(pr.X + b.Region.X * kx, pr.Y + b.Region.Y * ky, b.Region.Width * kx, b.Region.Height * ky));
                }

                List<SearchMatch> ms;
                if (Matches.TryGetValue(i, out ms))
                    foreach (SearchMatch m in ms)
                        foreach (Box x in m.Boxes)
                            dc.DrawRectangle(m == CurrentMatch ? CurMatchBrush : MatchBrush, null, ToView(i, pr, x));

                if (speechPage == i && speechBoxes != null)
                    foreach (Box x in speechBoxes) dc.DrawRectangle(SpeechBrush, null, ToView(i, pr, x));

                int s, e; PageInfo info;
                if (SelectionOn(i, out s, out e) && infos.TryGetValue(i, out info))
                    foreach (Box x in info.RangeBoxes(s, e)) dc.DrawRectangle(SelBrush, null, ToView(i, pr, x));

                RenderEdit(dc, i, pr);
            }
        }

        public void SetSpeech(int page, List<Box> boxes)
        {
            speechPage = page; speechBoxes = boxes;
            if (boxes != null && boxes.Count > 0) EnsureVisible(page, boxes[0]);
            InvalidateVisual();
        }

        // ---------- zaznaczanie ----------

        public bool HasSelection { get { return aPage >= 0 && fPage >= 0 && (aPage != fPage || aIdx != fIdx); } }

        void Ordered(out int p1, out int i1, out int p2, out int i2)
        {
            bool fwd = aPage < fPage || (aPage == fPage && aIdx <= fIdx);
            p1 = fwd ? aPage : fPage; i1 = fwd ? aIdx : fIdx;
            p2 = fwd ? fPage : aPage; i2 = fwd ? fIdx : aIdx;
        }

        bool SelectionOn(int page, out int s, out int e)
        {
            s = e = 0;
            if (!HasSelection) return false;
            int p1, i1, p2, i2;
            Ordered(out p1, out i1, out p2, out i2);
            if (page < p1 || page > p2) return false;
            s = page == p1 ? i1 : 0;
            e = page == p2 ? i2 : int.MaxValue;
            return e > s;
        }

        public bool GetSelection(out int p1, out int i1, out int p2, out int i2)
        {
            p1 = i1 = p2 = i2 = 0;
            if (!HasSelection) return false;
            Ordered(out p1, out i1, out p2, out i2);
            return true;
        }

        public void SelectAll()
        {
            aPage = 0; aIdx = 0; fPage = sizes.Length - 1; fIdx = int.MaxValue;
            SelChanged();
        }

        public void ClearSelection()
        {
            if (aPage < 0) return;
            aPage = fPage = -1;
            SelChanged();
        }

        void SelChanged() { InvalidateVisual(); if (SelectionChanged != null) SelectionChanged(); }

        /// Wolac poza watkiem interfejsu.
        public static string CollectText(PdfDoc doc, int p1, int i1, int p2, int i2)
        {
            StringBuilder sb = new StringBuilder();
            for (int p = p1; p <= p2; p++)
            {
                PageInfo info = doc.GetInfo(p);
                if (p > p1) sb.Append("\r\n");
                sb.Append(info.CopyText(p == p1 ? i1 : 0, p == p2 ? i2 : int.MaxValue));
            }
            return sb.ToString();
        }

        /// Znak pod punktem; "nearest" szuka najblizszego, gdy wskaznik jest obok tekstu.
        static int CharAt(PageInfo info, Point p, bool nearest, out bool after)
        {
            after = false;
            int best = -1; double bestD = double.MaxValue;
            for (int i = 0; i < info.Boxes.Length; i++)
            {
                Box b = info.Boxes[i];
                if (b.Empty) continue;
                double dx = p.X < b.L ? b.L - p.X : p.X > b.R ? p.X - b.R : 0;
                double dy = p.Y < b.T ? b.T - p.Y : p.Y > b.B ? p.Y - b.B : 0;
                double dist = dx + dy * 4;
                if (dist < bestD) { bestD = dist; best = i; if (dist == 0) break; }
            }
            if (best < 0 || (!nearest && bestD > 0)) return -1;
            after = p.X > (info.Boxes[best].L + info.Boxes[best].R) / 2;
            return best;
        }

        bool Hit(Point v, bool nearest, out int page, out int idx)
        {
            idx = 0;
            page = PageAtY(offY + v.Y);
            PageInfo info;
            if (!infos.TryGetValue(page, out info)) return false;
            bool after;
            int c = CharAt(info, ViewToPt(page, PageRect(page), v), nearest, out after);
            if (c < 0) return false;
            idx = after ? c + 1 : c;
            return true;
        }

        LinkInfo LinkAt(Point v)
        {
            int page = PageAtY(offY + v.Y);
            PageInfo info;
            if (!infos.TryGetValue(page, out info)) return null;
            Point p = ViewToPt(page, PageRect(page), v);
            foreach (LinkInfo l in info.Links)
                if (p.X >= l.Area.L && p.X <= l.Area.R && p.Y >= l.Area.T && p.Y <= l.Area.B) return l;
            return null;
        }

        void SelectWord(Point v)
        {
            int page = PageAtY(offY + v.Y);
            PageInfo info; bool after;
            if (!infos.TryGetValue(page, out info)) return;
            int c = CharAt(info, ViewToPt(page, PageRect(page), v), false, out after);
            if (c < 0) return;
            int s = c, e = c;
            while (s > 0 && char.IsLetterOrDigit(info.Text[s - 1])) s--;
            while (e < info.Text.Length && char.IsLetterOrDigit(info.Text[e])) e++;
            if (e == s) e = c + 1;
            aPage = fPage = page; aIdx = s; fIdx = e;
            SelChanged();
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            Point p = e.GetPosition(this);
            if (e.ChangedButton == MouseButton.Middle)
            {
                panning = true; panStart = p; panX = offX; panY = offY;
                Cursor = Cursors.ScrollAll;
                CaptureMouse();
                e.Handled = true;
            }
            else if (e.ChangedButton == MouseButton.Left)
            {
                e.Handled = true;
                if (Pressed != null) Pressed();
                if (EditDown(p, e.ClickCount)) return;
                if (e.ClickCount == 2) { SelectWord(p); if (IsMarkup) MarkupDone(); return; }
                int page, idx;
                bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
                pressedLink = shift || IsMarkup ? null : LinkAt(p);
                if (shift && aPage >= 0)
                {
                    if (Hit(p, true, out page, out idx)) { fPage = page; fIdx = idx; SelChanged(); }
                }
                else
                {
                    ClearSelection();
                    if (Hit(p, true, out page, out idx)) { aPage = fPage = page; aIdx = fIdx = idx; }
                }
                selecting = aPage >= 0;
                CaptureMouse();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Point p = e.GetPosition(this);
            if (panning) { ScrollTo(panX - (p.X - panStart.X), panY - (p.Y - panStart.Y)); return; }
            if (EditMove(p)) return;
            if (IsMouseCaptured && selecting)
            {
                if (p.Y < 0) ScrollTo(offX, offY + p.Y / 2);
                else if (p.Y > ActualHeight) ScrollTo(offX, offY + (p.Y - ActualHeight) / 2);
                Point c = new Point(p.X, Math.Max(0, Math.Min(ActualHeight - 1, p.Y)));
                int page, idx;
                if (Hit(c, true, out page, out idx) && (page != fPage || idx != fIdx))
                {
                    fPage = page; fIdx = idx;
                    SelChanged();
                }
                return;
            }
            LinkInfo link = IsMarkup ? null : LinkAt(p);
            int pg, ix;
            Cursor = link != null ? Cursors.Hand : Hit(p, false, out pg, out ix) ? Cursors.IBeam : Cursors.Arrow;
            string tip = link == null ? null : link.Uri ?? L.T("Przejdź do strony ") + (link.Page + 1);
            if (!Equals(ToolTip, tip)) ToolTip = tip;
        }

        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.ChangedButton == MouseButton.Middle && panning) { panning = false; Cursor = Cursors.Arrow; ReleaseMouseCapture(); }
            if (e.ChangedButton == MouseButton.Left && EditUp(e.GetPosition(this))) return;
            if (e.ChangedButton == MouseButton.Left && IsMouseCaptured)
            {
                selecting = false;
                if (IsMarkup && HasSelection) { ReleaseMouseCapture(); MarkupDone(); return; }
                ReleaseMouseCapture();
                LinkInfo l = pressedLink;
                pressedLink = null;
                if (l != null && !HasSelection && LinkAt(e.GetPosition(this)) == l && LinkClicked != null) LinkClicked(l);
            }
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            selecting = panning = false;
            EditLost();
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            e.Handled = true;
            if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
            {
                SetZoom(zoom * Math.Pow(1.1, e.Delta / 120.0), e.GetPosition(this));
                return;
            }
            double lines = SystemParameters.WheelScrollLines;
            double step = (lines < 0 ? ActualHeight * 0.9 : lines * 36) * e.Delta / 120.0;
            if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0) ScrollTo(offX - step, offY);
            else ScrollTo(offX, offY - step);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Alt)) != 0) return;
            double page = Math.Max(60, ActualHeight - 60);
            bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
            if (Nudge(e.Key, shift ? 10 : 1)) { e.Handled = true; return; }
            switch (e.Key)
            {
                case Key.Down: ScrollTo(offX, offY + 60); break;
                case Key.Up: ScrollTo(offX, offY - 60); break;
                case Key.Left: if (MaxX > 0) ScrollTo(offX - 60, offY); else GoToPage(current - 1, -1); break;
                case Key.Right: if (MaxX > 0) ScrollTo(offX + 60, offY); else GoToPage(current + 1, -1); break;
                case Key.PageDown: ScrollTo(offX, offY + page); break;
                case Key.PageUp: ScrollTo(offX, offY - page); break;
                case Key.Space: ScrollTo(offX, offY + (shift ? -page : page)); break;
                case Key.Home: ScrollTo(offX, 0); break;
                case Key.End: ScrollTo(offX, MaxY); break;
                default: return;
            }
            e.Handled = true;
        }
    }

    /// PdfCanvas z paskami przewijania.
    class PdfView : Grid
    {
        public readonly PdfCanvas Canvas;
        /// Nakladka na strone: pole, w ktorym wpisuje sie tekst.
        public readonly System.Windows.Controls.Canvas Overlay = new System.Windows.Controls.Canvas { ClipToBounds = true };
        readonly ScrollBar v = new ScrollBar(), h = new ScrollBar();
        bool updating;

        public PdfView(PdfDoc doc, RenderWorker worker)
        {
            Canvas = new PdfCanvas(doc, worker);
            ColumnDefinitions.Add(new ColumnDefinition());
            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition());
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            v.Orientation = Orientation.Vertical;
            h.Orientation = Orientation.Horizontal;
            SetColumn(v, 1); SetRow(h, 1);
            Children.Add(Canvas); Children.Add(Overlay); Children.Add(v); Children.Add(h);
            Canvas.ViewChanged += Sync;
            v.ValueChanged += delegate { if (!updating) Canvas.ScrollTo(Canvas.OffsetX, v.Value); };
            h.ValueChanged += delegate { if (!updating) Canvas.ScrollTo(h.Value, Canvas.OffsetY); };
        }

        void Sync()
        {
            updating = true;
            v.Maximum = Canvas.MaxY; v.ViewportSize = Canvas.ActualHeight; v.LargeChange = Math.Max(1, Canvas.ActualHeight * 0.9); v.SmallChange = 60;
            h.Maximum = Canvas.MaxX; h.ViewportSize = Canvas.ActualWidth; h.LargeChange = Math.Max(1, Canvas.ActualWidth * 0.9); h.SmallChange = 60;
            v.Value = Canvas.OffsetY; h.Value = Canvas.OffsetX;
            v.IsEnabled = Canvas.MaxY > 0.5;
            h.Visibility = Canvas.MaxX > 0.5 ? Visibility.Visible : Visibility.Collapsed;
            updating = false;
        }
    }
}
