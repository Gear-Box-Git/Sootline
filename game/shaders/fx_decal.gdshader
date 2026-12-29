shader_type spatial;
// Light and marks thrown onto whatever is already drawn: road, barriers, wave. Reads depth, so it follows any slope.
// Custom: x = kind, y = life fraction, z = seed, w = height of the light above the surface.
render_mode blend_premul_alpha, depth_draw_never, depth_test_disabled, cull_front, unshaded, fog_disabled, shadows_disabled;
#include "fx_common.gdshaderinc"
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
varying flat vec4 tint;
varying flat vec4 info;
varying flat mat4 inv;
varying flat vec3 up_w;
varying flat vec3 centre_w;
void vertex() { tint = COLOR; info = INSTANCE_CUSTOM; inv = inverse(MODEL_MATRIX); up_w = normalize(MODEL_MATRIX[1].xyz); centre_w = MODEL_MATRIX[3].xyz; }
void fragment() {
	float d = texture(depth_tex, SCREEN_UV).r; vec4 vp = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, d, 1.0); vp.xyz /= vp.w;
	vec3 w = (INV_VIEW_MATRIX * vec4(vp.xyz, 1.0)).xyz; vec3 p = (inv * vec4(w, 1.0)).xyz * 2.0; // -1..1
	if (max(abs(p.x), max(abs(p.y), abs(p.z))) > 1.0) discard;
	float r = length(p.xz), k = info.y, edge = 1.0 - smoothstep(0.55, 1.0, abs(p.y)), fade = far_fade(-vp.z);
	vec3 col = vec3(0.0); float a = 0.0;
	float low = 1.0 - smoothstep(0.35, 0.8, abs(dot(w - centre_w, up_w))); // hulls hover above this and stay clean
	if (info.x < 0.5) { // shock ring: bright front, dust drawn in behind it
		float n = texture(noise, p.xz * 0.6 + info.z).r, at = 0.94 * (1.0 - pow(1.0 - k, 2.5));
		float f = (r - at) / (0.035 + 0.05 * k), front = exp(-f * f), wake = smoothstep(at - 0.45, at, r) * step(r, at) * n;
		float e = pow(1.0 - k, 1.6);
		col = tint.rgb * (front * 1.5 + wake * 0.5) * e; a = (front * 0.3 + wake * 0.45) * e; col *= low; a *= low;
	} else if (info.x < 1.5) { // pool of light, plus the long streak a wet road throws back at the viewer
		float g = max(1.0 - r, 0.0); vec3 V = normalize(INV_VIEW_MATRIX[3].xyz - w), L = normalize(centre_w + up_w * info.w - w), H = normalize(V + L);
		float wet = low * pow(max(dot(up_w, H), 0.0), 220.0) * smoothstep(0.0, 0.4, g);
		col = tint.rgb * (g * g * 0.5 * mix(0.35, 1.0, low) + wet * 1.3) * (0.75 + 0.5 * texture(noise, w.xz * 0.05).r);
	} else { // scorch
		float n = texture(noise, p.xz * 0.35 + info.z).r; a = smoothstep(0.35, 0.8, (1.0 - r) + (n - 0.5) * 0.9) * (1.0 - smoothstep(0.6, 1.0, k)) * 0.7;
		col = vec3(0.012, 0.010, 0.009) * a + vec3(1.6, 0.35, 0.05) * smoothstep(0.55, 0.9, n) * a * pow(max(1.0 - k * 5.0, 0.0), 2.0); col *= low; a *= low;
	}
	ALBEDO = col * tint.a * edge * fade; ALPHA = clamp(a * tint.a * edge * fade, 0.0, 1.0);
}
