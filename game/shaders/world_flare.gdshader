shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled, skip_vertex_transform;
// Upright cards that turn to the eye. INSTANCE_CUSTOM: x kind (0 fire, 1 smoke, 2 steam), y seed, z lean, w density.
#include "world_common.gdshaderinc"
uniform sampler2D grunge : filter_linear_mipmap, repeat_enable;
varying flat vec4 cu; varying flat vec4 zn; varying vec3 wp;
void vertex() {
	cu = INSTANCE_CUSTOM; zn = soot_view_zone[soot_view(CAMERA_POSITION_WORLD)];
	vec3 b = MODEL_MATRIX[3].xyz; float w = length(MODEL_MATRIX[0].xyz), h = length(MODEL_MATRIX[1].xyz);
	vec3 to = CAMERA_POSITION_WORLD - b; vec3 r = normalize(vec3(to.z, 0.0, -to.x) + 1e-4);
	float y = VERTEX.y + 0.5; vec3 wind = vec3(0.8, 0.0, 0.6);
	wp = b + r * VERTEX.x * w * (cu.x > 0.5 ? 0.35 + 1.0 * y : 1.0) + vec3(0.0, y * h, 0.0) + wind * cu.z * h * y * y;
	if (cu.x < 0.5) wp += wind * sin(soot_time * 3.0 + cu.y * 20.0 + y * 2.0) * 0.10 * h * y;
	VERTEX = (VIEW_MATRIX * vec4(wp, 1.0)).xyz;
}
void fragment() {
	vec2 u = vec2(UV.x * 2.0 - 1.0, 1.0 - UV.y); float t = soot_time; vec4 fg = smog(CAMERA_POSITION_WORLD, wp, zn);
	if (cu.x < 0.5) {
		float n = texture(grunge, vec2(UV.x * 0.22 + cu.y, u.y * 0.20 - t * 0.50)).r * 0.65 + texture(grunge, vec2(UV.x * 0.5 - cu.y, u.y * 0.45 - t * 0.95)).r * 0.35;
		float wd = mix(0.16, 0.62, smoothstep(0.0, 0.35, u.y)) * (1.0 - 0.75 * smoothstep(0.35, 1.0, u.y));
		float x = u.x + (n - 0.5) * 1.1 * u.y; float a = smoothstep(1.0, 0.45, abs(x) / wd) * smoothstep(1.0, 0.62, u.y + (0.6 - n) * 0.9) * smoothstep(0.0, 0.04, u.y);
		vec3 c = mix(vec3(1.0, 0.20, 0.03), vec3(1.0, 0.62, 0.18), smoothstep(0.35, 0.95, a * (1.2 - u.y * 0.5))) * 5.0;
		c = mix(c, fg.rgb * 1.6, fg.a * 0.42); ALBEDO = c * a; ALPHA = a * 0.85;
	} else {
		float n = texture(grunge, vec2(UV.x * 0.35 + cu.y, u.y * 0.55 - t * 0.022)).r * 0.6 + texture(grunge, vec2(UV.x * 0.9 - cu.y, u.y * 1.4 - t * 0.05)).r * 0.4;
		float a = smoothstep(1.0, 0.15, abs(u.x)) * smoothstep(0.28, 0.72, n) * smoothstep(0.0, 0.06, u.y) * (1.0 - smoothstep(0.35, 1.0, u.y)) * cu.w;
		vec3 c = cu.x < 1.5 ? vec3(0.055, 0.045, 0.037) : fg.rgb * 1.10 + 0.02;
		c = mix(c, fg.rgb, fg.a * 0.9); a *= 1.0 - fg.a * 0.55; ALBEDO = c * a; ALPHA = a;
	}
}
