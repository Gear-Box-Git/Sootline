// Shared by every world shader: per-view state, smog that matches the sky, lamp data.
// Up to four views are drawn from one scene, so per-view values travel in global matrices and each vertex picks the
// column whose camera is nearest. Zone weights: x Stacks, y Works, z Sump. w is the storm flash, 0 to 1.
global uniform mat4 soot_view_pos;
global uniform mat4 soot_view_vel;
global uniform mat4 soot_view_zone;
global uniform vec4 soot_sun;   // xyz: direction to the glow behind the smog
global uniform float soot_time;

int soot_view(vec3 cam) {
	int b = 0; float bd = 1e20;
	for (int i = 0; i < 4; i++) { vec3 d = soot_view_pos[i].xyz - cam; float q = dot(d, d); if (q < bd) { bd = q; b = i; } }
	return b;
}
vec3 zone_mix(vec4 z, vec3 stacks, vec3 works, vec3 sump) { return stacks * z.x + works * z.y + sump * z.z; }

// Colour of the air in a direction. The sky uses the same function, so solid things fade into it without a seam.
vec3 smog_colour(vec3 dir, vec4 z) {
	float up = clamp(dir.y, 0.0, 1.0);
	vec3 hor = zone_mix(z, vec3(0.43, 0.345, 0.25), vec3(0.255, 0.262, 0.172), vec3(0.20, 0.215, 0.135));
	vec3 mid = zone_mix(z, vec3(0.205, 0.172, 0.138), vec3(0.076, 0.092, 0.077), vec3(0.075, 0.095, 0.072));
	vec3 top = zone_mix(z, vec3(0.085, 0.078, 0.069), vec3(0.021, 0.030, 0.030), vec3(0.028, 0.042, 0.038));
	vec3 c = mix(hor, mid, smoothstep(0.0, 0.30, up)); c = mix(c, top, smoothstep(0.22, 0.85, up));
	float s = clamp(dot(normalize(vec3(dir.x, dir.y * 1.4, dir.z)), soot_sun.xyz), 0.0, 1.0);
	vec3 glow = zone_mix(z, vec3(0.90, 0.67, 0.39), vec3(0.24, 0.25, 0.12), vec3(0.50, 0.46, 0.22));
	c += glow * (0.36 * pow(s, 5.0) + 0.34 * pow(s, 26.0));
	c *= mix(1.0, 0.62, smoothstep(0.0, -0.35, dir.y));
	return c + vec3(0.62, 0.66, 0.95) * z.w * (0.35 + 0.65 * up);
}
// Fraction of smog between the eye and a point. Thicker near the ground.
float smog_amount(vec3 cam, vec3 p, vec4 z) {
	float d = distance(cam, p);
	float den = dot(z.xyz, vec3(0.00215, 0.00150, 0.00165));
	float h = mix(1.0, 0.55, smoothstep(10.0, 120.0, p.y - cam.y));
	h = mix(h, 1.6, smoothstep(-6.0, -40.0, p.y - cam.y));
	float x = max(d - 18.0, 0.0) * den * h;
	return 1.0 - exp(-x - x * x * 0.35);
}
vec4 smog(vec3 cam, vec3 p, vec4 z) { return vec4(smog_colour(normalize(p - cam), z), smog_amount(cam, p, z)); }
float hash1(float n) { return fract(sin(n * 12.9898) * 43758.5453); }
float hash2(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
