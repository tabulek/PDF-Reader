// Widok dokumentu, czesc edycyjna: rysowanie narzedziami, wskazywanie, przenoszenie i skalowanie elementow.
// Widok niczego nie zmienia w dokumencie - zglasza zdarzenia, a zmiany wykonuje okno (EditWindow.cs).
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace CzytnikPDF
{
    partial class PdfCanvas
    {
        /// Narysowany ksztalt pokazywany do chwili, gdy nowy obraz strony juz go zawiera.
        class Ghost { public int Page, Rev; public Tool Tool; public List<Point> Points; public Color Color; public double Width; }

        const int DragNone = 0, DragMove = 1, DragSize = 2;
        const double Grip = 9;

        Tool tool = Tool.Read;
        ObjInfo sel;
        public Color InkColor = Colors.Black;
        public double InkWidth = 2;

        readonly Dictionary<int, int> revs = new Dictionary<int, int>();
        int revAll, revNext, structureRev;
        readonly List<Ghost> ghosts = new List<Ghost>();

        Ghost drawing;
        int drag, corner, pressPage;
        Point press; Rect dragRect; bool dragged;
        FieldInfo pressedField;

        public event Action Pressed;
        public event Action<int, Point> TextPlaced;
        public event Action<Tool, int, List<Point>> Drawn;
        public event Action<Tool> MarkupReady;
        public event Action<int, Point, bool> ObjectWanted;
        public event Action<ObjInfo, Rect> ObjectMoved;
        public event Action<int, FieldInfo> FieldClicked;

        static readonly Brush FieldBrush = Frozen(Color.FromArgb(34, 0, 103, 192));
        static readonly Brush AccentBrush = Frozen(Color.FromRgb(0, 103, 192));
        static readonly Pen SelPen = MakeSelPen();
        static Pen MakeSelPen() { Pen p = new Pen(Frozen(Color.FromRgb(0, 103, 192)), 1.5) { DashStyle = new DashStyle(new double[] { 4, 3 }, 0) }; p.Freeze(); return p; }

        public Tool Tool
        {
            get { return tool; }
            set
            {
                if (tool == value) return;
                tool = value;
                drawing = null; drag = DragNone;
                Cursor = Cursors.Arrow; ToolTip = null;
                if (value != Tool.Read && !IsMarkup) ClearSelection();
                if (value != Tool.Select) Sel = null;
                InvalidateVisual();
            }
        }

        public ObjInfo Sel
        {
            get { return sel; }
            set { sel = value; if (!IsMouseCaptured || value == null) drag = DragNone; InvalidateVisual(); if (ObjectSelected != null) ObjectSelected(); }
        }
        public event Action ObjectSelected;

        bool IsMarkup { get { return tool == Tool.Highlight || tool == Tool.Underline || tool == Tool.Strike; } }
        bool IsDrawing { get { return tool == Tool.Pen || tool == Tool.Rect || tool == Tool.Line || tool == Tool.Arrow || tool == Tool.Cover; } }

        // ---------- zmiana dokumentu ----------

        int RevOf(int page) { int r; return revs.TryGetValue(page, out r) ? r : revAll; }

        /// Po zmianie w dokumencie: page = zmieniona strona albo -1, gdy zmienil sie uklad stron.
        public void DocumentChanged(int page)
        {
            revNext++;
            if (page >= 0) { revs[page] = revNext; infos.Remove(page); }
            else
            {
                revs.Clear(); revAll = revNext; structureRev++;
                sizes = doc.PageSizes;
                bases.Clear(); details.Clear(); infos.Clear(); ghosts.Clear();
                aPage = fPage = -1; speechPage = -1;
                BuildLayout();
                current = Math.Min(current, sizes.Length - 1);
                if (fit != FitMode.None && ActualWidth > 0) zoom = Math.Max(MinZoom, Math.Min(MaxZoom, FitZoom()));
                SetOffset(offX, offY);
            }
            Changed();
        }

        void DropGhosts(int page, int rev) { ghosts.RemoveAll(delegate(Ghost g) { return g.Page == page && rev > g.Rev; }); }
        public void ClearGhosts() { ghosts.Clear(); InvalidateVisual(); }

        // ---------- polozenie dla pola tekstowego ----------

        public double Scale { get { return S; } }
        public Point ToScreen(int page, Point p) { return PtToView(page, PageRect(page), p.X, p.Y); }
        public Rect ToScreen(int page, Box b) { return ToView(page, PageRect(page), b); }

        public void ScrollDown(double px) { SetOffset(offX, offY + px); Changed(); }

        /// Punkt strony odpowiadajacy srodkowi widoku; tam trafiaja obrazy i tekst ze schowka.
        public Point Center(out int page)
        {
            Point v = new Point(ActualWidth / 2, ActualHeight / 2);
            page = PageAtY(offY + v.Y);
            return Inside(page, ViewToPt(page, PageRect(page), v));
        }

        Point Inside(int page, Point p)
        {
            return new Point(Math.Max(0, Math.Min(sizes[page].Width, p.X)), Math.Max(0, Math.Min(sizes[page].Height, p.Y)));
        }

        // ---------- mysz ----------

        FieldInfo FieldAt(Point v, out int page)
        {
            page = PageAtY(offY + v.Y);
            PageInfo info;
            if ((tool != Tool.Read && tool != Tool.Select) || !doc.CanFill || !infos.TryGetValue(page, out info)) return null;
            Point p = ViewToPt(page, PageRect(page), v);
            foreach (FieldInfo f in info.Fields)
                if (f.Fillable && p.X >= f.Area.L && p.X <= f.Area.R && p.Y >= f.Area.T && p.Y <= f.Area.B) return f;
            return null;
        }

        bool EditDown(Point v, int clicks)
        {
            int page;
            FieldInfo field = FieldAt(v, out page);
            if (field != null) { pressedField = field; pressPage = page; CaptureMouse(); return true; }
            if (tool == Tool.Read) return false;
            Rect pr = PageRect(page);
            bool on = pr.Contains(v);
            Point p = ViewToPt(page, pr, v);
            if (IsMarkup)
            {
                // Skan nie ma tekstu do zaznaczenia, wiec zakresla sie prostokatem.
                PageInfo info;
                if (!on || !infos.TryGetValue(page, out info) || info.Boxes.Length > 0) return false;
            }
            if (!on && tool != Tool.Select) return true;
            if (tool == Tool.Text) { if (TextPlaced != null) TextPlaced(page, p); return true; }
            if (IsDrawing || IsMarkup)
            {
                drawing = new Ghost { Page = page, Tool = tool, Points = new List<Point> { p }, Color = InkColor, Width = InkWidth };
                CaptureMouse();
                return true;
            }

            // Tool.Select
            press = v; pressPage = page; dragged = false;
            corner = sel != null && sel.CanMove ? GripAt(v) : -1;
            if (corner >= 0) { drag = DragSize; dragRect = SelRect(); CaptureMouse(); return true; }
            if (clicks == 2) { if (ObjectWanted != null) ObjectWanted(page, p, true); return true; }
            if (sel != null && SelRect().Contains(v)) { drag = sel.CanMove ? DragMove : DragNone; dragRect = SelRect(); CaptureMouse(); return true; }
            Sel = null;
            if (!on) return true;
            drag = DragMove; dragRect = Rect.Empty;
            CaptureMouse();
            if (ObjectWanted != null) ObjectWanted(page, p, false);
            return true;
        }

        bool EditMove(Point v)
        {
            if (drawing != null)
            {
                Rect pr = PageRect(drawing.Page);
                Point p = Inside(drawing.Page, ViewToPt(drawing.Page, pr, v));
                List<Point> l = drawing.Points;
                if (drawing.Tool == Tool.Pen) { if ((l[l.Count - 1] - p).Length * S > 1.5) l.Add(p); }
                else
                {
                    if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0) p = Straight(drawing.Tool, l[0], p);
                    if (l.Count == 1) l.Add(p); else l[1] = p;
                }
                InvalidateVisual();
                return true;
            }
            if (IsMouseCaptured && pressedField != null) return true;
            if (tool == Tool.Select && IsMouseCaptured)
            {
                if (sel == null || drag == DragNone) return true;
                if (!dragged && (v - press).Length < 4) return true;
                dragged = true;
                Rect r = SelRect();
                if (drag == DragMove) r.Offset(v - press);
                else r = Resized(r, v);
                dragRect = r;
                InvalidateVisual();
                return true;
            }
            int page;
            if (FieldAt(v, out page) != null) { Cursor = Cursors.Hand; ToolTip = null; return true; }
            if (tool == Tool.Read || IsMarkup) return false;
            if (tool == Tool.Select)
            {
                int g = sel != null && sel.CanMove ? GripAt(v) : -1;
                Cursor = g == 0 || g == 3 ? Cursors.SizeNWSE : g > 0 ? Cursors.SizeNESW : sel != null && sel.CanMove && SelRect().Contains(v) ? Cursors.SizeAll : Cursors.Arrow;
            }
            else Cursor = tool == Tool.Text ? Cursors.IBeam : tool == Tool.Pen ? Cursors.Pen : Cursors.Cross;
            return true;
        }

        bool EditUp(Point v)
        {
            if (drawing != null)
            {
                Ghost g = drawing;
                drawing = null;
                ReleaseMouseCapture();
                InvalidateVisual();
                if (g.Tool == Tool.Pen && g.Points.Count == 1) g.Points.Add(new Point(g.Points[0].X + 0.1, g.Points[0].Y));
                if (g.Points.Count < 2 || (g.Tool != Tool.Pen && (g.Points[0] - g.Points[1]).Length * S < 4)) return true;
                g.Rev = RevOf(g.Page);
                ghosts.Add(g);
                if (Drawn != null) Drawn(g.Tool, g.Page, g.Points);
                return true;
            }
            if (pressedField != null)
            {
                FieldInfo f = pressedField;
                pressedField = null;
                ReleaseMouseCapture();
                int page;
                if (FieldAt(v, out page) == f && FieldClicked != null) FieldClicked(page, f);
                return true;
            }
            if (tool != Tool.Select || !IsMouseCaptured) return false;
            bool moved = dragged && sel != null && drag != DragNone;
            Rect to = dragRect;
            bool again = !dragged && sel != null && drag == DragMove && dragRect != Rect.Empty;
            // dragRect zostaje na ekranie do chwili, gdy okno ustawi Sel po wykonaniu zmiany.
            if (!moved) drag = DragNone;
            dragged = false;
            ReleaseMouseCapture();
            if (moved)
            {
                drag = DragMove;
                Rect pr = PageRect(sel.Page);
                Rect r = new Rect(ViewToPt(sel.Page, pr, to.TopLeft), ViewToPt(sel.Page, pr, to.BottomRight));
                if (ObjectMoved != null) ObjectMoved(sel, r);
            }
            else if (again && ObjectWanted != null) ObjectWanted(pressPage, ViewToPt(pressPage, PageRect(pressPage), v), false);
            InvalidateVisual();
            return true;
        }

        void EditLost() { drawing = null; pressedField = null; if (dragged) { dragged = false; drag = DragNone; } InvalidateVisual(); }

        static Point Straight(Tool t, Point a, Point p)
        {
            Vector d = p - a;
            if (t == Tool.Rect || t == Tool.Cover)
            {
                double m = Math.Max(Math.Abs(d.X), Math.Abs(d.Y));
                return new Point(a.X + (d.X < 0 ? -m : m), a.Y + (d.Y < 0 ? -m : m));
            }
            double ang = Math.Round(Math.Atan2(d.Y, d.X) / (Math.PI / 4)) * (Math.PI / 4);
            return a + new Vector(Math.Cos(ang), Math.Sin(ang)) * d.Length;
        }

        void MarkupDone() { if (MarkupReady != null) MarkupReady(tool); }

        bool Nudge(Key k, double step)
        {
            if (sel == null || !sel.CanMove || ObjectMoved == null) return false;
            Vector d = k == Key.Left ? new Vector(-step, 0) : k == Key.Right ? new Vector(step, 0) : k == Key.Up ? new Vector(0, -step) : k == Key.Down ? new Vector(0, step) : new Vector();
            if (d.Length == 0) return false;
            Rect pr = PageRect(sel.Page), r = SelRect();
            r.Offset(d * S);
            ObjectMoved(sel, new Rect(ViewToPt(sel.Page, pr, r.TopLeft), ViewToPt(sel.Page, pr, r.BottomRight)));
            return true;
        }

        // ---------- ramka zaznaczonego elementu ----------

        Rect SelRect() { return ToScreen(sel.Page, sel.Area); }

        static Point CornerOf(Rect r, int i) { return new Point((i & 1) == 0 ? r.Left : r.Right, i < 2 ? r.Top : r.Bottom); }

        int GripAt(Point v)
        {
            Rect r = SelRect();
            for (int i = 3; i >= 0; i--) { Vector d = CornerOf(r, i) - v; if (Math.Abs(d.X) <= Grip && Math.Abs(d.Y) <= Grip) return i; }
            return -1;
        }

        /// Tekst i obrazy zachowuja proporcje, ksztalty mozna rozciagac dowolnie.
        Rect Resized(Rect r, Point v)
        {
            Point fix = CornerOf(r, 3 - corner), from = CornerOf(r, corner);
            double kx = r.Width < 1 ? 1 : (v.X - fix.X) / (from.X - fix.X), ky = r.Height < 1 ? 1 : (v.Y - fix.Y) / (from.Y - fix.Y);
            double min = 6 / Math.Max(1, Math.Max(r.Width, r.Height));
            kx = Math.Max(min, kx); ky = Math.Max(min, ky);
            if (sel.Kind != "kształt") kx = ky = Math.Max(kx, ky);
            return new Rect(fix, new Point(fix.X + (from.X - fix.X) * kx, fix.Y + (from.Y - fix.Y) * ky));
        }

        // ---------- rysowanie ----------

        void RenderEdit(DrawingContext dc, int page, Rect pr)
        {
            PageInfo info;
            if (doc.CanFill && infos.TryGetValue(page, out info))
                foreach (FieldInfo f in info.Fields) if (f.Fillable) dc.DrawRectangle(FieldBrush, null, ToView(page, pr, f.Area));

            dc.PushClip(new RectangleGeometry(pr));
            foreach (Ghost g in ghosts) if (g.Page == page) DrawGhost(dc, g, pr);
            if (drawing != null && drawing.Page == page) DrawGhost(dc, drawing, pr);
            dc.Pop();

            if (sel == null || sel.Page != page) return;
            Rect r = SelRect();
            if (drag != DragNone && dragRect != Rect.Empty && dragRect != r)
            {
                Bmp b;
                Rect src = Rect.Intersect(r, pr);
                if (bases.TryGetValue(page, out b) && b.Img != null && !src.IsEmpty && r.Width > 1 && r.Height > 1)
                {
                    double kx = b.Img.PixelWidth / pr.Width, ky = b.Img.PixelHeight / pr.Height;
                    ImageBrush br = new ImageBrush(b.Img) { ViewboxUnits = BrushMappingMode.RelativeToBoundingBox, Stretch = Stretch.Fill };
                    br.Viewbox = new Rect((r.X - pr.X) / pr.Width, (r.Y - pr.Y) / pr.Height, r.Width / pr.Width, r.Height / pr.Height);
                    dc.PushOpacity(0.7);
                    dc.DrawRectangle(br, null, dragRect);
                    dc.Pop();
                }
                r = dragRect;
            }
            Rect frame = r; frame.Inflate(2, 2);
            dc.DrawRectangle(null, SelPen, frame);
            if (!sel.CanMove) return;
            for (int i = 0; i < 4; i++)
            {
                Point c = CornerOf(frame, i);
                dc.DrawRectangle(Brushes.White, new Pen(AccentBrush, 1.5), new Rect(c.X - 4, c.Y - 4, 8, 8));
            }
        }

        void DrawGhost(DrawingContext dc, Ghost g, Rect pr)
        {
            if (g.Points.Count < 2) return;
            if (g.Tool == Tool.Highlight || g.Tool == Tool.Underline || g.Tool == Tool.Strike)
            {
                Rect m = new Rect(PtToView(g.Page, pr, g.Points[0].X, g.Points[0].Y), PtToView(g.Page, pr, g.Points[1].X, g.Points[1].Y));
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(110, g.Color.R, g.Color.G, g.Color.B)), null, m);
                return;
            }
            bool cover = g.Tool == Tool.Cover, close = cover || g.Tool == Tool.Rect;
            StreamGeometry geo = new StreamGeometry();
            using (StreamGeometryContext c = geo.Open())
                foreach (List<Point> l in Shape(g.Tool, g.Points, g.Width))
                {
                    c.BeginFigure(PtToView(g.Page, pr, l[0].X, l[0].Y), close, close);
                    for (int i = 1; i < l.Count; i++) c.LineTo(PtToView(g.Page, pr, l[i].X, l[i].Y), true, true);
                }
            Brush b = new SolidColorBrush(g.Color);
            Pen pen = new Pen(b, g.Width * S) { LineJoin = close ? PenLineJoin.Miter : PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            dc.DrawGeometry(cover ? b : null, cover ? null : pen, geo);
        }

        /// Linie lamane tworzace ksztalt - te same w podgladzie i w dokumencie.
        public static List<List<Point>> Shape(Tool t, List<Point> p, double width)
        {
            List<List<Point>> l = new List<List<Point>>();
            if (t == Tool.Rect || t == Tool.Cover)
                l.Add(new List<Point> { p[0], new Point(p[1].X, p[0].Y), p[1], new Point(p[0].X, p[1].Y) });
            else l.Add(p);
            if (t == Tool.Arrow)
            {
                Vector d = p[1] - p[0];
                double len = Math.Min(d.Length * 0.6, 8 + width * 3);
                d.Normalize();
                Vector n = new Vector(-d.Y, d.X);
                l.Add(new List<Point> { p[1] - d * len + n * len * 0.5, p[1], p[1] - d * len - n * len * 0.5 });
            }
            return l;
        }
    }
}
