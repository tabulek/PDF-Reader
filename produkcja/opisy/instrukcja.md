# PDF Reader - instrukcja

## Instalacja

1. Uruchom `PDF_Reader_Setup_1.2.0.exe`. Hasło administratora nie jest potrzebne. Starszą wersję instalator zastąpi sam, nie trzeba jej odinstalowywać.
2. Wybierz język. Program zacznie działać w tym języku, a zmienić go możesz w każdej chwili.
3. Instalator nie ma płatnego podpisu cyfrowego, więc Windows może pokazać niebieskie okno „System Windows ochronił ten komputer”. Wybierz **Więcej informacji**, potem **Uruchom mimo to**.
4. Na końcu zostaw zaznaczone „Ustaw jako domyślny program”. Otworzą się Ustawienia Windows: wybierz tam PDF Reader dla plików `.pdf`. Windows nie pozwala programom zrobić tego samodzielnie.

Wymagania: Windows 10 (1809 lub nowszy) albo Windows 11, 64-bitowy.

## Język

Menu „⋯” w prawym górnym rogu > **Język: polski** albo **Language: English**. Zmiana działa od razu. Polecenia w menu prawego przycisku myszy w Windows mają język wybrany przy instalacji.

## Integracja z Windows

- dwuklik w plik PDF (po ustawieniu jako domyślny) i „Otwórz za pomocą”
- prawy przycisk myszy na pliku: „Otwórz w PDF Reader” i „Czytaj na głos”. W Windows 11 są pod „Pokaż więcej opcji”.
- przeciąganie plików na okno; kolejne pliki otwierają się w kartach tego samego okna

## Edycja

Włącz ją ołówkiem na pasku albo Ctrl+E. Pojawi się pasek narzędzi:

| Narzędzie | Jak działa |
|---|---|
| Wskaż | Kliknij tekst, obraz lub rysunek, żeby go zaznaczyć. Przeciągnij, żeby przenieść, złap za róg, żeby zmienić rozmiar, Delete usuwa. Strzałki przesuwają o 1 punkt, z Shift o 10. |
| Tekst | Kliknij puste miejsce i pisz (Enter = nowy wiersz) albo kliknij istniejący tekst, żeby go poprawić. Kończy kliknięcie obok lub Ctrl+Enter, Esc rezygnuje. |
| Zakreśl, Podkreśl, Przekreśl | Przeciągnij po tekście. Na skanie zakreśla się prostokątem. |
| Rysuj odręcznie, Ramka, Linia, Strzałka | Przeciągnij po stronie. Shift daje kwadrat albo kąt co 45°. |
| Zakryj | Biały prostokąt. **Treść pod nim zostaje w pliku** i da się ją odczytać. Żeby naprawdę usunąć tekst, wskaż go i naciśnij Delete. |
| Obraz | Wstawia plik PNG, JPG itp., np. podpis z przezroczystym tłem. Ctrl+V wkleja obraz lub tekst ze schowka. |

**Strony:** zaznacz miniatury (Ctrl lub Shift, żeby wybrać kilka) i przeciągnij je w nowe miejsce. Obracanie, usuwanie, pusta strona, wstawianie stron z innego PDF i zapis wybranych stron do nowego pliku są pod przyciskiem „Strony…” i pod prawym przyciskiem myszy.

**Formularze:** kliknij pole i wpisz tekst, bez włączania edycji. Tab przechodzi do następnego pola tekstowego.

**Zapis:** zmiany trafiają do pliku dopiero po Ctrl+S. „Zapisz jako” (Ctrl+Shift+S) tworzy nowy plik, a oryginał zostawia bez zmian. Kropka przed nazwą na karcie oznacza niezapisane zmiany.

## Skróty

| Klawisze | Działanie |
|---|---|
| Ctrl+O | otwórz |
| Ctrl+S, Ctrl+Shift+S | zapisz, zapisz jako |
| Ctrl+E | włącz lub wyłącz edycję |
| Ctrl+Z, Ctrl+Y | cofnij, ponów |
| Delete | usuń zaznaczony element albo strony zaznaczone na miniaturach |
| Ctrl+P | drukuj |
| Ctrl+F, F3, Shift+F3 | szukaj, następne, poprzednie |
| Ctrl+G | przejdź do strony |
| Ctrl + kółko myszy | powiększenie |
| Ctrl+1, Ctrl+2, Ctrl+0 | szerokość okna, cała strona, 100% |
| Ctrl+R | obróć tylko widok (nie zmienia pliku) |
| Ctrl+C, Ctrl+A | kopiuj, zaznacz wszystko |
| Ctrl+D | tryb nocny |
| F5 | czytaj na głos, pauza |
| F4, F11 | panel boczny, pełny ekran |
| Ctrl+Tab, Ctrl+W | następna karta, zamknij kartę |
| środkowy przycisk myszy | przesuwanie strony |

## Drukowanie rysunków 1:1

W oknie drukowania wybierz **Rzeczywisty rozmiar 1:1**. We „Właściwościach” drukarki wyłącz jej własne skalowanie, jeśli je ma, i zmierz pierwszy wydruk.

## Czego program nie robi

- Nie odczytuje tekstu ze skanów (brak OCR): takich stron nie da się przeszukać ani odsłuchać.
- Tekst poprawia się po jednym fragmencie, zwykle wierszu. Reszta akapitu nie przesuwa się i nie zawija na nowo.
- Jeśli czcionka z pliku nie ma potrzebnej litery, poprawiony fragment dostaje podobną czcionkę z Windows.
- Niektórych stron o nietypowej budowie nie da się bezpiecznie zmienić. Program wtedy odmawia i zostawia stronę bez zmian.
- Plików większych niż 300 MB ani zablokowanych przez autora nie edytuje.
- Zmiana dokumentu podpisanego cyfrowo unieważnia podpis (program o tym uprzedza). Własnych podpisów cyfrowych nie składa.

## Odinstalowanie

Ustawienia > Aplikacje > Zainstalowane aplikacje > PDF Reader > Odinstaluj.
