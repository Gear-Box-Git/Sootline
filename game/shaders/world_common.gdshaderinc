// Shared by every world shader: per-view state, smog that matches the sky, lamp data.
// Up to four views are drawn from one scene, so per-view values travel in global matrices and each vertex picks the
// column whose camera is nearest. Zone weights: x Stacks, y Works, z Sump. w is the storm flash, 0 to 1.
global uniform mat4 soot_view_pos;
global uniform mat4 soot_view_vel;
global uniform mat4 soot_view_zone;
global uniform vec4 soot_sun;   // xyz: direction to the glow behind the smog
global uniform float soot_time;
// The hour and weather of this course (Mood.cs). rgb colours the air: low, overhead, toward the low light, street lamps. w: haze, cloud, lit windows, sign light.
global uniform vec4 soot_low;
global uniform vec4 soot_high;
global uniform vec4 soot_glow;
global uniform vec4 soot_lamp;
// One column per craft: position and burner power (below 0 = not drawn), then flame colour and heading.
global uniform mat4 soot_craft_a;
global uniform mat4 soot_craft_b;
global uniform mat4 soot_hue_a;
global uniform mat4 soot_hue_b;

// Parts grow in from nothing over the last sixth of their reach, so nothing pops up. 0 = always there. Kit sets the reach.
uniform float part_reach = 0.0;
float grown(vec3 at, vec3 cam) { return part_reach > 0.0 ? 1.0 - smoothstep(part_reach * 0.83, part_reach, distance(at, cam)) : 1.0; }

int soot_view(vec3 cam) {
	int b = 0; float bd = 1e20;
	for (int i = 0; i < 4; i++) { vec3 d = soot_view_pos[i].xyz - cam; float q = dot(d, d); if (q < bd) { bd = q; b = i; } }
	return b;
}
vec3 zone_mix(vec4 z, vec3 stacks, vec3 works, vec3 sump) { return stacks * z.x + works * z.y + sump * z.z; }

// The Sump's clear air: bone haze low down, warm toward the sun, dark green overhead.
vec3 sump_haze(vec3 d) {
	float h = max(d.y, 0.0), toward = max(dot(normalize(d.xz + 1e-5), normalize(soot_sun.xz)), 0.0);
	vec3 low = mix(vec3(0.190, 0.202, 0.158) * soot_low.rgb, vec3(0.50, 0.40, 0.23) * soot_glow.rgb, pow(toward, 3.0));
	return mix(low, vec3(0.026, 0.039, 0.037) * soot_high.rgb, 1.0 - exp(-h * mix(5.2, 3.2, toward)));
}
// Colour of the air in a direction. The sky uses the same function, so solid things fade into it without a seam.
vec3 smog_colour(vec3 dir, vec4 z) {
	float up = clamp(dir.y, 0.0, 1.0);
	vec3 hor = zone_mix(z, vec3(0.36, 0.285, 0.200), vec3(0.172, 0.182, 0.128), vec3(0.0));
	vec3 mid = zone_mix(z, vec3(0.205, 0.172, 0.138), vec3(0.050, 0.062, 0.054), vec3(0.0));
	vec3 top = zone_mix(z, vec3(0.085, 0.078, 0.069), vec3(0.021, 0.030, 0.030), vec3(0.0));
	hor *= soot_low.rgb; mid *= mix(soot_low.rgb, soot_high.rgb, 0.5); top *= soot_high.rgb;
	vec3 c = mix(hor, mid, smoothstep(0.0, 0.30, up)); c = mix(c, top, smoothstep(0.22, 0.85, up));
	float s = clamp(dot(normalize(vec3(dir.x, dir.y * 1.4, dir.z)), soot_sun.xyz), 0.0, 1.0);
	vec3 glow = zone_mix(z, vec3(0.84, 0.60, 0.33), vec3(0.21, 0.21, 0.11), vec3(0.0));
	c += glow * soot_glow.rgb * (0.36 * pow(s, 5.0) + 0.34 * pow(s, 26.0));
	c *= mix(1.0, 0.62, smoothstep(0.0, -0.35, dir.y));
	c += sump_haze(dir) * z.z;
	return c + vec3(0.62, 0.66, 0.95) * z.w * (0.35 + 0.65 * up);
}
// Fraction of smog between the eye and a point. Thicker near the ground.
float smog_amount(vec3 cam, vec3 p, vec4 z) {
	float d = distance(cam, p);
	float den = dot(z.xyz, vec3(0.00170, 0.00140, 0.00088)) * soot_low.w;
	float h = mix(1.0, 0.55, smoothstep(10.0, 120.0, p.y - cam.y));
	h = mix(h, 1.6, smoothstep(-6.0, -40.0, p.y - cam.y));
	float x = max(d - 18.0, 0.0) * den * h;
	return 1.0 - exp(-x - x * x * 0.35);
}
vec4 smog(vec3 cam, vec3 p, vec4 z) { return vec4(smog_colour(normalize(p - cam), z), smog_amount(cam, p, z)); }
float hash1(float n) { return fract(sin(n * 12.9898) * 43758.5453); }
float hash2(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }

// Engine light and hull shadow of the eight craft on a surface at p with normal n. vh is the flat view direction, tanv the
// height of the eye over its distance, wob the ripple. Light falls as a pool; a wet surface also draws a streak toward the eye.
void craft_light(vec3 p, vec3 n, vec2 vh, float tanv, vec2 wob, out vec3 pool, out vec3 streak, out float shade) {
	pool = vec3(0.0); streak = vec3(0.0); shade = 1.0;
	for (int i = 0; i < 8; i++) {
		vec4 c = i < 4 ? soot_craft_a[i] : soot_craft_b[i - 4]; if (c.w < 0.0) continue;
		vec3 d = p - c.xyz; float far = dot(d, d); if (far > 67600.0) continue; // 260 m
		vec4 hue = i < 4 ? soot_hue_a[i] : soot_hue_b[i - 4]; vec2 f = vec2(cos(hue.w), sin(hue.w));
		float z = dot(d.xz, f), x = dot(d.xz, vec2(-f.y, f.x)), up = max(-dot(d, n), 0.0), wide = 1.0 + up * 0.22;
		if (abs(z) < 14.0 && abs(x) < 10.0 && up < 14.0) shade *= 1.0 - 0.82 * exp(-(x * x / 5.4 + (z + 0.3) * (z + 0.3) / 13.0) / (wide * wide)) / wide;
		vec3 e = c.xyz - vec3(f.x, 0.0, f.y) * 5.5 - p; float h = max(dot(e, n), 0.35), q = dot(e, e);
		pool += hue.rgb * c.w * h / (q * 0.45 + 2.2) * exp(-q * 0.004);
		float al = dot(e.xz, vh); if (al < 0.8) continue;
		float az = (e.x * vh.y - e.z * vh.x) / al + wob.x, el = log(max(tanv * al / h, 1e-3)) + wob.y, wa = 0.012 + 1.5 / al;
		streak += hue.rgb * c.w * exp(-az * az / (wa * wa) - el * el * 1.6) * (0.35 + 0.65 * exp(-al / 120.0)) * smoothstep(67600.0, 40000.0, far) * smoothstep(0.8, 5.0, al); // eased in, or the wet ends in a hard bright disc at the driver's feet
	}
}
