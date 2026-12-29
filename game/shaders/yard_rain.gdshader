shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, shadows_disabled, fog_disabled;
// Falling streaks in a fixed box over the street. NORMAL carries the seed.
uniform vec3 box = vec3(40.0, 14.0, 26.0);
uniform vec3 colour = vec3(0.60, 0.55, 0.48);
varying float a;
void vertex() {
	vec3 s = CUSTOM0.xyz; float v = 13.0 + 5.0 * s.x;
	vec3 p = vec3((s.x - 0.5) * box.x, fract(s.y - TIME * v / box.y) * box.y, (s.z - 0.5) * box.z);
	vec3 w = (MODEL_MATRIX * vec4(p, 1.0)).xyz; vec3 to = normalize(CAMERA_POSITION_WORLD - w);
	vec3 dir = normalize(vec3(0.10, -1.0, 0.03)); vec3 side = normalize(cross(dir, to));
	float d = distance(CAMERA_POSITION_WORLD, w);
	w += dir * VERTEX.y * 0.55 + side * VERTEX.x * max(0.006, d * 0.0009);
	POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(w, 1.0);
	a = (0.10 + 0.16 * fract(s.x * 7.3)) * smoothstep(1.0, 3.0, d);
}
void fragment() { ALBEDO = colour; ALPHA = a * (1.0 - abs(UV.x * 2.0 - 1.0)); }
