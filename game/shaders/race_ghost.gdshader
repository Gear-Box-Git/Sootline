shader_type spatial;
// A ghost craft: a pale shell, brightest where the surface turns away. The depth prepass hides its insides, and it writes no shadow.
render_mode unshaded, depth_prepass_alpha, cull_back, shadows_disabled, fog_disabled;
uniform vec3 tint : source_color = vec3(.62, .78, .86);
uniform float strength = 1.0;
varying float high;
void vertex() { high = VERTEX.y; }
void fragment() {
	float rim = pow(1.0 - clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0), 2.2);
	float lines = .86 + .14 * sin(FRAGCOORD.y * 1.4);
	ALBEDO = tint * (.55 + 1.1 * rim);
	ALPHA = clamp((.13 + .62 * rim) * lines, 0.0, .8) * strength;
}
