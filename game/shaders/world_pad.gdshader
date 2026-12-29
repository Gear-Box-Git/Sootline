shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled, skip_vertex_transform;
// Pick-ups. INSTANCE_CUSTOM: kind (0 Slug, 1 Hound, 2 Turbo), ready 0..1, 1 = standing icon or 0 = floor plate, phase.
#include "world_common.gdshaderinc"
varying flat vec4 cu; varying float fade;
void vertex() {
	cu = INSTANCE_CUSTOM; vec3 c = MODEL_MATRIX[3].xyz;
	if (cu.z > 0.5) {
		vec3 to = CAMERA_POSITION_WORLD - c; vec3 r = normalize(vec3(to.z, 0.0, -to.x) + 1e-4); float s = length(MODEL_MATRIX[0].xyz);
		vec3 up = MODEL_MATRIX[1].xyz; vec3 w = c + r * VERTEX.x * s + up * (VERTEX.y + 0.06 * sin(soot_time * 3.0 + cu.w)) ;
		VERTEX = (VIEW_MATRIX * vec4(w, 1.0)).xyz;
	} else VERTEX = (VIEW_MATRIX * MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	// The icon goes as the craft takes it, before it can fly through the eye.
	fade = (cu.z > 0.5 ? smoothstep(5.0, 15.0, distance(CAMERA_POSITION_WORLD, c)) : 1.0) * (1.0 - 0.7 * smog_amount(CAMERA_POSITION_WORLD, c, soot_view_zone[soot_view(CAMERA_POSITION_WORLD)]));
}
float seg(vec2 p, vec2 a, vec2 b) { vec2 pa = p - a, ba = b - a; return length(pa - ba * clamp(dot(pa, ba) / dot(ba, ba), 0.0, 1.0)); }
float shape(vec2 p, float k) {
	if (k < 0.5) { // Slug: one fat dart
		float b = max(abs(p.x) - 0.20, abs(p.y + 0.22) - 0.40); float h = max(abs(p.x) * 0.9 + (p.y - 0.18) * 0.62 - 0.36, 0.18 - p.y); return min(b, h);
	}
	if (k < 1.5) { // Hound: a ring that hunts, with four teeth
		float r = abs(length(p) - 0.52) - 0.09; vec2 q = abs(p); float t = min(max(q.x - 0.08, abs(q.y - 0.72) - 0.22), max(q.y - 0.08, abs(q.x - 0.72) - 0.22));
		return min(min(r, t), length(p) - 0.16);
	}
	float a = min(seg(vec2(abs(p.x), p.y), vec2(0.0, 0.72), vec2(0.62, 0.12)), min(seg(vec2(abs(p.x), p.y), vec2(0.0, 0.22), vec2(0.62, -0.38)), seg(vec2(abs(p.x), p.y), vec2(0.0, -0.28), vec2(0.62, -0.88)))); return a - 0.12; // Turbo: three chevrons
}
void fragment() {
	vec2 p = vec2(UV.x * 2.0 - 1.0, 1.0 - UV.y * 2.0) * 1.12; float k = cu.x; float d = shape(p, k); float w = fwidth(p.x) + 0.01;
	vec3 c = k < 0.5 ? vec3(1.0, 0.62, 0.12) : (k < 1.5 ? vec3(0.42, 0.68, 1.0) : vec3(1.0, 0.16, 0.05));
	float fill = 1.0 - smoothstep(-w, w, d); float glow = exp(-max(d, 0.0) * 6.0) * 0.40; float edge = 1.0 - smoothstep(0.02, 0.05 + w, abs(d));
	float box = max(abs(p.x), abs(p.y)); float vig = 1.0 - smoothstep(0.86, 1.10, box);
	float a = fill * 1.5 + glow + edge * 0.6;
	if (cu.z < 0.5) { float fr = 1.0 - smoothstep(0.03, 0.05 + w, abs(box - 0.98)); a = a * 0.85 * vig + fr * 0.9 + 0.10 * vig; float run = fract(p.y * 0.5 - soot_time * 1.4); a *= 0.8 + 0.5 * run; }
	else a *= vig;
	float ready = cu.y; float dead = cu.z < 0.5 ? 0.10 : 0.0;
	ALBEDO = c * a * fade * mix(dead, 2.1, ready);
}
