shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
#include "water_air.gdshaderinc"
varying vec4 v_c; varying vec3 v_w;
varying flat vec4 v_zone;
void vertex() {
	v_zone = soot_view_zone[soot_view(CAMERA_POSITION_WORLD)];
	v_c = INSTANCE_CUSTOM; v_w = MODEL_MATRIX[3].xyz;
	float s = length(MODEL_MATRIX[0].xyz);
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * s, INV_VIEW_MATRIX[1] * s, INV_VIEW_MATRIX[2] * s, MODEL_MATRIX[3]);
}
void fragment() {
	vec2 q = UV * 2.0 - 1.0; float r = dot(q, q);
	// Ragged flecks at birth, soft mist as it falls.
	float n = air_fbm(UV * 4.5 + v_c.yz * 37.0, 3), fleck = smoothstep(0.45, 0.62, air_noise(UV * 15.0 + v_c.zy * 91.0));
	float a = smoothstep(1.0, 0.1, r + (n - 0.45) * 1.5) * mix(0.55 + 0.45 * fleck, 0.5, v_c.x) * (1.0 - v_c.x) * smoothstep(0.0, 0.08, v_c.x);
	vec3 d = normalize(v_w - CAMERA_POSITION_WORLD);
	ALBEDO = vec3(0.62, 0.57, 0.44) * mix(0.55, 1.25, pow(max(dot(d, SUN), 0.0), 3.0)) * (0.6 + 0.5 * n);
	ALPHA = a * 0.8 * v_c.w;
}
