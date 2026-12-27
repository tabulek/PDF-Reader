// Start programu, jedno okno na uzytkownika, motyw, ustawienia, proste okna dialogowe.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

[assembly: AssemblyTitle("PDF Reader")]
[assembly: AssemblyProduct("PDF Reader")]
[assembly: AssemblyDescription("PDF Reader")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace CzytnikPDF
{
    static class App
    {
        public const string Name = "PDF Reader";
        public const string AppId = "CzytnikPDF.App";

        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SetCurrentProcessExplicitAppUserModelID(string id);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        public static bool Dark { get; private set; }

#if !TESTY
        [STAThread]
        static int Main(string[] args)
        {
            SetCurrentProcessExplicitAppUserModelID(AppId);
            string cmd = EncodeArgs(args);
            string pipe = "CzytnikPDF_" + System.Diagnostics.Process.GetCurrentProcess().SessionId + "_" + Environment.UserName;
            bool first;
            using (Mutex m = new Mutex(true, "Local\\CzytnikPDF", out first))
            {
                if (!first && SendToRunning(pipe, cmd)) return 0;
                Application app = CreateApplication();
                MainWindow w = new MainWindow();
                app.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e)
                {
                    e.Handled = true;
                    MessageBox.Show(w.W, L.T("Coś poszło nie tak:\n") + e.Exception.Message, Name, MessageBoxButton.OK, MessageBoxImage.Error);
                };
                if (first) Listen(pipe, delegate(string line) { app.Dispatcher.BeginInvoke(new Action(delegate { w.Activate(); w.Execute(DecodeArgs(line)); })); });
                w.W.Show();
                app.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate { w.Execute(DecodeArgs(cmd)); }));
                app.Run(w.W);
                GC.KeepAlive(m);
            }
            return 0;
        }
#endif

        public static Application CreateApplication()
        {
            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            Settings.Load();
            L.Apply(L.Default());
            ApplyTheme();
            app.Resources.MergedDictionaries.Add((ResourceDictionary)LoadXaml("Theme.xaml"));
            FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
                new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));
            return app;
        }

        // --- jedno dzialajace okno: kolejne uruchomienia przekazuja mu pliki ---

        static string EncodeArgs(string[] args)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string a in args)
            {
                string v = a;
                if (!a.StartsWith("/")) { try { v = Path.GetFullPath(a); } catch (Exception) { } }
                if (sb.Length > 0) sb.Append('|');
                sb.Append(v);
            }
            return sb.ToString();
        }

        static string[] DecodeArgs(string s) { return s.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries); }

        static bool SendToRunning(string pipe, string cmd)
        {
            try
            {
                AllowSetForegroundWindow(-1);
                using (NamedPipeClientStream c = new NamedPipeClientStream(".", pipe, PipeDirection.Out))
                {
                    c.Connect(5000);
                    byte[] b = Encoding.UTF8.GetBytes(cmd);
                    c.Write(b, 0, b.Length);
                }
                return true;
            }
            catch (Exception) { return false; }
        }

        static void Listen(string pipe, Action<string> got)
        {
            Thread t = new Thread(delegate()
            {
                while (true)
                {
                    try
                    {
                        using (NamedPipeServerStream s = new NamedPipeServerStream(pipe, PipeDirection.In, 1))
                        {
                            s.WaitForConnection();
                            using (StreamReader r = new StreamReader(s, Encoding.UTF8)) got(r.ReadToEnd());
                        }
                    }
                    catch (IOException) { Thread.Sleep(200); }
                    catch (UnauthorizedAccessException) { return; }
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        // --- wyglad ---

        public static object LoadXaml(string name)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using (StreamReader r = new StreamReader(s, Encoding.UTF8)) return XamlReader.Parse(L.Xaml(r.ReadToEnd()));
        }

        public static void ApplyTheme()
        {
            Dark = false;
            if (Settings.Theme == "ciemny") Dark = true;
            else if (Settings.Theme != "jasny")
            {
                object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
                Dark = v is int && (int)v == 0;
            }
            Set("Bar", Dark ? "#2B2B2B" : "#FBFBFB");
            Set("CanvasBg", Dark ? "#191919" : "#E6E7EA");
            Set("Field", Dark ? "#1F1F1F" : "#FFFFFF");
            Set("Fg", Dark ? "#F2F2F2" : "#1B1B1B");
            Set("Dim", Dark ? "#A9A9A9" : "#5F6368");
            Set("Line", Dark ? "#444444" : "#D5D7DB");
            Set("Hover", Dark ? "#3A3A3A" : "#ECEDF0");
            Set("Pressed", Dark ? "#454545" : "#DFE1E5");
            Set("Selected", Dark ? "#1F3D55" : "#DCEBF9");
            Set("Accent", Dark ? "#6CB8F6" : "#0A5EA8");
            Set("AccentFill", "#0A5EA8");
            Set("Thumb", Dark ? "#6A6A6A" : "#A3A7AD");
            Set("Paper", "#FFFFFF");
            Set("ToastBg", Dark ? "#4A4A4A" : "#303236");
        }

        static void Set(string key, string color)
        {
            SolidColorBrush b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
            b.Freeze();
            Application.Current.Resources[key] = b;
        }

        public static void DarkTitle(Window w)
        {
            int v = Dark ? 1 : 0;
            IntPtr h = new WindowInteropHelper(w).Handle;
            if (h != IntPtr.Zero) DwmSetWindowAttribute(h, 20, ref v, 4);
        }

        // --- male okna ---

        static Window Dialog(Window owner, string title, UIElement content)
        {
            Window w = new Window();
            w.Title = title; w.Owner = owner; w.Content = content;
            w.SizeToContent = SizeToContent.WidthAndHeight;
            w.ResizeMode = ResizeMode.NoResize; w.ShowInTaskbar = false;
            w.WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen;
            w.SetResourceReference(Control.BackgroundProperty, "Bar");
            w.FontFamily = new FontFamily("Segoe UI"); w.FontSize = 13; w.UseLayoutRounding = true;
            w.SourceInitialized += delegate { DarkTitle(w); };
            return w;
        }

        static TextBlock Label(string text, string brush)
        {
            TextBlock t = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
            t.SetResourceReference(TextBlock.ForegroundProperty, brush);
            return t;
        }

        public static string AskPassword(Window owner, string file, bool wrong)
        {
            StackPanel p = new StackPanel { Margin = new Thickness(22, 18, 22, 18), Width = 340 };
            p.Children.Add(Label((wrong ? L.T("Hasło jest nieprawidłowe. Spróbuj ponownie.\n") : L.T("Ten plik jest chroniony hasłem.\n")) + file, "Fg"));
            PasswordBox box = new PasswordBox { Margin = new Thickness(0, 14, 0, 18) };
            p.Children.Add(box);
            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Button ok = new Button { Content = L.T("Otwórz"), IsDefault = true, MinWidth = 90, Style = (Style)Application.Current.FindResource("Primary") };
            row.Children.Add(ok);
            row.Children.Add(new Button { Content = L.T("Anuluj"), IsCancel = true, MinWidth = 90, Margin = new Thickness(8, 0, 0, 0) });
            p.Children.Add(row);
            Window w = Dialog(owner, L.T("Podaj hasło"), p);
            ok.Click += delegate { w.DialogResult = true; };
            w.Loaded += delegate { box.Focus(); };
            return w.ShowDialog() == true ? box.Password : null;
        }

        public static void ShowInfo(Window owner, string title, List<KeyValuePair<string, string>> rows)
        {
            Grid g = new Grid { Margin = new Thickness(22, 18, 22, 18) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { MaxWidth = 420 });
            int i = 0;
            foreach (KeyValuePair<string, string> r in rows)
            {
                g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                TextBlock a = Label(r.Key, "Dim"), b = Label(r.Value, "Fg");
                a.Margin = new Thickness(0, 4, 24, 4); b.Margin = new Thickness(0, 4, 0, 4);
                Grid.SetRow(a, i); Grid.SetRow(b, i); Grid.SetColumn(b, 1);
                g.Children.Add(a); g.Children.Add(b);
                i++;
            }
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Button ok = new Button { Content = L.T("Zamknij"), IsDefault = true, IsCancel = true, MinWidth = 90, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
            Grid.SetRow(ok, i); Grid.SetColumnSpan(ok, 2);
            g.Children.Add(ok);
            Dialog(owner, title, g).ShowDialog();
        }
    }

    class RecentFile
    {
        public string FilePath;
        public int Page;
        public double Zoom = 1;
        public FitMode Fit = FitMode.Width;
        public string Name { get { return Path.GetFileName(FilePath); } }
        public string Folder { get { return Path.GetDirectoryName(FilePath); } }
    }

    /// Ustawienia w %APPDATA%\CzytnikPDF\ustawienia.txt (klucz=wartosc).
    static class Settings
    {
        public static string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CzytnikPDF");
        public static List<RecentFile> Recent = new List<RecentFile>();
        public static string Theme = "system", Voice = "", LastFolder = "";
        /// "pl", "en" albo "" (jeszcze nie wybrany, patrz L.Default).
        public static string Language = "";
        public static int Rate;
        public static bool Night, Side = true, Maximized;
        public static double Width = 1180, Height = 860;

        static string FileName { get { return Path.Combine(Folder, "ustawienia.txt"); } }

        public static void Load()
        {
            string[] lines;
            try { lines = File.ReadAllLines(FileName, Encoding.UTF8); }
            catch (Exception) { return; }
            foreach (string l in lines)
            {
                int eq = l.IndexOf('=');
                if (eq < 0) continue;
                string k = l.Substring(0, eq), v = l.Substring(eq + 1);
                double d; double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d);
                switch (k)
                {
                    case "motyw": Theme = v; break;
                    case "jezyk": Language = v; break;
                    case "glos": Voice = v; break;
                    case "folder": LastFolder = v; break;
                    case "tempo": Rate = Math.Max(-10, Math.Min(10, (int)d)); break;
                    case "noc": Night = v == "1"; break;
                    case "panel": Side = v == "1"; break;
                    case "zmaksymalizowane": Maximized = v == "1"; break;
                    case "szerokosc": if (d >= 400) Width = d; break;
                    case "wysokosc": if (d >= 300) Height = d; break;
                    case "plik":
                        string[] f = v.Split('|');
                        if (f.Length != 4) break;
                        RecentFile r = new RecentFile { FilePath = f[3] };
                        int.TryParse(f[0], out r.Page);
                        double.TryParse(f[1], NumberStyles.Float, CultureInfo.InvariantCulture, out r.Zoom);
                        Enum.TryParse(f[2], out r.Fit);
                        Recent.Add(r);
                        break;
                }
            }
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                CultureInfo c = CultureInfo.InvariantCulture;
                List<string> l = new List<string>();
                l.Add("motyw=" + Theme);
                l.Add("jezyk=" + Language);
                l.Add("glos=" + Voice);
                l.Add("folder=" + LastFolder);
                l.Add("tempo=" + Rate);
                l.Add("noc=" + (Night ? 1 : 0));
                l.Add("panel=" + (Side ? 1 : 0));
                l.Add("zmaksymalizowane=" + (Maximized ? 1 : 0));
                l.Add("szerokosc=" + Width.ToString(c));
                l.Add("wysokosc=" + Height.ToString(c));
                foreach (RecentFile r in Recent) l.Add("plik=" + r.Page + "|" + r.Zoom.ToString(c) + "|" + r.Fit + "|" + r.FilePath);
                File.WriteAllLines(FileName, l, Encoding.UTF8);
            }
            catch (Exception) { }
        }

        public static RecentFile Find(string path)
        {
            return Recent.Find(delegate(RecentFile r) { return string.Equals(r.FilePath, path, StringComparison.OrdinalIgnoreCase); });
        }

        public static void Remember(RecentFile r)
        {
            Recent.RemoveAll(delegate(RecentFile x) { return string.Equals(x.FilePath, r.FilePath, StringComparison.OrdinalIgnoreCase); });
            Recent.Insert(0, r);
            if (Recent.Count > 30) Recent.RemoveRange(30, Recent.Count - 30);
        }
    }
}
