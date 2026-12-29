shader_type sky;
// Storm and smog sky. Zone weights come per camera from its own Environment. Far city and hill layers are drawn here for free.
#include "world_common.gdshaderinc"
uniform vec4 zone = vec4(1.0, 0.0, 0.0, 0.0);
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
	// Cloud deck projected on a plane, two drifting layers.
	float up = max(d.y, 0.0); vec2 p = d.xz / (up + 0.16); float t = TIME;
	float n = texture(grunge, p * 0.055 + t * 0.0012).r * 0.62 + texture(grunge, p * 0.17 - t * 0.002).r * 0.38;
	float storm = z.y + z.z * 0.7; float cl = smoothstep(0.38, 0.72, n) * smoothstep(0.02, 0.22, up);
	c = mix(c, c * mix(vec3(0.70, 0.71, 0.74), vec3(0.36, 0.44, 0.44), storm), cl * 0.75);
	c += smog_colour(vec3(0.0, 0.1, 0.0) + d, z) * smoothstep(0.62, 0.95, 1.0 - n) * smoothstep(0.0, 0.3, up) * 0.18;
	c += vec3(0.55, 0.6, 1.0) * z.w * cl * 0.8;
	// Pale sun of the Sump.
	float s = dot(d, normalize(vec3(soot_sun.x, 0.16, soot_sun.z))); c += vec3(1.0, 0.92, 0.55) * z.z * (smoothstep(0.9985, 0.9991, s) * 0.9 + pow(max(s, 0.0), 90.0) * 0.25);
	float az = atan(d.x, d.z) / 6.2831853 + 0.5; float lit; vec3 hor = smog_colour(normalize(vec3(d.x, 0.02, d.z)), z);
	if (z.x > 0.01 && d.y < 0.5) {
		for (int k = 0; k < 3; k++) {
			float fk = float(k); float a = towers(az, 90.0 - 22.0 * fk, 11.0 + fk * 17.0, lit, d.y, 0.085 + 0.065 * fk);
			vec3 tc = hor * (0.86 - 0.13 * fk) * vec3(1.0, 0.97, 0.94); c = mix(c, tc, a * z.x * (0.75 + 0.1 * fk)); c += vec3(1.0, 0.62, 0.25) * lit * z.x * (0.10 + 0.07 * fk);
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
