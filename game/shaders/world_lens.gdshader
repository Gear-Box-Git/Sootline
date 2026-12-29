shader_type canvas_item;
// The lens of one view, applied to its SubViewportContainer: radial blur outside a sharp centre, grade, vignette, grain.
uniform float blur = 0.0; uniform vec2 centre = vec2(0.5, 0.42); uniform float grain = 0.05; uniform vec4 zone = vec4(1.0, 0.0, 0.0, 0.0);
uniform int taps : hint_range(4, 24) = 14; uniform float aspect = 1.78; uniform float grade = 1.0;
float h(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
void fragment() {
	vec2 px = UV / TEXTURE_PIXEL_SIZE; float seed = fract(TIME * 7.13) * 91.0;
	vec3 c = texture(TEXTURE, UV).rgb;
	vec2 d = UV - centre;
	// Sharp zone: an ellipse round the vanishing point, plus the player's own craft low in the middle.
	float r = length(d * vec2(aspect * 0.62, 1.0)); float k = smoothstep(0.17, 0.72, r);
	vec2 own = (UV - vec2(0.5, 0.74)) / vec2(0.21, 0.24); k *= smoothstep(0.55, 1.35, length(own));
	float amt = blur * k;
	if (amt > 0.002) {
		float j = h(px + seed); vec3 acc = vec3(0.0); float ws = 0.0;
		for (int i = 0; i < taps; i++) {
			float t = (float(i) + j) / float(taps); vec3 s = texture(TEXTURE, UV - d * amt * (t - 0.35)).rgb;
			float w = 0.35 + dot(s, vec3(0.6)); acc += s * w; ws += w;   // bright things leave longer streaks, as on film
		}
		c = acc / ws;
	}
	// Grade: lifted warm shadows, soft shoulder, richer reds.
	float l = dot(c, vec3(0.299, 0.587, 0.114));
	vec3 lift = vec3(0.030, 0.021, 0.012) * zone.x + vec3(0.012, 0.020, 0.014) * zone.y + vec3(0.012, 0.021, 0.018) * zone.z;
	vec3 gain = vec3(1.045, 1.0, 0.925) * zone.x + vec3(0.985, 1.02, 0.94) * zone.y + vec3(0.99, 1.01, 0.95) * zone.z;
	vec3 g = mix(vec3(l), c, 1.06); g = g * gain; g = mix(g, g * g * (3.0 - 2.0 * g), 0.28); g += lift * (1.0 - l);
	c = mix(c, g, grade);
	vec2 v = UV - 0.5; c *= 1.0 - 0.62 * pow(dot(v, v) * 1.75, 1.35);
	float n = h(px + seed * 3.7) + h(px * 0.5 + seed * 1.3) - 1.0; c += n * grain * (1.15 - 0.7 * l);
	COLOR = vec4(c, 1.0);
}
