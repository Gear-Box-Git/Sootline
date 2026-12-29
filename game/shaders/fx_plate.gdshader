shader_type spatial;
// Flat cards placed in the world or facing the camera: rings, flares and halos.
// Custom: x = kind, y = life fraction, z = seed, w = least size in pixels (facing cards only).
render_mode blend_premul_alpha, depth_draw_never, cull_disabled, unshaded, fog_disabled, skip_vertex_transform, shadows_disabled;
#include "fx_common.gdshaderinc"
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
varying flat vec4 tint;
varying flat vec4 info;
void vertex() {
	tint = COLOR; info = INSTANCE_CUSTOM;
	vec3 c = (VIEW_MATRIX * vec4(MODEL_MATRIX[3].xyz, 1.0)).xyz; float dist = max(-c.z, 0.05);
	if (info.x > 5.5) {
		float s = length(MODEL_MATRIX[0].xyz), px = abs(2.0 * dist / (PROJECTION_MATRIX[1][1] * VIEWPORT_SIZE.y));
		s = max(s, info.w * px);
		c *= 1.0 - min(0.6, dist * 0.2) / dist; // step toward the viewer so the source does not hide its own glow
		VERTEX = c + vec3((UV * 2.0 - 1.0) * vec2(1.0, -1.0) * s, 0.0);
		tint.a *= smoothstep(0.8, 3.0, dist);
	} else VERTEX = (VIEW_MATRIX * MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	tint.a *= info.x > 7.5 ? 1.0 : far_fade(dist);
	NORMAL = vec3(0.0, 0.0, 1.0);
}
float ring(float r, float at, float w) { float d = (r - at) / w; return exp(-d * d); }
void fragment() {
	vec2 q = UV * 2.0 - 1.0; float r = length(q), k = info.y, a = 0.0, an = atan(q.y, q.x);
	vec3 col = vec3(0.0);
	if (info.x < 0.5) { // turbo ring: thin hot hoop with a torn outer edge
		float n = texture(noise, vec2(an * 0.318, info.z + k * 0.4)).g;
		float g = ring(r, 0.72, 0.035) * 2.2 + ring(r, 0.72 + n * 0.12, 0.10) * n * 0.9 + smoothstep(0.3, 0.72, r) * step(r, 0.72) * 0.25;
		col = tint.rgb * g * (1.0 - k) * (1.0 - k);
	} else if (info.x < 1.5) { // perfect reflect: hard double hoop with ticks, like a struck dial
		float seg = smoothstep(0.42, 0.46, abs(fract(an * 3.8197) - 0.5) ); // 24 ticks
		float g = ring(r, 0.90, 0.020) * 1.3 + ring(r, 0.72, 0.012) + (1.0 - seg) * smoothstep(0.76, 0.78, r) * (1.0 - smoothstep(0.85, 0.87, r)) * 0.4;
		g += pow(max(1.0 - r, 0.0), 3.0) * (1.0 - k) * 0.5;
		a = clamp(g, 0.0, 1.0) * (1.0 - smoothstep(0.35, 1.0, k)) * tint.a; col = tint.rgb * a; a *= 0.5;
		ALBEDO = col; ALPHA = a;
	} else if (info.x < 2.5) { // rejoin scan: hoop with a fine grid inside
		vec2 g2 = abs(fract(q * 7.0) - 0.5); float grid = smoothstep(0.44, 0.5, max(g2.x, g2.y)) * step(r, 0.9);
		float g = ring(r, 0.90, 0.018) * 1.2 + grid * 0.22 + step(r, 0.9) * 0.06;
		col = tint.rgb * g * sin(clamp(k, 0.0, 1.0) * PI);
	} else if (info.x < 6.5) { // flare: core, wide cross streak and uneven rays
		float rays = texture(noise, vec2(an * 0.6366, info.z)).g; float g = max(1.0 - r, 0.0);
		float s = pow(g, 5.0) * 3.0 + pow(g, 2.0) * smoothstep(0.35, 0.8, rays) * 0.9;
		s += exp(-abs(q.y) * 38.0) * pow(max(1.0 - abs(q.x), 0.0), 2.0) * 1.3;
		col = tint.rgb * s * (1.0 - k) * (1.0 - k * 0.5);
	} else if (info.x < 7.5) { // halo: steady glow
		float g = max(1.0 - r, 0.0); col = tint.rgb * (pow(g, 2.2) * 0.45 + pow(g, 9.0) * 2.4);
	} else { // sky sheet: the cloud lit from inside by a distant strike
		float g = max(1.0 - r, 0.0), n = texture(noise, UV * vec2(0.9, 0.5) + info.z).r;
		col = tint.rgb * g * g * smoothstep(0.25, 0.75, n) * (1.0 - k);
	}
	ALBEDO = info.x > 0.5 && info.x < 1.5 ? col : col * tint.a; ALPHA = a;
}
