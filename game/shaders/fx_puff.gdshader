shader_type spatial;
// Smoke, fire, spray and dust. Premultiplied, so glowing and dark matter share one draw call.
render_mode blend_premul_alpha, depth_draw_never, cull_disabled, unshaded, fog_disabled, skip_vertex_transform, shadows_disabled;
#include "fx_common.gdshaderinc"
uniform sampler2D noise : filter_linear_mipmap, repeat_enable; // r billow, g streaks, b droplets
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform vec3 sun_view_dir_world = vec3(0.4, 0.7, 0.3);
uniform vec3 lit = vec3(0.75, 0.66, 0.54);
uniform vec3 shade = vec3(0.24, 0.21, 0.18);
varying flat vec4 tint;
varying flat vec4 info; // life fraction, kind, seed, w
varying flat vec3 sun_v;
varying flat float radius;
void vertex() {
	vec4 r0 = row(MODEL_MATRIX, 0), r1 = row(MODEL_MATRIX, 1), r2 = row(MODEL_MATRIX, 2);
	float age = now - r0.w, k = age / max(r1.w, 1e-4), kind = floor(INSTANCE_CUSTOM.x), seed = fract(INSTANCE_CUSTOM.x);
	tint = COLOR; info = vec4(k, kind, seed, INSTANCE_CUSTOM.w); radius = 1.0;
	sun_v = normalize((VIEW_MATRIX * vec4(sun_view_dir_world, 0.0)).xyz);
	if (age < 0.0 || k >= 1.0) { VERTEX = vec3(0.0); }
	else {
		vec3 p = travel(r0, r1, r2, INSTANCE_CUSTOM.y, age, 0.0);
		vec3 c = (VIEW_MATRIX * vec4(p, 1.0)).xyz;
		radius = r2.x * (1.0 + INSTANCE_CUSTOM.z * (1.0 - exp(-2.6 * k)) );
		float a = seed * 6.2831 + (seed - 0.5) * age * 1.6; vec2 q = UV * 2.0 - 1.0;
		vec2 stretch = vec2(1.0);
		if (kind > 1.5) { // spray is drawn out along its motion on screen
			vec3 v = (VIEW_MATRIX * vec4(r1.xyz * exp(-r2.y * age) - vec3(0.0, r2.z * age, 0.0), 0.0)).xyz;
			float sp = length(v.xy); if (sp > 0.5) { a = atan(v.y, v.x); stretch = vec2(1.0 + min(sp * 0.05, 1.3), 0.85); }
		}
		q *= stretch; q = vec2(q.x * cos(a) - q.y * sin(a), q.x * sin(a) + q.y * cos(a));
		float dist = max(-c.z, 0.05);
		tint.a *= far_fade(dist) * smoothstep(radius * 0.5 + 0.6, radius * 1.3 + 5.5, dist);
		VERTEX = c + vec3(q * radius, 0.0);
	}
	NORMAL = vec3(0.0, 0.0, 1.0);
}
void fragment() {
	vec2 q = UV * 2.0 - 1.0; float r = length(q), k = info.x;
	float soft_round = 1.0 - smoothstep(0.35, 1.0, r);
	vec2 u = UV * 0.42 + vec2(info.z * 7.31, info.z * 3.77);
	vec3 n = texture(noise, u + vec2(0.0, -k * 0.10)).rgb; float n2 = texture(noise, u * 2.3 + k * 0.08).r;
	float bill = n.r * 0.65 + n2 * 0.35;
	float d = texture(depth_tex, SCREEN_UV).r; vec4 vp = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, d, 1.0);
	float soft = clamp((VERTEX.z - vp.z / vp.w) / (radius * 0.55 + 0.05), 0.0, 1.0);
	vec3 col; float a;
	if (info.y < 0.5) { // smoke and dust
		a = smoothstep(0.30 + k * 0.38, 0.62 + k * 0.3, bill + soft_round * 0.55 - 0.18) * soft_round;
		a *= smoothstep(0.0, 0.08, k) * (1.0 - k) * (1.0 - k * 0.4);
		float l = clamp(dot(normalize(vec3(q + (bill - 0.5) * 1.6, sqrt(max(1.0 - r * r, 0.05)))), sun_v) * 0.55 + 0.45 + (bill - 0.5) * 0.7, 0.0, 1.0);
		col = tint.rgb * mix(shade, lit, l) * 1.5;
		// w = heat still inside the smoke, from fire below it
		col += vec3(1.5, 0.38, 0.06) * info.w * smoothstep(0.45, 0.8, bill) * pow(max(1.0 - k * 3.2, 0.0), 2.0);
		a = clamp(a * tint.a, 0.0, 1.0); col *= a;
	} else if (info.y < 1.5) { // fire: burns away through the noise
		float body = soft_round * 1.25 + bill * 0.9 - 0.55 - k * 1.25;
		float heat = clamp(body * 1.7, 0.0, 1.0);
		a = smoothstep(0.02, 0.22, body) * tint.a;
		vec3 ramp = mix(vec3(0.35, 0.03, 0.005), vec3(1.0, 0.30, 0.04), smoothstep(0.0, 0.4, heat));
		ramp = mix(ramp, vec3(1.0, 0.66, 0.24), smoothstep(0.45, 1.0, heat));
		col = ramp * tint.rgb * (0.32 + 0.62 * heat * heat) * a; a *= mix(0.9, 0.35, heat);
	} else if (info.y < 2.5) { // water: ragged sheets and beads
		float drops = smoothstep(0.35 + k * 0.42, 0.75 + k * 0.2, n.b * 0.75 + n.g * 0.45 + soft_round * 0.42 - 0.15);
		float mist = soft_round * soft_round * (0.35 + bill * 0.4);
		a = mix(drops, mist, clamp(info.w, 0.0, 1.0)) * soft_round * smoothstep(0.0, 0.05, k) * (1.0 - k);
		float l = clamp(0.55 + dot(vec3(q, 0.5), sun_v) * 0.4 + (n.b - 0.5) * 0.5, 0.0, 1.0);
		col = tint.rgb * mix(shade * 1.5, lit * 1.55, l);
		a = clamp(a * tint.a, 0.0, 1.0); col *= a;
	} else { // pure glow
		float g = max(1.0 - r, 0.0); a = 0.0;
		col = tint.rgb * tint.a * (g * g * 0.6 + pow(g, 6.0) * 1.8) * (1.0 - k) * (1.0 - k);
	}
	ALBEDO = col * soft; ALPHA = a * soft;
}
