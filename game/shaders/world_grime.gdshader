shader_type spatial;
// Metal, concrete and brick. COLOR = paint (vertex times instance); COLOR.a 0 = lamp.
// INSTANCE_CUSTOM: rust 0..1, lamp energy, readability glow, gloss (below 0: earth, never wet).
render_mode cull_back;
#include "world_common.gdshaderinc"
uniform sampler2D grunge : filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 wp; varying vec3 wn; varying flat vec4 cu; varying flat vec4 zn;
void vertex() {
	if (!IN_SHADOW_PASS) VERTEX *= grown(MODEL_MATRIX[3].xyz, CAMERA_POSITION_WORLD);
	wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = normalize(MODEL_NORMAL_MATRIX * NORMAL);
	cu = INSTANCE_CUSTOM; zn = soot_view_zone[soot_view(CAMERA_POSITION_WORLD)];
}
void fragment() {
	vec3 a = abs(wn); vec2 uv = a.y > 0.62 ? wp.xz : (a.x > a.z ? wp.zy : wp.xy);
	vec4 g = texture(grunge, uv / 11.0), g2 = texture(grunge, uv / 2.9 + 0.37);
	vec3 col = COLOR.rgb * (0.62 + 0.55 * g.r) * (0.84 + 0.32 * g2.g);
	float vert = 1.0 - smoothstep(0.4, 0.7, a.y);
	col *= 1.0 - 0.55 * g.b * vert;
	float r = smoothstep(1.05 - cu.x, 1.25 - cu.x, g2.a * 0.45 + g.r * 0.65 + 0.12 * g2.r);
	col = mix(col, vec3(0.115, 0.043, 0.020) * (0.40 + 1.1 * g2.r), r * 0.88);
	float wet = smoothstep(0.55, 0.95, wn.y) * step(0.0, cu.w);
	ALBEDO = col * mix(1.0, 0.72, wet);
	ROUGHNESS = mix(mix(0.78, 0.92, r), 0.24, max(wet * 0.8, max(cu.w, 0.0))); SPECULAR = 0.5;
	float lamp = 1.0 - COLOR.a;
	EMISSION = COLOR.rgb * lamp * cu.y + col * cu.z;
	FOG = smog(CAMERA_POSITION_WORLD, wp, zn);
	FOG.a *= 1.0 - 0.35 * lamp;
}
