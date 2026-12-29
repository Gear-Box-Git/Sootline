// The Sump's air: one sky and one haze, shared by the sky, the sea and the scenery so the horizon never shows a seam.
const vec3 SUN = vec3(0.4461, 0.1736, -0.8780);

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
// Clear-air colour for a direction, without clouds or the sun's disc.
vec3 air_haze(vec3 d) {
	float h = max(d.y, 0.0), toward = max(dot(normalize(d.xz + 1e-5), normalize(SUN.xz)), 0.0);
	vec3 low = mix(vec3(0.255, 0.262, 0.205), vec3(0.50, 0.42, 0.26), pow(toward, 3.0));
	vec3 high = vec3(0.050, 0.068, 0.064);
	return mix(low, high, 1.0 - exp(-h * mix(4.6, 3.0, toward)));
}
vec3 air_sky(vec3 d, int oct) {
	vec3 c = air_haze(d);
	float h = max(d.y, 0.0);
	if (h > 0.004) {
		// Torn bands of soot, flattened toward the horizon.
		vec2 p = d.xz / (h + 0.11);
		float n = air_fbm(p * vec2(0.55, 0.9) + 3.1, oct), m = air_fbm(p * vec2(1.5, 2.4) + n * 1.6 + 11.0, oct);
		float band = smoothstep(0.44, 0.74, n * 0.65 + m * 0.42) * smoothstep(0.01, 0.13, h);
		float lit = pow(max(dot(d, SUN), 0.0), 6.0);
		c = mix(c, mix(vec3(0.040, 0.054, 0.053), vec3(0.46, 0.37, 0.22), lit * 0.7), band * 0.78);
		c += vec3(0.10, 0.095, 0.07) * smoothstep(0.5, 0.8, m) * (1.0 - band) * smoothstep(0.02, 0.2, h);
	}
	float s = max(dot(d, SUN), 0.0);
	c += vec3(1.0, 0.84, 0.54) * (pow(s, 18.0) * 0.17 + pow(s, 120.0) * 0.55 + smoothstep(0.9983, 0.9992, s) * 2.6);
	return c;
}
// Share of haze between the eye and a point this many metres away.
float air_fog(float dist) { return 1.0 - exp(-pow(dist * 0.00105, 1.25)); }
