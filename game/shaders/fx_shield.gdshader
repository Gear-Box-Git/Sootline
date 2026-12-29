shader_type spatial;
// Bone-coloured bubble with faint grid lines. Color = hit direction (xyz) and mode: 0 own, 1 perfect reflect, 2 lent to someone else.
// Custom: x = seconds since raised, y = fade, z = seconds since hit, w = charge left 0..1.
render_mode blend_premul_alpha, depth_draw_never, cull_disabled, unshaded, fog_disabled, shadows_disabled;
#include "fx_common.gdshaderinc"
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
varying flat vec4 hit;
varying flat vec4 info;
varying vec3 dir;
void vertex() {
	hit = COLOR; info = INSTANCE_CUSTOM; dir = normalize(VERTEX);
	float s = smoothstep(0.0, 0.14, info.x); s *= 1.0 + 0.10 * sin(clamp(info.x / 0.28, 0.0, 1.0) * PI);
	float w = dot(dir, normalize(hit.xyz + vec3(1e-4))); // the struck side dents, then rings
	s -= 0.10 * exp(-info.z * 7.0) * cos(info.z * 34.0) * smoothstep(0.2, 1.0, w);
	VERTEX *= mix(0.55, 1.0, s) * (hit.w > 0.5 && hit.w < 1.5 ? 1.0 + 0.45 * (1.0 - exp(-info.z * 9.0)) : 1.0);
}
float line(float v, float n) { float x = v * n, f = abs(fract(x) - 0.5), w = max(fwidth(x), 1e-4); return smoothstep(0.5 - w * 1.4, 0.5 - w * 0.4, f) * clamp(0.35 / w, 0.0, 1.0); }
void fragment() {
	vec3 n = normalize(NORMAL), d = normalize(dir); if (!FRONT_FACING) n = -n;
	float f = 1.0 - clamp(abs(dot(n, VIEW)), 0.0, 1.0), rim = pow(f, 2.6);
	float lat = asin(clamp(d.y, -1.0, 1.0)) / PI, lon = atan(d.x, d.z) / TAU;
	float grid = max(line(lat, 18.0), line(lon, 28.0) * smoothstep(0.99, 0.85, abs(d.y)));
	vec3 bone = vec3(0.92, 0.82, 0.66); vec3 green = vec3(0.42, 0.80, 0.45);
	vec3 c = hit.w > 1.5 ? green : bone;
	float a = 0.05 + rim * 0.62 + grid * (0.13 + 0.2 * f);
	float glow = rim * 0.25;
	// Raise: the wall climbs from the road with a bright lip.
	float h = d.y * 0.5 + 0.5, lip = clamp(info.x / 0.16, 0.0, 1.2); a *= smoothstep(lip, lip - 0.08, h);
	glow += exp(-pow((h - lip) * 22.0, 2.0)) * 0.45 * step(lip, 1.19);
	// Hit: rings run out from the point of contact, and the grid lights up under them.
	float ang = acos(clamp(dot(d, normalize(hit.xyz + vec3(1e-4))), -1.0, 1.0)), t = info.z;
	float wave = exp(-pow((ang - t * 6.0) * 5.0, 2.0)) + 0.6 * exp(-pow((ang - t * 6.0 + 0.55) * 7.0, 2.0)), dec = exp(-t * 4.0);
	glow += (wave * (0.7 + grid * 2.0) + exp(-ang * 5.0) * 2.0) * dec; a += wave * dec * 0.35;
	// Running dry: the wall thins into patches. Slow drift, never a strobe.
	float low = smoothstep(0.30, 0.04, info.w), m = texture(noise, vec2(lon * 3.0, lat * 2.0 + now * 0.35)).r;
	float hole = smoothstep(0.62, 0.40, m + (1.0 - low) * 0.6); a *= 1.0 - hole * 0.8; glow = glow * (1.0 - hole * 0.6) + low * smoothstep(0.035, 0.0, abs(m - 0.51)) * 0.4;
	if (hit.w > 0.5 && hit.w < 1.5) { // perfect: the wall goes solid, facets show, and it flies apart
		float facet = max(line(lat, 6.0), line(lon + floor(lat * 6.0 + 0.5) * 0.0625, 8.0)); float b = exp(-t * 5.0);
		c = mix(c, vec3(1.0, 0.96, 0.86), 0.7); a = (0.25 + facet * 0.7 + rim * 0.5) * b; glow = (facet * 1.5 + rim * 0.9) * b;
	}
	float near = smoothstep(0.4, 2.2, -VERTEX.z); a = clamp(a, 0.0, 0.92) * info.y * near * (FRONT_FACING ? 1.0 : 0.45); glow *= info.y * near * (FRONT_FACING ? 1.0 : 0.5);
	ALBEDO = c * (a + glow); ALPHA = a;
}
