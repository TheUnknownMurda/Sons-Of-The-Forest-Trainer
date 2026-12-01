# Dessine les images de l'installateur dans installer/images (Python 3 et Pillow).
#   python tools/wizard_images.py
import math
import os
from PIL import Image, ImageDraw, ImageFont

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "installer", "images")
SS = 4  # suréchantillonnage

BG_TOP, BG_LOW = (16, 23, 20), (12, 17, 15)
LINE, LINE2 = (27, 38, 33), (38, 52, 45)
TEXT, MUTE, DIM = (233, 236, 228), (154, 166, 156), (102, 115, 106)
EMBER, MOSS, ICE, GOLD, RED = (255, 122, 61), (163, 214, 114), (111, 208, 227), (242, 194, 91), (236, 95, 84)


def font(size, bold=True):
    f = ImageFont.truetype(r"C:\Windows\Fonts\bahnschrift.ttf", size)
    try:
        f.set_variation_by_name(b"Bold" if bold else b"Regular")
    except Exception:
        pass
    return f


def field(x, y):
    u, v = x / 90, y / 90
    return (math.sin(u * 1.3 + math.sin(v * .9) * 1.4) + math.cos(v * 1.1 + math.sin(u * .7 + 2) * 1.6)
            + .5 * math.sin((u + v) * 1.9))


def contour(d, w, h, k, step=5.0, zoom=1.0):
    """Lignes de niveau, les mêmes que dans le trainer (k = pixels par point)."""
    nx, ny = int(w / step) + 2, int(h / step) + 2
    g = [[field(i * step / zoom, j * step / zoom) for i in range(nx)] for j in range(ny)]
    n, l = 0, -2.4
    while l < 2.5:
        col = LINE if n % 4 else LINE2
        for j in range(ny - 1):
            for i in range(nx - 1):
                a, b, e, f = g[j][i] - l, g[j][i + 1] - l, g[j + 1][i + 1] - l, g[j + 1][i] - l
                p = []
                if a * b < 0: p.append((i + a / (a - b), j))
                if b * e < 0: p.append((i + 1, j + b / (b - e)))
                if e * f < 0: p.append((i + f / (f - e), j + 1))
                if f * a < 0: p.append((i, j + a / (a - f)))
                if len(p) >= 2:
                    d.line([(p[0][0] * step * k, p[0][1] * step * k), (p[1][0] * step * k, p[1][1] * step * k)], fill=col, width=max(1, round(k)))
        n += 1
        l += .28


def gradient(w, h):
    im = Image.new("RGB", (w, h))
    d = ImageDraw.Draw(im)
    for y in range(h):
        t = y / max(1, h - 1)
        d.line([(0, y), (w, y)], fill=tuple(round(a + (b - a) * t) for a, b in zip(BG_TOP, BG_LOW)))
    return im


def arc(d, cx, cy, r, a0, a1, col, wd):
    d.arc([cx - r, cy - r, cx + r, cy + r], a0, a1, fill=col, width=round(wd))
    for a in (a0, a1):
        x, y = cx + (r - wd / 2) * math.cos(math.radians(a)), cy + (r - wd / 2) * math.sin(math.radians(a))
        d.ellipse([x - wd / 2, y - wd / 2, x + wd / 2, y + wd / 2], fill=col)


def compass(d, cx, cy, r, letters=True):
    """Cadran du trainer : anneau jour et nuit, quatre jauges, aiguille."""
    d.ellipse([cx - r * 1.02, cy - r * 1.02, cx + r * 1.02, cy + r * 1.02], fill=(13, 18, 16))
    d.arc([cx - r, cy - r, cx + r, cy + r], 180, 360, fill=(78, 60, 34), width=round(r * .045))
    d.arc([cx - r, cy - r, cx + r, cy + r], 0, 180, fill=(28, 36, 66), width=round(r * .045))
    for i in range(24):
        a = math.radians(i * 15)
        l = .10 if i % 6 == 0 else .05
        d.line([(cx + r * math.cos(a), cy + r * math.sin(a)), (cx + r * (1 - l) * math.cos(a), cy + r * (1 - l) * math.sin(a))],
               fill=MUTE if i % 6 == 0 else (60, 72, 65), width=max(1, round(r * .014)))
    g = r * .80
    for a0, col in ((184, GOLD), (274, RED), (4, MOSS), (94, ICE)):
        arc(d, cx, cy, g, a0, a0 + 82, col, r * .075)
    # aiguille
    a = math.radians(-52)
    ux, uy, px, py = math.cos(a), math.sin(a), -math.sin(a), math.cos(a)
    n, w = r * .50, r * .115
    d.polygon([(cx + ux * n, cy + uy * n), (cx + px * w, cy + py * w), (cx - px * w, cy - py * w)], fill=EMBER)
    d.polygon([(cx - ux * n, cy - uy * n), (cx + px * w, cy + py * w), (cx - px * w, cy - py * w)], fill=TEXT)
    d.ellipse([cx - r * .05, cy - r * .05, cx + r * .05, cy + r * .05], fill=(13, 18, 16))


def text(d, cx, y, s, f, col, gap=0):
    w = sum(d.textlength(c, font=f) for c in s) + gap * (len(s) - 1)
    x = cx - w / 2
    for c in s:
        d.text((x, y), c, font=f, fill=col, anchor="lm")
        x += d.textlength(c, font=f) + gap


def banner(scale):
    w, h = round(164 * scale), round(314 * scale)
    k = scale * SS
    im = gradient(w * SS, h * SS)
    d = ImageDraw.Draw(im)
    contour(d, 164, 314, k, 4)
    compass(d, 82 * k, 112 * k, 58 * k)
    text(d, 82 * k, 204 * k, "SAM", font(round(34 * k)), TEXT, 3 * k)
    text(d, 82 * k, 230 * k, "TRAINER", font(round(13 * k)), EMBER, 5 * k)
    text(d, 82 * k, 288 * k, "Sons of the Forest", font(round(11 * k), False), MUTE, .3 * k)
    d.line([(w * SS - k / 2, 0), (w * SS - k / 2, h * SS)], fill=(37, 49, 43), width=max(1, round(k)))
    return im.resize((w, h), Image.LANCZOS)


def small(size):
    k = size / 58 * SS
    im = Image.new("RGBA", (size * SS, size * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    compass(d, 29 * k, 29 * k, 27 * k, False)
    return im.resize((size, size), Image.LANCZOS)


def back(scale):
    """Fond de toutes les pages : lignes de niveau très discrètes."""
    w, h = round(600 * scale), round(420 * scale)
    k = scale * SS
    im = Image.new("RGB", (w * SS, h * SS), (13, 18, 16))
    d = ImageDraw.Draw(im)
    contour(d, 600, 420, k, 6, 1.35)
    im = im.resize((w, h), Image.LANCZOS)
    return Image.blend(Image.new("RGB", im.size, (13, 18, 16)), im, .55)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for s in (1, 1.5, 2):
        banner(s).save(os.path.join(OUT, f"wizard-{round(s * 100)}.png"), optimize=True)
        back(s).save(os.path.join(OUT, f"back-{round(s * 100)}.png"), optimize=True)
    for px in (58, 87, 116):
        small(px).save(os.path.join(OUT, f"small-{px}.png"), optimize=True)
    for f in sorted(os.listdir(OUT)):
        print(f, os.path.getsize(os.path.join(OUT, f)))
