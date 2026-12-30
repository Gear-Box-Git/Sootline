shader_type spatial;
render_mode cull_back;
#include "water_air.gdshaderinc"
#include "water_field.gdshaderinc"
// Floating marks ride the same surface as the craft. INSTANCE_CUSTOM: r = blink phase.
varying vec3 v_w; varying float v_glow; varying float v_l;
varying flat vec4 v_zone;
void vertex() {
	v_zone = soot_view_zone[soot_view(CAMERA_POSITION_WORLD)];
	vec3 o = MODEL_MATRIX[3].xyz; vec2 p = o.xz; float h = water_height(p, 0.0);
	vec2 s = vec2(water_height(p + vec2(2.0, 0), 0.0) - water_height(p - vec2(2.0, 0), 0.0), water_height(p + vec2(0, 2.0), 0.0) - water_height(p - vec2(0, 2.0), 0.0)) / 4.0;
	s += vec2(sin(u_time_s * 1.3 + p.x), cos(u_time_s * 1.1 + p.y)) * 0.05;
	vec3 up = normalize(vec3(-s.x, 1.0, -s.y)), r = normalize(cross(up, vec3(0, 0, 1))), f = cross(r, up);
	mat3 m = mat3(r, up, f) * mat3(MODEL_MATRIX);
	v_w = vec3(o.x, h, o.z) + m * VERTEX; v_l = VERTEX.y;
	VERTEX = (inverse(MODEL_MATRIX) * vec4(v_w, 1.0)).xyz; NORMAL = normalize(inverse(mat3(MODEL_MATRIX)) * (m * NORMAL));
	v_glow = COLOR.a * mix(0.35, 1.0, smoothstep(0.1, 0.5, sin(u_time_s * 4.0 + INSTANCE_CUSTOM.r * TAU)));
}
void fragment() {
	float dist = length(CAMERA_POSITION_WORLD - v_w), n = air_fbm(vec2(atan(v_w.x, v_w.z) * 60.0, v_l * 2.0) + v_w.xz, 3);
	// A mark that comes right up to the eye dissolves instead of filling the view.
	if (dist < 5.0 + 5.0 * fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715))))) discard;
	vec3 c = mix(COLOR.rgb, vec3(0.12, 0.05, 0.025), smoothstep(0.5, 0.68, n) * 0.7) * (0.8 + 0.4 * n);
	ALBEDO = mix(c, vec3(0.012, 0.018, 0.014), (1.0 - smoothstep(0.2, 0.9, v_l)) * 0.8); ROUGHNESS = 0.45; SPECULAR = 0.5;
	// A little self light keeps paint readable against the sun.
	EMISSION = COLOR.rgb * (v_glow * 5.0 + 0.16);
	vec3 v = normalize(v_w - CAMERA_POSITION_WORLD); FOG = vec4(smog_colour(vec3(v.x, max(v.y, 0.0), v.z), v_zone), air_fog(dist, v_zone) * (1.0 - COLOR.a * 0.6));
}
