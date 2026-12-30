shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_opaque;
#include "water_air.gdshaderinc"
#include "water_field.gdshaderinc"
// Arrow above the next gate. Faces the eye and grows with distance so it reads from 400 m.
uniform float u_side = 1.0;
varying float v_d;
varying flat vec4 v_zone;
void vertex() {
	v_zone = soot_view_zone[soot_view(CAMERA_POSITION_WORLD)];
	vec3 o = MODEL_MATRIX[3].xyz; v_d = distance(o, CAMERA_POSITION_WORLD); float s = clamp(v_d / 62.0, 0.8, 5.5); vec3 r = normalize(MODEL_MATRIX[0].xyz);
	float h = water_height(o.xz, 0.0) + 9.2 + s * 1.9 + sin(u_time_s * 5.0) * 0.25 * s;
	// Slides toward the gap a little, beckoning.
	vec3 w = vec3(o.x, h, o.z) + r * (VERTEX.x * s + u_side * (0.5 + 0.5 * sin(u_time_s * 5.0)) * 0.7 * s) + vec3(0, 1, 0) * VERTEX.y * s; MODELVIEW_MATRIX = VIEW_MATRIX; VERTEX = w;
}
void fragment() { ALBEDO = COLOR.rgb * COLOR.rgb * 1.7; FOG = vec4(0.0); }
