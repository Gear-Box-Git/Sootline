"""How much a loop repeats itself. Cuts each track into four-bar blocks and compares each block's band-by-band rhythm with the ones before it.
Usage: python repeat.py   Prints, per track, the likeness (0 to 1) to the closest earlier block, and how many blocks are close copies (over .97)."""
import json, sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from build import OUT, ROOT
from listen import *
M = json.load(open(f"{ROOT}/tools/audio/manifest.json"))
for t, m in M["tracks"].items():
    for tag, core in (("race mix", [k for k in m["stems"] if k != "final"]), ("last lap", m["stems"])):
        if tag == "last lap" and "final" not in m["stems"]: continue
        x = sum(mono(read(f"{OUT}/music/{t}_{k}.ogg")) for k in core); bars = int(round(m["n"] / (240 * SR / m["bpm"]))); B = bands3(x, 1024); B = 10 * np.log10(B); B = np.maximum(B, B.max() - 60); q = bars // 4; k = len(B) // q
        V = np.stack([(b := B[i * k:(i + 1) * k] - B.mean(0)).ravel() / np.linalg.norm(b) for i in range(q)]); C = V @ V.T; near = [C[i, :i].max() for i in range(1, q)]
        print(f"{t:8s} {tag}  {m['n'] / SR:5.1f} s, {bars} bars: " + " ".join(f"{v:.2f}" for v in near) + f"   copies {sum(v > .97 for v in near)}")
