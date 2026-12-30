shader_type spatial;
render_mode cull_back;
#include "water_air.gdshaderinc"
varying vec3 v_w; varying vec3 v_n; varying float v_glow;
varying flat vec4 v_zone;
void vertex() {
	v_zone = soot_view_zone[soot_view(CAMERA_POSITION_WORLD)]; v_w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; v_n = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz); v_glow = COLOR.a; }
void fragment() {
	vec3 a = abs(v_n); vec2 q = a.y > 0.7 ? v_w.xz : (a.x > a.z ? v_w.zy : v_w.xy);
	float dist = length(CAMERA_POSITION_WORLD - v_w), fine = exp(-dist * 0.012);
	float blot = air_fbm(q * 0.16 + 3.0, 3), run = air_fbm(vec2(q.x * 1.1, q.y * 0.07) + 9.0, 3), grit = mix(0.5, air_noise(q * 5.0), fine);
	vec3 paint = COLOR.rgb;
	// Rust eats the paint in patches and bleeds downward; soot lies on top.
	float eaten = smoothstep(0.42, 0.62, blot * 0.7 + run * 0.35 + (grit - 0.5) * 0.25);
	paint = mix(paint, vec3(0.155, 0.062, 0.030) * (0.6 + 0.9 * grit), eaten * 0.62);
	paint *= mix(1.0, 0.42, smoothstep(0.40, 0.66, run) * step(a.y, 0.7)); paint *= 0.72 + 0.5 * grit;
	// Tide band: slick, black-green, with a pale oil line.
	float tide = v_w.y + (run - 0.5) * 2.4; float wet = 1.0 - smoothstep(1.6, 3.4, tide);
	paint = mix(paint, vec3(0.012, 0.020, 0.015), wet * 0.85); paint += vec3(0.05, 0.048, 0.036) * smoothstep(0.5, 0.0, abs(tide - 3.3)) * grit;
	ALBEDO = paint; ROUGHNESS = mix(mix(0.72, 0.9, grit), 0.25, wet); METALLIC = 0.0; SPECULAR = 0.4;
	EMISSION = COLOR.rgb * v_glow * 3.2 * (0.75 + 0.35 * grit);
	vec3 v = normalize(v_w - CAMERA_POSITION_WORLD);
	FOG = vec4(smog_colour(vec3(v.x, max(v.y, 0.0), v.z), v_zone), air_fog(dist, v_zone) * (1.0 - v_glow * 0.45));
}
