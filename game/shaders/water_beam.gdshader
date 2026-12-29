shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never, shadows_disabled;
#include "water_air.gdshaderinc"
// Two slow arms of light from a lighthouse. UV.x runs from the lamp outward. INSTANCE_CUSTOM: r = seed. One turn takes eleven seconds.
varying vec3 v_w; varying flat vec4 v_zone;
void vertex() {
	v_zone = soot_view_zone[soot_view(CAMERA_POSITION_WORLD)]; vec3 o = MODEL_MATRIX[3].xyz; float s = length(MODEL_MATRIX[0].xyz), a = soot_time * 0.57 + INSTANCE_CUSTOM.r * 40.0, t = VERTEX.x + 0.5;
	vec3 d = vec3(cos(a), 0.035, sin(a)), p = o + d * (UV.x * 2.0 - 1.0) * s; vec3 side = normalize(cross(d, CAMERA_POSITION_WORLD - p) + 1e-5);
	v_w = p + side * VERTEX.y * s * (0.012 + 0.16 * abs(UV.x * 2.0 - 1.0)); MODELVIEW_MATRIX = VIEW_MATRIX; VERTEX = v_w;
}
void fragment() {
	float r = abs(UV.x * 2.0 - 1.0), y = UV.y * 2.0 - 1.0; float a = pow(1.0 - r, 1.6) * exp(-y * y * 4.5) * (1.0 - y * y);
	vec3 v = normalize(v_w - CAMERA_POSITION_WORLD); float dist = length(v_w - CAMERA_POSITION_WORLD);
	ALBEDO = vec3(1.0, 0.86, 0.56) * a * 0.42 * (1.0 - air_fog(dist, v_zone) * 0.7) * smoothstep(6.0, 40.0, dist); FOG = vec4(0.0);
}
