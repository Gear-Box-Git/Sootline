"""Checks every committed sound: loudness, clipping, loop seams, stem lengths, size, and that each race event has a decision in AudioDirector.
Usage: python check.py [picture folder] [--mix file.wav]   Exits 1 if anything is out of bounds. With a folder it also draws spectrograms."""
import json, os, re, sys, glob
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from build import OUT, ROOT, TRACKS, CUES, KEYS
from view import *
import sfx, radio
bad = []; M = json.load(open(f"{ROOT}/tools/audio/manifest.json"))
def need(ok, what):
    if not ok: bad.append(what)
def seam(x):
    """The jump from last sample to first, against the biggest ordinary jump nearby. About 1 or less cannot be heard as a click."""
    x = st(x); j = np.abs(x[:, 0] - x[:, -1]).max(); w = 2205; near = np.concatenate([np.abs(np.diff(x[:, :w])).ravel(), np.abs(np.diff(x[:, -w:])).ravel()]); return j / (near.max() + 1e-4)
def seam_hf(x):
    """Energy above 9 kHz in 3 ms across the seam, against the same measure through the loop, in dB over its 99th percentile."""
    y = hp(np.roll(mono(x), x.shape[-1] // 2), 9000, 4); k = 128; e = np.convolve(y ** 2, np.ones(k) / k, "same") + 1e-10; c = x.shape[-1] // 2; return 10 * np.log10(e[c - k:c + k].max() / np.percentile(e, 99))
CORE = {"haul": ("core", "stacks", "works", "sump"), "duel": ("l1", "l2"), "menu": ("band",), "results": ("mix",)}
print("MUSIC            LUFS   peak  range  corr  seam  hf    seconds")
pics = []
for t in TRACKS:
    stems = {k: read(f"{OUT}/music/{t}_{k}.ogg") for k in M["tracks"][t]["stems"]}; n = M["tracks"][t]["n"]
    for k, x in stems.items(): need(x.shape[1] == n, f"{t}_{k} has {x.shape[1]} samples, not {n}"); need(np.isfinite(x).all(), f"{t}_{k} not finite")
    core = CORE.get(t, ("l1", "l2", "l3")); mix = sum(stems[k] for k in core); full = sum(stems.values())
    L = lufs(mix); pk = np.abs(full).max(); b = loud_blocks(mix, 3, 1); rng = np.percentile(b, 95) - np.percentile(b, 5); s, h = seam(full), seam_hf(full); c = np.corrcoef(mix)[0, 1]
    print(f"{t:14s} {L:6.1f}  {pk:5.2f}  {rng:5.1f}  {c:4.2f}  {s:4.2f}  {h:5.1f} {n / SR:6.1f}   " + " ".join(f"{k} {lufs(x):.1f}" for k, x in stems.items()))
    need(abs(L + 16) < 1.3, f"{t} loudness {L:.1f}"); need(pk < 1, f"{t} peak {pk:.2f}"); need(s < 1.3, f"{t} seam {s:.2f}"); need(c > .3, f"{t} mono risk {c:.2f}")
    pics += [(f"{t}: race mix", mix, 0)] + [(f"{t}: {k}", x, 0) for k, x in stems.items() if len(stems) > 1]
for f in sorted(glob.glob(f"{OUT}/music/*.ogg") + glob.glob(f"{OUT}/music/hum*.wav")):
    k = os.path.basename(f)[:-4]
    if k not in M["cues"] and not k.startswith(("hum", "air")): continue
    x = read(f); loop = k.startswith(("hum", "air")); L = lufs(x); pk = np.abs(x).max(); print(f"{k:14s} {L:6.1f}  {pk:5.2f}" + (f"  seam {seam(x):.2f} hf {seam_hf(x):.1f}" if loop else f"  {x.shape[1] / SR:.1f}s end {np.abs(x[:, -20:]).max():.4f}"))
    need(pk < 1, f"{k} clips"); need(not loop or seam(x) < 1.3, f"{k} seam"); need(loop or np.abs(x[:, -20:]).max() < .01, f"{k} ends abruptly"); pics.append((k, x, 0))
if len(sys.argv) > 1 and not sys.argv[1].startswith("--"): os.makedirs(sys.argv[1], exist_ok=True); sheet_of(pics, f"{sys.argv[1]}/music.png", 4, 480, 150); pics = []
print("EFFECTS          LUFS  target  peak  seam")
for k, m in sorted(M["sfx"].items()):
    for v in range(m["variants"]):
        x = read(f"{OUT}/sfx/{k}{'_' + str(v + 1) if m['variants'] > 1 else ''}.{m['ext']}"); L = lufs(x) if m["loop"] else peak_short(x); T = sfx.E[k][1]; pk = np.abs(x).max(); s = seam(x) if m["loop"] else 0; e = np.abs(x[..., -8:]).max()
        if v == 0: print(f"{k:14s} {L:6.1f}  {T:5d}   {pk:4.2f}  " + (f"{s:4.2f}" if m["loop"] else "")); pics.append((f"{k} {x.shape[-1] / SR:.2f}s", x, 0))
        need(abs(L - T) < 1.2, f"{k} loudness {L:.1f} not {T}"); need(pk < .95, f"{k} peak {pk:.2f}"); need(s < 1.3, f"{k} seam {s:.2f}"); need(m["loop"] or e < .01, f"{k} ends abruptly {e:.3f}")
for p in sfx.CRAFT:
    for l in ("low", "mid", "high"): x = read(f"{OUT}/engine/{p}_{l}.wav"); s = seam(x); need(s < 1.3, f"engine {p} {l} seam {s:.2f}"); need(np.abs(x).max() < .9, f"engine {p} {l} peak"); pics.append((f"{p} {l}", x, 0))
for p in radio.V:
    for m in radio.MOODS:
        for i in range(4): x = read(f"{OUT}/radio/{p}_{m}_{i}.ogg"); L = lufs(x); need(abs(L + 17) < 1.5, f"radio {p} {m} {i} {L:.1f}"); need(np.abs(x).max() < .95, f"radio {p} {m} {i} peak")
        pics.append((f"{p} {m}", x, 0))
if len(sys.argv) > 1 and not sys.argv[1].startswith("--"): sheet_of(pics, f"{sys.argv[1]}/effects.png", 8, 236, 110)
ev = open(f"{ROOT}/src/Sootline.Core/Sim/RaceEvent.cs").read(); ev = re.findall(r"\w+", re.search(r"enum Ev[^{]*\{([^}]*)\}", ev)[1]); src = open(f"{ROOT}/game/src/Audio/AudioDirector.cs").read(); cases = set(re.findall(r"Ev\.(\w+)", " ".join(re.findall(r"case (Ev\.[^:]*):", src))))
miss = [e for e in ev if e not in cases]; need(not miss, "events without a decision: " + ", ".join(miss)); print(f"EVENTS {len(ev) - len(miss)} of {len(ev)} decided")
allsrc = src + open(f"{ROOT}/game/src/Audio/Sound.cs").read(); unused = [k for k in M["sfx"] if not k.startswith(("ui_", "amb_yard")) and "Sfx." + "".join(w.capitalize() for w in k.split("_")) not in allsrc]; need(not unused, "effects never played: " + ", ".join(unused))
size = sum(os.path.getsize(f) for f in glob.glob(f"{OUT}/*/*") if not f.endswith(".import")) / 1e6; print(f"SIZE {size:.1f} MB"); need(size < 60, "too big")
if "--mix" in sys.argv:
    x = read(sys.argv[sys.argv.index("--mix") + 1]); L = loud_blocks(x, 1, 1); print(f"MIX {lufs(x):.1f} LUFS, peak {np.abs(x).max():.2f}, clipped samples {int((np.abs(x) > .999).sum())}\n  each second: " + " ".join(f"{v:.0f}" for v in L)); need((np.abs(x) > .999).sum() == 0, "mix clips"); need(-18 < lufs(x) < -11, "mix loudness")
print("\nFAILED\n  " + "\n  ".join(bad) if bad else "\nALL GOOD"); sys.exit(bool(bad))
