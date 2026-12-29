shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never, shadows_disabled;
#include "water_air.gdshaderinc"
// Gas flare on an upright card that turns to face the eye. INSTANCE_CUSTOM: r = seed.
varying float v_s; varying float v_d;
void vertex() {
	v_s = INSTANCE_CUSTOM.r * 40.0; vec3 o = MODEL_MATRIX[3].xyz, d = CAMERA_POSITION_WORLD - o; v_d = length(d); vec3 r = normalize(vec3(d.z, 0.0, -d.x)); float s = length(MODEL_MATRIX[0].xyz);
	vec3 w = o + r * VERTEX.x * s + vec3(0.0, 1.0, 0.0) * (VERTEX.y + 0.36) * s; MODELVIEW_MATRIX = VIEW_MATRIX; VERTEX = w;
}
void fragment() {
	float y = 1.0 - UV.y, x = UV.x * 2.0 - 1.0; vec2 p = vec2(x * 1.6, y * 2.2 - TIME * 2.6) + v_s;
	float n = air_fbm(p * 1.6, 3) - 0.45; x += (n * 1.1 + 0.16 * sin(TIME * 5.0 + y * 5.0 + v_s)) * y; x -= y * y * 0.35;
	float w = mix(0.20, 0.34, smoothstep(0.0, 0.3, y)) * (1.0 - smoothstep(0.35, 0.92, y + n * 0.5)); float core = smoothstep(w, w * 0.15, abs(x)) * step(0.02, y);
	float halo = exp(-dot(vec2(UV.x - 0.5, y - 0.34), vec2(UV.x - 0.5, y - 0.34)) * 22.0);
	vec3 c = mix(vec3(1.0, 0.30, 0.05), vec3(1.0, 0.72, 0.28), core) * core * 5.5 + vec3(1.0, 0.42, 0.12) * halo * 0.42 * smoothstep(0.5, 0.2, length(UV - 0.5));
	ALBEDO = c * (1.0 - air_fog(v_d) * 0.55); FOG = vec4(0.0);
}
