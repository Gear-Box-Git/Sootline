shader_type spatial;
// Land between things. COLOR.r = share of city floor, g = share of moor.
#include "world_common.gdshaderinc"
uniform sampler2D grunge : filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 wp; varying vec3 wn; varying flat vec4 zn;
void vertex() { wp = VERTEX; wn = NORMAL; zn = soot_view_zone[soot_view(CAMERA_POSITION_WORLD)]; }
void fragment() {
	vec4 g = texture(grunge, wp.xz / 90.0), g2 = texture(grunge, wp.xz / 17.0);
	vec3 yard = mix(vec3(0.045, 0.038, 0.032), vec3(0.10, 0.082, 0.065), g2.r) * (1.0 - 0.5 * g.a);
	vec2 q = abs(fract(wp.xz / 24.0) - 0.5); yard *= 1.0 - 0.5 * step(0.49, max(q.x, q.y));
	float sl = clamp(wn.y, 0.0, 1.0);
	vec3 moor = mix(vec3(0.030, 0.036, 0.022), vec3(0.088, 0.100, 0.056), g.r * 0.55 + g2.r * 0.45) * (0.35 + 0.8 * sl * sl);
	ALBEDO = yard * COLOR.r + moor * (1.0 - COLOR.r); ROUGHNESS = mix(0.95, 0.35, COLOR.r * g.r); SPECULAR = 0.3;
	FOG = smog(CAMERA_POSITION_WORLD, wp, zn);
}
