# Tworzy ikony programu (app.ico) i dokumentu PDF (dokument_czerwony.ico). Wymaga: pip install pillow
import os
from PIL import Image, ImageDraw, ImageFont
HERE = os.path.dirname(os.path.abspath(__file__))
BLUE, DARK, WHITE = (10, 94, 168, 255), (7, 66, 120, 255), (255, 255, 255, 255)
RED = (200, 28, 36, 255)
S = 1024

def page(d, box, fold, fill, edge=None, foldfill=(190, 214, 236, 255)):
    l, t, r, b = box
    pts = [(l, t), (r - fold, t), (r, t + fold), (r, b), (l, b)]
    d.polygon(pts, fill=fill)
    if edge:
        d.line(pts + [pts[0]], fill=edge, width=26, joint="curve")
    d.polygon([(r - fold, t), (r - fold, t + fold), (r, t + fold)], fill=foldfill)

def app(small):
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rounded_rectangle((40, 40, S - 40, S - 40), 200, fill=BLUE)
    page(d, (270, 180, 754, 844), 170, WHITE)
    w = 74 if small else 48
    for i, x in enumerate((640, 640, 520)):
        y = 470 + i * (125 if small else 110)
        d.rounded_rectangle((370, y, x + 15, y + w), w // 2, fill=BLUE)
    return im

def doc(small):
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    page(d, (170, 50, 854, 974), 230, WHITE, (140, 140, 144, 255), (222, 222, 226, 255))
    d.rounded_rectangle((60, 520, 780, 850), 50, fill=RED)
    f = ImageFont.truetype("seguibl.ttf", 290)
    d.text((420, 680), "PDF", font=f, fill=WHITE, anchor="mm")
    return im

def save(fn, name):
    sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    ims = [fn(s <= 24).resize((s, s), Image.LANCZOS) for s in sizes]
    ims[-1].save(os.path.join(HERE, name), format="ICO", sizes=[(s, s) for s in sizes], append_images=ims[:-1])

save(app, "app.ico"); save(doc, "dokument_czerwony.ico")
prev = Image.new("RGBA", (560, 270), (240, 240, 240, 255))
for i, fn in enumerate((app, doc)):
    prev.alpha_composite(fn(False).resize((200, 200), Image.LANCZOS), (10 + i * 270, 10))
    prev.alpha_composite(fn(False).resize((32, 32), Image.LANCZOS), (10 + i * 270, 225)); prev.alpha_composite(fn(True).resize((16, 16), Image.LANCZOS), (60 + i * 270, 230))
if os.environ.get("PODGLAD"): prev.save(os.environ["PODGLAD"])
