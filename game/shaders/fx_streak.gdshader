shader_type spatial;
// Sparks, embers, droplets and wind lines: camera-facing ribbons stretched along their own path.
render_mode blend_add, depth_draw_never, cull_disabled, unshaded, fog_disabled, skip_vertex_transform, shadows_disabled;
#include "fx_common.gdshaderinc"
varying flat vec4 tint;
varying flat vec3 info; // life fraction, kind, cold (electric sparks keep their colour)
void vertex() {
	vec4 r0 = row(MODEL_MATRIX, 0), r1 = row(MODEL_MATRIX, 1), r2 = row(MODEL_MATRIX, 2);
	float age = now - r0.w, k = age / max(r1.w, 1e-4), kind = floor(INSTANCE_CUSTOM.x);
	tint = COLOR; info = vec3(k, kind, INSTANCE_CUSTOM.w);
	if (age < 0.0 || k >= 1.0) { VERTEX = vec3(0.0); }
	else {
		vec3 h = travel(r0, r1, r2, INSTANCE_CUSTOM.y, age, 0.35), t;
		if ((kind > 0.5 && kind < 1.5) || kind > 2.5) t = h - r1.xyz * INSTANCE_CUSTOM.z; // wind lines keep their length
		else t = travel(r0, r1, r2, INSTANCE_CUSTOM.y, max(age - INSTANCE_CUSTOM.z, 0.0), 0.35);
		h = (VIEW_MATRIX * vec4(h, 1.0)).xyz; t = (VIEW_MATRIX * vec4(t, 1.0)).xyz;
		vec3 c = mix(t, h, UV.x);
		vec3 side = cross(h - t, (h + t) * 0.5);
		float l = length(side); side = l > 1e-4 ? side / l : vec3(1.0, 0.0, 0.0);
		// Never thinner than about a pixel and a bit, so sparks survive a quarter-screen pane.
		float dist = max(-c.z, 0.05), px = 2.0 * dist / (PROJECTION_MATRIX[1][1] * VIEWPORT_SIZE.y);
		px = abs(px);
		bool wind = kind > 0.5 && kind < 1.5; float w = max(r2.x, px * (wind ? 1.3 : 2.4));
		tint.a *= mix(1.0, r2.x / w, 0.6) * far_fade(dist) * (wind ? smoothstep(4.0, 11.0, dist) : smoothstep(3.0, 8.0, dist)) * smoothstep(3.0, 6.5, max(-max(h.z, t.z), 0.05)); // a streak with one end at the lens would cross the whole picture;
		VERTEX = c + side * (UV.y - 0.5) * w + normalize(h - t + vec3(1e-5)) * (UV.x - 0.5) * w;
	}
	NORMAL = vec3(0.0, 0.0, 1.0);
}
void fragment() {
	float y = clamp(abs(UV.y * 2.0 - 1.0), 0.0, 1.0), body = exp(-y * y * 5.0) * (1.0 - y), a;
	vec3 c = tint.rgb;
	if (info.y < 0.5) { // hot metal: white-yellow head, amber tail, cooling with age
		a = smoothstep(0.0, 0.55, UV.x) * (1.0 - smoothstep(0.55, 1.0, info.x));
		c *= mix(mix(vec3(1.0, 0.42, 0.10), vec3(1.15, 1.0, 0.75), clamp(UV.x * 1.25 - info.x * 0.7, 0.0, 1.0)), vec3(0.9), info.z);
		c *= 1.0 + 1.6 * smoothstep(0.7, 1.0, UV.x) * (1.0 - info.x);
	} else if (info.y < 1.5) { a = sin(UV.x * PI) * smoothstep(0.0, 0.25, info.x) * (1.0 - smoothstep(0.6, 1.0, info.x)); }
	else if (info.y < 2.5) { a = smoothstep(0.0, 0.4, UV.x) * (1.0 - info.x); } // droplets
	else { a = sin(UV.x * PI) * pow(1.0 - info.x, 1.6); } // rocket trail: segments overlap by half
	ALBEDO = c; ALPHA = clamp(a * body * 1.6 * tint.a, 0.0, 1.0);
}
