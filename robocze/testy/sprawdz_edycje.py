# Sprawdza pliki zapisane przez testy edycji niezaleznym programem (MuPDF). Uzycie: python sprawdz_edycje.py <folder>
import sys, os, pymupdf as fitz
F = sys.argv[1]; zle = 0
fitz.TOOLS.mupdf_display_errors(False)
def ok(nazwa, warunek, info=""):
    global zle
    if not warunek: zle += 1
    print(("OK    " if warunek else "BLAD  ") + "MuPDF: " + nazwa + (("  [%s]" % info) if info != "" else ""))
def otworz(n):
    fitz.TOOLS.reset_mupdf_warnings()
    d = fitz.open(os.path.join(F, n + ".pdf"))
    return d
def wszystko(d):  # cala zawartosc pliku, takze obiekty, do ktorych nic nie prowadzi
    b = b""
    for x in range(1, d.xref_length()):
        try:
            b += d.xref_object(x).encode("utf8", "ignore")
            if d.xref_is_stream(x): b += d.xref_stream(x) or b""
        except RuntimeError: pass  # wolny numer obiektu
    return b

d = otworz("1_tekst")
ok("polskie znaki w dopisku", all("Łódź" in p.get_text() and "Poprawione" in p.get_text() for p in d))
ok("czcionki okrojone do uzytych znakow", os.path.getsize(os.path.join(F, "1_tekst.pdf")) < 300000, os.path.getsize(os.path.join(F, "1_tekst.pdf")))
ok("plik nienaprawiany przy otwieraniu", not d.is_repaired, fitz.TOOLS.mupdf_warnings())
d = otworz("2_trudny"); t = d[0].get_text()
ok("poprawiony wiersz", "1050" in t and "Zmieniona żółta linia" in t and "1500" not in t)
b = wszystko(d); ok("usuniety tekst zniknal z pliku", b"TAJNE" not in b and b"TAJNE".hex().upper().encode() not in b)
d = otworz("3_rysunki"); typy = sorted(a.type[1] for a in d[0].annots())
ok("zaznaczenia", typy == ["Highlight", "StrikeOut", "Underline"], typy)
ok("obrazy", len(d[0].get_images()) >= 1 and any(i[8] == "DCTDecode" for i in d[1].get_images()))
d = otworz("4_strony"); ok("strony", len(d) == 14 and "unikat12" in d[0].get_text() and d[0].rotation == 90, len(d))
ok("usunietych stron nie ma w pliku", not any("unikat02" in p.get_text() or "unikat04" in p.get_text() for p in d))
d = otworz("5_wyciag"); ok("wyciag stron", len(d) == 2 and "unikat12" in d[0].get_text() and "PIERWSZA" in d[1].get_text())
d = otworz("6_formularz"); w = {x.field_name: x.field_value for x in d[0].widgets()}
ok("pola formularza", w["imie"] == "Łucja Żółć" and w["miasto"] == "Łódź" and w["zgoda"] not in ("Off", False, None), w)
d = otworz("7_haslo"); ok("szyfrowanie zachowane", d.needs_pass and d.authenticate("żółw1") > 0 and "Dopisek w szyfrowanym" in d[0].get_text() and "unikat01" in d[0].get_text())
print("MuPDF: " + ("WSZYSTKO OK" if not zle else "BLEDOW: %d" % zle)); sys.exit(zle)
