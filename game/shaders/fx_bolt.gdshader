shader_type spatial;
// One ribbon per instance between two points. r0 = A, seed. r1 = B, width. r2 = jitter in metres, reveal 0..1, taper, mode.
// Mode 0 lightning, 1 steady tether with running dashes. Custom: x = brightness of the core, yzw = bow direction.
render_mode blend_add, depth_draw_never, cull_disabled, unshaded, fog_disabled, skip_vertex_transform, shadows_disabled;
#include "fx_common.gdshaderinc"
varying flat vec4 tint;
varying flat vec4 info;
varying float along;
varying float near;
float zig(float t, float f, float s) { float x = t * f, i = floor(x); return mix(hash1(i * 12.989 + s), hash1((i + 1.0) * 12.989 + s), x - i) * 2.0 - 1.0; }
vec3 path(vec3 a, vec3 b, float t, vec4 r2, float seed, vec3 bow) {
	vec3 d = b - a; float l = max(length(d), 1e-3); vec3 f = d / l;
	vec3 s = normalize(cross(f, abs(f.y) > 0.9 ? vec3(1.0, 0.0, 0.0) : vec3(0.0, 1.0, 0.0))), u = cross(s, f);
	float w = min(t, 1.0 - t) * 5.0; w = min(w, 1.0);
	float x = zig(t, 5.0, seed) + zig(t, 11.0, seed + 3.1) * 0.55 + zig(t, 27.0, seed + 7.7) * 0.28;
	float y = zig(t, 4.0, seed + 11.3) + zig(t, 13.0, seed + 17.9) * 0.5 + zig(t, 25.0, seed + 23.1) * 0.28;
	return a + d * t + (s * x + u * y) * r2.x * w + bow * 4.0 * t * (1.0 - t);
}
void vertex() {
	vec4 r0 = row(MODEL_MATRIX, 0), r1 = row(MODEL_MATRIX, 1), r2 = row(MODEL_MATRIX, 2);
	tint = COLOR; info = vec4(r2.w, INSTANCE_CUSTOM.x, r0.w, 0.0);
	float t = min(UV.x, r2.y), e = 0.016; vec3 bow = INSTANCE_CUSTOM.yzw;
	vec3 p = (VIEW_MATRIX * vec4(path(r0.xyz, r1.xyz, t, r2, r0.w, bow), 1.0)).xyz;
	vec3 q = (VIEW_MATRIX * vec4(path(r0.xyz, r1.xyz, min(t + e, 1.0), r2, r0.w, bow), 1.0)).xyz;
	vec3 o = (VIEW_MATRIX * vec4(path(r0.xyz, r1.xyz, max(t - e, 0.0), r2, r0.w, bow), 1.0)).xyz;
	vec3 side = cross(q - o, p); float l = length(side); side = l > 1e-4 ? side / l : vec3(1.0, 0.0, 0.0);
	float dist = max(-p.z, 0.05), px = abs(2.0 * dist / (PROJECTION_MATRIX[1][1] * VIEWPORT_SIZE.y));
	// The ribbon is six times wider than the core: the rest is glow.
	float w = max(r1.w * mix(1.0, 1.0 - UV.x, r2.z), px * 1.1) * 6.0;
	// Where a kink folds toward the eye the ribbon narrows, or its glow would open into a flat sheet. Close to the lens it fades.
	w = min(w, l / max(length(p), 0.1) * 1.4 + r1.w * 2.0); near = smoothstep(2.0, 6.5, length(p));
	along = UV.x * distance(r0.xyz, r1.xyz);
	tint.a *= UV.x > r2.y + 0.04 ? 0.0 : 1.0;
	VERTEX = p + side * (UV.y - 0.5) * w; NORMAL = vec3(0.0, 0.0, 1.0);
}
void fragment() {
	float y = clamp(abs(UV.y * 2.0 - 1.0), 0.0, 1.0); vec3 c; float g;
	if (info.x < 0.5) {
		float core = 1.0 - smoothstep(0.10, 0.22, y), halo = pow(1.0 - y, 2.4);
		c = vec3(1.0, 0.98, 1.0) * core * info.y + tint.rgb * halo;
	} else {
		float dash = smoothstep(0.25, 0.4, abs(fract(along * 0.45 - now * 2.0) - 0.5));
		float edge = exp(-pow((y - 0.55) * 9.0, 2.0)); c = tint.rgb * (edge + (1.0 - smoothstep(0.1, 0.25, y)) * dash * 1.6 + (1.0 - y) * 0.15) * info.y;
	}
	ALBEDO = c * tint.a * near; ALPHA = 1.0;
}
