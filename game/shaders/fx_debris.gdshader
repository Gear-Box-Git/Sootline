shader_type spatial;
// Tumbling plates, bolts and paint flecks. Lit by the world. Custom w = heat left in the metal.
render_mode cull_disabled, skip_vertex_transform, shadows_disabled;
#include "fx_common.gdshaderinc"
varying flat vec4 tint;
varying flat float heat;
void vertex() {
	vec4 r0 = row(MODEL_MATRIX, 0), r1 = row(MODEL_MATRIX, 1), r2 = row(MODEL_MATRIX, 2);
	float age = now - r0.w, k = age / max(r1.w, 1e-4), seed = fract(INSTANCE_CUSTOM.x);
	tint = COLOR; heat = INSTANCE_CUSTOM.w * pow(max(1.0 - k, 0.0), 2.0);
	if (age < 0.0 || k >= 1.0) { VERTEX = vec3(0.0); NORMAL = vec3(0.0, 0.0, 1.0); }
	else {
		vec3 ax = normalize(vec3(hash1(seed * 91.7) - 0.5, hash1(seed * 37.1) - 0.5, hash1(seed * 11.3) - 0.5) + 1e-3);
		float an = age * mix(5.0, 17.0, hash1(seed * 5.7)) * INSTANCE_CUSTOM.z + seed * 40.0, s = sin(an), c = cos(an);
		vec3 shape = vec3(0.6 + hash1(seed * 3.0) * 0.9, 0.35 + hash1(seed * 7.0) * 0.8, 0.6 + hash1(seed * 13.0) * 1.2);
		vec3 p = VERTEX * shape, n = NORMAL;
		p = p * c + cross(ax, p) * s + ax * dot(ax, p) * (1.0 - c);
		n = n * c + cross(ax, n) * s + ax * dot(ax, n) * (1.0 - c);
		vec3 o = travel(r0, r1, r2, INSTANCE_CUSTOM.y, age, 0.35);
		float size = r2.x * (1.0 - smoothstep(0.8, 1.0, k));
		vec4 vc = VIEW_MATRIX * vec4(o + vec3(0.0, size * 0.3, 0.0), 1.0);
		size *= smoothstep(1.0, 6.0, -vc.z); // nothing big across the lens
		size = max(size, abs(2.0 * vc.z / (PROJECTION_MATRIX[1][1] * VIEWPORT_SIZE.y)) * 1.6 * step(0.01, size));
		VERTEX = vc.xyz + (VIEW_MATRIX * vec4(p * size, 0.0)).xyz; NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
	}
}
void fragment() {
	if (!FRONT_FACING) NORMAL = -NORMAL;
	ALBEDO = tint.rgb; ROUGHNESS = 0.6; METALLIC = 0.2; EMISSION = vec3(1.3, 0.28, 0.04) * heat * heat;
}
