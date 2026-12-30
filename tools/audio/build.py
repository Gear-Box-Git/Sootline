"""Builds every sound in game/assets/audio and the C# table that names them.
Usage: python build.py [music|cues|sfx|engine|radio ...]   No argument builds all. Results are the same on every run."""
import json, os, sys, glob
from concurrent.futures import ProcessPoolExecutor
os.environ.setdefault("OPENBLAS_NUM_THREADS", "1")
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from dsp import *
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../.."))
OUT = os.path.join(ROOT, "game/assets/audio")
TRACKS = ("stacks1", "stacks2", "works", "sump", "haul", "duel", "menu", "results"); CUES = ("victory", "defeat", "ending_quiet", "ending_ash", "ending_road", "duel_sting")
KEYS = {"stacks1": 0, "stacks2": 2, "works": -5, "sump": -2, "haul": 0, "duel": 0, "menu": 3, "results": 0}
Q = {"menu": 4.5, "results": 4}  # race stems never play alone: each hides behind the others, the engines and the road, so they need less

def track(name):
    import music_race, music_cues
    s, o = getattr(music_race if hasattr(music_race, name) else music_cues, name)()
    if "air" in o: write(f"{OUT}/music/air.ogg", o.pop("air"), 3)  # a drone, so it runs free of the beat and serves the Haul too
    for k, x in o.items(): write(f"{OUT}/music/{name}_{k}.ogg", x, Q.get(name, 2.5))
    return "tracks", {name: dict(bpm=s.bpm, n=s.n, stems=list(o))}
def hums(_):
    import music_race
    for k in ("low", "high"): write(f"{OUT}/music/hum_{k}.wav", music_race.hum(k), half=k == "low")  # PCM: a bare tone shows up any seam
    return "tracks", {}
def cue(name):
    import music_cues; write(f"{OUT}/music/{name}.ogg", getattr(music_cues, name)(), 4.5); return "cues", {name: 1}
def rivals(_):
    import music_cues; o = music_cues.rivals()
    for k, x in o.items(): write(f"{OUT}/music/rival_{k}.ogg", x, 4.5)
    return "cues", {f"rival_{k}": 1 for k in o}
def one(name):
    import sfx; f, L, nv, loop, tone = sfx.E[name]; ln = 0
    for v in range(nv):
        x = f(v)
        if not loop:
            e = np.nonzero(np.abs(mono(x)) > 2e-3 * np.abs(x).max())[0][-1] + 200; x = x[..., :e]; x = fades(x, .0004, min(.25, x.shape[-1] / SR * .25))
        x = x * db(L - (lufs(x) if loop else peak_short(x))); x = limit(x, .86) if np.abs(x).max() > .86 else x; ln = x.shape[-1]
        # Loops and short sounds stay PCM; long tails and stereo beds are Vorbis.
        ext = "ogg" if (x.ndim == 2 or ln > SR * 1.3) and not (loop and ln < SR * 3.5) else "wav"
        write(f"{OUT}/sfx/{name}{'_' + str(v + 1) if nv > 1 else ''}.{ext}", x, 4)
    return "sfx", {name: dict(variants=nv, loop=loop, tone=tone, ext=ext, n=ln)}
def engines(pid):
    import sfx
    for l, L in (("low", -20), ("mid", -21), ("high", -25)): x = sfx.engine(pid, l); write(f"{OUT}/engine/{pid}_{l}.wav", x * db(L - lufs(x)), half=l == "low")  # the low layer stops at 1.1 kHz
    return "engines", {pid: 1}
def radio(pid):
    import radio as r
    for m, nm in enumerate(r.MOODS):
        for i, L in enumerate(r.LENGTHS): x = r.babble(pid, m, L); x = x * db(-17 - lufs(x)); write(f"{OUT}/radio/{pid}_{nm}_{i}.ogg", limit(x, .85), 3)
    return "radio", {pid: 1}

def imports():
    """Loops need exact samples, so Godot must not recompress the WAV files. Runs on the .import files Godot has written."""
    for f in glob.glob(f"{OUT}/*/*.wav.import"):
        s = open(f).read(); t = s.replace("compress/mode=2", "compress/mode=0")
        if s != t: open(f, "w").write(t)
def table(meta):
    s, t = meta["sfx"], meta["tracks"]; names = sorted(s); pas = lambda n: "".join(w.capitalize() for w in n.split("_"))
    L = ["// Written by tools/audio/build.py. Do not edit.", "namespace Sootline.Game;", "public enum Sfx : byte { " + ", ".join(pas(n) for n in names) + " }", "public static class SoundBank", "{",
         "    /// <summary>File stem, variants, extension, loops, tuned to the music's key.</summary>", "    public static readonly (string File, int Variants, string Ext, bool Loop, bool Tone)[] Sfx =", "    ["]
    L += [f'        ("{n}", {s[n]["variants"]}, "{s[n]["ext"]}", {str(s[n]["loop"]).lower()}, {str(s[n]["tone"]).lower()}),' for n in names]
    L += ["    ];", "    /// <summary>Music that loops: stems of equal length, tempo, and key in semitones from D.</summary>", "    public static readonly (string Id, string[] Stems, float Bpm, int Samples, int Key)[] Tracks =", "    ["]
    L += [f'        ("{n}", [{", ".join(chr(34) + k + chr(34) for k in t[n]["stems"])}], {t[n]["bpm"]}f, {t[n]["n"]}, {KEYS[n]}),' for n in TRACKS if n in t]
    L += ["    ];", "    public static readonly string[] Cues = [" + ", ".join(f'"{c}"' for c in sorted(meta["cues"])) + "];", "    public static readonly string[] Engines = [" + ", ".join(f'"{c}"' for c in sorted(meta["engines"])) + "];",
          "    public static readonly string[] Voices = [" + ", ".join(f'"{c}"' for c in sorted(meta["radio"])) + "];", "    public static readonly string[] Moods = [\"hostile\", \"neutral\", \"friendly\"];", "    public static readonly float[] VoiceSeconds = [.9f, 1.6f, 2.5f, 3.7f];", "}"]
    open(f"{ROOT}/game/src/Audio/SoundBank.g.cs", "w").write("\n".join(L) + "\n")

if __name__ == "__main__":
    want = sys.argv[1:] or ["music", "cues", "sfx", "engine", "radio"]  # "imports" alone only fixes import settings
    import sfx, radio as rd
    jobs = []
    if "music" in want: jobs += [(track, n) for n in TRACKS] + [(hums, 0)]
    if "cues" in want: jobs += [(cue, n) for n in CUES] + [(rivals, 0)]
    if "sfx" in want: jobs += [(one, n) for n in sfx.E]
    if "engine" in want: jobs += [(engines, n) for n in sfx.CRAFT]
    if "radio" in want: jobs += [(radio, n) for n in rd.V]
    if "hum" in want: jobs += [(hums, 0)]
    jobs += [(track, n[6:]) for n in want if n.startswith("track:")]
    mp = f"{ROOT}/tools/audio/manifest.json"; meta = json.load(open(mp)) if os.path.exists(mp) else dict(sfx={}, tracks={}, cues={}, engines={}, radio={})
    if "sfx" in want: meta["sfx"] = {}; [os.remove(f) for f in glob.glob(f"{OUT}/sfx/*") if not f.endswith(".import")]
    with ProcessPoolExecutor(3) as ex:
        for fu in [ex.submit(f, a) for f, a in jobs]: k, v = fu.result(); meta[k].update(v)
    imports(); json.dump(meta, open(mp, "w"), indent=1, sort_keys=True); table(meta)
    print("files", sum(len(f) for _, _, f in os.walk(OUT)), "MB", round(sum(os.path.getsize(os.path.join(d, f)) for d, _, fs in os.walk(OUT) for f in fs) / 1e6, 1))
