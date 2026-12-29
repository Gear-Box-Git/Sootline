// The shader's copy of WaterField.Height: BaseY + cap*tanh((grid + swell)/cap) + walls. Keep in step with WaterField.cs.
uniform sampler2DArray u_grid : filter_linear, repeat_disable; // r = metres, g = foam. 8x8 tiles of 128 texels, each with a one-texel border.
uniform vec2 u_origin;
uniform float u_cell = 2.0;
uniform float u_base = 0.0;
uniform float u_cap = 5.5;
uniform float u_time_s = 0.0;
uniform float u_swell = 0.5;
uniform vec4 u_swells[4];
uniform int u_walls = 0;
uniform vec4 u_wall_a[8]; // position xz, direction xz
uniform vec4 u_wall_b[8]; // crest height, thickness, age, sag
uniform float u_wall_half = 13.0;

const float TILE = 128.0;

// Exactly the bilinear blend that physics uses.
float grid_exact(vec2 p) {
	vec2 f = (p - u_origin) / u_cell - 0.5; vec2 fi = floor(f);
	if (fi.x < 0.0 || fi.y < 0.0 || fi.x >= 1023.0 || fi.y >= 1023.0) return 0.0;
	f -= fi; ivec2 i = ivec2(fi), t = i / 128, l = i - t * 128 + 1; int layer = t.y * 8 + t.x;
	float a = texelFetch(u_grid, ivec3(l, layer), 0).r, b = texelFetch(u_grid, ivec3(l + ivec2(1, 0), layer), 0).r;
	float c = texelFetch(u_grid, ivec3(l + ivec2(0, 1), layer), 0).r, d = texelFetch(u_grid, ivec3(l + ivec2(1, 1), layer), 0).r;
	return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}
// Filtered by the hardware: cheaper, for shading only.
vec2 grid_soft(vec2 p) {
	vec2 f = (p - u_origin) / u_cell - 0.5;
	if (f.x < 0.0 || f.y < 0.0 || f.x >= 1023.0 || f.y >= 1023.0) return vec2(0.0);
	vec2 t = floor(f / TILE);
	return textureLod(u_grid, vec3((f - t * TILE + 1.5) / (TILE + 2.0), t.y * 8.0 + t.x), 0.0).rg;
}
// x = height, yz = slope. keep fades waves too short for this distance.
vec3 swell_at(vec2 p, float dist) {
	vec3 r = vec3(0.0);
	for (int i = 0; i < 4; i++) {
		vec4 w = u_swells[i]; float k = TAU / w.z, a = dot(p, w.xy) * k - sqrt(9.8 * k) * u_time_s;
		float keep = 1.0 - smoothstep(w.z * 16.0, w.z * 40.0, dist);
		r += w.w * keep * vec3(sin(a), cos(a) * k * w.xy);
	}
	return r * u_swell;
}
// x = height, y = 0..1 closeness to a crest line, z = metres along the crest, w = signed metres through the wall.
vec4 walls_at(vec2 p) {
	vec4 best = vec4(0.0);
	for (int i = 0; i < u_walls; i++) {
		vec4 w = u_wall_a[i], s = u_wall_b[i]; vec2 d = p - w.xy;
		float along = dot(d, w.zw), across = dot(d, vec2(-w.w, w.z));
		if (abs(along) > s.y * 3.0 || abs(across) > u_wall_half * 1.5) continue;
		float g = exp(-along * along / (s.y * s.y)), ends = 1.0 - smoothstep(u_wall_half * 0.6, u_wall_half * 1.5, abs(across));
		float h = s.x * (1.0 + 0.1 * sin(across * 0.47 + w.x) + 0.05 * sin(across * 1.13 + w.y)) * g * ends;
		if (h > best.x) best = vec4(h, g * ends, across, along);
	}
	return best;
}
float water_height(vec2 p, float dist) {
	float g = grid_exact(p) + swell_at(p, dist).x;
	return u_base + u_cap * tanh(g / u_cap) + walls_at(p).x;
}
