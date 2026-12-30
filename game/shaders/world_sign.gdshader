shader_type spatial;
render_mode cull_disabled;
// Painted signs from the atlas. INSTANCE_CUSTOM: cell, light, flip u.
#include "world_common.gdshaderinc"
uniform sampler2D atlas : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
varying vec3 wp; varying flat vec4 cu; varying flat vec4 zn;
void vertex() { VERTEX *= grown(MODEL_MATRIX[3].xyz, CAMERA_POSITION_WORLD); wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; cu = INSTANCE_CUSTOM; zn = soot_view_zone[soot_view(CAMERA_POSITION_WORLD)]; }
void fragment() {
	vec2 u = UV; if (cu.z > 0.5) u.x = 1.0 - u.x;
	float c = floor(cu.x + 0.5);
	vec3 t = texture(atlas, (vec2(mod(c, 4.0), floor(c / 4.0)) + clamp(u, 0.004, 0.996)) / vec2(4.0, 8.0)).rgb;
	if (!FRONT_FACING) t = vec3(0.05, 0.042, 0.035);
	ALBEDO = t; ROUGHNESS = 0.6; EMISSION = t * cu.y * soot_lamp.w * (0.75 + 0.5 * u.y);
	FOG = smog(CAMERA_POSITION_WORLD, wp, zn); FOG.a *= 1.0 - 0.3 * min(cu.y, 1.0);
}
