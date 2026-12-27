// Warstwa silnika PDF: wywolania natywne PDFium i klasa PdfDoc.
// PDFium nie jest wielowatkowy - kazde wywolanie idzie pod blokada PdfDoc.Sync.
// Watek interfejsu nie powinien wolac niczego, co bierze te blokade.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CzytnikPDF
{
    static partial class Native
    {
        const string D = "pdfium.dll";

        [StructLayout(LayoutKind.Sequential)]
        public struct SizeF { public float W, H; }
        [StructLayout(LayoutKind.Sequential)]
        public struct RectF { public float Left, Top, Right, Bottom; }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate int GetBlock(IntPtr param, uint position, IntPtr buf, uint size);

        [StructLayout(LayoutKind.Sequential)]
        public struct FileAccess
        {
            public uint FileLen;
            public GetBlock Block;
            public IntPtr Param;
        }

        [DllImport(D)] public static extern void FPDF_InitLibrary();
        [DllImport(D)] public static extern IntPtr FPDF_LoadCustomDocument(IntPtr access, byte[] password);
        [DllImport(D)] public static extern uint FPDF_GetLastError();
        [DllImport(D)] public static extern void FPDF_CloseDocument(IntPtr doc);
        [DllImport(D)] public static extern int FPDF_GetPageCount(IntPtr doc);
        [DllImport(D)] public static extern uint FPDF_GetDocPermissions(IntPtr doc);
        [DllImport(D)] public static extern int FPDF_GetPageSizeByIndexF(IntPtr doc, int index, out SizeF size);
        [DllImport(D)] public static extern IntPtr FPDF_LoadPage(IntPtr doc, int index);
        [DllImport(D)] public static extern void FPDF_ClosePage(IntPtr page);
        [DllImport(D)] public static extern int FPDF_PageToDevice(IntPtr page, int sx, int sy, int w, int h, int rot, double px, double py, out int dx, out int dy);
        [DllImport(D)] public static extern uint FPDF_GetMetaText(IntPtr doc, [MarshalAs(UnmanagedType.LPStr)] string tag, byte[] buf, uint len);

        [DllImport(D)] public static extern IntPtr FPDFBitmap_CreateEx(int w, int h, int format, IntPtr scan0, int stride);
        [DllImport(D)] public static extern int FPDFBitmap_FillRect(IntPtr bmp, int l, int t, int w, int h, uint color);
        [DllImport(D)] public static extern void FPDFBitmap_Destroy(IntPtr bmp);
        [DllImport(D)] public static extern void FPDF_RenderPageBitmap(IntPtr bmp, IntPtr page, int sx, int sy, int w, int h, int rot, int flags);

        [DllImport(D)] public static extern int FPDF_GetFormType(IntPtr doc);
        [DllImport(D)] public static extern IntPtr FPDFDOC_InitFormFillEnvironment(IntPtr doc, IntPtr info);
        [DllImport(D)] public static extern void FPDFDOC_ExitFormFillEnvironment(IntPtr form);
        [DllImport(D)] public static extern void FPDF_SetFormFieldHighlightAlpha(IntPtr form, byte alpha);
        [DllImport(D)] public static extern void FORM_OnAfterLoadPage(IntPtr page, IntPtr form);
        [DllImport(D)] public static extern void FORM_OnBeforeClosePage(IntPtr page, IntPtr form);
        [DllImport(D)] public static extern void FPDF_FFLDraw(IntPtr form, IntPtr bmp, IntPtr page, int sx, int sy, int w, int h, int rot, int flags);

        [DllImport(D)] public static extern IntPtr FPDFText_LoadPage(IntPtr page);
        [DllImport(D)] public static extern void FPDFText_ClosePage(IntPtr text);
        [DllImport(D)] public static extern int FPDFText_CountChars(IntPtr text);
        [DllImport(D)] public static extern uint FPDFText_GetUnicode(IntPtr text, int index);
        [DllImport(D)] public static extern int FPDFText_GetLooseCharBox(IntPtr text, int index, out RectF rect);

        [DllImport(D)] public static extern IntPtr FPDFLink_LoadWebLinks(IntPtr text);
        [DllImport(D)] public static extern void FPDFLink_CloseWebLinks(IntPtr links);
        [DllImport(D)] public static extern int FPDFLink_CountWebLinks(IntPtr links);
        [DllImport(D)] public static extern int FPDFLink_GetURL(IntPtr links, int index, byte[] buf, int len);
        [DllImport(D)] public static extern int FPDFLink_CountRects(IntPtr links, int index);
        [DllImport(D)] public static extern int FPDFLink_GetRect(IntPtr links, int index, int rect, out double l, out double t, out double r, out double b);

        [DllImport(D)] public static extern int FPDFLink_Enumerate(IntPtr page, ref int pos, out IntPtr link);
        [DllImport(D)] public static extern int FPDFLink_GetAnnotRect(IntPtr link, out RectF rect);
        [DllImport(D)] public static extern IntPtr FPDFLink_GetDest(IntPtr doc, IntPtr link);
        [DllImport(D)] public static extern IntPtr FPDFLink_GetAction(IntPtr link);
        [DllImport(D)] public static extern uint FPDFAction_GetType(IntPtr action);
        [DllImport(D)] public static extern IntPtr FPDFAction_GetDest(IntPtr doc, IntPtr action);
        [DllImport(D)] public static extern uint FPDFAction_GetURIPath(IntPtr doc, IntPtr action, byte[] buf, uint len);
        [DllImport(D)] public static extern int FPDFDest_GetDestPageIndex(IntPtr doc, IntPtr dest);
        [DllImport(D)] public static extern int FPDFDest_GetLocationInPage(IntPtr dest, out int hasX, out int hasY, out int hasZoom, out float x, out float y, out float zoom);

        [DllImport(D)] public static extern IntPtr FPDFBookmark_GetFirstChild(IntPtr doc, IntPtr bookmark);
        [DllImport(D)] public static extern IntPtr FPDFBookmark_GetNextSibling(IntPtr doc, IntPtr bookmark);
        [DllImport(D)] public static extern uint FPDFBookmark_GetTitle(IntPtr bookmark, byte[] buf, uint len);
        [DllImport(D)] public static extern IntPtr FPDFBookmark_GetDest(IntPtr doc, IntPtr bookmark);
        [DllImport(D)] public static extern IntPtr FPDFBookmark_GetAction(IntPtr bookmark);
    }

    class PdfPasswordException : Exception { }
    class PdfOpenException : Exception { public PdfOpenException(string m) : base(m) { } }

    /// Prostokat w punktach strony: poczatek w lewym gornym rogu, bez obrotu widoku.
    struct Box
    {
        public float L, T, R, B;
        public bool Empty { get { return R <= L || B <= T; } }
    }

    class LinkInfo
    {
        public Box Area;
        public string Uri;
        public int Page = -1;
        public double Y = -1;
    }

    class OutlineItem
    {
        public string Title { get; set; }
        public int Page { get; set; }
        public double Y;
        public List<OutlineItem> Children { get; set; }
    }

    /// Tekst i linki jednej strony. Boxes[i] odpowiada Text[i].
    class PageInfo
    {
        public string Text = "";
        public Box[] Boxes = new Box[0];
        public List<LinkInfo> Links = new List<LinkInfo>();
        public List<FieldInfo> Fields = new List<FieldInfo>();

        string norm;
        int[] map;

        /// Tekst ciagly (bez podzialu wierszy i przeniesien wyrazow) - do szukania i czytania na glos.
        public string Norm { get { Build(); return norm; } }
        /// Pozycja w Text dla znaku z Norm.
        public int ToText(int normIndex)
        {
            Build();
            if (map.Length == 0) return 0;
            return map[Math.Max(0, Math.Min(map.Length - 1, normIndex))];
        }
        public int ToNorm(int textIndex)
        {
            Build();
            int i = Array.BinarySearch(map, textIndex);
            return i >= 0 ? i : Math.Min(~i, map.Length);
        }

        void Build()
        {
            lock (this)
            {
                if (norm != null) return;
                StringBuilder sb = new StringBuilder(Text.Length);
                List<int> m = new List<int>(Text.Length);
                for (int i = 0; i < Text.Length; i++)
                {
                    char c = Text[i];
                    bool hyphen = c == '\u0002' || c == '\uFFFE' || c == '\u00AD' || SplitsWord(i);
                    if (hyphen)
                    {
                        while (i + 1 < Text.Length && (Text[i + 1] == '\r' || Text[i + 1] == '\n')) i++;
                        continue;
                    }
                    if (char.IsWhiteSpace(c) || c == '\0')
                    {
                        if (sb.Length > 0 && sb[sb.Length - 1] != ' ') { sb.Append(' '); m.Add(i); }
                        continue;
                    }
                    if (c == '\uFB01') { sb.Append("fi"); m.Add(i); m.Add(i); continue; }
                    if (c == '\uFB02') { sb.Append("fl"); m.Add(i); m.Add(i); continue; }
                    sb.Append(c); m.Add(i);
                }
                map = m.ToArray();
                norm = sb.ToString();
            }
        }

        /// Lacznik na koncu wiersza, po ktorym wyraz ciagnie sie dalej mala litera.
        bool SplitsWord(int i)
        {
            char c = Text[i];
            if (c != '-' && c != '\u2010') return false;
            int n = i + 1;
            while (n < Text.Length && (Text[n] == '\r' || Text[n] == '\n')) n++;
            return n > i + 1 && n < Text.Length && i > 0 && char.IsLetter(Text[i - 1]) && char.IsLower(Text[n]);
        }

        /// Prostokaty zakresu tekstu, polaczone w obrebie wiersza.
        public List<Box> RangeBoxes(int start, int end)
        {
            List<Box> list = new List<Box>();
            start = Math.Max(0, start);
            end = Math.Min(Boxes.Length, end);
            for (int i = start; i < end; i++)
            {
                Box b = Boxes[i];
                if (b.Empty) continue;
                if (list.Count > 0)
                {
                    Box p = list[list.Count - 1];
                    float h = Math.Min(p.B - p.T, b.B - b.T);
                    float overlap = Math.Min(p.B, b.B) - Math.Max(p.T, b.T);
                    float gap = b.L - p.R;
                    if (overlap > h * 0.5f && gap < h * 2.5f && gap > -h * 2f)
                    {
                        p.L = Math.Min(p.L, b.L); p.R = Math.Max(p.R, b.R);
                        p.T = Math.Min(p.T, b.T); p.B = Math.Max(p.B, b.B);
                        list[list.Count - 1] = p;
                        continue;
                    }
                }
                list.Add(b);
            }
            return list;
        }

        public string CopyText(int start, int end)
        {
            start = Math.Max(0, Math.Min(Text.Length, start));
            end = Math.Max(start, Math.Min(Text.Length, end));
            string t = Text.Substring(start, end - start).Replace("\0", "");
            t = Regex.Replace(t, "[\u0002\uFFFE\u00AD](\r?\n)?", "");
            return Regex.Replace(t, "(?<=\\p{L})[-\u2010]\r?\n(?=\\p{Ll})", "");
        }
    }

    partial class PdfDoc : IDisposable
    {
        public static readonly object Sync = new object();
        static bool initialized;

        const int FlagAnnot = 0x01, FlagGray = 0x08, FlagPrint = 0x800;
        const int FormatBGRx = 3;
        const int PageCacheSize = 4, InfoCacheSize = 40;

        IntPtr doc, form, accessPtr, formInfo;
        Native.FileAccess access;
        Stream stream;
        byte[] readBuffer = new byte[65536];
        bool disposed;

        public string FilePath { get; private set; }
        public Size[] PageSizes { get; private set; }
        public int PageCount { get { return PageSizes.Length; } }
        public bool CanPrint { get; private set; }
        public bool CanCopy { get; private set; }
        public bool CanModify { get; private set; }
        public bool CanAnnotate { get; private set; }
        public bool CanFill { get; private set; }
        public bool CanAssemble { get; private set; }
        public int Signatures { get; private set; }
        string password;

        readonly LinkedList<KeyValuePair<int, IntPtr>> pages = new LinkedList<KeyValuePair<int, IntPtr>>();
        readonly LinkedList<KeyValuePair<int, PageInfo>> infos = new LinkedList<KeyValuePair<int, PageInfo>>();

        PdfDoc() { }

        public static PdfDoc Open(string path, string password)
        {
            PdfDoc d = new PdfDoc();
            d.FilePath = path;
            try { d.Load(path, password); }
            catch { d.Dispose(); throw; }
            return d;
        }

        void Load(string path, string password)
        {
            // Plik jest zwalniany od razu po wczytaniu, zeby inne programy mogly go nadpisac.
            // Bardzo duze pliki czytamy z dysku na biezaco.
            FileStream fs = new FileStream(path, FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            stream = fs;
            if (fs.Length == 0) throw new PdfOpenException(L.T("Plik jest pusty."));
            if (fs.Length > uint.MaxValue) throw new PdfOpenException(L.T("Plik jest za duży (ponad 4 GB)."));
            if (fs.Length <= 300L * 1024 * 1024)
            {
                MemoryStream ms = new MemoryStream((int)fs.Length);
                fs.CopyTo(ms);
                fs.Dispose();
                stream = ms;
            }

            lock (Sync) OpenNative(password);
        }

        /// Otwiera "stream". Wolac pod blokada Sync.
        void OpenNative(string password)
        {
            if (!initialized) { Native.FPDF_InitLibrary(); initialized = true; }
            this.password = password;

            access = new Native.FileAccess();
            access.FileLen = (uint)stream.Length;
            access.Block = ReadBlock;
            accessPtr = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Native.FileAccess)));
            Marshal.StructureToPtr(access, accessPtr, false);

            byte[] pw = password == null ? null : Encoding.UTF8.GetBytes(password + "\0");
            doc = Native.FPDF_LoadCustomDocument(accessPtr, pw);
            if (doc == IntPtr.Zero)
            {
                uint err = Native.FPDF_GetLastError();
                if (err == 4) throw new PdfPasswordException();
                if (err == 5) throw new PdfOpenException(L.T("Plik ma zabezpieczenie, którego ten program nie obsługuje."));
                throw new PdfOpenException(L.T("To nie jest poprawny plik PDF albo plik jest uszkodzony."));
            }
            ReadSizes();

            uint perm = Native.FPDF_GetDocPermissions(doc);
            CanPrint = (perm & 0x4) != 0;
            CanModify = (perm & 0x8) != 0;
            CanCopy = (perm & 0x10) != 0;
            CanAnnotate = (perm & 0x20) != 0;
            CanFill = CanAnnotate || (perm & 0x100) != 0;
            CanAssemble = CanModify || (perm & 0x400) != 0;
            Signatures = Math.Max(0, Native.FPDF_GetSignatureCount(doc));

            if (Native.FPDF_GetFormType(doc) != 0)
            {
                // Struktura bez funkcji zwrotnych: pola wypelnia Editing.cs, a obraz strony i tak rysujemy od nowa.
                formInfo = Marshal.AllocHGlobal(1024);
                for (int i = 0; i < 1024; i += 4) Marshal.WriteInt32(formInfo, i, 0);
                Marshal.WriteInt32(formInfo, 0, 2);
                form = Native.FPDFDOC_InitFormFillEnvironment(doc, formInfo);
                if (form != IntPtr.Zero) Native.FPDF_SetFormFieldHighlightAlpha(form, 0);
            }
        }

        void ReadSizes()
        {
            int n = Native.FPDF_GetPageCount(doc);
            if (n <= 0) throw new PdfOpenException(L.T("Dokument nie zawiera żadnych stron."));
            Size[] sizes = new Size[n];
            for (int i = 0; i < n; i++)
            {
                Native.SizeF s;
                if (Native.FPDF_GetPageSizeByIndexF(doc, i, out s) == 0 || !(s.W > 0) || !(s.H > 0)) { s.W = 595; s.H = 842; }
                sizes[i] = new Size(s.W, s.H);
            }
            PageSizes = sizes;
        }

        int ReadBlock(IntPtr param, uint position, IntPtr buf, uint size)
        {
            try
            {
                stream.Position = position;
                int done = 0;
                while (done < size)
                {
                    int r = stream.Read(readBuffer, 0, (int)Math.Min(readBuffer.Length, size - done));
                    if (r <= 0) return 0;
                    Marshal.Copy(readBuffer, 0, IntPtr.Add(buf, done), r);
                    done += r;
                }
                return 1;
            }
            catch { return 0; }
        }

        // --- wszystko ponizej "GetPage" wolno wolac tylko pod blokada Sync ---

        IntPtr GetPage(int index)
        {
            for (LinkedListNode<KeyValuePair<int, IntPtr>> n = pages.First; n != null; n = n.Next)
                if (n.Value.Key == index) { pages.Remove(n); pages.AddFirst(n); return n.Value.Value; }
            IntPtr p = Native.FPDF_LoadPage(doc, index);
            if (p == IntPtr.Zero) return p;
            if (form != IntPtr.Zero) Native.FORM_OnAfterLoadPage(p, form);
            pages.AddFirst(new KeyValuePair<int, IntPtr>(index, p));
            while (pages.Count > PageCacheSize) { ClosePage(pages.Last.Value.Value); pages.RemoveLast(); }
            return p;
        }

        void ClosePage(IntPtr p)
        {
            if (form != IntPtr.Zero) Native.FORM_OnBeforeClosePage(p, form);
            Native.FPDF_ClosePage(p);
        }

        bool Draw(int index, IntPtr scan0, int stride, int w, int h, int x, int y, int fullW, int fullH, int rot, int flags)
        {
            lock (Sync)
            {
                if (disposed || index >= PageCount) return false;
                IntPtr page = GetPage(index);
                if (page == IntPtr.Zero) return false;
                IntPtr bmp = Native.FPDFBitmap_CreateEx(w, h, FormatBGRx, scan0, stride);
                if (bmp == IntPtr.Zero) return false;
                Native.FPDFBitmap_FillRect(bmp, 0, 0, w, h, 0xFFFFFFFF);
                Native.FPDF_RenderPageBitmap(bmp, page, -x, -y, fullW, fullH, rot, flags);
                if (form != IntPtr.Zero) Native.FPDF_FFLDraw(form, bmp, page, -x, -y, fullW, fullH, rot, flags);
                Native.FPDFBitmap_Destroy(bmp);
                return true;
            }
        }

        /// Rysuje wycinek "region" strony, ktorej cala szerokosc i wysokosc w pikselach to fullW x fullH.
        public BitmapSource Render(int index, int fullW, int fullH, Int32Rect region, int rot, bool night)
        {
            int stride = region.Width * 4;
            byte[] data = new byte[stride * region.Height];
            GCHandle pin = GCHandle.Alloc(data, GCHandleType.Pinned);
            try
            {
                if (!Draw(index, pin.AddrOfPinnedObject(), stride, region.Width, region.Height, region.X, region.Y, fullW, fullH, rot, FlagAnnot))
                    return null;
            }
            finally { pin.Free(); }
            if (night) Invert(data);
            BitmapSource b = BitmapSource.Create(region.Width, region.Height, 96, 96, PixelFormats.Bgr32, null, data, stride);
            b.Freeze();
            return b;
        }

        /// Odwraca jasnosc z zachowaniem barwy: biale tlo robi sie ciemne, czerwony zostaje czerwony.
        static void Invert(byte[] d)
        {
            for (int i = 0; i < d.Length; i += 4)
            {
                int b = d[i], g = d[i + 1], r = d[i + 2];
                int max = b > g ? b : g; if (r > max) max = r;
                int min = b < g ? b : g; if (r < min) min = r;
                int k = 255 - max - min;
                b = 30 + (b + k) * 205 / 255; g = 30 + (g + k) * 205 / 255; r = 30 + (r + k) * 205 / 255;
                if (max - min > 8)
                {
                    // Jasne, nasycone tlo (np. zolte zakreslenie) sciemnia sie, bo tekst na nim jest teraz jasny.
                    int f = 65025 - 165 * (max - min) * (r * 77 + g * 150 + b * 29 >> 8) / 255;
                    b = b * f / 65025; g = g * f / 65025; r = r * f / 65025;
                }
                d[i] = (byte)b; d[i + 1] = (byte)g; d[i + 2] = (byte)r;
            }
        }

        public System.Drawing.Bitmap RenderForPrint(int index, int w, int h, int rot, bool gray)
        {
            System.Drawing.Bitmap bmp = new System.Drawing.Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
            System.Drawing.Imaging.BitmapData bd = bmp.LockBits(new System.Drawing.Rectangle(0, 0, w, h),
                System.Drawing.Imaging.ImageLockMode.WriteOnly, bmp.PixelFormat);
            bool ok;
            try { ok = Draw(index, bd.Scan0, bd.Stride, w, h, 0, 0, w, h, rot, FlagAnnot | FlagPrint | (gray ? FlagGray : 0)); }
            finally { bmp.UnlockBits(bd); }
            if (!ok) { bmp.Dispose(); throw new PdfOpenException(L.F("Nie udało się przygotować strony {0} do druku.", index + 1)); }
            return bmp;
        }

        public PageInfo GetInfo(int index)
        {
            lock (Sync)
            {
                if (disposed || index >= PageCount) return new PageInfo();
                for (LinkedListNode<KeyValuePair<int, PageInfo>> n = infos.First; n != null; n = n.Next)
                    if (n.Value.Key == index) { infos.Remove(n); infos.AddFirst(n); return n.Value.Value; }
                PageInfo info = ReadInfo(index);
                infos.AddFirst(new KeyValuePair<int, PageInfo>(index, info));
                while (infos.Count > InfoCacheSize) infos.RemoveLast();
                return info;
            }
        }

        /// Przeksztalcenie: wspolrzedne PDF -> punkty od lewego gornego rogu (uwzglednia CropBox i obrot strony).
        Matrix PageMatrix(IntPtr page, int index)
        {
            const int S = 1000;
            int w = (int)(PageSizes[index].Width * S), h = (int)(PageSizes[index].Height * S);
            int x0, y0, x1, y1, x2, y2;
            Native.FPDF_PageToDevice(page, 0, 0, w, h, 0, 0, 0, out x0, out y0);
            Native.FPDF_PageToDevice(page, 0, 0, w, h, 0, 1000, 0, out x1, out y1);
            Native.FPDF_PageToDevice(page, 0, 0, w, h, 0, 0, 1000, out x2, out y2);
            double k = 1000.0 * S;
            return new Matrix((x1 - x0) / k, (y1 - y0) / k, (x2 - x0) / k, (y2 - y0) / k, x0 / (double)S, y0 / (double)S);
        }

        static Box ToBox(Matrix m, double l, double t, double r, double b)
        {
            Point p = m.Transform(new Point(l, t)), q = m.Transform(new Point(r, b));
            Box x = new Box();
            x.L = (float)Math.Min(p.X, q.X); x.R = (float)Math.Max(p.X, q.X);
            x.T = (float)Math.Min(p.Y, q.Y); x.B = (float)Math.Max(p.Y, q.Y);
            return x;
        }

        PageInfo ReadInfo(int index)
        {
            PageInfo info = new PageInfo();
            IntPtr page = GetPage(index);
            if (page == IntPtr.Zero) return info;
            Matrix m = PageMatrix(page, index);

            int pos = 0; IntPtr link;
            while (Native.FPDFLink_Enumerate(page, ref pos, out link) != 0)
            {
                Native.RectF r;
                if (Native.FPDFLink_GetAnnotRect(link, out r) == 0) continue;
                LinkInfo li = new LinkInfo();
                li.Area = ToBox(m, r.Left, r.Top, r.Right, r.Bottom);
                IntPtr dest = Native.FPDFLink_GetDest(doc, link);
                if (dest == IntPtr.Zero)
                {
                    IntPtr act = Native.FPDFLink_GetAction(link);
                    if (act != IntPtr.Zero)
                    {
                        uint type = Native.FPDFAction_GetType(act);
                        if (type == 1) dest = Native.FPDFAction_GetDest(doc, act);
                        else if (type == 3)
                        {
                            uint len = Native.FPDFAction_GetURIPath(doc, act, null, 0);
                            if (len > 1 && len < 65536)
                            {
                                byte[] buf = new byte[len];
                                Native.FPDFAction_GetURIPath(doc, act, buf, len);
                                li.Uri = Encoding.UTF8.GetString(buf, 0, (int)len - 1);
                            }
                        }
                    }
                }
                if (dest != IntPtr.Zero) ReadDest(dest, out li.Page, out li.Y);
                if (li.Uri != null || li.Page >= 0) info.Links.Add(li);
            }

            if (form != IntPtr.Zero) ReadFields(page, m, info);

            IntPtr text = Native.FPDFText_LoadPage(page);
            if (text == IntPtr.Zero) return info;
            try
            {
                int n = Native.FPDFText_CountChars(text);
                StringBuilder sb = new StringBuilder(Math.Max(n, 0));
                List<Box> boxes = new List<Box>(Math.Max(n, 0));
                for (int i = 0; i < n; i++)
                {
                    uint u = Native.FPDFText_GetUnicode(text, i);
                    Native.RectF r;
                    Box b = new Box();
                    if (u != '\r' && u != '\n' && Native.FPDFText_GetLooseCharBox(text, i, out r) != 0)
                        b = ToBox(m, r.Left, r.Top, r.Right, r.Bottom);
                    if (u > 0xFFFF && u <= 0x10FFFF)
                    {
                        sb.Append(char.ConvertFromUtf32((int)u));
                        boxes.Add(b); boxes.Add(b);
                    }
                    else { sb.Append((char)u); boxes.Add(b); }
                }
                info.Text = sb.ToString();
                info.Boxes = boxes.ToArray();

                IntPtr web = Native.FPDFLink_LoadWebLinks(text);
                if (web != IntPtr.Zero)
                {
                    int wn = Native.FPDFLink_CountWebLinks(web);
                    for (int i = 0; i < wn; i++)
                    {
                        int len = Native.FPDFLink_GetURL(web, i, null, 0);
                        if (len <= 1 || len > 32768) continue;
                        byte[] buf = new byte[len * 2];
                        Native.FPDFLink_GetURL(web, i, buf, len);
                        string url = Encoding.Unicode.GetString(buf, 0, (len - 1) * 2);
                        int rn = Native.FPDFLink_CountRects(web, i);
                        for (int k = 0; k < rn; k++)
                        {
                            double l, t, r, b;
                            if (Native.FPDFLink_GetRect(web, i, k, out l, out t, out r, out b) == 0) continue;
                            LinkInfo li = new LinkInfo();
                            li.Area = ToBox(m, l, t, r, b);
                            li.Uri = url;
                            info.Links.Add(li);
                        }
                    }
                    Native.FPDFLink_CloseWebLinks(web);
                }
            }
            finally { Native.FPDFText_ClosePage(text); }
            return info;
        }

        void ReadDest(IntPtr dest, out int page, out double y)
        {
            y = -1;
            page = Native.FPDFDest_GetDestPageIndex(doc, dest);
            if (page < 0 || page >= PageCount) { page = -1; return; }
            int hx, hy, hz; float fx, fy, fz;
            if (Native.FPDFDest_GetLocationInPage(dest, out hx, out hy, out hz, out fx, out fy, out fz) != 0 && hy != 0)
                y = Math.Max(0, PageSizes[page].Height - fy);
        }

        public List<OutlineItem> GetOutline()
        {
            lock (Sync)
            {
                if (disposed) return new List<OutlineItem>();
                int budget = 20000;
                return ReadOutline(IntPtr.Zero, 0, new HashSet<IntPtr>(), ref budget);
            }
        }

        List<OutlineItem> ReadOutline(IntPtr parent, int depth, HashSet<IntPtr> seen, ref int budget)
        {
            List<OutlineItem> list = new List<OutlineItem>();
            if (depth > 30) return list;
            IntPtr b = Native.FPDFBookmark_GetFirstChild(doc, parent);
            while (b != IntPtr.Zero && seen.Add(b) && budget-- > 0)
            {
                OutlineItem it = new OutlineItem();
                it.Page = -1; it.Y = -1;
                uint len = Native.FPDFBookmark_GetTitle(b, null, 0);
                it.Title = "";
                if (len > 2 && len < 65536)
                {
                    byte[] buf = new byte[len];
                    Native.FPDFBookmark_GetTitle(b, buf, len);
                    it.Title = Encoding.Unicode.GetString(buf, 0, (int)len - 2).Trim();
                }
                IntPtr dest = Native.FPDFBookmark_GetDest(doc, b);
                if (dest == IntPtr.Zero)
                {
                    IntPtr act = Native.FPDFBookmark_GetAction(b);
                    if (act != IntPtr.Zero && Native.FPDFAction_GetType(act) == 1) dest = Native.FPDFAction_GetDest(doc, act);
                }
                if (dest != IntPtr.Zero)
                {
                    int p; double y;
                    ReadDest(dest, out p, out y);
                    it.Page = p; it.Y = y;
                }
                it.Children = ReadOutline(b, depth + 1, seen, ref budget);
                list.Add(it);
                b = Native.FPDFBookmark_GetNextSibling(doc, b);
            }
            return list;
        }

        public string GetMeta(string tag)
        {
            lock (Sync)
            {
                if (disposed) return "";
                uint len = Native.FPDF_GetMetaText(doc, tag, null, 0);
                if (len <= 2 || len > 65536) return "";
                byte[] buf = new byte[len];
                Native.FPDF_GetMetaText(doc, tag, buf, len);
                return Encoding.Unicode.GetString(buf, 0, (int)len - 2);
            }
        }

        public void Dispose()
        {
            lock (Sync)
            {
                if (disposed) return;
                disposed = true;
                CloseNative();
                if (stream != null) stream.Dispose();
            }
        }

        void ForgetPages()
        {
            foreach (KeyValuePair<int, IntPtr> p in pages) ClosePage(p.Value);
            pages.Clear();
            infos.Clear();
        }

        void CloseNative()
        {
            ForgetPages();
            foreach (IntPtr f in fonts.Values) Native.FPDFFont_Close(f);
            fonts.Clear();
            if (form != IntPtr.Zero) Native.FPDFDOC_ExitFormFillEnvironment(form);
            if (doc != IntPtr.Zero) Native.FPDF_CloseDocument(doc);
            form = doc = IntPtr.Zero;
            if (formInfo != IntPtr.Zero) Marshal.FreeHGlobal(formInfo);
            if (accessPtr != IntPtr.Zero)
            {
                Marshal.DestroyStructure(accessPtr, typeof(Native.FileAccess));
                Marshal.FreeHGlobal(accessPtr);
            }
            formInfo = accessPtr = IntPtr.Zero;
        }
    }
}
