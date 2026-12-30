shader_type sky;
// Storm and smog sky. Zone weights come per camera from its own Environment. Far city and hill layers are drawn here for free.
#include "water_air.gdshaderinc"
uniform vec4 zone = vec4(1.0, 0.0, 0.0, 0.0);
uniform float calm = 0.0; // 1 when flashes are reduced: far strikes become a slow, faint swell with no bolt
uniform sampler2D grunge : filter_linear_mipmap, repeat_enable;
float towers(float az, float cells, float seed, out float lit, float y, float amp) {
	float x = az * cells; float i = floor(x), f = fract(x); float h = hash1(i + seed), h2 = hash1(i * 3.1 + seed);
	float top = (0.25 + 0.75 * h * h) * amp; float w = 0.55 + 0.45 * h2; if (h2 < 0.14) { w = 0.12; top = amp * (0.9 + 0.8 * h); }
	float e = fwidth(x); float in_ = 1.0 - smoothstep(w * 0.5 - e, w * 0.5 + e, abs(f - 0.5));
	float a = in_ * (1.0 - smoothstep(top - 0.0015, top + 0.0015, y));
	vec2 wc = vec2(f * 9.0, y * 260.0); lit = step(0.945, hash2(floor(wc) + i * 7.0 + seed)) * a; return a;
}
void sky() {
	vec3 d = EYEDIR; vec4 z = zone; vec3 c = smog_colour(d, z);
	vec3 clear = c;
	// Cloud deck projected on a plane, two drifting layers.
	float up = max(d.y, 0.0); vec2 p = d.xz / (up + 0.16); float t = soot_time; // not TIME: the engine rebuilds the sky's light maps every frame for a sky that reads TIME
	float n = texture(grunge, p * 0.055 + t * 0.0012).r * 0.62 + texture(grunge, p * 0.17 - t * 0.002).r * 0.38;
	float storm = z.y; n = mix(n, n * 0.55 + texture(grunge, p * 0.021 - t * 0.0007).r * 0.50, z.y); float cl = smoothstep(mix(0.38, 0.41, z.y), mix(0.72, 0.60, z.y), n) * smoothstep(0.01, mix(0.22, 0.12, z.y), up);
	c = mix(c, c * mix(vec3(0.70, 0.71, 0.74), vec3(0.13, 0.165, 0.18), storm), clamp(cl * mix(0.75, 0.88, z.y) * soot_high.w, 0.0, 1.0));
	c += smog_colour(vec3(0.0, 0.1, 0.0) + d, z) * smoothstep(0.62, 0.95, 1.0 - n) * smoothstep(0.0, 0.3, up) * mix(0.18, 0.75, z.y);
	c += vec3(0.55, 0.6, 1.0) * z.w * cl * 0.8;
	c = mix(c, air_bands(vec3(d.x, up, d.z), AT_CUBEMAP_PASS ? 2 : 5, clear), z.z);
	float az = atan(d.x, d.z) / 6.2831853 + 0.5; float lit; vec3 hor = smog_colour(normalize(vec3(d.x, 0.02, d.z)), z);
	if (z.y > 0.01) {
		// Far strikes behind the hills. Two slots take turns, so one falls every few seconds.
		for (int k = 0; k < 2; k++) {
			float q = soot_time / 5.2 + float(k) * 0.5, slot = floor(q), f = fract(q) * 5.2, h0 = hash1(slot * 7.13 + float(k) * 3.7); if (h0 < 0.35) continue;
			float da = az - hash1(slot * 3.31 + float(k) * 9.1); da = (da - round(da)) * 6.2831853;
			float hit = mix(exp(-f * 7.0) + 0.7 * exp(-pow((f - 0.24) * 14.0, 2.0)), sin(clamp(f / 5.2, 0.0, 1.0) * 3.14159) * 0.16, calm);
			c += vec3(0.58, 0.62, 0.66) * z.y * hit * exp(-da * da * 9.0 - pow(d.y - 0.22, 2.0) * 22.0) * (0.06 + 0.42 * cl);
			float top = 0.30 + 0.12 * h0, off = (texture(grunge, vec2(d.y * 1.3 + slot * 0.37, 0.2)).r - 0.5) * 0.30 + (texture(grunge, vec2(d.y * 6.0, slot * 0.21)).r - 0.5) * 0.05;
			float w = abs(da - off); c += vec3(0.78, 0.80, 1.0) * z.y * hit * (1.0 - calm) * (exp(-w * w * 5.0e5) * 5.0 + exp(-w * 55.0) * 0.22) * (1.0 - smoothstep(top * 0.7, top, d.y)) * step(0.0, d.y);
		}
	}
	if (z.x > 0.01 && d.y < 0.5) {
		for (int k = 0; k < 3; k++) {
			float fk = float(k); float a = towers(az, 90.0 - 22.0 * fk, 11.0 + fk * 17.0, lit, d.y, 0.085 + 0.065 * fk);
			vec3 tc = hor * (0.86 - 0.13 * fk) * vec3(1.0, 0.97, 0.94); c = mix(c, tc, a * z.x * (0.75 + 0.1 * fk)); c += vec3(1.0, 0.62, 0.25) * lit * z.x * soot_glow.w * (0.10 + 0.07 * fk);
		}
	}
	if (z.y > 0.01 && d.y < 0.3) {
		for (int k = 0; k < 2; k++) {
			float fk = float(k); float h = (texture(grunge, vec2(az * (2.0 + fk), 0.31 + 0.2 * fk)).r * 0.6 + texture(grunge, vec2(az * 7.0, 0.7)).r * 0.15) * (0.075 - 0.022 * fk) + 0.004;
			c = mix(c, hor * (0.66 - 0.22 * fk), (1.0 - smoothstep(h - 0.001, h + 0.001, d.y)) * z.y * 0.85);
		}
	}
	COLOR = c;
}
