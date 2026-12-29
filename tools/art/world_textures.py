"""Generates every world texture. Run: /opt/tools/bvenv/bin/python -I tools/art/world_textures.py [font.ttf]
grunge.png  tileable data: R blotch, G grit, B vertical drips, A rust patches
road.png    tileable data, U = 16 m across, V = 64 m along: R tone, G scorch streaks, B puddles, A cracks and patch edges
signs.png   atlas, 4 x 8 cells of 512 x 256, painted signs in Big Shoulders Stencil (OFL). Order matches Signs.cs.
"""
import sys, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "../.."))
OUT = os.path.join(ROOT, "game/assets/textures/world")
FONT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "game/assets/fonts/BigShouldersStencil.ttf")
rng = np.random.default_rng(44)

def field(h, w, beta=2.0, lo=1, sx=1.0, sy=1.0, hi=1e9):
    """Periodic noise by shaping white noise in the frequency domain. sx, sy stretch features. Returns rank-uniform 0..1."""
    fy = np.fft.fftfreq(h)[:, None] * h * sy; fx = np.fft.rfftfreq(w)[None] * w * sx
    f = np.sqrt(fx * fx + fy * fy); a = np.where((f < lo) | (f > hi), 0, 1 / np.maximum(f, 1) ** (beta / 2))
    n = np.fft.irfft2(np.fft.rfft2(rng.standard_normal((h, w))) * a, s=(h, w))
    r = np.empty(h * w); r[np.argsort(n, axis=None)] = np.linspace(0, 1, h * w); return r.reshape(h, w)
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def save(name, chans):
    a = np.stack([np.clip(c, 0, 1) * 255 + .5 for c in chans], -1).astype(np.uint8)
    Image.fromarray(a, "RGBA" if len(chans) == 4 else "RGB").save(os.path.join(OUT, name), optimize=True)

os.makedirs(OUT, exist_ok=True)
N = 1024
blotch = field(N, N, 3.2, 2)
grit = .5 + (field(N, N, .7, 24) - .5) * .9
drip = step(.5, 1, field(N, N, 1.6, 5, 1, 14)) * (.4 + .6 * field(N, N, 3, 2))
rustf = field(N, N, 2.5, 3); rust = step(.62, .68, rustf + (field(N, N, 1.2, 30) - .5) * .16)
save("grunge.png", [blotch, grit, drip, rust])

W, H = 512, 2048
tone = .5 * field(H, W, 2.6, 2, 1, .5) + .3 * field(H, W, .8, 30) + .2 * field(H, W, 1.4, 4, 1, 30)
sc = step(.62, .97, field(H, W, 1.3, 5, 1, 60)) * step(.25, .8, field(H, W, 3, 2, 1, .5))
pud = field(H, W, 3.4, 3, 1.3, .8)
crk = np.zeros((H, W))
r1 = field(H, W, 2.2, 3, 1, 1); crk = np.maximum(crk, (1 - step(0, .006, np.abs(r1 - .5))) * step(.45, .7, field(H, W, 3, 2)))
patch = np.zeros((H, W))
for _ in range(9):
    x, y, w, h = rng.integers(10, 400), rng.integers(10, 1800), rng.integers(50, 100), rng.integers(70, 220)
    patch[y:y+h, x:x+w] = 1; crk[y:y+h, [x, x+1, x+w, x+w-1]] = .9; crk[[y, y+1, y+h, y+h-1], x:x+w] = .9
tone = np.clip(tone * (1 - .22 * patch), 0, 1)
save("road.png", [tone, sc, pud, crk])

RED, BONE, INK, YEL, GRN, TEAL = (150, 38, 24), (222, 209, 184), (26, 23, 20), (214, 160, 52), (88, 104, 78), (32, 74, 68)
S = [("The Stacks", "Burn clean or burn", RED, BONE), ("Flare Row", "No open flames", BONE, RED), ("Slag & Sons", "Bought by the ton", RED, BONE), ("Pressure 9", "Keep clear", YEL, INK),
     ("Scrap", "We weigh, you wait", TEAL, BONE), ("Hot pipe", "It is always hot", YEL, INK), ("Nan's", "Tea and torque", RED, BONE), ("Soot tax", "Pay at the gate", BONE, INK),
     ("Yard 9", "Parts, no questions", INK, YEL), ("No stopping", "Craft will be sold", RED, BONE), ("Rooms", "Mostly dry", TEAL, BONE), ("Low air", "Hold your breath", YEL, INK),
     ("The Works", "Live line overhead", YEL, INK), ("Grid 7", "Humming is normal", BONE, INK), ("High load", "Do not touch", YEL, INK), ("Mind the arc", "It minds you", RED, BONE),
     (">>>", "", RED, BONE), (">>>", "", YEL, INK), (">", "", INK, YEL), ("Shut", "Class too low", RED, BONE),
     ("High road", "Unsafe and up", INK, YEL), ("No road", "Jump", RED, BONE), ("Finish", "", INK, BONE), ("Start", "", INK, BONE),
     ("Coal", "Last delivery 2061", INK, BONE), ("Union 44", "Ask for Vex", GRN, BONE), ("Boiler", "Room 12 to 60", TEAL, BONE), ("Gas", "Mind the pilot", RED, YEL),
     ("The Sump", "Swim at own risk", TEAL, BONE), ("The Long Haul", "Fuel up now", INK, YEL), ("Slow", "Said nobody", YEL, INK), ("Exit", "There is no exit", BONE, RED)]
def font(sz, wght):
    f = ImageFont.truetype(FONT, sz)
    try: f.set_variation_by_axes([wght if b"eight" in a["name"] else a["default"] for a in f.get_variation_axes()])
    except OSError: pass
    return f
CW, CH = 512, 256; atlas = Image.new("RGB", (CW * 4, CH * 8))
for i, (big, small, bg, fg) in enumerate(S):
    K = 2; im = Image.new("RGB", (CW * K, CH * K), bg); d = ImageDraw.Draw(im); w, h = im.size
    if big[0] == ">":
        n = len(big)
        for k in range(n):
            cx = w * (k + .5) / n; r = h * .36; t = r * .75
            d.polygon([(cx - r * .8, h/2 - r), (cx - r * .8 + t, h/2 - r), (cx + r * .8, h/2), (cx - r * .8 + t, h/2 + r), (cx - r * .8, h/2 + r), (cx + r * .8 - t, h/2)], fill=fg)
    else:
        sz = 330
        while True:
            f = font(sz, 900); b = d.textbbox((0, 0), big, font=f)
            if b[2] - b[0] < w * .86 and b[3] - b[1] < h * (.52 if small else .7): break
            sz -= 8
        cy = h * (.40 if small else .5)
        d.text((w/2 - (b[0]+b[2])/2, cy - (b[1]+b[3])/2), big, font=f, fill=fg)
        if small:
            f = font(84, 800); b = d.textbbox((0, 0), small, font=f); d.text((w/2 - (b[0]+b[2])/2, h * .8 - (b[1]+b[3])/2), small, font=f, fill=fg)
    d.rectangle([10, 10, w - 11, h - 11], outline=fg, width=10)
    a = np.asarray(im.resize((CW, CH), Image.LANCZOS)).astype(float) / 255
    n1 = field(CH, CW, 2.4, 3); n2 = field(CH, CW, 1.1, 20); dr = step(.7, 1, field(CH, CW, 1.6, 4, 1, 12))
    wear = step(.88, .93, n1 + (n2 - .5) * .25)[..., None]
    a = a * (.72 + .4 * n2[..., None]) * (1 - .45 * dr[..., None]); a = a * (1 - wear) + np.array([.20, .085, .04]) * (.6 + .8 * n2[..., None]) * wear
    atlas.paste(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)), (i % 4 * CW, i // 4 * CH))
atlas = atlas.quantize(256, dither=Image.Dither.NONE).convert('P'); atlas.save(os.path.join(OUT, "signs.png"), optimize=True)
IMP = '[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\n\n[deps]\n\nsource_file="res://assets/textures/world/%s"\n\n[params]\n\ncompress/mode=%d\nmipmaps/generate=true\nprocess/fix_alpha_border=false\ndetect_3d/compress_to=0\n'
for n, m in [("grunge.png", 0), ("road.png", 0), ("signs.png", 2)]:
    p = os.path.join(OUT, n + ".import")
    if not os.path.exists(p): open(p, "w").write(IMP % (n, m))
