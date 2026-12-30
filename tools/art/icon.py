"""Draws the game's icon: a patched cargo craft seen from behind, two unequal engines burning, soot trailing off.
Usage: python3 tools/art/icon.py [preview.png]   writes game/icon.png (256) and game/icon.ico (16 to 256). Needs Pillow.
Each size is drawn for itself, because details that make the large one rich only make the small ones dirty."""
import math, pathlib, random, sys
from PIL import Image, ImageChops, ImageDraw, ImageFilter
OUT = pathlib.Path(__file__).resolve().parents[2] / "game"
INK, BONE, RED, DARKRED, AMBER, LAMP = (28, 24, 21), (230, 222, 203), (209, 63, 36), (134, 34, 20), (224, 163, 58), (255, 198, 140)
S = 1024  # everything is laid out on this square


def mix(a, b, t): return tuple(round(x + (y - x) * t) for x, y in zip(a, b))


def glow(im, at, r, colour, power=2.0, strength=1.0):
    """A soft round light, added to the picture."""
    d = Image.new("L", (128, 128)); px = d.load()
    for y in range(128):
        for x in range(128):
            v = max(0.0, 1 - math.hypot(x - 63.5, y - 63.5) / 63.5); px[x, y] = round(255 * strength * v ** power)
    d = d.resize((2 * r, 2 * r), Image.BICUBIC); lay = Image.new("RGB", im.size); lay.paste(colour, (at[0] - r, at[1] - r), d); return ImageChops.add(im, lay)


def draw(size):
    fine, mid = size >= 96, size >= 40; rnd = random.Random(7)
    # Dirty amber dusk, brightest at the horizon, over a wet road.
    im = Image.new("RGB", (S, S)); d = ImageDraw.Draw(im); hz = 470
    for y in range(S):
        t = y / hz if y < hz else (y - hz) / (S - hz)
        d.line([(0, y), (S, y)], fill=mix((92, 48, 22), (246, 166, 74), t ** 1.5) if y < hz else mix((92, 50, 28), (22, 18, 16), t ** .6))
    if mid:  # stacks against the light
        for x, w, h in ((40, 74, 250), (150, 120, 150), (300, 44, 330), (700, 56, 300), (790, 130, 170), (940, 60, 260)): d.rectangle([x, hz - h, x + w, hz], fill=(74, 40, 24))
        for x, h in ((300, 330), (700, 300)):
            for i in range(9): r = 30 + i * 11; cx = x + 24 + i * 34; cy = hz - h - 8 - i * 20; d.ellipse([cx - r, cy - r * .62, cx + r, cy + r * .62], fill=(74 + i * 4, 40 + i * 3, 24 + i * 2))
    im = glow(im, (512, hz), 420, (90, 50, 18), 1.6)
    d = ImageDraw.Draw(im)
    if mid:  # wet road running to the vanishing point, with worn marks
        d.polygon([(470, hz), (560, hz), (1180, S), (-160, S)], fill=(44, 33, 27))
        for t0, t1 in ((.52, .66), (.80, 1.0)): d.polygon([(515 - 6 * t0 * 8, hz + t0 * 554), (515 + 6 * t0 * 8, hz + t0 * 554), (515 + 6 * t1 * 9, hz + t1 * 554), (515 - 6 * t1 * 9, hz + t1 * 554)], fill=(214, 160, 92))
    big, small = (330, 520), (738, 560); rb, rs = 218, 158
    # Exhaust, drawn towards us and out to the sides. This is what makes it fast.
    fl = Image.new("RGB", (S, S)); f = ImageDraw.Draw(fl)
    for (x, y), r, tip in ((big, rb, (150, 1060)), (small, rs, (900, 1040))):
        for k, col in ((.80, (150, 50, 12)), (.58, (215, 104, 30)), (.32, (255, 190, 100))):
            f.polygon([(x - r * k, y), (x + r * k, y), (tip[0] + r * k * .5, tip[1]), (tip[0] - r * k * .5, tip[1])], fill=col)
    fl = fl.filter(ImageFilter.GaussianBlur(16)); fade = Image.new("L", (1, S)); [fade.putpixel((0, y), max(0, min(255, round(255 * (1 - max(0, y - 600) / 430))))) for y in range(S)]
    fade = fade.resize((S, S)); im = ImageChops.add(im, ImageChops.multiply(fl, Image.merge("RGB", (fade,) * 3))); d = ImageDraw.Draw(im)
    # Hull: a flat dart hung between the engines, nose away from us. The dark edge keeps it clear of the sky at any size.
    e = 0 if mid else 14
    d.polygon([(250, 470 - e), (440, 372 - e), (560, 330 - e), (690, 380 - e), (820, 500 - e), (806, 650), (640, 716 + e), (440, 716 + e), (260, 650)], fill=INK)
    d.polygon([(290, 480), (450, 396), (558, 358), (674, 402), (780, 506), (770, 600), (300, 600)], fill=RED); d.polygon([(300, 600), (770, 600), (630, 690), (450, 690)], fill=DARKRED)
    # The tall fin, crooked because it was borrowed.
    d.polygon([(520, 470), (560, 96), (668, 60), (640, 480)], fill=INK); d.polygon([(550, 460), (586, 122), (640, 104), (612, 468)], fill=BONE)
    if mid: d.polygon([(573, 246), (629, 232), (622, 308), (565, 322)], fill=RED)
    if fine:
        d.polygon([(500, 560), (616, 548), (622, 642), (508, 654)], fill=BONE)  # patch plate
        for x, y in ((512, 572), (604, 562), (610, 632), (520, 642)): d.ellipse([x - 5, y - 5, x + 5, y + 5], fill=INK)
        d.line([(528, 634), (598, 570)], fill=INK, width=15); d.line([(452, 410), (430, 210)], fill=INK, width=9)
        for _ in range(260):
            a = rnd.uniform(290, 780), rnd.uniform(370, 690); r = rnd.uniform(2, 9)
            if im.getpixel((int(a[0]), int(a[1]))) in (RED, DARKRED): d.ellipse([a[0] - r, a[1] - r * .6, a[0] + r, a[1] + r * .6], fill=mix(DARKRED, INK, rnd.random() * .8))
    # Two engines that never came from the same craft.
    for (x, y), r in ((big, rb), (small, rs)):
        d.ellipse([x - r, y - r, x + r, y + r], fill=INK)
        if mid: d.ellipse([x - r * .92, y - r * .92, x + r * .92, y + r * .92], fill=(150, 60, 34) if r == rb else (120, 96, 70)); d.ellipse([x - r * .80, y - r * .80, x + r * .80, y + r * .80], fill=INK)
        if fine:
            for i in range(12): q = i * math.tau / 12 + .2; cx, cy = x + math.cos(q) * r * .86, y + math.sin(q) * r * .86; d.ellipse([cx - 7, cy - 7, cx + 7, cy + 7], fill=INK)
        d.ellipse([x - r * .74, y - r * .74, x + r * .74, y + r * .74], fill=(226, 84, 20)); d.ellipse([x - r * .58, y - r * .58, x + r * .58, y + r * .58], fill=(255, 168, 66)); d.ellipse([x - r * .36, y - r * .36, x + r * .36, y + r * .36], fill=(255, 244, 214))
    im = glow(im, big, 330, (120, 52, 14), 2.0); im = glow(im, small, 250, (120, 52, 14), 2.0)
    if fine:  # vignette and grain, as in the game's own lens
        v = Image.radial_gradient("L").resize((S, S)).point(lambda p: 255 - max(0, p - 150)); im = ImageChops.multiply(im, Image.merge("RGB", (v, v, v)))
        n = Image.effect_noise((S // 3, S // 3), 9).resize((S, S)); im = ImageChops.add(im, Image.merge("RGB", (n, n, n)), 1, -128)
    # A plate with cut corners, like the plates in the menus.
    m = Image.new("L", (S, S)); c, e = 120, 16; ImageDraw.Draw(m).polygon([(c, e), (S - e, e), (S - e, S - c), (S - c, S - e), (e, S - e), (e, c)], fill=255)
    out = im.convert("RGBA"); out.putalpha(m); r = out.resize((size, size), Image.LANCZOS)
    return r if size > 64 else r.filter(ImageFilter.UnsharpMask(.6, 60, 0))


if __name__ == "__main__":
    sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]; all_ = {s: draw(s) for s in sizes}
    all_[256].save(OUT / "icon.png", optimize=True); all_[256].save(OUT / "icon.ico", sizes=[(s, s) for s in sizes], append_images=[all_[s] for s in sizes[:-1]])
    if len(sys.argv) > 1:
        sheet = Image.new("RGB", (900, 560), (44, 48, 56)); x = 10
        for s in sizes: sheet.paste(all_[s], (x, 10), all_[s]); x += s + 10
        x = 10
        for s in (16, 24, 32, 48): b = all_[s].resize((200, 200), Image.NEAREST); sheet.paste(b, (x, 290), b); x += 215
        sheet.save(sys.argv[1])
    print("icon.png and icon.ico written")
