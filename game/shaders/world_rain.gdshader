shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled, skip_vertex_transform;
// One mesh serves every view: drops wrap in a box around whichever camera is drawing and stretch along the motion that camera sees.
#include "world_common.gdshaderinc"
uniform float density = 1.0; uniform float heavy = 1.0;
varying float a; varying vec3 tint;
void vertex() {
	int v = soot_view(CAMERA_POSITION_WORLD); vec3 cv = soot_view_vel[v].xyz; vec4 z = soot_view_zone[v];
	vec3 fall = vec3(-7.0, -34.0, 4.0); vec3 box = vec3(34.0, 22.0, 34.0);
	vec3 ahead = CAMERA_POSITION_WORLD - INV_VIEW_MATRIX[2].xyz * 12.0;
	vec3 p = mod(CUSTOM0.xyz * box + fall * soot_time - ahead, box) - box * 0.5 + ahead;
	vec3 rel = fall - cv; vec3 st = rel * 0.0065; st *= min(1.0, 0.75 / length(st));
	vec3 q = p + st * VERTEX.y; vec3 view = normalize(q - CAMERA_POSITION_WORLD); vec3 s = normalize(cross(st, view) + 1e-5);
	float d = distance(q, CAMERA_POSITION_WORLD); float w = max(0.004, d * 0.00075); q += s * VERTEX.x * w;
	a = (UV2.x < density ? 1.0 : 0.0) * smoothstep(1.2, 4.0, d) * (1.0 - smoothstep(12.0, 24.0, d)) * 0.26 * heavy * (1.0 - 0.85 * z.z);
	// Few drops cross the middle of the view, where the driver looks.
	vec4 cp = PROJECTION_MATRIX * VIEW_MATRIX * vec4(q, 1.0); a *= mix(0.12, 1.0, smoothstep(0.18, 0.85, length(cp.xy / max(cp.w, 0.01))));
	tint = smog_colour(vec3(0.0, 0.25, 1.0), z) * 1.6 + 0.10; VERTEX = (VIEW_MATRIX * vec4(q, 1.0)).xyz;
}
void fragment() { ALBEDO = tint; ALPHA = a * (1.0 - abs(UV.y * 2.0 - 1.0)); }
