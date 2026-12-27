// Test zmiany jezyka: angielski przy starcie, przelaczenie w dzialajacym oknie i z powrotem.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace CzytnikPDF
{
    static partial class Testy
    {
        /// Teksty z polskimi literami widoczne w oknie; "skip" to czesc z trescia dokumentu.
        static void Polish(DependencyObject d, HashSet<object> skip, List<string> found)
        {
            if (skip.Contains(d)) return;
            List<string> l = new List<string>();
            FrameworkElement fe = d as FrameworkElement;
            if (fe != null) { l.Add(fe.ToolTip as string); l.Add(fe.Tag as string); l.Add(AutomationProperties.GetName(fe)); }
            TextBlock t = d as TextBlock; if (t != null) l.Add(t.Text);
            ContentControl c = d as ContentControl; if (c != null) l.Add(c.Content as string);
            foreach (string s in l) if (s != null && Regex.IsMatch(s, "[ąćęłńóśźżĄĆĘŁŃÓŚŹŻ]")) found.Add(s);
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) Polish(VisualTreeHelper.GetChild(d, i), skip, found);
        }

        static string Heads(ContextMenu m)
        {
            List<string> l = new List<string>();
            foreach (object o in m.Items) { MenuItem i = o as MenuItem; if (i != null) l.Add((i.IsChecked ? "*" : "") + i.Header); }
            return string.Join("|", l);
        }

        static void Jezyk()
        {
            Settings.Language = "en";
            Check("wybor uzytkownika", L.Default() == "en", null);
            Settings.Language = "";
            Check("jezyk domyslny", L.Default() == "pl" || L.Default() == "en", L.Default());
            Directory.CreateDirectory(Settings.Folder);
            File.WriteAllText(Path.Combine(Settings.Folder, "ustawienia.txt"), "jezyk=en\r\n");
            Application app = App.CreateApplication();
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            Exception crash = null;
            app.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e) { crash = e.Exception; e.Handled = true; Console.WriteLine(e.Exception); };
            Check("jezyk z ustawien", L.Code == "en", L.Code);
            Settings.Theme = "jasny"; App.ApplyTheme();
            MainWindow m = new MainWindow();
            Window w = m.W;
            w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = -4000; w.Top = 0; w.ShowInTaskbar = false; w.ShowActivated = false;
            w.Width = 1180; w.Height = 860; w.Show(); Wait(400);
            Button open = (Button)w.FindName("bOpen");
            Check("start po angielsku", (string)open.ToolTip == "Open file (Ctrl+O)" && AutomationProperties.GetName(open) == "Open" && w.Title == "PDF Reader", open.ToolTip);
            Shot(w, "40_start_en");

            ListBox tabs = Get<ListBox>(m, "tabList"), thumbs = Get<ListBox>(m, "thumbs");
            DocTab t = OpenTab(m, tabs, P("tekst.pdf"));
            Call(m, "ToggleEdit"); Call(m, "SetTool", Tool.Text); Wait(400);
            HashSet<object> skip = new HashSet<object> { thumbs, w.FindName("outline"), t.Canvas };
            List<string> pl = new List<string>();
            Polish(w, skip, pl);
            Check("okno bez polskich tekstow", pl.Count == 0, string.Join(" / ", pl));
            Check("licznik stron", Get<TextBlock>(m, "lPages").Text == "of 12", null);
            Shot(w, "41_edycja_en");
            string pages = Heads((ContextMenu)Call(m, "PagesMenu"));
            Check("menu stron", pages.StartsWith("Page 1|Rotate right|") && !Regex.IsMatch(pages, "[ąćęłńóśźż]"), pages);
            Call(m, "DeletePages", t, new List<int> { 0 }); Idle(t);
            Check("komunikat", Get<TextBlock>(m, "toastText").Text == "Page deleted. Ctrl+Z restores it.", Get<TextBlock>(m, "toastText").Text);
            Call(m, "Step", true); Idle(t);
            Check("cofniecie", Get<TextBlock>(m, "toastText").Text == "Undone: page deletion.", Get<TextBlock>(m, "toastText").Text);
            Exception ex = null;
            try { t.Doc.DeletePages(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 }); } catch (EditException e) { ex = e; }
            Check("blad silnika", ex != null && ex.Message == "The document must have at least one page.", ex == null ? "brak" : ex.Message);

            Window print = (Window)App.LoadXaml("Print.xaml");
            print.WindowStartupLocation = WindowStartupLocation.Manual; print.Left = -4000; print.ShowInTaskbar = false; print.ShowActivated = false;
            print.Show(); Wait(200);
            pl.Clear(); Polish(print, new HashSet<object>(), pl);
            Check("okno drukowania", print.Title == "Print" && pl.Count == 0, string.Join(" / ", pl));
            Shot(print, "42_drukowanie_en"); print.Close();

            w.Width = 900; Wait(300); Shot(w, "43_waskie_en"); w.Width = 1180;

            // przelaczenie w trakcie czytania i edycji
            Call(m, "ToggleRead"); Wait(300);
            ComboBox voice = Get<ComboBox>(m, "rVoice");
            bool reading = voice.Items.Count > 0;
            if (reading) Check("lista glosow po angielsku", (string)voice.Items[0] == "Automatic (by language)" && voice.SelectedIndex == 0, voice.Items[0]);
            Call(m, "SetLanguage", "pl"); Wait(300);
            Check("przelaczenie na polski", (string)open.ToolTip == "Otwórz plik (Ctrl+O)" && Get<TextBlock>(m, "lPages").Text == "z 12" && tabs.SelectedItem == t, open.ToolTip);
            if (reading) Check("lista glosow po polsku", (string)voice.Items[0] == "Automatyczny (wg języka)" && voice.SelectedIndex == 0, voice.Items[0]);
            Check("wybor zapisany", File.ReadAllText(Path.Combine(Settings.Folder, "ustawienia.txt")).Contains("jezyk=pl"), null);
            Shot(w, "44_po_polsku");
            Call(m, "SetLanguage", "en"); Wait(200);
            Check("z powrotem na angielski", (string)open.ToolTip == "Open file (Ctrl+O)", open.ToolTip);
            if (Get<SpeechReader>(m, "reader").Active) Call(m, "ToggleRead");
            Call(m, "MainMenu"); Wait(400);
            Check("zadnego brakujacego tlumaczenia", L.Missing.Count == 0, string.Join(" / ", L.Missing));
            Check("brak nieobsluzonych wyjatkow", crash == null, crash);
            m.AskSave = delegate { return MessageBoxResult.No; };
            w.Close(); Wait(300);
        }
    }
}
