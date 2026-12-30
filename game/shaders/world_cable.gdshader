shader_type spatial;
render_mode cull_disabled, unshaded;
// Wires as eye-facing ribbons that never get thinner than a pixel; far ones fade instead of shimmering.
#include "world_common.gdshaderinc"
varying vec3 wp; varying flat vec4 zn; varying float thin;
void vertex() {
	wp = VERTEX; vec3 v = normalize(wp - CAMERA_POSITION_WORLD); vec3 s = normalize(cross(NORMAL, v));
	float d = distance(wp, CAMERA_POSITION_WORLD); float px = d * 1.5 / VIEWPORT_SIZE.y; float r = max(UV.y, px * 0.75); thin = UV.y / r;
	wp += s * r * (UV.x * 2.0 - 1.0); VERTEX = wp; zn = soot_view_zone[soot_view(CAMERA_POSITION_WORLD)];
}
void fragment() {
	ALBEDO = vec3(0.018, 0.016, 0.014); FOG = smog(CAMERA_POSITION_WORLD, wp, zn); FOG.a = 1.0 - (1.0 - FOG.a) * mix(0.35, 1.0, thin);
}
