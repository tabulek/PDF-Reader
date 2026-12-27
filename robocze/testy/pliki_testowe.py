# Tworzy pliki PDF do testow. Wymaga: pip install pymupdf. Uzycie: python pliki_testowe.py <folder>
import pymupdf as fitz, sys, os
out = sys.argv[1]; os.makedirs(out, exist_ok=True)
F = "C:/Windows/Fonts/segoeui.ttf"
P = lambda n: os.path.join(out, n)
LOREM = ("Zażółć gęślą jaźń. To jest zwykły akapit, w którym sprawdzamy zaznaczanie, wyszukiwanie oraz czytanie na głos. "
         "Frezarka pracuje z prędkością 12000 obrotów na minutę, a posuw wynosi 300 milimetrów. ")

d = fitz.open()
for i in range(12):
    p = d.new_page(width=595, height=842)
    p.insert_font("f", F)
    p.insert_text((60, 90), "Rozdział %d" % (i + 1), fontname="f", fontsize=24)
    p.insert_textbox(fitz.Rect(60, 120, 535, 600), (LOREM * 5), fontname="f", fontsize=11)
    p.insert_text((60, 700), "Strona unikat%02d" % (i + 1), fontname="f", fontsize=11)
p = d[0]
p.insert_text((60, 640), "Odnośnik do rozdziału 5", fontname="f", fontsize=11, color=(0, 0, .8))
p.insert_link({"kind": fitz.LINK_GOTO, "from": fitz.Rect(60, 628, 200, 645), "page": 4, "to": fitz.Point(0, 100)})
p.insert_text((60, 660), "https://example.com/strona", fontname="f", fontsize=11)
p.insert_text((60, 680), "Po dziale przenie-", fontname="f", fontsize=11)
p.insert_text((60, 694), "sienie wyrazu", fontname="f", fontsize=11)
d.set_toc([[1 if i % 3 == 0 else 2, "Rozdział %d" % (i + 1), i + 1] for i in range(12)])
d.set_metadata({"title": "Dokument próbny", "author": "Test", "creationDate": "D:20261227101500+01'00'"})
d.save(P("tekst.pdf"))
d.save(P("haslo.pdf"), encryption=fitz.PDF_ENCRYPT_AES_256, user_pw="żółw1", owner_pw="wlasciciel", permissions=fitz.PDF_PERM_PRINT)
d.save(P("zażółć gęślą – kopia (1).pdf"))

pix = d[1].get_pixmap(dpi=100)
s = fitz.open()
for _ in range(2): s.new_page(width=595, height=842).insert_image(fitz.Rect(0, 0, 595, 842), pixmap=pix)
s.save(P("skan.pdf"))

m = fitz.open()  # rozne rozmiary, obrot strony, CropBox
a = m.new_page(width=595, height=842); a.insert_text((50, 100), "PIERWSZA pionowa", fontsize=20)
b = m.new_page(width=595, height=842); b.insert_text((50, 100), "OBROCONA strona", fontsize=20); b.set_rotation(90)
c = m.new_page(width=842, height=595); c.insert_text((250, 300), "PRZYCIETA strona", fontsize=20); c.set_cropbox(fitz.Rect(200, 200, 600, 400))
m.save(P("mieszany.pdf"))

g = fitz.open(); q = g.new_page(width=3370, height=2384); sh = q.new_shape()  # A0 poziomo
for x in range(0, 3370, 20): sh.draw_line((x, 0), (x, 2384))
for y in range(0, 2384, 20): sh.draw_line((0, y), (3370, y))
sh.finish(width=.3, color=(.6, .6, .6)); sh.commit()
q.insert_text((1600, 1200), "DETAL 0,1 mm", fontsize=6)
g.save(P("rysunek_A0.pdf"))

k = fitz.open(); r = k.new_page(width=595, height=842)  # kwadrat 100x100 mm do sprawdzenia druku 1:1
mm = 72 / 25.4
r.draw_rect(fitz.Rect(50 * mm, 80 * mm, 150 * mm, 180 * mm), color=(0, 0, 0), width=.5)
k.save(P("wymiar_100mm.pdf"))

w = fitz.open(); t = w.new_page()
def pole(typ, nazwa, wartosc, rect, **kw):
    x = fitz.Widget(); x.field_type = typ; x.field_name = nazwa; x.field_value = wartosc; x.rect = fitz.Rect(rect); x.fill_color = (1, 1, .8); x.border_color = (0, 0, 0)
    for k, v in kw.items(): setattr(x, k, v)
    t.add_widget(x)
pole(fitz.PDF_WIDGET_TYPE_TEXT, "imie", "WPISANE POLE", (60, 60, 300, 90))
pole(fitz.PDF_WIDGET_TYPE_CHECKBOX, "zgoda", False, (60, 110, 80, 130))
pole(fitz.PDF_WIDGET_TYPE_COMBOBOX, "miasto", "Gdynia", (60, 150, 300, 175), choice_values=["Gdynia", "Kraków", "Łódź"])
pole(fitz.PDF_WIDGET_TYPE_TEXT, "uwagi", "", (60, 190, 300, 260), field_flags=4096)
w.save(P("formularz.pdf"))

# Trudna strona: wyciecie, cieniowanie, przezroczystosc, slowa jako osobne obiekty, tekst w grupie.
T = fitz.open(); z = T.new_page(width=595, height=842)
z.insert_font("f", F)
x0 = 60
for slowo in ["Cena", "netto", "wynosi", "1500", "zł"]:
    z.insert_text((x0, 100), slowo, fontname="f", fontsize=14); x0 += fitz.Font(fontfile=F).text_length(slowo + " ", 14)
z.insert_text((60, 140), "Standard Helvetica line", fontname="helv", fontsize=14)
z.insert_text((60, 170), "Do usuniecia TAJNE123", fontname="helv", fontsize=14)
z.insert_image(fitz.Rect(60, 400, 260, 540), pixmap=fitz.Pixmap(d[1].get_pixmap(dpi=30), 0))
z.draw_rect(fitz.Rect(300, 400, 500, 540), color=(1, 0, 0), width=2)
xr = T.get_new_xref(); T.update_object(xr, "<</ShadingType 2/ColorSpace/DeviceRGB/Coords[0 0 595 0]/Extend[true true]/Function<</FunctionType 2/Domain[0 1]/C0[1 0 0]/C1[0 0 1]/N 1>>>>")
rs = z.xref; typ, res = T.xref_get_key(rs, "Resources")
if typ == "xref": T.xref_set_key(int(res.split()[0]), "Shading", "<</Sh1 %d 0 R>>" % xr)
else: T.xref_set_key(rs, "Resources/Shading", "<</Sh1 %d 0 R>>" % xr)
c = T.get_new_xref(); T.update_object(c, "<<>>"); T.update_stream(c, b"q 100 100 80 60 re W n 0 .6 0 rg 90 90 200 200 re f Q\nq 300 100 150 60 re W n /Sh1 sh Q\nBT /helv 12 Tf 60 60 Td (Obok cieniowania) Tj ET\n")
T.xref_set_key(rs, "Contents", "[%s %d 0 R]" % (" ".join("%d 0 R" % i for i in z.get_contents()), c))
T.save(P("trudny.pdf"))

png = fitz.Pixmap(fitz.csRGB, 60, 30, bytes(60 * 30 * 4), True)
for i in range(10, 50):
    for j in range(10, 20): png.set_pixel(i, j, (0, 0, 200, 255))
png.save(P("podpis.png")); d[0].get_pixmap(dpi=40).save(P("foto.jpg"))

L = fitz.open()
for i in range(1500): L.new_page().insert_text((60, 90), "Page %d of the long document and this is English" % (i + 1), fontsize=14)
L.save(P("dlugi.pdf"))
open(P("uszkodzony.pdf"), "wb").write(b"%PDF-1.7\nto nie jest pdf")
open(P("pusty.pdf"), "wb").close()
