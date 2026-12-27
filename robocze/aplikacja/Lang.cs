// Jezyk programu. Zrodlem jest tekst polski: L.T("tekst") zwraca go albo jego tlumaczenie.
// W plikach XAML tlumacza sie same teksty zapisane po polsku (App.LoadXaml podmienia je na zasoby), dlatego jezyk zmienia sie od razu.
// Nowy tekst w programie = nowa para w tabeli ponizej; brak wykryje testy\sprawdz_tlumaczenia.py.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using Microsoft.Win32;

namespace CzytnikPDF
{
    static class L
    {
        /// "pl" albo "en".
        public static string Code = "pl";
        public static CultureInfo Culture { get { return CultureInfo.GetCultureInfo(Code == "pl" ? "pl-PL" : "en-GB"); } }

        static readonly Dictionary<string, int> index = new Dictionary<string, int>();
        /// Teksty, dla ktorych zabraklo tlumaczenia; sprawdzaja to testy.
        internal static readonly HashSet<string> Missing = new HashSet<string>();

        static L() { for (int i = 0; i < Pairs.GetLength(0); i++) index.Add(Pairs[i, 0], i); }

        public static string T(string pl)
        {
            if (Code == "pl") return pl;
            int i;
            if (index.TryGetValue(pl, out i)) return Pairs[i, 1];
            Missing.Add(pl);
            return pl;
        }

        public static string F(string pl, params object[] a) { return string.Format(T(pl), a); }

        /// Wybor uzytkownika, a gdy go nie ma: jezyk instalatora, potem jezyk Windows.
        public static string Default()
        {
            if (Settings.Language == "pl" || Settings.Language == "en") return Settings.Language;
            string s = Registry.GetValue(@"HKEY_CURRENT_USER\Software\CzytnikPDF", "Jezyk", null) as string;
            if (s == "pl" || s == "en") return s;
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pl" ? "pl" : "en";
        }

        public static void Apply(string code)
        {
            Code = code;
            for (int i = 0; i < Pairs.GetLength(0); i++) Application.Current.Resources["L" + i] = T(Pairs[i, 0]);
        }

        static readonly Regex Attr = new Regex("(?<![\\w.])(Title|Text|Content|ToolTip|Tag|AutomationProperties\\.Name)=\"([^\"{&]+)\"");

        public static string Xaml(string s)
        {
            return Attr.Replace(s, delegate(Match m)
            {
                int i;
                return index.TryGetValue(m.Groups[2].Value, out i) ? m.Groups[1].Value + "=\"{DynamicResource L" + i + "}\"" : m.Value;
            });
        }

        static readonly string[,] Pairs =
        {
            // pasek glowny i ekran startowy
            { "Panel boczny: strony i spis treści (F4)", "Side panel: pages and contents (F4)" },
            { "Panel boczny", "Side panel" },
            { "Otwórz plik (Ctrl+O)", "Open file (Ctrl+O)" },
            { "Otwórz", "Open" },
            { "Drukuj (Ctrl+P)", "Print (Ctrl+P)" },
            { "Drukuj", "Print" },
            { "Edytuj dokument (Ctrl+E)", "Edit document (Ctrl+E)" },
            { "Edytuj", "Edit" },
            { "Poprzednia strona", "Previous page" },
            { "Następna strona", "Next page" },
            { "Numer strony (Ctrl+G)", "Page number (Ctrl+G)" },
            { "Numer strony", "Page number" },
            { "Pomniejsz (Ctrl+−)", "Zoom out (Ctrl+−)" },
            { "Pomniejsz", "Zoom out" },
            { "Wybierz powiększenie", "Choose zoom" },
            { "Powiększenie", "Zoom" },
            { "Powiększ (Ctrl++)", "Zoom in (Ctrl++)" },
            { "Powiększ", "Zoom in" },
            { "Dopasuj szerokość (Ctrl+1)", "Fit width (Ctrl+1)" },
            { "Dopasuj szerokość", "Fit width" },
            { "Cała strona (Ctrl+2)", "Whole page (Ctrl+2)" },
            { "Cała strona", "Whole page" },
            { "Obróć w prawo (Ctrl+R)", "Rotate right (Ctrl+R)" },
            { "Obróć", "Rotate" },
            { "Więcej", "More" },
            { "Tryb nocny (Ctrl+D)", "Night mode (Ctrl+D)" },
            { "Tryb nocny", "Night mode" },
            { "Czytaj na głos (F5)", "Read aloud (F5)" },
            { "Czytaj na głos", "Read aloud" },
            { "Następne (F3)", "Next (F3)" },
            { "Następne trafienie", "Next match" },
            { "Poprzednie (Shift+F3)", "Previous (Shift+F3)" },
            { "Poprzednie trafienie", "Previous match" },
            { "Szukaj w dokumencie", "Search document" },
            { "Szukaj", "Search" },
            { "Zamknij (Ctrl+W)", "Close (Ctrl+W)" },
            { "Zamknij kartę", "Close tab" },
            { "Strony", "Pages" },
            { "Spis treści", "Contents" },
            { "Ten dokument nie ma spisu treści.", "This document has no table of contents." },
            { "Otwórz dokument PDF", "Open a PDF document" },
            { "Wybierz plik albo przeciągnij go na to okno.", "Choose a file or drag it onto this window." },
            { "Wybierz plik", "Choose file" },
            { "Ustaw jako domyślny czytnik", "Set as default PDF app" },
            { "Ostatnio otwierane", "Recent files" },
            { "z {0}", "of {0}" },
            { "szukam…", "searching…" },
            { "brak", "none" },

            // pasek edycji
            { "Wskaż: kliknij element, żeby go przenieść, zmienić lub usunąć", "Select: click an item to move, change or delete it" },
            { "Wskaż", "Select" },
            { "Tekst: kliknij puste miejsce, żeby pisać, albo istniejący tekst, żeby go poprawić", "Text: click an empty spot to type, or existing text to correct it" },
            { "Tekst", "Text" },
            { "Zakreśl: zaznacz tekst", "Highlight: select text" },
            { "Zakreśl", "Highlight" },
            { "Podkreśl: zaznacz tekst", "Underline: select text" },
            { "Podkreśl", "Underline" },
            { "Przekreśl: zaznacz tekst", "Strikethrough: select text" },
            { "Przekreśl", "Strikethrough" },
            { "Rysuj odręcznie: także podpis", "Draw freehand: also for signatures" },
            { "Rysuj odręcznie", "Draw freehand" },
            { "Ramka: Shift rysuje kwadrat", "Rectangle: Shift draws a square" },
            { "Ramka", "Rectangle" },
            { "Linia: Shift trzyma kąt 45°", "Line: Shift snaps to 45°" },
            { "Linia", "Line" },
            { "Strzałka: Shift trzyma kąt 45°", "Arrow: Shift snaps to 45°" },
            { "Strzałka", "Arrow" },
            { "Zakryj białym prostokątem (treść pod nim zostaje w pliku)", "Cover with a white rectangle (the content under it stays in the file)" },
            { "Zakryj", "Cover" },
            { "Wstaw obraz (Ctrl+V wkleja ze schowka)", "Insert image (Ctrl+V pastes from the clipboard)" },
            { "Wstaw obraz", "Insert image" },
            { "Kolor", "Color" },
            { "Grubość linii", "Line width" },
            { "Czcionka", "Font" },
            { "Rozmiar tekstu", "Text size" },
            { "Pogrubienie", "Bold" },
            { "Usuń zaznaczony element (Delete)", "Delete the selected item (Delete)" },
            { "Usuń element", "Delete item" },
            { "Zapisz zmiany w pliku (Ctrl+S)", "Save changes to the file (Ctrl+S)" },
            { "Zapisz", "Save" },
            { "Ponów (Ctrl+Y)", "Redo (Ctrl+Y)" },
            { "Ponów", "Redo" },
            { "Cofnij (Ctrl+Z)", "Undo (Ctrl+Z)" },
            { "Cofnij", "Undo" },
            { "Usuń, obróć, przenieś lub dodaj strony", "Delete, rotate, move or add pages" },
            { "Strony…", "Pages…" },
            { "Czarny", "Black" }, { "Biały", "White" }, { "Czerwony", "Red" }, { "Pomarańczowy", "Orange" }, { "Żółty", "Yellow" },
            { "Zielony", "Green" }, { "Niebieski", "Blue" }, { "Atramentowy", "Ink blue" }, { "Fioletowy", "Purple" }, { "Szary", "Gray" },

            // czytanie na glos
            { "Wolniej", "Slower" },
            { "Szybciej", "Faster" },
            { "Tempo", "Speed" },
            { "Głos", "Voice" },
            { "Wstrzymaj lub wznów (F5)", "Pause or resume (F5)" },
            { "Wstrzymaj lub wznów", "Pause or resume" },
            { "Zakończ czytanie (Esc)", "Stop reading (Esc)" },
            { "Zakończ czytanie", "Stop reading" },
            { "Automatyczny (wg języka)", "Automatic (by language)" },
            { "Wstrzymano na stronie ", "Paused on page " },
            { "Czytam stronę ", "Reading page " },
            { "Koniec czytania.", "Finished reading." },
            { "Tu nie ma tekstu do przeczytania. Strony są prawdopodobnie skanem.", "There is no text to read here. The pages are probably a scan." },
            { "W Windows nie ma zainstalowanego głosu. Dodasz go w: Ustawienia > Czas i język > Mowa.", "Windows has no voice installed. Add one in Settings > Time & language > Speech." },
            { "Nie można czytać na głos: ", "Cannot read aloud: " },

            // drukowanie
            { "Drukarka", "Printer" },
            { "Właściwości", "Properties" },
            { "Wszystkie", "All" },
            { "Bieżąca", "Current" },
            { "Zakres", "Range" },
            { "Zakres stron", "Page range" },
            { "np. 1-3, 5, 8", "e.g. 1-3, 5, 8" },
            { "Rozmiar", "Size" },
            { "Dopasuj do kartki", "Fit to paper" },
            { "Rzeczywisty rozmiar 1:1 (rysunki, szablony)", "Actual size 1:1 (drawings, templates)" },
            { "Liczba kopii", "Copies" },
            { "Dwustronnie", "Two-sided" },
            { "Druk dwustronny", "Two-sided printing" },
            { "Jakość", "Quality" },
            { "Anuluj", "Cancel" },
            { "Nie", "No" },
            { "Długa krawędź", "Long edge" },
            { "Krótka krawędź", "Short edge" },
            { "Kolorowo", "Color printing" },
            { "Odcienie szarości", "Grayscale" },
            { "Normalna (300 dpi)", "Normal (300 dpi)" },
            { "Wysoka (600 dpi)", "High (600 dpi)" },
            { "Nie znaleziono żadnej drukarki.", "No printer found." },
            { "Podaj strony od 1 do {0}, na przykład 1-3, 5.", "Enter pages from 1 to {0}, for example 1-3, 5." },
            { "Liczba kopii musi być od 1 do 999.", "The number of copies must be from 1 to 999." },
            { "Autor tego dokumentu zablokował drukowanie.", "The author of this document has disabled printing." },
            { "Przygotowywanie wydruku: strona {0} z {1}", "Preparing to print: page {0} of {1}" },
            { "Wysłano do drukarki.", "Sent to the printer." },
            { "Nie udało się wydrukować.\n", "Printing failed.\n" },
            { "Trwa przygotowywanie wydruku. Zamknięcie programu go przerwie. Zamknąć?", "A print job is being prepared. Closing the app will cancel it. Close anyway?" },
            { "Poczekaj, aż skończy się przygotowywanie wydruku.", "Wait until the print job is ready." },
            { "Nie udało się przygotować strony {0} do druku.", "Could not prepare page {0} for printing." },

            // otwieranie
            { "Coś poszło nie tak:\n", "Something went wrong:\n" },
            { "Hasło jest nieprawidłowe. Spróbuj ponownie.\n", "The password is incorrect. Try again.\n" },
            { "Ten plik jest chroniony hasłem.\n", "This file is password-protected.\n" },
            { "Podaj hasło", "Enter password" },
            { "Zamknij", "Close" },
            { "Dokumenty PDF (*.pdf)|*.pdf|Wszystkie pliki (*.*)|*.*", "PDF documents (*.pdf)|*.pdf|All files (*.*)|*.*" },
            { "Dokumenty PDF (*.pdf)|*.pdf", "PDF documents (*.pdf)|*.pdf" },
            { "Dokument PDF (*.pdf)|*.pdf", "PDF document (*.pdf)|*.pdf" },
            { "Nie ma takiego pliku. Mógł zostać przeniesiony lub usunięty.", "The file does not exist. It may have been moved or deleted." },
            { "Nie ma takiego folderu. Plik mógł zostać przeniesiony.", "The folder does not exist. The file may have been moved." },
            { "Brak dostępu do tego pliku.", "Access to this file is denied." },
            { "Nieprawidłowa nazwa pliku.", "Invalid file name." },
            { "Nie można otworzyć pliku:\n", "Cannot open the file:\n" },
            { "Plik jest pusty.", "The file is empty." },
            { "Plik jest za duży (ponad 4 GB).", "The file is too large (over 4 GB)." },
            { "Plik ma zabezpieczenie, którego ten program nie obsługuje.", "The file uses a type of protection this app does not support." },
            { "To nie jest poprawny plik PDF albo plik jest uszkodzony.", "This is not a valid PDF file, or the file is damaged." },
            { "Dokument nie zawiera żadnych stron.", "The document contains no pages." },
            { "Ten plik zmienił inny program. Twoje niezapisane zmiany zostają w tym oknie.", "Another program changed this file. Your unsaved changes stay in this window." },
            { "Plik zmienił się na dysku. Wczytano nową wersję.", "The file changed on disk. The new version has been loaded." },
            { "Podaj numer strony od 1 do {0}.", "Enter a page number from 1 to {0}." },
            { "Pełny ekran. Naciśnij Esc, aby wrócić.", "Full screen. Press Esc to exit." },
            { "Przejdź do strony ", "Go to page " },
            { "Ten odnośnik nie prowadzi do strony internetowej, więc nie został otwarty.", "This link does not lead to a website, so it was not opened." },
            { "Otworzyć ten odnośnik?\n\n", "Open this link?\n\n" },
            { "Nie udało się otworzyć: ", "Could not open: " },

            // menu i okna informacyjne
            { "Zapisz zmiany", "Save changes" },
            { "Zapisz jako…", "Save as…" },
            { "Zapisz tekst do pliku…", "Save text to a file…" },
            { "Pokaż w folderze", "Show in folder" },
            { "Właściwości dokumentu", "Document properties" },
            { "Obróć w lewo", "Rotate left" },
            { "Obróć w prawo", "Rotate right" },
            { "Pełny ekran", "Full screen" },
            { "Wygląd: jak w Windows", "Appearance: same as Windows" },
            { "Wygląd: jasny", "Appearance: light" },
            { "Wygląd: ciemny", "Appearance: dark" },
            { "Wyczyść listę ostatnich plików", "Clear recent files" },
            { "O programie", "About" },
            { "Kopiuj", "Copy" },
            { "Zaznacz wszystko", "Select all" },
            { "Czytaj zaznaczenie na głos", "Read the selection aloud" },
            { "Czytaj na głos od tej strony", "Read aloud from this page" },
            { "Drukuj…", "Print…" },
            { "Program", "Application" },
            { "Wersja", "Version" },
            { "Silnik PDF", "PDF engine" },
            { "PDFium (licencje: BSD 3-Clause i Apache 2.0)", "PDFium (licenses: BSD 3-Clause and Apache 2.0)" },
            { "Tytuł", "Title" }, { "Autor", "Author" }, { "Temat", "Subject" }, { "Słowa kluczowe", "Keywords" },
            { "Utworzył PDF", "PDF producer" }, { "Utworzono", "Created" }, { "Zmieniono", "Modified" },
            { "Plik", "File" },
            { "Rozmiar pliku", "File size" },
            { "Liczba stron", "Number of pages" },
            { "Wymiary tej strony", "Size of this page" },

            // kopiowanie i zapis
            { "Autor tego dokumentu zablokował kopiowanie tekstu.", "The author of this document has disabled copying text." },
            { "Zaznaczenie nie zawiera tekstu.", "The selection contains no text." },
            { "Schowek jest zajęty przez inny program. Spróbuj ponownie.", "The clipboard is in use by another program. Try again." },
            { "Skopiowano tekst z {0} stron.", "Copied text from {0} pages." },
            { "Plik tekstowy (*.txt)|*.txt", "Text file (*.txt)|*.txt" },
            { "Zapisywanie tekstu…", "Saving text…" },
            { "Zapisano: ", "Saved: " },
            { "Ten dokument nie zawiera tekstu. Strony są prawdopodobnie skanem.", "This document contains no text. The pages are probably a scan." },
            { "Nie udało się zapisać tekstu.\n", "Could not save the text.\n" },
            { " (kopia)", " (copy)" },
            { "Ten plik jest otwarty w innej karcie. Wybierz inną nazwę.", "This file is open in another tab. Choose a different name." },
            { "Nie udało się zapisać kopii.\n", "Could not save the copy.\n" },
            { "Nie ma nowych zmian do zapisania.", "There are no new changes to save." },
            { "Ten plik został w międzyczasie zmieniony przez inny program. Zapisanie zastąpi tamte zmiany Twoimi.\n\nZapisać mimo to?", "Another program has changed this file in the meantime. Saving will replace those changes with yours.\n\nSave anyway?" },
            { "Nie udało się zapisać pliku:\n{0}\n\n{1}\n\nTwoje zmiany są nadal w oknie. Możesz użyć „Zapisz jako” i wybrać inne miejsce.", "Could not save the file:\n{0}\n\n{1}\n\nYour changes are still in the window. You can use “Save as” and choose another location." },
            { "Zapisać zmiany w pliku „{0}”?", "Save changes to “{0}”?" },

            // edycja: podpowiedzi i komunikaty
            { "Kliknij puste miejsce, żeby pisać, albo istniejący tekst, żeby go poprawić.", "Click an empty spot to type, or existing text to correct it." },
            { "Kliknij element, żeby go przenieść lub usunąć. Dwuklik poprawia tekst.", "Click an item to move or delete it. Double-click corrects text." },
            { "Przeciągnij po tekście.", "Drag across the text." },
            { "Prostokąt tylko zakrywa treść. Żeby usunąć ją z pliku, wskaż ją i naciśnij Delete.", "The rectangle only covers the content. To remove it from the file, select it and press Delete." },
            { "Tego pliku nie można edytować, bo ma ponad 300 MB.", "This file cannot be edited because it is over 300 MB." },
            { "Autor tego dokumentu zablokował takie zmiany.", "The author of this document has disabled such changes." },
            { "Ten dokument jest podpisany cyfrowo. Zapisanie zmian unieważni podpis.\n\nCzy mimo to chcesz go zmienić?", "This document is digitally signed. Saving changes will invalidate the signature.\n\nDo you still want to change it?" },
            { "Czcionka {0} nie ma znaku „{1}”. Usuń go albo zmień czcionkę.", "The font {0} has no character “{1}”. Remove it or change the font." },
            { "Czcionka {0} nie ma znaku „{1}”.", "The font {0} has no character “{1}”." },
            { "Pole formularza ", "Form field " },
            { "Tekst na stronie", "Text on the page" },
            { "Popraw tekst", "Correct text" },
            { "Edytuj dokument", "Edit document" },
            { "Usuń {0}", "Delete {0}" },
            { "Obrazy|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|Wszystkie pliki (*.*)|*.*", "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|All files (*.*)|*.*" },
            { "Nie udało się odczytać tego obrazu.", "Could not read this image." },
            { "W schowku nie ma obrazu ani tekstu.", "The clipboard contains no image or text." },
            { "Cofnięto {0}.", "Undone: {0}." },
            { "Ponowiono {0}.", "Redone: {0}." },

            // nazwy elementow i zmian (w kodzie sa kluczami, tlumaczy sie je przy pokazywaniu)
            { "tekst", "text" }, { "obraz", "image" }, { "kształt", "shape" }, { "grupa", "group" }, { "adnotacja", "annotation" },
            { "zakreślenie", "highlight" }, { "podkreślenie", "underline" }, { "przekreślenie", "strikethrough" },
            { "rysunek", "drawing" }, { "ramkę", "rectangle" }, { "linię", "line" }, { "strzałkę", "arrow" }, { "zakrycie", "cover" },
            { "zmianę koloru", "color change" },
            { "zmianę wyglądu tekstu", "text style change" },
            { "przesunięcie", "move" },
            { "usunięcie", "deletion" },
            { "wstawienie obrazu", "inserted image" },
            { "obrót stron", "page rotation" },
            { "przeniesienie stron", "page move" },
            { "usunięcie stron", "page deletion" },
            { "dodanie strony", "added page" },
            { "wstawienie stron", "inserted pages" },
            { "wypełnienie pola", "form field change" },
            { "dopisanie tekstu", "added text" },
            { "poprawienie tekstu", "text correction" },

            // strony
            { "strona ", "page " },
            { "strony ", "pages " },
            { "Przenieś wyżej", "Move up" },
            { "Przenieś niżej", "Move down" },
            { "Usuń z dokumentu", "Delete from the document" },
            { "Dodaj pustą stronę niżej", "Add a blank page below" },
            { "Wstaw niżej strony z pliku PDF…", "Insert pages from a PDF file below…" },
            { "Zapisz tę stronę jako nowy plik…", "Save this page as a new file…" },
            { "Zapisz te strony jako nowy plik…", "Save these pages as a new file…" },
            { "Dokument musi mieć przynajmniej jedną stronę.", "The document must have at least one page." },
            { "Usunięto stronę. Ctrl+Z cofa.", "Page deleted. Ctrl+Z restores it." },
            { "Usunięto strony: {0}. Ctrl+Z cofa.", "Pages deleted: {0}. Ctrl+Z restores them." },
            { "Autor tamtego dokumentu zablokował kopiowanie stron.", "The author of that document has disabled copying pages." },
            { "Autor tego dokumentu zablokował kopiowanie stron.", "The author of this document has disabled copying pages." },
            { "Wstawiono strony: {0}.", "Pages inserted: {0}." },
            { "Ten plik jest otwarty. Wybierz inną nazwę.", "This file is open. Choose a different name." },
            { "Nie udało się zapisać stron.\n", "Could not save the pages.\n" },

            // bledy edycji
            { "Nie udało się przygotować pliku do zapisu.", "Could not prepare the file for saving." },
            { "Zapisany plik nie przeszedł kontroli. Oryginał pozostał bez zmian.", "The saved file failed verification. The original was left unchanged." },
            { "Nie udało się wczytać strony.", "Could not load the page." },
            { "Nie udało się zapisać zmian na stronie.", "Could not store the changes on the page." },
            { "Zmiana tego elementu naruszyłaby resztę strony, więc została wycofana.", "Changing this item would damage the rest of the page, so the change was undone." },
            { "Nie udało się wczytać czcionki.", "Could not load the font." },
            { "Nie udało się wstawić tekstu.", "Could not insert the text." },
            { "Tego tekstu nie da się zmienić.", "This text cannot be changed." },
            { "Nie udało się wstawić obrazu.", "Could not insert the image." },
            { "Nie udało się dodać zaznaczenia.", "Could not add the markup." },
            { "Ten element już nie istnieje. Wskaż go ponownie.", "This item no longer exists. Select it again." },
            { "Nie udało się usunąć elementu.", "Could not delete the item." },
            { "Nie udało się przenieść stron.", "Could not move the pages." },
            { "Nie udało się dodać strony.", "Could not add the page." },
            { "Nie udało się wstawić stron z tego pliku.", "Could not insert pages from this file." },
            { "Nie udało się skopiować stron.", "Could not copy the pages." },
            { "Nie ma już tego pola.", "This field no longer exists." },
            { "Nie udało się wypełnić tego pola.", "Could not fill in this field." },
            { "Nie udało się wybrać tej pozycji.", "Could not select this option." },
        };
    }
}
