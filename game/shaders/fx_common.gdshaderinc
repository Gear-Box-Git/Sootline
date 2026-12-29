// Shared by all effect shaders. A particle is written once, at birth; the GPU works out where it is now.
// Instance layout (rows of the 3x4 transform): r0 = position, birth. r1 = velocity, life. r2 = size, drag, gravity, ground height.
// Custom: x = kind + seed fraction, y = ground slope along the motion, z = stretch or growth, w = kind-specific.
uniform float now;
uniform float haze = 0.0022;

vec4 row(mat4 m, int r) { return vec4(m[0][r], m[1][r], m[2][r], m[3][r]); }
float hash1(float n) { return fract(sin(n) * 43758.5453); }
vec3 travel(vec4 r0, vec4 r1, vec4 r2, float slope, float t, float bounce) {
	float e = r2.y > 0.01 ? (1.0 - exp(-r2.y * t)) / r2.y : t;
	vec3 d = r1.xyz * e;
	vec3 p = r0.xyz + d;
	p.y -= 0.5 * r2.z * t * t;
	float g = r2.w + slope * length(d.xz);
	if (p.y < g) { float u = g - p.y; p.y = g + max(0.0, bounce * u * (1.0 - 0.3 * u)); }
	return p;
}
float far_fade(float dist) { return exp(-max(dist - 20.0, 0.0) * haze); }
