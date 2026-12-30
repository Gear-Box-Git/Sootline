// The Sump's sky, for the sky itself and for reflections. Haze and sun come from world_common, so the horizon has no seam.
#include "world_common.gdshaderinc"
#define SUN (soot_sun.xyz)

float air_hash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float air_noise(vec2 p) {
	vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(air_hash(i), air_hash(i + vec2(1, 0)), f.x), mix(air_hash(i + vec2(0, 1)), air_hash(i + vec2(1, 1)), f.x), f.y);
}
float air_fbm(vec2 p, int oct) {
	float a = 0.5, s = 0.0;
	for (int i = 0; i < oct; i++) { s += a * air_noise(p); p = mat2(vec2(1.6, 1.2), vec2(-1.2, 1.6)) * p + 7.3; a *= 0.5; }
	return s;
}
// Torn soot bands and the pale sun, laid over the air colour c.
vec3 air_bands(vec3 d, int oct, vec3 c) {
	float h = max(d.y, 0.0);
	if (h > 0.004) {
		// Torn bands of soot, flattened toward the horizon.
		vec2 p = d.xz / (h + 0.11);
		float n = air_fbm(p * vec2(0.55, 0.9) + 3.1, oct), m = air_fbm(p * vec2(1.5, 2.4) + n * 1.6 + 11.0, oct);
		float band = smoothstep(0.44, 0.74, n * 0.65 + m * 0.42) * smoothstep(0.01, 0.13, h);
		float lit = pow(max(dot(d, SUN), 0.0), 6.0);
		c = mix(c, mix(vec3(0.026, 0.036, 0.036) * soot_high.rgb, vec3(0.36, 0.28, 0.16) * soot_glow.rgb, lit * 0.7), clamp(band * 0.85 * soot_high.w, 0.0, 1.0));
		c += vec3(0.07, 0.068, 0.050) * smoothstep(0.5, 0.8, m) * (1.0 - band) * smoothstep(0.02, 0.2, h);
	}
	float s = max(dot(d, SUN), 0.0);
	c += vec3(1.0, 0.84, 0.54) * soot_glow.rgb * (pow(s, 18.0) * 0.17 + pow(s, 120.0) * 0.55 + smoothstep(0.9983, 0.9992, s) * 2.6);
	return c;
}
vec3 air_sky(vec3 d, int oct, vec4 z) { vec3 c = smog_colour(d, z); return mix(c, air_bands(d, oct, c), z.z); }
// Share of haze between the eye and a point this many metres away, near the water.
float air_fog(float dist, vec4 z) { float x = max(dist - 18.0, 0.0) * dot(z.xyz, vec3(0.00170, 0.00140, 0.00088)) * soot_low.w; return 1.0 - exp(-x - x * x * 0.35); }
