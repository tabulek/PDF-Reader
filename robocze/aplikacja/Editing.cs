// Edycja dokumentu: tekst, obrazy, rysunki, zaznaczenia, strony, formularze i zapis.
// Wszystkie wspolrzedne na zewnatrz sa w punktach od lewego gornego rogu strony (jak Box).
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CzytnikPDF
{
    static partial class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct Mat { public float A, B, C, D, E, F; }
        [StructLayout(LayoutKind.Sequential)]
        public struct Quad { public float X1, Y1, X2, Y2, X3, Y3, X4, Y4; }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate int WriteBlock(IntPtr self, IntPtr data, uint size);
        [StructLayout(LayoutKind.Sequential)]
        public struct FileWrite { public int Version; public WriteBlock Block; }

        [DllImport(D)] public static extern int FPDF_SaveAsCopy(IntPtr doc, ref FileWrite w, uint flags);
        [DllImport(D)] public static extern int FPDF_GetSignatureCount(IntPtr doc);

        [DllImport(D)] public static extern int FPDFPage_CountObjects(IntPtr page);
        [DllImport(D)] public static extern IntPtr FPDFPage_GetObject(IntPtr page, int index);
        [DllImport(D)] public static extern int FPDFPage_InsertObject(IntPtr page, IntPtr obj);
        [DllImport(D)] public static extern int FPDFPage_RemoveObject(IntPtr page, IntPtr obj);
        [DllImport(D)] public static extern int FPDFPage_GenerateContent(IntPtr page);
        [DllImport(D)] public static extern int FPDFPageObj_GetType(IntPtr obj);
        [DllImport(D)] public static extern void FPDFPageObj_Destroy(IntPtr obj);
        [DllImport(D)] public static extern int FPDFPageObj_GetBounds(IntPtr obj, out float l, out float b, out float r, out float t);
        [DllImport(D)] public static extern int FPDFPageObj_GetMatrix(IntPtr obj, out Mat m);
        [DllImport(D)] public static extern int FPDFPageObj_SetMatrix(IntPtr obj, ref Mat m);
        [DllImport(D)] public static extern void FPDFPageObj_Transform(IntPtr obj, double a, double b, double c, double d, double e, double f);
        [DllImport(D)] public static extern void FPDFPageObj_TransformClipPath(IntPtr obj, double a, double b, double c, double d, double e, double f);
        [DllImport(D)] public static extern int FPDFPageObj_SetFillColor(IntPtr obj, uint r, uint g, uint b, uint a);
        [DllImport(D)] public static extern int FPDFPageObj_SetStrokeColor(IntPtr obj, uint r, uint g, uint b, uint a);
        [DllImport(D)] public static extern int FPDFPageObj_GetFillColor(IntPtr obj, out uint r, out uint g, out uint b, out uint a);
        [DllImport(D)] public static extern int FPDFPageObj_GetStrokeColor(IntPtr obj, out uint r, out uint g, out uint b, out uint a);
        [DllImport(D)] public static extern int FPDFPageObj_SetStrokeWidth(IntPtr obj, float w);
        [DllImport(D)] public static extern int FPDFPageObj_GetStrokeWidth(IntPtr obj, out float w);
        [DllImport(D)] public static extern int FPDFPageObj_SetLineJoin(IntPtr obj, int v);
        [DllImport(D)] public static extern int FPDFPageObj_SetLineCap(IntPtr obj, int v);
        [DllImport(D)] public static extern IntPtr FPDFPageObj_AddMark(IntPtr obj, [MarshalAs(UnmanagedType.LPStr)] string name);
        [DllImport(D)] public static extern int FPDFPageObj_CountMarks(IntPtr obj);
        [DllImport(D)] public static extern IntPtr FPDFPageObj_GetMark(IntPtr obj, uint index);
        [DllImport(D)] public static extern int FPDFPageObjMark_SetIntParam(IntPtr doc, IntPtr obj, IntPtr mark, [MarshalAs(UnmanagedType.LPStr)] string key, int value);
        [DllImport(D)] public static extern int FPDFPageObjMark_GetParamIntValue(IntPtr mark, [MarshalAs(UnmanagedType.LPStr)] string key, out int value);

        [DllImport(D)] public static extern IntPtr FPDFText_LoadCidType2Font(IntPtr doc, byte[] data, uint size, byte[] toUnicode, byte[] cidToGid, uint mapSize);
        [DllImport(D)] public static extern int FPDFText_SetCharcodes(IntPtr obj, uint[] codes, UIntPtr count);
        [DllImport(D)] public static extern void FPDFFont_Close(IntPtr font);
        [DllImport(D)] public static extern IntPtr FPDFPageObj_CreateTextObj(IntPtr doc, IntPtr font, float size);
        [DllImport(D, CharSet = CharSet.Unicode)] public static extern int FPDFText_SetText(IntPtr obj, string text);
        [DllImport(D)] public static extern IntPtr FPDFTextObj_GetFont(IntPtr obj);
        [DllImport(D)] public static extern int FPDFTextObj_GetFontSize(IntPtr obj, out float size);
        [DllImport(D)] public static extern uint FPDFTextObj_GetText(IntPtr obj, IntPtr textPage, byte[] buf, uint len);
        [DllImport(D)] public static extern UIntPtr FPDFFont_GetBaseFontName(IntPtr font, byte[] buf, UIntPtr len);
        [DllImport(D)] public static extern int FPDFFont_GetFlags(IntPtr font);
        [DllImport(D)] public static extern int FPDFFont_GetWeight(IntPtr font);
        [DllImport(D)] public static extern IntPtr FPDFFont_GetGlyphPath(IntPtr font, uint glyph, float size);
        [DllImport(D)] public static extern int FPDFGlyphPath_CountGlyphSegments(IntPtr path);
        [DllImport(D)] public static extern int FPDFFont_GetGlyphWidth(IntPtr font, uint glyph, float size, out float width);

        [DllImport(D)] public static extern IntPtr FPDFPageObj_CreateNewPath(float x, float y);
        [DllImport(D)] public static extern int FPDFPath_MoveTo(IntPtr path, float x, float y);
        [DllImport(D)] public static extern int FPDFPath_LineTo(IntPtr path, float x, float y);
        [DllImport(D)] public static extern int FPDFPath_Close(IntPtr path);
        [DllImport(D)] public static extern int FPDFPath_SetDrawMode(IntPtr path, int fill, int stroke);
        [DllImport(D)] public static extern int FPDFPath_GetDrawMode(IntPtr path, out int fill, out int stroke);
        [DllImport(D)] public static extern int FPDFPath_CountSegments(IntPtr path);
        [DllImport(D)] public static extern IntPtr FPDFPath_GetPathSegment(IntPtr path, int index);
        [DllImport(D)] public static extern int FPDFPathSegment_GetPoint(IntPtr seg, out float x, out float y);
        [DllImport(D)] public static extern int FPDFPathSegment_GetType(IntPtr seg);
        [DllImport(D)] public static extern int FPDFPathSegment_GetClose(IntPtr seg);

        [DllImport(D)] public static extern IntPtr FPDFPageObj_GetClipPath(IntPtr obj);
        [DllImport(D)] public static extern int FPDFClipPath_CountPaths(IntPtr clip);
        [DllImport(D)] public static extern int FPDFClipPath_CountPathSegments(IntPtr clip, int path);
        [DllImport(D)] public static extern IntPtr FPDFClipPath_GetPathSegment(IntPtr clip, int path, int segment);

        [DllImport(D)] public static extern IntPtr FPDFPageObj_NewImageObj(IntPtr doc);
        [DllImport(D)] public static extern int FPDFImageObj_SetBitmap(IntPtr pages, int count, IntPtr obj, IntPtr bmp);
        [DllImport(D)] public static extern int FPDFImageObj_LoadJpegFileInline(IntPtr pages, int count, IntPtr obj, IntPtr access);

        [DllImport(D)] public static extern void FPDFPage_Delete(IntPtr doc, int index);
        [DllImport(D)] public static extern IntPtr FPDFPage_New(IntPtr doc, int index, double w, double h);
        [DllImport(D)] public static extern int FPDFPage_GetRotation(IntPtr page);
        [DllImport(D)] public static extern void FPDFPage_SetRotation(IntPtr page, int rot);
        [DllImport(D)] public static extern int FPDF_MovePages(IntPtr doc, int[] pages, uint len, int dest);
        [DllImport(D)] public static extern int FPDF_ImportPagesByIndex(IntPtr dest, IntPtr src, int[] pages, uint len, int index);
        [DllImport(D)] public static extern IntPtr FPDF_CreateNewDocument();

        [DllImport(D)] public static extern IntPtr FPDFPage_CreateAnnot(IntPtr page, int subtype);
        [DllImport(D)] public static extern int FPDFPage_GetAnnotCount(IntPtr page);
        [DllImport(D)] public static extern IntPtr FPDFPage_GetAnnot(IntPtr page, int index);
        [DllImport(D)] public static extern void FPDFPage_CloseAnnot(IntPtr annot);
        [DllImport(D)] public static extern int FPDFPage_RemoveAnnot(IntPtr page, int index);
        [DllImport(D)] public static extern int FPDFAnnot_GetSubtype(IntPtr annot);
        [DllImport(D)] public static extern int FPDFAnnot_SetColor(IntPtr annot, int type, uint r, uint g, uint b, uint a);
        [DllImport(D)] public static extern int FPDFAnnot_AppendAttachmentPoints(IntPtr annot, ref Quad q);
        [DllImport(D)] public static extern int FPDFAnnot_SetRect(IntPtr annot, ref RectF r);
        [DllImport(D)] public static extern int FPDFAnnot_GetRect(IntPtr annot, out RectF r);
        [DllImport(D)] public static extern int FPDFAnnot_SetFlags(IntPtr annot, int flags);
        [DllImport(D)] public static extern int FPDFAnnot_GetFlags(IntPtr annot);

        [DllImport(D)] public static extern int FPDFAnnot_GetFormFieldType(IntPtr form, IntPtr annot);
        [DllImport(D)] public static extern int FPDFAnnot_GetFormFieldFlags(IntPtr form, IntPtr annot);
        [DllImport(D)] public static extern uint FPDFAnnot_GetFormFieldName(IntPtr form, IntPtr annot, byte[] buf, uint len);
        [DllImport(D)] public static extern uint FPDFAnnot_GetFormFieldValue(IntPtr form, IntPtr annot, byte[] buf, uint len);
        [DllImport(D)] public static extern int FPDFAnnot_GetOptionCount(IntPtr form, IntPtr annot);
        [DllImport(D)] public static extern uint FPDFAnnot_GetOptionLabel(IntPtr form, IntPtr annot, int index, byte[] buf, uint len);
        [DllImport(D)] public static extern int FPDFAnnot_IsOptionSelected(IntPtr form, IntPtr annot, int index);
        [DllImport(D)] public static extern int FPDFAnnot_IsChecked(IntPtr form, IntPtr annot);
        [DllImport(D)] public static extern int FORM_SetFocusedAnnot(IntPtr form, IntPtr annot);
        [DllImport(D)] public static extern int FORM_SelectAllText(IntPtr form, IntPtr page);
        [DllImport(D, CharSet = CharSet.Unicode)] public static extern void FORM_ReplaceSelection(IntPtr form, IntPtr page, string text);
        [DllImport(D)] public static extern int FORM_SetIndexSelected(IntPtr form, IntPtr page, int index, int selected);
        [DllImport(D)] public static extern int FORM_ForceToKillFocus(IntPtr form);
        [DllImport(D)] public static extern int FORM_OnMouseMove(IntPtr form, IntPtr page, int mod, double x, double y);
        [DllImport(D)] public static extern int FORM_OnLButtonDown(IntPtr form, IntPtr page, int mod, double x, double y);
        [DllImport(D)] public static extern int FORM_OnLButtonUp(IntPtr form, IntPtr page, int mod, double x, double y);
    }

    /// Komunikat dla uzytkownika: zmiany nie da sie wykonac, dokument wraca do stanu sprzed niej.
    class EditException : Exception { public EditException(string m) : base(m) { } }

    class FieldInfo
    {
        public const int CheckBox = 2, Radio = 3, Combo = 4, ListBox = 5, TextField = 6;
        public int Index, Type, Selected = -1;
        public Box Area;
        public string Name = "", Value = "";
        public bool ReadOnly, Multiline, Checked;
        public List<string> Options = new List<string>();
        public bool Fillable { get { return !ReadOnly && Type >= CheckBox && Type <= TextField; } }
    }

    class TextStyle
    {
        public static readonly string[] Fonts = { "Arial", "Times New Roman", "Courier New", "Segoe Script" };
        public string Font = "Arial";
        public bool Bold;
        public double Size = 12;
        public Color Color = Colors.Black;

        public TextStyle Clone() { return (TextStyle)MemberwiseClone(); }

        public string File
        {
            get
            {
                string n = Font == "Times New Roman" ? "times" : Font == "Courier New" ? "cour" : Font == "Segoe Script" ? "segoesc" : "arial";
                if (Bold) n += n == "segoesc" ? "b" : "bd";
                string dir = Environment.GetFolderPath(Environment.SpecialFolder.Fonts), f = Path.Combine(dir, n + ".ttf");
                return System.IO.File.Exists(f) ? f : Path.Combine(dir, "arial.ttf");
            }
        }
        public double Baseline { get { return new FontFamily(Font).Baseline * Size; } }
        public double LineHeight { get { return new FontFamily(Font).LineSpacing * Size; } }

        /// Pierwszy znak, ktorego nie ma w czcionce, albo null.
        public string Missing(string text)
        {
            GlyphTypeface g = new GlyphTypeface(new Uri(File));
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '\n' || text[i] == '\r') continue;
                int c = char.ConvertToUtf32(char.IsSurrogatePair(text, i) ? text.Substring(i, 2) : text.Substring(i, 1).Replace('\t', ' '), 0);
                if (!g.CharacterToGlyphMap.ContainsKey(c)) return char.ConvertFromUtf32(c);
                if (c > 0xFFFF) i++;
            }
            return null;
        }

        /// Najblizszy odpowiednik czcionki z dokumentu.
        public static string Match(string name, int flags)
        {
            string n = name.ToLowerInvariant();
            if (n.Contains("segoescript")) return "Segoe Script";
            if (n.Contains("arial") || n.Contains("helvet") || n.Contains("sans")) return "Arial";
            if (n.Contains("cour") || n.Contains("mono") || n.Contains("consol") || (flags & 1) != 0) return "Courier New";
            if (n.Contains("times") || n.Contains("serif") || n.Contains("roman") || n.Contains("georgia") || n.Contains("garamond") || (flags & 2) != 0) return "Times New Roman";
            return "Arial";
        }
    }

    /// Element strony wskazany przez uzytkownika. Kilka obiektow moze tworzyc jeden wiersz tekstu.
    class ObjInfo
    {
        public int Page;
        public bool Annot, Own;
        public int[] Index;
        public Box Area;
        public string Kind;
        public string Text;
        public TextStyle Style;
        public Color Color;
        public bool CanMove { get { return !Annot; } }
        public bool IsText { get { return Text != null; } }
    }

    partial class PdfDoc
    {
        const int ObjText = 1, ObjPath = 2, ObjImage = 3, ObjForm = 5;
        const string MarkName = "CzytnikPDF";
        public const int Highlight = 9, Underline = 10, StrikeOut = 12;
        const int AnnotLink = 2, AnnotPopup = 16, AnnotWidget = 20;
        const uint SaveFull = 2, SaveSubset = 8;
        public const long MaxEditBytes = 300L * 1024 * 1024;

        readonly Dictionary<string, IntPtr> fonts = new Dictionary<string, IntPtr>();
        static readonly Random random = new Random();

        // ---------- zapis i cofanie ----------

        /// Najwieksze pliki sa czytane wprost z dysku, wiec nie da sie ich bezpiecznie nadpisac.
        public bool TooBigToEdit { get { return !(stream is MemoryStream); } }

        /// Dokladna kopia pliku, z ktorego otwarto dokument (stan przed pierwsza zmiana).
        public byte[] OriginalBytes() { lock (Sync) return ((MemoryStream)stream).ToArray(); }

        public byte[] Snapshot()
        {
            lock (Sync)
            {
                MemoryStream ms = new MemoryStream((int)Math.Min(stream.Length + 65536, int.MaxValue / 2));
                Write(doc, ms, SaveFull);
                return ms.ToArray();
            }
        }

        public void Restore(byte[] data)
        {
            lock (Sync)
            {
                if (disposed) return;
                CloseNative();
                stream.Dispose();
                stream = new MemoryStream(data, false);
                OpenNative(password);
            }
        }

        static void Write(IntPtr d, Stream to, uint flags)
        {
            byte[] buf = new byte[65536];
            Exception fail = null;
            Native.FileWrite w = new Native.FileWrite();
            w.Version = 1;
            w.Block = delegate(IntPtr self, IntPtr data, uint size)
            {
                try
                {
                    for (int done = 0; done < size; )
                    {
                        int n = (int)Math.Min(buf.Length, size - done);
                        Marshal.Copy(IntPtr.Add(data, done), buf, 0, n);
                        to.Write(buf, 0, n);
                        done += n;
                    }
                    return 1;
                }
                catch (Exception ex) { fail = ex; return 0; }
            };
            int ok = Native.FPDF_SaveAsCopy(d, ref w, flags);
            GC.KeepAlive(w.Block);
            if (fail != null) throw fail;
            if (ok == 0) throw new EditException(L.T("Nie udało się przygotować pliku do zapisu."));
        }

        /// Zapis przez plik tymczasowy: oryginal znika dopiero, gdy nowy plik jest kompletny i daje sie otworzyc.
        public void SaveTo(string path)
        {
            string tmp = path + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp";
            try
            {
                int count;
                lock (Sync)
                {
                    count = PageCount;
                    using (FileStream f = File.Create(tmp)) Write(doc, f, SaveFull | SaveSubset);
                }
                CheckSaved(tmp, password, count);
                Swap(tmp, path);
                FilePath = path;
            }
            finally { try { if (File.Exists(tmp)) File.Delete(tmp); } catch (Exception) { } }
        }

        static void CheckSaved(string file, string password, int pages)
        {
            using (PdfDoc d = Open(file, password))
                if (d.PageCount != pages) throw new EditException(L.T("Zapisany plik nie przeszedł kontroli. Oryginał pozostał bez zmian."));
        }

        static void Swap(string tmp, string path)
        {
            if (File.Exists(path)) File.Replace(tmp, path, null, true);
            else File.Move(tmp, path);
        }

        // ---------- wspolne ----------

        IntPtr NeedPage(int index)
        {
            IntPtr p = index < 0 || index >= PageCount ? IntPtr.Zero : GetPage(index);
            if (p == IntPtr.Zero) throw new EditException(L.T("Nie udało się wczytać strony."));
            return p;
        }

        /// Zapisuje zmieniona tresc strony i wczytuje ja od nowa.
        void Commit(int index, IntPtr page)
        {
            if (Native.FPDFPage_GenerateContent(page) == 0) throw new EditException(L.T("Nie udało się zapisać zmian na stronie."));
            Reload(index);
        }

        void Reload(int index)
        {
            for (LinkedListNode<KeyValuePair<int, IntPtr>> n = pages.First; n != null; n = n.Next)
                if (n.Value.Key == index) { ClosePage(n.Value.Value); pages.Remove(n); break; }
            for (LinkedListNode<KeyValuePair<int, PageInfo>> n = infos.First; n != null; n = n.Next)
                if (n.Value.Key == index) { infos.Remove(n); break; }
        }

        byte[] Proof(int index, out int w, out int h, out double k)
        {
            Size s = PageSizes[index];
            k = 1200 / Math.Max(s.Width, s.Height);
            w = Math.Max(1, (int)(s.Width * k)); h = Math.Max(1, (int)(s.Height * k));
            byte[] d = new byte[w * h * 4];
            GCHandle pin = GCHandle.Alloc(d, GCHandleType.Pinned);
            try { Draw(index, pin.AddrOfPinnedObject(), w * 4, w, h, 0, 0, w, h, 0, FlagAnnot); }
            finally { pin.Free(); }
            return d;
        }

        /// Zmiana istniejacych elementow przepisuje tresc strony. Niektore strony tego nie znosza (np. cieniowania),
        /// dlatego po zmianie sprawdzamy, czy poza wskazanym miejscem obraz jest taki sam.
        void Guarded(int index, Box area, Func<IntPtr, Box> change)
        {
            int w, h; double k;
            byte[] before = Proof(index, out w, out h, out k);
            IntPtr page = NeedPage(index);
            Box to = change(page);
            Commit(index, page);
            byte[] after = Proof(index, out w, out h, out k);
            Int32Rect a = Pixels(area, k), b = Pixels(to, k);
            int bad = 0;
            for (int y = 0, i = 0; y < h; y++)
                for (int x = 0; x < w; x++, i += 4)
                {
                    if (Math.Abs(before[i] - after[i]) < 48 && Math.Abs(before[i + 1] - after[i + 1]) < 48 && Math.Abs(before[i + 2] - after[i + 2]) < 48) continue;
                    if (Inside(a, x, y) || Inside(b, x, y)) continue;
                    bad++;
                }
            if (bad > 30) throw new EditException(L.T("Zmiana tego elementu naruszyłaby resztę strony, więc została wycofana."));
        }

        static Int32Rect Pixels(Box b, double k)
        {
            int l = (int)(b.L * k) - 5, t = (int)(b.T * k) - 5;
            return new Int32Rect(l, t, (int)((b.R - b.L) * k) + 11, (int)((b.B - b.T) * k) + 11);
        }
        static bool Inside(Int32Rect r, int x, int y) { return x >= r.X && y >= r.Y && x < r.X + r.Width && y < r.Y + r.Height; }

        static Matrix Inv(Matrix m) { m.Invert(); return m; }
        static Native.Mat ToMat(Matrix m)
        {
            Native.Mat r = new Native.Mat();
            r.A = (float)m.M11; r.B = (float)m.M12; r.C = (float)m.M21; r.D = (float)m.M22; r.E = (float)m.OffsetX; r.F = (float)m.OffsetY;
            return r;
        }
        static Matrix GetMatrix(IntPtr obj)
        {
            Native.Mat m;
            if (Native.FPDFPageObj_GetMatrix(obj, out m) == 0) return Matrix.Identity;
            return new Matrix(m.A, m.B, m.C, m.D, m.E, m.F);
        }

        static bool Bounds(IntPtr obj, Matrix m, out Box b)
        {
            float l, bo, r, t;
            b = new Box();
            if (Native.FPDFPageObj_GetBounds(obj, out l, out bo, out r, out t) == 0) return false;
            b = ToBox(m, l, t, r, bo);
            return true;
        }

        /// Widoczna czesc obiektu: jego ramka przycieta do wyciecia, w ktorym lezy.
        static bool Visible(IntPtr obj, Matrix m, out Box b)
        {
            if (!Bounds(obj, m, out b)) return false;
            IntPtr c = Native.FPDFPageObj_GetClipPath(obj);
            int n = c == IntPtr.Zero ? 0 : Native.FPDFClipPath_CountPaths(c);
            for (int i = 0; i < n; i++)
            {
                int k = Native.FPDFClipPath_CountPathSegments(c, i);
                if (k < 2) continue;
                Box q = new Box { L = float.MaxValue, T = float.MaxValue, R = float.MinValue, B = float.MinValue };
                for (int j = 0; j < k; j++)
                {
                    float x, y; Native.FPDFPathSegment_GetPoint(Native.FPDFClipPath_GetPathSegment(c, i, j), out x, out y);
                    Point p = m.Transform(new Point(x, y));
                    q.L = Math.Min(q.L, (float)p.X); q.R = Math.Max(q.R, (float)p.X); q.T = Math.Min(q.T, (float)p.Y); q.B = Math.Max(q.B, (float)p.Y);
                }
                b.L = Math.Max(b.L, q.L); b.T = Math.Max(b.T, q.T); b.R = Math.Min(b.R, q.R); b.B = Math.Min(b.B, q.B);
            }
            return b.R >= b.L && b.B >= b.T;
        }

        static Box Union(Box a, Box b)
        {
            if (a.R == 0 && a.B == 0 && a.L == 0 && a.T == 0) return b;
            a.L = Math.Min(a.L, b.L); a.T = Math.Min(a.T, b.T); a.R = Math.Max(a.R, b.R); a.B = Math.Max(a.B, b.B);
            return a;
        }

        /// Uklad "prosto dla patrzacego": x w prawo, y w dol od punktu "at", takze gdy widok jest obrocony.
        static Matrix Frame(Point at, int viewRot)
        {
            if (viewRot == 1) return new Matrix(0, -1, 1, 0, at.X, at.Y);
            if (viewRot == 2) return new Matrix(-1, 0, 0, -1, at.X, at.Y);
            if (viewRot == 3) return new Matrix(0, 1, -1, 0, at.X, at.Y);
            return new Matrix(1, 0, 0, 1, at.X, at.Y);
        }

        static string ReadWide(Func<byte[], uint, uint> f)
        {
            uint n = f(null, 0);
            if (n <= 2 || n > 1 << 24) return "";
            byte[] b = new byte[n];
            f(b, n);
            return Encoding.Unicode.GetString(b, 0, (int)n - 2);
        }

        // ---------- tekst ----------

        IntPtr FontFor(TextStyle st)
        {
            string file = st.File;
            IntPtr f;
            if (fonts.TryGetValue(file, out f)) return f;
            byte[] data = File.ReadAllBytes(file);
            GlyphTypeface g = new GlyphTypeface(new Uri(file));
            byte[] ids = new byte[g.GlyphCount * 2];
            for (int i = 0; i < g.GlyphCount; i++) { ids[2 * i] = (byte)(i >> 8); ids[2 * i + 1] = (byte)i; }
            f = Native.FPDFText_LoadCidType2Font(doc, data, (uint)data.Length, ToUnicode(g), ids, (uint)ids.Length);
            if (f == IntPtr.Zero) throw new EditException(L.T("Nie udało się wczytać czcionki."));
            fonts[file] = f;
            return f;
        }

        /// Tabela "numer znaku w czcionce -> litera", z ktorej korzysta szukanie i kopiowanie w kazdym programie.
        /// Jeden ksztalt sluzy czasem kilku literom (spacja i twarda spacja, lacznik i lacznik miekki) - wygrywa zwykla.
        static byte[] ToUnicode(GlyphTypeface g)
        {
            SortedDictionary<int, int> best = new SortedDictionary<int, int>();
            foreach (KeyValuePair<int, ushort> kv in g.CharacterToGlyphMap)
            {
                int old;
                if (kv.Key < 32 || kv.Value == 0) continue;
                if (!best.TryGetValue(kv.Value, out old) || kv.Key < old) best[kv.Value] = kv.Key;
            }
            StringBuilder sb = new StringBuilder("/CIDInit /ProcSet findresource begin\n12 dict begin\nbegincmap\n/CIDSystemInfo << /Registry (Adobe) /Ordering (UCS) /Supplement 0 >> def\n/CMapName /Adobe-Identity-UCS def\n/CMapType 2 def\n1 begincodespacerange\n<0000> <FFFF>\nendcodespacerange\n");
            List<int> keys = new List<int>(best.Keys);
            for (int i = 0; i < keys.Count; i += 100)
            {
                int n = Math.Min(100, keys.Count - i);
                sb.Append(n).Append(" beginbfchar\n");
                for (int k = i; k < i + n; k++)
                {
                    sb.Append('<').Append(keys[k].ToString("X4")).Append("> <");
                    foreach (char c in char.ConvertFromUtf32(best[keys[k]])) sb.Append(((int)c).ToString("X4"));
                    sb.Append(">\n");
                }
                sb.Append("endbfchar\n");
            }
            sb.Append("endcmap\nCMapName currentdict /CMap defineresource pop\nend\nend\n\0");
            return Encoding.ASCII.GetBytes(sb.ToString());
        }

        /// Numery znakow w czcionce; te same numery sa kodami w pliku.
        static uint[] Codes(TextStyle st, string line)
        {
            GlyphTypeface g = new GlyphTypeface(new Uri(st.File));
            List<uint> l = new List<uint>();
            for (int i = 0; i < line.Length; i++)
            {
                int c = char.IsSurrogatePair(line, i) ? char.ConvertToUtf32(line, i++) : line[i];
                ushort id;
                if (g.CharacterToGlyphMap.TryGetValue(c, out id)) l.Add(id);
            }
            return l.ToArray();
        }

        public void AddText(int index, TextStyle st, string text, Point topLeft, int viewRot)
        {
            lock (Sync)
            {
                IntPtr page = NeedPage(index);
                PutText(index, page, st, text, Frame(topLeft, viewRot));
                Commit(index, page);
            }
        }

        Box PutText(int index, IntPtr page, TextStyle st, string text, Matrix frame)
        {
            IntPtr font = FontFor(st);
            Matrix m = PageMatrix(page, index), inv = Inv(m);
            int group = random.Next(1, int.MaxValue);
            string[] lines = text.Replace("\r", "").Replace('\t', ' ').Split('\n');
            Box area = new Box();
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;
                IntPtr o = Native.FPDFPageObj_CreateTextObj(doc, font, (float)st.Size);
                uint[] codes = Codes(st, lines[i]);
                if (o == IntPtr.Zero || Native.FPDFText_SetCharcodes(o, codes, (UIntPtr)codes.Length) == 0) throw new EditException(L.T("Nie udało się wstawić tekstu."));
                Matrix d = new Matrix(1, 0, 0, -1, 0, st.Baseline + i * st.LineHeight);
                Native.Mat om = ToMat(d * frame * inv);
                Native.FPDFPageObj_SetMatrix(o, ref om);
                Native.FPDFPageObj_SetFillColor(o, st.Color.R, st.Color.G, st.Color.B, 255);
                IntPtr mark = Native.FPDFPageObj_AddMark(o, MarkName);
                Native.FPDFPageObjMark_SetIntParam(doc, o, mark, "Grupa", group);
                Native.FPDFPageObjMark_SetIntParam(doc, o, mark, "Wiersz", i);
                Native.FPDFPage_InsertObject(page, o);
                Box b;
                if (Bounds(o, m, out b)) area = Union(area, b);
            }
            return area;
        }

        static bool OwnMark(IntPtr obj, out int group, out int line)
        {
            group = line = 0;
            int n = Native.FPDFPageObj_CountMarks(obj);
            for (int i = 0; i < n; i++)
            {
                IntPtr k = Native.FPDFPageObj_GetMark(obj, (uint)i);
                if (k != IntPtr.Zero && Native.FPDFPageObjMark_GetParamIntValue(k, "Grupa", out group) != 0
                    && Native.FPDFPageObjMark_GetParamIntValue(k, "Wiersz", out line) != 0) return true;
            }
            return false;
        }

        static string ObjText_(IntPtr obj, IntPtr text)
        {
            return ReadWide(delegate(byte[] b, uint n) { return Native.FPDFTextObj_GetText(obj, text, b, n); }).Replace("\r", "").Replace("\n", "").Replace("\0", "");
        }

        static string FontName(IntPtr font)
        {
            byte[] b = new byte[256];
            int n = (int)Native.FPDFFont_GetBaseFontName(font, b, (UIntPtr)256);
            return n <= 1 || n > 256 ? "" : Encoding.UTF8.GetString(b, 0, n - 1);
        }

        TextStyle StyleOf(IntPtr obj, Matrix m)
        {
            TextStyle st = new TextStyle();
            IntPtr font = Native.FPDFTextObj_GetFont(obj);
            string name = FontName(font);
            st.Font = TextStyle.Match(name, Native.FPDFFont_GetFlags(font));
            st.Bold = name.IndexOf("bold", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("black", StringComparison.OrdinalIgnoreCase) >= 0 || Native.FPDFFont_GetWeight(font) >= 600;
            float size; Native.FPDFTextObj_GetFontSize(obj, out size);
            Matrix l = GetMatrix(obj) * m;
            st.Size = Math.Max(1, Math.Round(Math.Abs(size) * new Vector(l.M21, l.M22).Length, 2));
            uint r, g, b, a;
            if (Native.FPDFPageObj_GetFillColor(obj, out r, out g, out b, out a) != 0) st.Color = Color.FromRgb((byte)r, (byte)g, (byte)b);
            return st;
        }

        /// Obiekty tekstowe tworzace razem jeden wiersz (programy czesto dziela wiersz na slowa).
        List<int> LineOf(IntPtr page, int index)
        {
            IntPtr me = Native.FPDFPage_GetObject(page, index);
            Matrix mm = GetMatrix(me);
            float size; Native.FPDFTextObj_GetFontSize(me, out size);
            List<int> only = new List<int> { index };
            if (!mm.HasInverse || size == 0) return only;
            size = Math.Abs(size);
            Matrix toMe = Inv(mm);
            IntPtr font = Native.FPDFTextObj_GetFont(me);
            uint r0, g0, b0, a0; Native.FPDFPageObj_GetFillColor(me, out r0, out g0, out b0, out a0);

            List<KeyValuePair<int, Box>> row = new List<KeyValuePair<int, Box>>();
            int n = Native.FPDFPage_CountObjects(page);
            for (int i = 0; i < n; i++)
            {
                IntPtr o = Native.FPDFPage_GetObject(page, i);
                if (Native.FPDFPageObj_GetType(o) != ObjText) continue;
                int g, ln;
                if (i != index && (Native.FPDFTextObj_GetFont(o) != font || OwnMark(o, out g, out ln))) continue;
                Matrix rel = GetMatrix(o) * toMe;
                float s2; Native.FPDFTextObj_GetFontSize(o, out s2);
                if (Math.Abs(rel.OffsetY) > size * 0.12 || Math.Abs(rel.M12) > 0.02 || rel.M22 * Math.Abs(s2) < size * 0.9 || rel.M22 * Math.Abs(s2) > size * 1.1) continue;
                uint r1, g1, b1, a1; Native.FPDFPageObj_GetFillColor(o, out r1, out g1, out b1, out a1);
                if (r1 != r0 || g1 != g0 || b1 != b0) continue;
                Box b;
                if (Bounds(o, toMe, out b)) row.Add(new KeyValuePair<int, Box>(i, b));
            }
            row.Sort(delegate(KeyValuePair<int, Box> a, KeyValuePair<int, Box> b) { return a.Value.L.CompareTo(b.Value.L); });
            int at = row.FindIndex(delegate(KeyValuePair<int, Box> x) { return x.Key == index; });
            if (at < 0) return only;
            int lo = at, hi = at;
            double max = size * 0.9;
            float right = row[at].Value.R;
            while (lo > 0 && row[lo].Value.L - row[lo - 1].Value.R < max) lo--;
            while (hi + 1 < row.Count && row[hi + 1].Value.L - right < max) { hi++; right = Math.Max(right, row[hi].Value.R); }
            List<int> list = new List<int>();
            for (int i = lo; i <= hi; i++) list.Add(row[i].Key);
            return list;
        }

        string LineText(IntPtr page, List<int> idx, IntPtr text)
        {
            StringBuilder sb = new StringBuilder();
            Matrix toFirst = Matrix.Identity; double size = 0; Box last = new Box();
            for (int i = 0; i < idx.Count; i++)
            {
                IntPtr o = Native.FPDFPage_GetObject(page, idx[i]);
                if (i == 0) { toFirst = GetMatrix(o); if (toFirst.HasInverse) toFirst.Invert(); float s; Native.FPDFTextObj_GetFontSize(o, out s); size = Math.Abs(s); }
                Box b; Bounds(o, toFirst, out b);
                string t = ObjText_(o, text);
                if (i > 0 && b.L - last.R > size * 0.12 && sb.Length > 0 && sb[sb.Length - 1] != ' ' && !t.StartsWith(" ")) sb.Append(' ');
                sb.Append(t);
                last = b;
            }
            return sb.ToString();
        }

        /// Zastepuje tekst. Gdy styl sie nie zmienil i czcionka dokumentu ma potrzebne znaki, zostaje oryginalna czcionka.
        public void ReplaceText(ObjInfo o, string text, TextStyle st, bool styleChanged)
        {
            lock (Sync)
                Guarded(o.Page, o.Area, delegate(IntPtr page)
                {
                    List<IntPtr> objs = Handles(page, o);
                    IntPtr first = objs[0];
                    Matrix m = PageMatrix(page, o.Page);
                    Matrix l = GetMatrix(first) * m;
                    int g, line = 0;
                    if (o.Own) OwnMark(first, out g, out line);

                    Box area = new Box();
                    bool done = false;
                    if (!o.Own && !styleChanged && text.IndexOf('\n') < 0) done = PutOriginal(page, m, first, text, out area);
                    if (!done)
                    {
                        // Uklad odczytany z pierwszego wiersza: kierunek i polozenie linii bazowej zostaja.
                        double k = new Vector(l.M21, l.M22).Length;
                        if (k == 0) throw new EditException(L.T("Tego tekstu nie da się zmienić."));
                        Matrix f = new Matrix(l.M11 / k, l.M12 / k, -l.M21 / k, -l.M22 / k, 0, 0);
                        Point shift = f.Transform(new Point(0, st.Baseline + line * st.LineHeight));
                        f.OffsetX = l.OffsetX - shift.X; f.OffsetY = l.OffsetY - shift.Y;
                        string miss = st.Missing(text);
                        if (miss != null) throw new EditException(L.F("Czcionka {0} nie ma znaku „{1}”.", st.Font, miss));
                        area = PutText(o.Page, page, st, text, f);
                    }
                    foreach (IntPtr x in objs) Remove(page, x);
                    return area;
                });
        }

        bool PutOriginal(IntPtr page, Matrix m, IntPtr first, string text, out Box area)
        {
            area = new Box();
            IntPtr font = Native.FPDFTextObj_GetFont(first);
            string name = FontName(font);
            bool subset = name.Length > 7 && name[6] == '+';
            HashSet<char> known = new HashSet<char>();
            IntPtr tp = Native.FPDFText_LoadPage(page);
            try
            {
                int n = Native.FPDFPage_CountObjects(page);
                for (int i = 0; i < n; i++)
                {
                    IntPtr x = Native.FPDFPage_GetObject(page, i);
                    if (Native.FPDFPageObj_GetType(x) == ObjText && Native.FPDFTextObj_GetFont(x) == font)
                        foreach (char c in ObjText_(x, tp)) known.Add(c);
                }
            }
            finally { Native.FPDFText_ClosePage(tp); }
            foreach (char c in text)
                if (c != ' ' && !known.Contains(c) && (subset || Native.FPDFGlyphPath_CountGlyphSegments(Native.FPDFFont_GetGlyphPath(font, c, 10)) <= 0)) return false;

            // Czcionki bez spacji (np. z LaTeX-a): kazde slowo osobno, odstep ze zmierzonej szerokosci.
            string[] parts = known.Contains(' ') ? new[] { text } : text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            float size; Native.FPDFTextObj_GetFontSize(first, out size);
            uint r, g, b, a; Native.FPDFPageObj_GetFillColor(first, out r, out g, out b, out a);
            Matrix om = GetMatrix(first);
            double x0 = 0;
            List<IntPtr> made = new List<IntPtr>();
            foreach (string p in parts)
            {
                IntPtr o = Native.FPDFPageObj_CreateTextObj(doc, font, size);
                if (o == IntPtr.Zero || Native.FPDFText_SetText(o, p) == 0) { foreach (IntPtr x in made) Remove(page, x); return false; }
                Native.Mat mt = ToMat(new Matrix(1, 0, 0, 1, x0, 0) * om);
                Native.FPDFPageObj_SetMatrix(o, ref mt);
                Native.FPDFPageObj_SetFillColor(o, r, g, b, a);
                Native.FPDFPage_InsertObject(page, o);
                made.Add(o);
                foreach (char c in p) { float cw; if (Native.FPDFFont_GetGlyphWidth(font, c, Math.Abs(size), out cw) != 0) x0 += cw; }
                x0 += Math.Abs(size) * 0.28;
            }
            // Odczyt kontrolny: znak spoza kodowania czcionki zapisalby sie jako inny.
            bool same = true;
            tp = Native.FPDFText_LoadPage(page);
            for (int i = 0; i < made.Count; i++)
            {
                if (ObjText_(made[i], tp).Replace(" ", "") != parts[i].Replace(" ", "")) same = false;
                Box bx;
                if (Bounds(made[i], m, out bx)) area = Union(area, bx);
            }
            Native.FPDFText_ClosePage(tp);
            if (!same) foreach (IntPtr x in made) Remove(page, x);
            return same;
        }

        // ---------- rysunki, obrazy, zaznaczenia ----------

        /// Linie lamane w punktach strony. Bez obrysu, gdy stroke = null; bez wypelnienia, gdy fill = null.
        public void AddPath(int index, List<List<Point>> lines, bool close, Color? stroke, double width, Color? fill)
        {
            lock (Sync)
            {
                IntPtr page = NeedPage(index);
                Matrix inv = Inv(PageMatrix(page, index));
                IntPtr o = IntPtr.Zero;
                foreach (List<Point> l in lines)
                {
                    Point p = inv.Transform(l[0]);
                    if (o == IntPtr.Zero) o = Native.FPDFPageObj_CreateNewPath((float)p.X, (float)p.Y);
                    else Native.FPDFPath_MoveTo(o, (float)p.X, (float)p.Y);
                    for (int i = 1; i < l.Count; i++) { p = inv.Transform(l[i]); Native.FPDFPath_LineTo(o, (float)p.X, (float)p.Y); }
                    if (close) Native.FPDFPath_Close(o);
                }
                if (stroke != null) Native.FPDFPageObj_SetStrokeColor(o, stroke.Value.R, stroke.Value.G, stroke.Value.B, 255);
                if (fill != null) Native.FPDFPageObj_SetFillColor(o, fill.Value.R, fill.Value.G, fill.Value.B, 255);
                Native.FPDFPageObj_SetStrokeWidth(o, (float)width);
                Native.FPDFPageObj_SetLineJoin(o, close ? 0 : 1);
                Native.FPDFPageObj_SetLineCap(o, 1);
                Native.FPDFPath_SetDrawMode(o, fill != null ? 2 : 0, stroke != null ? 1 : 0);
                Native.FPDFPage_InsertObject(page, o);
                Commit(index, page);
            }
        }

        /// Obraz w prostokacie szerokosc x wysokosc od punktu "at". JPEG trafia do pliku bez ponownej kompresji.
        public void AddImage(int index, ImageData img, Point at, double w, double h, int viewRot)
        {
            lock (Sync)
            {
                IntPtr page = NeedPage(index);
                Matrix d = new Matrix(w, 0, 0, -h, 0, h) * Frame(at, viewRot) * Inv(PageMatrix(page, index));
                IntPtr o = NewImage(img);
                if (o == IntPtr.Zero) throw new EditException(L.T("Nie udało się wstawić obrazu."));
                Native.FPDFPageObj_Transform(o, d.M11, d.M12, d.M21, d.M22, d.OffsetX, d.OffsetY);
                Native.FPDFPage_InsertObject(page, o);
                Commit(index, page);
            }
        }

        IntPtr NewImage(ImageData img)
        {
            IntPtr o = Native.FPDFPageObj_NewImageObj(doc);
            int ok;
            if (img.Jpeg != null)
            {
                Native.FileAccess fa = new Native.FileAccess();
                fa.FileLen = (uint)img.Jpeg.Length;
                fa.Block = delegate(IntPtr p, uint pos, IntPtr buf, uint size)
                {
                    if (pos + (long)size > img.Jpeg.Length) return 0;
                    Marshal.Copy(img.Jpeg, (int)pos, buf, (int)size);
                    return 1;
                };
                IntPtr fp = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Native.FileAccess)));
                Marshal.StructureToPtr(fa, fp, false);
                ok = Native.FPDFImageObj_LoadJpegFileInline(IntPtr.Zero, 0, o, fp);
                Marshal.DestroyStructure(fp, typeof(Native.FileAccess));
                Marshal.FreeHGlobal(fp);
                GC.KeepAlive(fa.Block);
            }
            else
            {
                GCHandle pin = GCHandle.Alloc(img.Bgra, GCHandleType.Pinned);
                IntPtr bmp = Native.FPDFBitmap_CreateEx(img.Width, img.Height, img.Alpha ? 4 : FormatBGRx, pin.AddrOfPinnedObject(), img.Width * 4);
                ok = Native.FPDFImageObj_SetBitmap(IntPtr.Zero, 0, o, bmp);
                Native.FPDFBitmap_Destroy(bmp);
                pin.Free();
            }
            if (ok != 0) return o;
            Native.FPDFPageObj_Destroy(o);
            return IntPtr.Zero;
        }

        public void AddMarkup(int index, int subtype, List<Box> boxes, Color c)
        {
            lock (Sync)
            {
                IntPtr page = NeedPage(index);
                Matrix inv = Inv(PageMatrix(page, index));
                IntPtr a = Native.FPDFPage_CreateAnnot(page, subtype);
                if (a == IntPtr.Zero) throw new EditException(L.T("Nie udało się dodać zaznaczenia."));
                try
                {
                    Native.FPDFAnnot_SetColor(a, 0, c.R, c.G, c.B, 255);
                    Native.FPDFAnnot_SetFlags(a, 4);
                    Native.RectF r = new Native.RectF();
                    r.Left = r.Bottom = float.MaxValue; r.Right = r.Top = float.MinValue;
                    foreach (Box b in boxes)
                    {
                        Point p1 = inv.Transform(new Point(b.L, b.T)), p2 = inv.Transform(new Point(b.R, b.T)), p3 = inv.Transform(new Point(b.L, b.B)), p4 = inv.Transform(new Point(b.R, b.B));
                        Native.Quad q = new Native.Quad();
                        q.X1 = (float)p1.X; q.Y1 = (float)p1.Y; q.X2 = (float)p2.X; q.Y2 = (float)p2.Y;
                        q.X3 = (float)p3.X; q.Y3 = (float)p3.Y; q.X4 = (float)p4.X; q.Y4 = (float)p4.Y;
                        Native.FPDFAnnot_AppendAttachmentPoints(a, ref q);
                        foreach (Point p in new[] { p1, p2, p3, p4 })
                        {
                            r.Left = Math.Min(r.Left, (float)p.X); r.Right = Math.Max(r.Right, (float)p.X);
                            r.Bottom = Math.Min(r.Bottom, (float)p.Y); r.Top = Math.Max(r.Top, (float)p.Y);
                        }
                    }
                    Native.FPDFAnnot_SetRect(a, ref r);
                }
                finally { Native.FPDFPage_CloseAnnot(a); }
                Reload(index);
            }
        }

        // ---------- wskazywanie i zmiana elementow ----------

        public ObjInfo Hit(int index, Point p, double tol)
        {
            lock (Sync)
            {
                if (disposed || index >= PageCount) return null;
                IntPtr page = GetPage(index);
                if (page == IntPtr.Zero) return null;
                Matrix m = PageMatrix(page, index);

                for (int i = Native.FPDFPage_GetAnnotCount(page) - 1; i >= 0; i--)
                {
                    IntPtr a = Native.FPDFPage_GetAnnot(page, i);
                    if (a == IntPtr.Zero) continue;
                    int sub = Native.FPDFAnnot_GetSubtype(a);
                    bool hidden = (Native.FPDFAnnot_GetFlags(a) & 2) != 0;
                    Native.RectF r;
                    bool ok = Native.FPDFAnnot_GetRect(a, out r) != 0;
                    Native.FPDFPage_CloseAnnot(a);
                    if (!ok || hidden || sub == AnnotLink || sub == AnnotPopup || sub == AnnotWidget) continue;
                    Box b = ToBox(m, r.Left, r.Top, r.Right, r.Bottom);
                    if (!Has(b, p, tol)) continue;
                    ObjInfo o = new ObjInfo();
                    o.Page = index; o.Annot = true; o.Index = new[] { i }; o.Area = b;
                    o.Kind = sub == Highlight ? "zakreślenie" : sub == Underline ? "podkreślenie" : sub == StrikeOut ? "przekreślenie" : "adnotacja";
                    return o;
                }

                // Od wierzchu. Grupy (np. znak wodny na cala strone) tylko wtedy, gdy nie ma nic innego.
                int group = -1;
                for (int i = Native.FPDFPage_CountObjects(page) - 1; i >= 0; i--)
                {
                    IntPtr o = Native.FPDFPage_GetObject(page, i);
                    Box b;
                    if (!Visible(o, m, out b) || !Has(b, p, tol)) continue;
                    int type = Native.FPDFPageObj_GetType(o);
                    if (type == ObjForm) { if (group < 0) group = i; continue; }
                    if (type == ObjPath && !OnPath(o, m, p, tol)) continue;
                    if (type == ObjText || type == ObjPath || type == ObjImage) return Describe(index, page, m, i);
                }
                return group < 0 ? null : Describe(index, page, m, group);
            }
        }

        static bool Has(Box b, Point p, double tol) { return p.X >= b.L - tol && p.X <= b.R + tol && p.Y >= b.T - tol && p.Y <= b.B + tol; }

        /// Ksztalt bez wypelnienia lapie sie tylko za linie, zeby ramka nie zaslaniala swojego wnetrza.
        static bool OnPath(IntPtr path, Matrix m, Point p, double tol)
        {
            int fill, stroke;
            if (Native.FPDFPath_GetDrawMode(path, out fill, out stroke) == 0) return false;
            if (fill != 0) return true;
            if (stroke == 0) return false;
            float w; Native.FPDFPageObj_GetStrokeWidth(path, out w);
            Matrix t = GetMatrix(path) * m;
            tol += w * Math.Sqrt(Math.Abs(t.Determinant)) / 2;
            Point start = new Point(), last = new Point();
            int n = Native.FPDFPath_CountSegments(path), bez = 0;
            Point[] c = new Point[4];
            for (int i = 0; i < n; i++)
            {
                IntPtr s = Native.FPDFPath_GetPathSegment(path, i);
                float x, y; Native.FPDFPathSegment_GetPoint(s, out x, out y);
                Point q = t.Transform(new Point(x, y));
                int type = Native.FPDFPathSegment_GetType(s);
                if (type == 2) { start = last = q; bez = 0; }
                else if (type == 1)
                {
                    if (bez == 0) c[0] = last;
                    c[++bez] = q;
                    if (bez == 3)
                    {
                        Point a = c[0];
                        for (int j = 1; j <= 10; j++)
                        {
                            double u = j / 10.0, v = 1 - u;
                            Point e = new Point(v * v * v * c[0].X + 3 * v * v * u * c[1].X + 3 * v * u * u * c[2].X + u * u * u * c[3].X,
                                v * v * v * c[0].Y + 3 * v * v * u * c[1].Y + 3 * v * u * u * c[2].Y + u * u * u * c[3].Y);
                            if (Near(a, e, p) <= tol) return true;
                            a = e;
                        }
                        bez = 0; last = q;
                    }
                }
                else { if (Near(last, q, p) <= tol) return true; last = q; }
                if (Native.FPDFPathSegment_GetClose(s) != 0) { if (Near(last, start, p) <= tol) return true; last = start; }
            }
            return false;
        }

        static double Near(Point a, Point b, Point p)
        {
            Vector d = b - a;
            double q = d.LengthSquared, t = q == 0 ? 0 : Math.Max(0, Math.Min(1, (p - a) * d / q));
            return (a + d * t - p).Length;
        }

        ObjInfo Describe(int index, IntPtr page, Matrix m, int i)
        {
            IntPtr obj = Native.FPDFPage_GetObject(page, i);
            int type = Native.FPDFPageObj_GetType(obj);
            ObjInfo o = new ObjInfo();
            o.Page = index;
            o.Kind = type == ObjText ? "tekst" : type == ObjImage ? "obraz" : type == ObjPath ? "kształt" : "grupa";
            List<int> idx = new List<int> { i };
            uint r, g, b, a;
            if (type == ObjText)
            {
                int grp, line;
                IntPtr tp = Native.FPDFText_LoadPage(page);
                try
                {
                    if (OwnMark(obj, out grp, out line))
                    {
                        o.Own = true;
                        SortedDictionary<int, int> lines = new SortedDictionary<int, int>();
                        int n = Native.FPDFPage_CountObjects(page);
                        for (int k = 0; k < n; k++)
                        {
                            int g2, l2;
                            IntPtr x = Native.FPDFPage_GetObject(page, k);
                            if (Native.FPDFPageObj_GetType(x) == ObjText && OwnMark(x, out g2, out l2) && g2 == grp) lines[l2] = k;
                        }
                        idx = new List<int>(lines.Values);
                        StringBuilder sb = new StringBuilder();
                        int at = -1;
                        foreach (KeyValuePair<int, int> kv in lines)
                        {
                            if (at < 0) at = kv.Key;
                            for (; at < kv.Key; at++) sb.Append('\n');
                            sb.Append(ObjText_(Native.FPDFPage_GetObject(page, kv.Value), tp).TrimEnd());
                        }
                        o.Text = sb.ToString();
                    }
                    else
                    {
                        idx = LineOf(page, i);
                        o.Text = LineText(page, idx, tp);
                    }
                }
                finally { Native.FPDFText_ClosePage(tp); }
                o.Style = StyleOf(Native.FPDFPage_GetObject(page, idx[0]), m);
                o.Color = o.Style.Color;
            }
            else if (type == ObjPath)
            {
                int fill, stroke; Native.FPDFPath_GetDrawMode(obj, out fill, out stroke);
                if (stroke != 0) Native.FPDFPageObj_GetStrokeColor(obj, out r, out g, out b, out a); else Native.FPDFPageObj_GetFillColor(obj, out r, out g, out b, out a);
                o.Color = Color.FromRgb((byte)r, (byte)g, (byte)b);
            }
            o.Index = idx.ToArray();
            foreach (int k in idx) { Box x; if (Visible(Native.FPDFPage_GetObject(page, k), m, out x)) o.Area = Union(o.Area, x); }
            return o;
        }

        /// Ten sam element po zmianie (kolejnosc obiektow na stronie sie nie zmienila).
        public ObjInfo Again(ObjInfo o)
        {
            lock (Sync)
            {
                IntPtr page = NeedPage(o.Page);
                return o.Annot || o.Index[0] >= Native.FPDFPage_CountObjects(page) ? null : Describe(o.Page, page, PageMatrix(page, o.Page), o.Index[0]);
            }
        }

        /// Ostatnio dodany element strony.
        public ObjInfo Last(int index)
        {
            lock (Sync)
            {
                IntPtr page = NeedPage(index);
                int n = Native.FPDFPage_CountObjects(page);
                return n == 0 ? null : Describe(index, page, PageMatrix(page, index), n - 1);
            }
        }

        static List<IntPtr> Handles(IntPtr page, ObjInfo o)
        {
            List<IntPtr> l = new List<IntPtr>();
            foreach (int i in o.Index)
            {
                IntPtr h = Native.FPDFPage_GetObject(page, i);
                if (h == IntPtr.Zero) throw new EditException(L.T("Ten element już nie istnieje. Wskaż go ponownie."));
                l.Add(h);
            }
            return l;
        }

        static void Remove(IntPtr page, IntPtr obj)
        {
            if (Native.FPDFPage_RemoveObject(page, obj) == 0) throw new EditException(L.T("Nie udało się usunąć elementu."));
            Native.FPDFPageObj_Destroy(obj);
        }

        public void Delete(ObjInfo o)
        {
            lock (Sync)
            {
                if (o.Annot)
                {
                    if (Native.FPDFPage_RemoveAnnot(NeedPage(o.Page), o.Index[0]) == 0) throw new EditException(L.T("Nie udało się usunąć elementu."));
                    Reload(o.Page);
                    return;
                }
                Guarded(o.Page, o.Area, delegate(IntPtr page) { foreach (IntPtr h in Handles(page, o)) Remove(page, h); return o.Area; });
            }
        }

        /// Przenosi i skaluje element tak, by jego ramka "Area" stala sie prostokatem "to".
        public void Transform(ObjInfo o, Rect to)
        {
            double w = o.Area.R - o.Area.L, h = o.Area.B - o.Area.T;
            double kx = w < 0.01 ? 1 : to.Width / w, ky = h < 0.01 ? 1 : to.Height / h;
            Matrix t = new Matrix(kx, 0, 0, ky, to.X - o.Area.L * kx, to.Y - o.Area.T * ky);
            Box b = new Box { L = (float)to.Left, T = (float)to.Top, R = (float)to.Right, B = (float)to.Bottom };
            lock (Sync)
                Guarded(o.Page, o.Area, delegate(IntPtr page)
                {
                    Matrix m = PageMatrix(page, o.Page), p = m * t * Inv(m);
                    foreach (IntPtr x in Handles(page, o))
                    {
                        Native.FPDFPageObj_Transform(x, p.M11, p.M12, p.M21, p.M22, p.OffsetX, p.OffsetY);
                        Native.FPDFPageObj_TransformClipPath(x, p.M11, p.M12, p.M21, p.M22, p.OffsetX, p.OffsetY);
                    }
                    return b;
                });
        }

        public void SetColor(ObjInfo o, Color c)
        {
            lock (Sync)
                Guarded(o.Page, o.Area, delegate(IntPtr page)
                {
                    foreach (IntPtr x in Handles(page, o))
                    {
                        int fill = 1, stroke = 0;
                        if (Native.FPDFPageObj_GetType(x) == ObjPath) Native.FPDFPath_GetDrawMode(x, out fill, out stroke);
                        if (stroke != 0) Native.FPDFPageObj_SetStrokeColor(x, c.R, c.G, c.B, 255);
                        else Native.FPDFPageObj_SetFillColor(x, c.R, c.G, c.B, 255);
                    }
                    return o.Area;
                });
        }

        // ---------- strony ----------

        void Structure(Action a)
        {
            lock (Sync) { ForgetPages(); a(); ForgetPages(); ReadSizes(); }
        }

        public void DeletePages(int[] list)
        {
            if (list.Length >= PageCount) throw new EditException(L.T("Dokument musi mieć przynajmniej jedną stronę."));
            int[] l = (int[])list.Clone(); Array.Sort(l);
            Structure(delegate { for (int i = l.Length - 1; i >= 0; i--) Native.FPDFPage_Delete(doc, l[i]); });
        }

        public void RotatePages(int[] list, int delta)
        {
            Structure(delegate
            {
                foreach (int i in list)
                {
                    IntPtr p = NeedPage(i);
                    Native.FPDFPage_SetRotation(p, (Native.FPDFPage_GetRotation(p) + delta + 4) & 3);
                }
            });
        }

        /// "before" = numer strony (w obecnej kolejnosci), przed ktora trafiaja wskazane strony. Zwraca nowy numer pierwszej z nich.
        public static int MoveTarget(int[] list, int before)
        {
            int d = before;
            foreach (int i in list) if (i < before) d--;
            return d;
        }

        public void MovePages(int[] list, int before)
        {
            int[] l = (int[])list.Clone(); Array.Sort(l);
            Structure(delegate { if (Native.FPDF_MovePages(doc, l, (uint)l.Length, MoveTarget(l, before)) == 0) throw new EditException(L.T("Nie udało się przenieść stron.")); });
        }

        public void InsertBlank(int at, Size size)
        {
            Structure(delegate
            {
                IntPtr p = Native.FPDFPage_New(doc, at, size.Width, size.Height);
                if (p == IntPtr.Zero) throw new EditException(L.T("Nie udało się dodać strony."));
                Native.FPDFPage_GenerateContent(p);
                Native.FPDF_ClosePage(p);
            });
        }

        public void InsertFrom(PdfDoc other, int at)
        {
            Structure(delegate { if (Native.FPDF_ImportPagesByIndex(doc, other.doc, null, 0, at) == 0) throw new EditException(L.T("Nie udało się wstawić stron z tego pliku.")); });
        }

        public void ExtractPages(int[] list, string path)
        {
            string tmp = path + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp";
            try
            {
                lock (Sync)
                {
                    IntPtr n = Native.FPDF_CreateNewDocument();
                    try
                    {
                        if (Native.FPDF_ImportPagesByIndex(n, doc, list, (uint)list.Length, 0) == 0) throw new EditException(L.T("Nie udało się skopiować stron."));
                        using (FileStream f = File.Create(tmp)) Write(n, f, SaveFull);
                    }
                    finally { Native.FPDF_CloseDocument(n); }
                }
                CheckSaved(tmp, null, list.Length);
                Swap(tmp, path);
            }
            finally { try { if (File.Exists(tmp)) File.Delete(tmp); } catch (Exception) { } }
        }

        // ---------- formularze ----------

        void ReadFields(IntPtr page, Matrix m, PageInfo info)
        {
            int n = Native.FPDFPage_GetAnnotCount(page);
            for (int i = 0; i < n; i++)
            {
                IntPtr a = Native.FPDFPage_GetAnnot(page, i);
                if (a == IntPtr.Zero) continue;
                try
                {
                    if (Native.FPDFAnnot_GetSubtype(a) != AnnotWidget || (Native.FPDFAnnot_GetFlags(a) & 2) != 0) continue;
                    Native.RectF r;
                    if (Native.FPDFAnnot_GetRect(a, out r) == 0) continue;
                    FieldInfo f = new FieldInfo();
                    f.Index = i;
                    f.Area = ToBox(m, r.Left, r.Top, r.Right, r.Bottom);
                    f.Type = Native.FPDFAnnot_GetFormFieldType(form, a);
                    int flags = Native.FPDFAnnot_GetFormFieldFlags(form, a);
                    f.ReadOnly = (flags & 1) != 0 || (Native.FPDFAnnot_GetFlags(a) & 64) != 0;
                    f.Multiline = f.Type == FieldInfo.TextField && (flags & (1 << 12)) != 0;
                    f.Name = ReadWide(delegate(byte[] b, uint l) { return Native.FPDFAnnot_GetFormFieldName(form, a, b, l); });
                    f.Value = ReadWide(delegate(byte[] b, uint l) { return Native.FPDFAnnot_GetFormFieldValue(form, a, b, l); });
                    f.Checked = Native.FPDFAnnot_IsChecked(form, a) != 0;
                    if (f.Type == FieldInfo.Combo || f.Type == FieldInfo.ListBox)
                    {
                        int k = Native.FPDFAnnot_GetOptionCount(form, a);
                        for (int j = 0; j < k; j++)
                        {
                            int q = j;
                            f.Options.Add(ReadWide(delegate(byte[] b, uint l) { return Native.FPDFAnnot_GetOptionLabel(form, a, q, b, l); }));
                            if (Native.FPDFAnnot_IsOptionSelected(form, a, j) != 0) f.Selected = j;
                        }
                    }
                    info.Fields.Add(f);
                }
                finally { Native.FPDFPage_CloseAnnot(a); }
            }
        }

        /// text dla pola tekstowego, option dla listy; pole wyboru i opcja przelaczaja sie jak po kliknieciu.
        public void SetField(int index, FieldInfo f, string text, int option)
        {
            lock (Sync)
            {
                IntPtr page = NeedPage(index);
                IntPtr a = Native.FPDFPage_GetAnnot(page, f.Index);
                if (a == IntPtr.Zero) throw new EditException(L.T("Nie ma już tego pola."));
                try
                {
                    if (f.Type == FieldInfo.CheckBox || f.Type == FieldInfo.Radio)
                    {
                        Point c = Inv(PageMatrix(page, index)).Transform(new Point((f.Area.L + f.Area.R) / 2, (f.Area.T + f.Area.B) / 2));
                        Native.FORM_OnMouseMove(form, page, 0, c.X, c.Y);
                        Native.FORM_OnLButtonDown(form, page, 0, c.X, c.Y);
                        Native.FORM_OnLButtonUp(form, page, 0, c.X, c.Y);
                    }
                    else
                    {
                        if (Native.FORM_SetFocusedAnnot(form, a) == 0) throw new EditException(L.T("Nie udało się wypełnić tego pola."));
                        if (f.Type == FieldInfo.TextField)
                        {
                            Native.FORM_SelectAllText(form, page);
                            Native.FORM_ReplaceSelection(form, page, text);
                        }
                        else if (Native.FORM_SetIndexSelected(form, page, option, 1) == 0) throw new EditException(L.T("Nie udało się wybrać tej pozycji."));
                    }
                    Native.FORM_ForceToKillFocus(form);
                }
                finally { Native.FPDFPage_CloseAnnot(a); }
                ForgetPages();
            }
        }
    }

    /// Obraz przygotowany do wstawienia: gotowy JPEG albo piksele BGRA.
    class ImageData
    {
        public byte[] Jpeg, Bgra;
        public int Width, Height;
        public bool Alpha;
        const int MaxSide = 5000;

        public static ImageData FromFile(string path)
        {
            byte[] raw = File.ReadAllBytes(path);
            BitmapFrame f = BitmapDecoder.Create(new MemoryStream(raw), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
            if (f.Decoder is JpegBitmapDecoder)
            {
                int turn = Orientation(f);
                bool plain = f.Format == PixelFormats.Bgr24 || f.Format == PixelFormats.Gray8 || f.Format == PixelFormats.Bgr32;
                if (turn == 0 && plain) return new ImageData { Jpeg = raw, Width = f.PixelWidth, Height = f.PixelHeight };
                BitmapSource s = new FormatConvertedBitmap(f, PixelFormats.Bgr24, null, 0);
                if (turn != 0) s = new TransformedBitmap(s, new RotateTransform(turn));
                JpegBitmapEncoder e = new JpegBitmapEncoder { QualityLevel = 93 };
                e.Frames.Add(BitmapFrame.Create(s));
                MemoryStream ms = new MemoryStream();
                e.Save(ms);
                return new ImageData { Jpeg = ms.ToArray(), Width = s.PixelWidth, Height = s.PixelHeight };
            }
            return FromBitmap(f, true);
        }

        /// Zdjecia z telefonu maja obrot zapisany obok obrazu.
        static int Orientation(BitmapFrame f)
        {
            try
            {
                BitmapMetadata m = f.Metadata as BitmapMetadata;
                object v = m == null ? null : m.GetQuery("/app1/ifd/{ushort=274}");
                if (v is ushort) switch ((ushort)v) { case 3: return 180; case 6: return 90; case 8: return 270; }
            }
            catch (Exception) { }
            return 0;
        }

        public static ImageData FromBitmap(BitmapSource s, bool alpha)
        {
            double k = (double)MaxSide / Math.Max(s.PixelWidth, s.PixelHeight);
            if (k < 1) s = new TransformedBitmap(s, new ScaleTransform(k, k));
            s = new FormatConvertedBitmap(s, alpha ? PixelFormats.Bgra32 : PixelFormats.Bgr32, null, 0);
            ImageData d = new ImageData { Width = s.PixelWidth, Height = s.PixelHeight };
            d.Bgra = new byte[d.Width * d.Height * 4];
            s.CopyPixels(d.Bgra, d.Width * 4, 0);
            if (alpha) for (int i = 3; i < d.Bgra.Length; i += 4) if (d.Bgra[i] != 255) { d.Alpha = true; break; }
            return d;
        }
    }
}
