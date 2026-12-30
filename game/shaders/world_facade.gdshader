shader_type spatial;
// A whole tower block on one box. The shader draws floors, ledges, deep windows, slats and stains in metres.
// COLOR = wall paint. INSTANCE_CUSTOM: seed, share of lit windows, style (0 slab, 1 panel, 2 sheet metal), height of the road above the base.
#include "world_common.gdshaderinc"
uniform sampler2D grunge : filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 wp; varying vec3 wn; varying vec3 vt; varying flat vec4 cu; varying flat vec4 zn; varying vec2 uvm; varying flat vec2 dims;
void vertex() {
	vec3 sc = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz));
	wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = normalize(MODEL_NORMAL_MATRIX * NORMAL);
	bool sx = abs(NORMAL.x) > 0.5; float w = sx ? sc.z : sc.x;
	float u = sx ? -VERTEX.z * sign(NORMAL.x) : VERTEX.x * sign(NORMAL.z + 0.001);
	uvm = vec2((u + 0.5) * w, (VERTEX.y + 0.5) * sc.y); dims = vec2(w, sc.y);
	vec3 tg = normalize(cross(vec3(0.0, 1.0, 0.0), wn + vec3(0.0, 0.0, 1e-5))); vec3 v = wp - CAMERA_POSITION_WORLD;
	vt = vec3(dot(v, tg), v.y, dot(v, -wn));
	cu = INSTANCE_CUSTOM; zn = soot_view_zone[soot_view(CAMERA_POSITION_WORLD)];
}
float box(vec2 p, vec2 lo, vec2 hi, vec2 w) { vec2 a = smoothstep(lo - w, lo + w, p) * (1.0 - smoothstep(hi - w, hi + w, p)); return a.x * a.y; }
void fragment() {
	vec4 g = texture(grunge, vec2(uvm.x + cu.x * 40.0, uvm.y) / 23.0), g2 = texture(grunge, uvm / 5.1 + cu.x);
	vec3 col = COLOR.rgb; vec3 em = vec3(0.0); float rough = 0.85;
	if (wn.y > 0.5) { col *= 0.35 + 0.4 * g.r; rough = 0.35; }
	else {
		float s = cu.x * 97.0; float sheet = step(1.5, cu.z), panel = step(0.5, cu.z) * (1.0 - sheet);
		float fh = 3.9 + 1.2 * hash1(s + 1.0), bw0 = mix(5.2, 3.4, panel) + 3.0 * hash1(s + 2.0) * (1.0 - panel);
		float bays = max(1.0, floor(dims.x / bw0)), bw = dims.x / bays;
		vec2 c = vec2(uvm.x / bw, uvm.y / fh), id = floor(c), f = fract(c) * vec2(bw, fh);
		vec2 fw = max(fwidth(uvm), vec2(1e-4)); float lod = clamp(1.0 - max(fw.x, fw.y) / 1.6, 0.0, 1.0);
		vec2 par = clamp(vt.xy / max(vt.z, 0.5), vec2(-2.2), vec2(2.2));
		// Horizontal structure: pale ledges proud of a darker recess.
		float ledgeH = mix(0.85, 0.5, panel); float ledge = 1.0 - smoothstep(ledgeH - fw.y, ledgeH + fw.y, f.y);
		float shade = smoothstep(fh, fh - 1.5, f.y);
		vec3 wall = mix(col * vec3(0.50, 0.47, 0.46), col * mix(vec3(1.45, 1.36, 1.2), vec3(1.0), panel), ledge);
		wall *= mix(1.0, mix(0.55, 1.0, shade), lod * (1.0 - ledge));
		float corr = 0.5 + 0.5 * sin(uvm.x * 11.0); wall = mix(wall, col * mix(0.75, 0.62 + 0.55 * corr, clamp(1.0 - fw.x * 4.0, 0.0, 1.0)) , sheet);
		// Windows. Depth from the view angle makes a real reveal.
		vec2 lo = mix(vec2(bw * 0.12, 1.25), vec2(bw * 0.26, 1.15), panel), hi = mix(vec2(bw * 0.90, fh - 0.55), vec2(bw * 0.74, fh - 0.75), panel);
		float h = hash2(id + floor(s) + wn.xz * 7.0), h2 = hash2(id.yx + floor(s) * 1.7 + wn.xz * 3.0);
		// Long openings span two bays now and then.
		float hole = box(f, lo, hi, fw * 0.7);
		float has = mix(step(h2, 0.72), step(h2, 0.92), panel); has = mix(has, step(h2, 0.16), sheet); hole *= has * step(uvm.y, dims.y - 1.2);
		vec2 q = f + par * 0.42; float inner = box(q, lo, hi, fw * 0.7 + 0.03);
		float litW = step(1.0 - min(cu.y * soot_glow.w, 0.62), h);
		float cool = step(0.80, fract(h * 37.0)), org = step(0.74, fract(h * 71.0)) * (1.0 - cool);
		float slat = 0.5 + 0.5 * sin(q.x * 21.0); slat = mix(0.78, 0.55 + 0.45 * slat, clamp(1.0 - fw.x * 7.0, 0.0, 1.0));
		float blind = step(fract(h * 13.0), 0.7); float bl = mix(1.0, slat, blind);
		vec3 lc = mix(mix(vec3(1.0, 0.72, 0.30), vec3(1.0, 0.38, 0.07), org), vec3(0.75, 0.78, 0.72), cool);
		float grad = 0.65 + 0.5 * smoothstep(lo.y, hi.y, q.y);
		vec3 glass = vec3(0.018, 0.018, 0.017) + smog_colour(reflect(normalize(wp - CAMERA_POSITION_WORLD), wn), zn) * 0.16 * bl;
		vec3 jamb = wall * 0.35;
		wall = mix(wall, mix(jamb, vec3(0.03), inner), hole);
		em = hole * inner * mix(glass, lc * bl * grad * (1.5 + 2.0 * fract(h * 53.0)) * mix(1.0, 0.55, cool), litW);
		// Light spills on the sill.
		em += wall * lc * litW * has * (1.0 - hole) * 0.9 * box(f, lo - 0.7, hi + 0.7, vec2(0.6)) * lod;
		col = wall; rough = mix(0.85, 0.3, hole);
		col *= (0.60 + 0.62 * g.r) * (0.85 + 0.3 * g2.g) * (1.0 - 0.62 * g.b);
		float r = smoothstep(0.62, 0.86, g.a * 0.42 + g2.r * 0.35 + g.b * 0.45 + (hash1(s) - 0.5) * 0.3) * (1.0 - hole);
		col = mix(col, vec3(0.12, 0.046, 0.022) * (0.5 + g2.r), r * 0.75);
		// Streets below the road are dark, and lamps warm the first floors above it.
		float up = uvm.y - cu.w; col *= mix(0.30, 1.0, smoothstep(-14.0, 22.0, up));
		em += col * vec3(1.0, 0.62, 0.28) * soot_lamp.rgb * 0.55 * smoothstep(-3.0, 2.0, up) * exp(-max(up, 0.0) / 7.0) * zn.x;
	}
	ALBEDO = col; EMISSION = em; ROUGHNESS = rough; SPECULAR = 0.3;
	FOG = smog(CAMERA_POSITION_WORLD, wp, zn);
}
