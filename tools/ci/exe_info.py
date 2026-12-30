"""Reads what Windows would show for an exe: icon sizes and version strings. Usage: exe_info.py Sootline.exe game/icon.ico 1.0.0.0
Fails if the icon is not ours or the strings still speak of Godot."""
import struct, sys
exe, ico, version = sys.argv[1:4]; b = open(exe, "rb").read()
u16 = lambda o: struct.unpack_from("<H", b, o)[0]; u32 = lambda o: struct.unpack_from("<I", b, o)[0]
pe = u32(0x3C); assert b[pe:pe + 4] == b"PE\0\0", "not an exe"
opt = pe + 24; dirs = opt + (112 if u16(opt) == 0x20B else 96); rsrc = u32(dirs + 16); secs = opt + u16(pe + 20)
def at(rva):
    for i in range(u16(pe + 6)):
        s = secs + 40 * i; va, size, raw = u32(s + 12), max(u32(s + 8), u32(s + 16)), u32(s + 20)
        if va <= rva < va + size: return raw + rva - va
    raise SystemExit("resource outside the file")
root = at(rsrc)
def walk(o, path=()):
    for i in range(u16(o + 12) + u16(o + 14)):
        k, v = u32(o + 16 + 8 * i), u32(o + 20 + 8 * i)
        if v >> 31: yield from walk(root + (v & 0x7FFFFFFF), path + (k,))
        else: d = root + v; yield path + (k,), b[at(u32(d)):at(u32(d)) + u32(d + 4)]
res = list(walk(root)); icons = {p[1]: d for p, d in res if p[0] == 3}; groups = [d for p, d in res if p[0] == 14]; ver = [d for p, d in res if p[0] == 16]
assert groups and ver, "no icon group or no version block"
g = groups[0]; n = struct.unpack_from("<H", g, 4)[0]; got = {}
for i in range(n):
    w, h, _, _, _, bits, size, ident = struct.unpack_from("<BBBBHHIH", g, 6 + 14 * i); got[w or 256] = icons[ident][:size]
f = open(ico, "rb").read(); want = {}
for i in range(struct.unpack_from("<H", f, 4)[0]):
    w, h, _, _, _, bits, size, off = struct.unpack_from("<BBBBHHII", f, 6 + 16 * i); want[w or 256] = f[off:off + size]
v = ver[0]; text = {}
fixed = v.index(struct.pack("<I", 0xFEEF04BD)); ms, ls, pms, pls = struct.unpack_from("<4I", v, fixed + 8)
num = lambda m, l: f"{m >> 16}.{m & 0xFFFF}.{l >> 16}.{l & 0xFFFF}"
def pad(o): return (o + 3) & ~3
def block(o):  # length, value length, type, key, value, children
    ln, vl, ty = struct.unpack_from("<3H", v, o); e = o + 6
    while v[e:e + 2] != b"\0\0": e += 2
    key = v[o + 6:e].decode("utf-16le"); val = pad(e + 2); end = o + ln
    if ty == 1 and vl: text[key] = v[val:min(end, val + 2 * vl)].decode("utf-16le").split("\0")[0]
    kid = pad(val + (vl if ty == 0 else 2 * vl))
    while kid + 6 < end and struct.unpack_from("<H", v, kid)[0]: kid = pad(kid + block(kid))
    return ln
block(0)
print("icon sizes:", ", ".join(str(s) for s in sorted(got))); print("numbers: file", num(ms, ls), "product", num(pms, pls)); [print(f"{k}: {x}") for k, x in text.items()]
bad = []
if not got or any(got[s] != want.get(s) for s in got) or 256 not in got: bad.append(f"the icon is not {ico}")
if num(ms, ls) != version or num(pms, pls) != version: bad.append(f"the numbers are not {version}")
if text.get("ProductName") != "Sootline" or not text.get("FileDescription", "").startswith("Sootline") or any("Godot" in x for x in text.values()): bad.append("the strings are not ours")
for x in bad: print("ERROR", x, file=sys.stderr)
sys.exit(bool(bad))
