shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled, skip_vertex_transform;
// Camera-facing glow around lamps. COLOR = light. INSTANCE_CUSTOM: energy, blink rate, phase, minimum pixel share.
#include "world_common.gdshaderinc"
varying flat vec4 cu; varying float fade;
void vertex() {
	vec3 c = MODEL_MATRIX[3].xyz; float s = length(MODEL_MATRIX[0].xyz); float d = distance(c, CAMERA_POSITION_WORLD); s = max(s, d * INSTANCE_CUSTOM.w);
	vec4 v = VIEW_MATRIX * vec4(c, 1.0); v.xy += VERTEX.xy * s; v.xyz *= 1.0 - min(1.2 / d, 0.3); VERTEX = v.xyz;
	cu = INSTANCE_CUSTOM; vec4 z = soot_view_zone[soot_view(CAMERA_POSITION_WORLD)];
	fade = (1.0 - smog_amount(CAMERA_POSITION_WORLD, c, z) * 0.80) * smoothstep(1.5, 9.0, d) * grown(c, CAMERA_POSITION_WORLD);
	if (cu.y > 0.0) fade *= smoothstep(0.35, 0.65, 0.5 + 0.5 * sin(soot_time * cu.y * 6.283 + cu.z * 6.283));
}
void fragment() {
	float r = length(UV - 0.5) * 2.0; float a = max(0.0, 1.0 - r);
	ALBEDO = COLOR.rgb * cu.x * fade * (a * a * 0.35 + pow(a, 7.0) * 1.6);
}
