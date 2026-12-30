shader_type spatial;
// Wet deck. UV = metres right, metres along. UV2 = half width, lamp index. COLOR: r left line, g right line, b hazard paint, a underside.
#include "world_common.gdshaderinc"
uniform sampler2D road : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D grunge : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D lamps : filter_nearest, repeat_disable; // row 0: position, energy. One texel per lamp slot along the route.
uniform float lamp_count = 1.0; uniform bool lamp_loop = true; uniform int lamp_taps = 7;
varying vec3 wp; varying vec3 wn; varying vec3 wf; varying flat vec4 zn;
void vertex() {
	wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = NORMAL; wf = TANGENT; zn = soot_view_zone[soot_view(CAMERA_POSITION_WORLD)];
}
void fragment() {
	vec2 m = UV; float hw = UV2.x; vec3 N = normalize(wn), F = normalize(wf); vec3 cam = CAMERA_POSITION_WORLD;
	vec3 V = wp - cam; float dist = length(V); V /= dist;
	vec4 t = texture(road, m / vec2(16.0, 64.0)); vec4 g = texture(grunge, m / 9.0), g3 = texture(grunge, m / vec2(37.0, 61.0));
	vec2 fw = max(fwidth(m), vec2(1e-4));
	vec3 base = zone_mix(zn, vec3(0.050, 0.045, 0.041), vec3(0.052, 0.054, 0.051), vec3(0.058, 0.060, 0.055));
	vec3 col = base * (0.45 + 1.0 * t.r) * (0.80 + 0.40 * g.g);
	// Lighter worn lanes, darker centre, long scorch streaks.
	float lane = abs(abs(m.x) - hw * 0.42); col *= 0.82 + 0.40 * exp(-lane * lane * 0.09);
	col *= 1.0 - 0.72 * t.g * (0.4 + 0.6 * g3.r);
	// Slab joints every 12 m, a seam under the centre line and hairline cracks.
	float j = abs(fract(m.y / 12.0 + 0.5) - 0.5) * 12.0; float jo = 1.0 - smoothstep(0.05, 0.09 + fw.y, j);
	col *= 1.0 - 0.7 * jo * clamp(0.25 / fw.y, 0.0, 1.0); col *= 1.0 - 0.6 * t.a;
	col = mix(col, vec3(0.13, 0.045, 0.018), g3.a * g.a * (0.10 + 0.25 * zn.x));
	// Paint.
	float wear = smoothstep(0.25, 0.55, g.r * 0.6 + g.g * 0.5 - g3.a * 0.10);
	float el = abs(m.x) - (hw - 1.55); float line = (1.0 - smoothstep(0.13, 0.13 + fw.x, abs(el))) * (m.x < 0.0 ? COLOR.r : COLOR.g);
	float dash = step(fract(m.y / 14.0), 0.45) * (1.0 - smoothstep(0.17, 0.17 + fw.x, abs(m.x)));
	// Short bars inside each edge line, 7 m apart. They run past quickly, close to the craft, and give the eye a measure of speed.
	float in_edge = hw - 1.9 - abs(m.x); float bar = step(fract(m.y / 7.0), 0.13) * smoothstep(0.0, fw.x, in_edge) * (1.0 - smoothstep(1.5, 1.5 + fw.x, in_edge)) * (m.x < 0.0 ? COLOR.r : COLOR.g) * clamp(0.9 / fw.y, 0.0, 1.0);
	line = max(line, max(dash, bar * 0.8)) * wear * clamp(0.4 / fw.x, 0.0, 1.0);
	vec3 pc = zone_mix(zn, vec3(0.62, 0.53, 0.38), vec3(0.50, 0.50, 0.42), vec3(0.5));
	float hz = COLOR.b; float st = step(0.5, fract((m.x + m.y) / 2.6));
	col = mix(col, mix(vec3(0.02), vec3(0.62, 0.36, 0.05), st), hz * wear * 0.9);
	col = mix(col, pc, line);
	// Water: puddles where the mask is low, a damp film everywhere.
	float pud = smoothstep(0.50, 1.0, t.b) * (1.0 - line * 0.6); float gloss = mix(0.22 + 0.34 * g.r * g3.r, 1.0, pud);
	col *= mix(0.92, 0.66, pud);
	float rip = sin(m.y * 7.0 + g.g * 9.0 + soot_time * 5.0) * 0.5; vec2 wob = vec2(g.g - 0.5, rip) * mix(0.05, 0.012, pud) * clamp(1.0 - dist / 160.0, 0.1, 1.0);
	vec3 R3 = cross(F, N); vec3 Nw = normalize(N + R3 * wob.x + F * wob.y);
	float nv = clamp(-dot(V, Nw), 0.0, 1.0); float fres = 0.025 + 0.975 * pow(1.0 - nv, 5.0);
	vec3 R = reflect(V, Nw); R.y = max(R.y, 0.02);
	// Streets reflect bright sky along the road and dark blocks to the side.
	float open = mix(1.0, smoothstep(0.72, 0.985, abs(dot(normalize(R.xz), normalize(F.xz)))) * 0.86 + 0.14, zn.x);
	open = max(open, smoothstep(0.45, 0.9, R.y));
	vec3 refl = smog_colour(R, zn) * open * 1.05;
	// Lamps: a pool of light on the deck and a long streak toward the eye.
	vec3 pool = vec3(0.0), streak = vec3(0.0);
	vec2 vh = normalize(V.xz); float gd = length(wp.xz - cam.xz), tanv = max(dot(cam - wp, N), 0.05) / max(gd, 0.1);
	vec3 lc = zone_mix(zn, vec3(1.0, 0.60, 0.22), vec3(0.85, 0.92, 0.80), vec3(1.0, 0.7, 0.35)) * soot_lamp.rgb;
	float side = dot(vh, F.xz) > 0.0 ? 1.0 : -1.0; float i0 = floor(UV2.y + 0.5);
	// Far off, only the nearest lamps still show in the wet.
	int ahead = dist > 220.0 ? min(lamp_taps, 2) : dist > 110.0 ? min(lamp_taps, 4) : lamp_taps;
	for (int k = dist > 110.0 ? -1 : -2; k < ahead; k++) {
		float i = i0 + float(k) * side; if (lamp_loop) i = mod(i, lamp_count); else if (i < 0.0 || i >= lamp_count) continue;
		vec4 L = texelFetch(lamps, ivec2(int(i), 0), 0); if (L.w <= 0.0) continue;
		vec3 d = L.xyz - wp; float h = max(dot(d, N), 0.3); float d2 = dot(d, d);
		pool += lc * L.w * 90.0 * h * h / (d2 * d2 + 200.0) * exp(-d2 / 1500.0);
		float al = dot(d.xz, vh); if (al < 0.5) continue;
		float az = (d.x * vh.y - d.z * vh.x) / al + wob.x * 1.2; float el2 = log(tanv * al / h) + wob.y * 1.5;
		float wa = 0.017 + 0.9 / al + 0.02 * (1.0 - gloss); float we = mix(0.95, 0.45, pud);
		streak += lc * L.w * exp(-az * az / (wa * wa) - el2 * el2 / (we * we)) * (0.40 + 0.6 * exp(-al / 90.0)) * smoothstep(0.5, 5.0, al);
	}
	vec3 ep, es; float shade; craft_light(wp, N, vh, tanv, wob * vec2(1.4, 2.2), ep, es, shade);
	refl *= mix(0.40, 0.95, pud * pud) * mix(1.0, 0.62, smoothstep(0.0, 0.5, zn.x));
	streak *= 0.30 + 0.70 * exp(-dist * dist / 3600.0); // far streaks pile up on the vanishing point, just where rivals and rockets are
	float sF = clamp(fres * 2.2 + 0.10, 0.0, 1.0);
	ALBEDO = col * shade; ROUGHNESS = mix(0.44, 0.10, pud) ; SPECULAR = 0.22 * (1.0 - 0.85 * zn.z); METALLIC = 0.0;
	EMISSION = col * (pool * 1.5 + ep * 9.0) * mix(1.0, shade, 0.6) + (refl * fres * gloss + streak * sF * (0.25 + 0.75 * gloss) * 4.2) * mix(1.0, shade, 0.8) + es * (0.12 + 0.88 * gloss) * (0.25 + 0.75 * sF) * 1.5;
	NORMAL = normalize((VIEW_MATRIX * vec4(FRONT_FACING ? Nw : -Nw, 0.0)).xyz);
	FOG = smog(cam, wp, zn);
}
