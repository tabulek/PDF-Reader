# PDF Reader

Czytnik i edytor PDF dla Windows. Program do czytania, poprawiania i drukowania plików PDF w Windows 10 i 11 (64-bit), po polsku. Nie wymaga konta, internetu ani hasła administratora.

![Okno programu z włączoną edycją](robocze/grafika/podglad.png)

**[Pobierz instalator](https://github.com/tabulek/PDF-Reader/releases/latest)** (ok. 5 MB). Instalator nie ma podpisu cyfrowego, więc Windows może ostrzec przy uruchomieniu - co wtedy zrobić, opisuje [instrukcja](produkcja/opisy/instrukcja.md).

- karty, wyszukiwanie, spis treści, tryb nocny, czytanie na głos, drukowanie w skali 1:1
- dopisywanie i poprawianie tekstu, zakreślanie, rysowanie, wstawianie obrazów i podpisu
- przestawianie, obracanie, usuwanie i łączenie stron
- wypełnianie formularzy
- integracja z Windows: „Otwórz za pomocą”, menu prawego przycisku myszy, program domyślny

## Co jest w repozytorium

- `produkcja/` - gotowy instalator i instrukcja. Zacznij od `produkcja/README.md`.
- `robocze/` - kod programu, skrypt instalatora i testy.

Zmiana programu: popraw pliki w `robocze/aplikacja/`, a potem uruchom

    powershell -ExecutionPolicy Bypass -File robocze\testy\testy.ps1
    powershell -ExecutionPolicy Bypass -File robocze\build.ps1

Nowy instalator trafi sam do `produkcja/aplikacja/`. Potrzebne: .NET Framework 4.8 (jest w Windows) i Inno Setup 6, a do testów Python z pakietem `pymupdf`.
Numer wersji jest w `robocze/aplikacja/App.cs` i `robocze/instalator/instalator.iss`.

## Użyte biblioteki

Strony rysuje i zapisuje [PDFium](https://pdfium.googlesource.com/pdfium/) (licencje BSD 3-Clause i Apache 2.0) w wersji binarnej z [pdfium-binaries](https://github.com/bblanchon/pdfium-binaries). Szczegóły: `robocze/biblioteki/LICENCJE.txt`.
