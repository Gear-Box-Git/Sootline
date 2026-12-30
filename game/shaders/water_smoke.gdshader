shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
#include "water_air.gdshaderinc"
// One long card per plume, leaning with the wind. UV.y = 1 at the source.
varying vec3 v_w; varying float v_s;
varying flat vec4 v_zone;
void vertex() {
	v_zone = soot_view_zone[soot_view(CAMERA_POSITION_WORLD)];
	v_s = INSTANCE_CUSTOM.r * 53.0; vec3 o = MODEL_MATRIX[3].xyz; float s = length(MODEL_MATRIX[0].xyz), t = VERTEX.y + 0.5; vec3 wind = normalize(vec3(-0.9, 0.0, 0.45));
	vec3 axis = o + (wind * (t * t * 0.75 + t * 0.25) + vec3(0, 1, 0) * (t * 0.95 - t * t * 0.35)) * s;
	vec3 along = normalize(wind * (1.5 * t + 0.25) + vec3(0, 1, 0) * (0.95 - 0.7 * t)), side = normalize(cross(along, CAMERA_POSITION_WORLD - axis));
	v_w = axis + side * VERTEX.x * s * mix(0.035, 0.52, pow(t, 0.8)); MODELVIEW_MATRIX = VIEW_MATRIX; VERTEX = v_w;
}
void fragment() {
	float t = 1.0 - UV.y, x = UV.x * 2.0 - 1.0; vec2 q = vec2(x * (0.5 + t), pow(t, 0.7) * 4.5 - TIME * 0.16) + v_s;
	float n = air_fbm(q * 1.5, 4), m = air_fbm(q * 3.6 + n * 1.4, 3); float d = smoothstep(1.0, 0.0, abs(x) + (n - 0.45) * 1.3);
	float a = d * smoothstep(0.18, 0.52, n * 0.6 + m * 0.5) * (1.0 - smoothstep(0.35, 1.0, t)) * smoothstep(0.0, 0.05, t);
	vec3 v = normalize(v_w - CAMERA_POSITION_WORLD); float dist = length(v_w - CAMERA_POSITION_WORLD), lit = pow(max(dot(v, SUN), 0.0), 4.0);
	vec3 c = mix(vec3(0.030, 0.034, 0.031), vec3(0.24, 0.18, 0.10), lit * 0.8) * (0.7 + m * 0.7); ALBEDO = mix(c, smog_colour(v, v_zone), air_fog(dist, v_zone) * 0.75); ALPHA = min(a * 1.25, 0.9) * (1.0 - air_fog(dist, v_zone) * 0.5); FOG = vec4(0.0);
}
