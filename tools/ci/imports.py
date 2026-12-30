"""Checks that every asset has its imported file. Usage: imports.py game"""
import pathlib, re, sys
root = pathlib.Path(sys.argv[1]); bad = 0; n = 0
for f in sorted(root.rglob("*.import")):
    if ".godot" in f.parts: continue
    n += 1; text = f.read_text(encoding="utf-8"); m = re.search(r"^dest_files=\[(.*?)\]", text, re.M | re.S)
    if "valid=false" in text: print(f"ERROR not importable: {f}", file=sys.stderr); bad += 1
    if not f.with_suffix("").exists(): print(f"ERROR settings without an asset: {f}", file=sys.stderr); bad += 1
    for d in re.findall(r'"res://([^"]+)"', m.group(1) if m else ""):
        p = root / d
        if not p.is_file() or p.stat().st_size == 0: print(f"ERROR missing import of {f.with_suffix('')}: {d}", file=sys.stderr); bad += 1
if n == 0: print("ERROR no imported assets found", file=sys.stderr); bad += 1
print(f"{n} imported assets checked, {bad} faults"); sys.exit(bad != 0)
