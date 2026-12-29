shader_type spatial;
render_mode cull_disabled;
// Yard 9. COLOR.rgb = square root of paint, COLOR.a = rust. UV = metres. UV2 = lightmap, or x = glow where nothing is baked.
uniform sampler2D grunge : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D light : filter_linear, repeat_disable;
uniform float baked = 1.0;       // 0 for the skyline and the lamps
uniform float power = 2.0;       // what white means in the lightmap
uniform vec3 key = vec3(1.0);    // dims the baked bounce with the lamp
uniform float wet = 0.0;         // the street is wet
varying vec3 wp; varying vec3 wn;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = normalize(MODEL_NORMAL_MATRIX * NORMAL); }
void fragment() {
	vec3 paint = COLOR.rgb * COLOR.rgb;
	if (baked < 0.5) {
		// Towers sink into lit smog. Lamps sit close, so the smog leaves them alone.
		float d = distance(CAMERA_POSITION_WORLD, wp); float haze = 1.0 - exp(-max(d - 14.0, 0.0) * 0.013);
		vec3 smog = mix(vec3(0.120, 0.078, 0.044), vec3(0.030, 0.024, 0.020), smoothstep(-0.05, 0.55, normalize(wp - CAMERA_POSITION_WORLD).y));
		ALBEDO = vec3(0.0); ROUGHNESS = 1.0; SPECULAR = 0.0; EMISSION = mix(paint * (UV2.x * 1.5 + 0.02), smog, haze * (UV2.x > 0.01 ? 0.55 : 1.0));
	} else {
		bool ground = wn.y > 0.9 && wp.y < 0.03;
		vec2 uv = ground ? wp.xz : UV;
		vec4 g = texture(grunge, uv / 7.0), f = texture(grunge, uv / 1.9 + 0.37), h = texture(grunge, uv / 0.53 + 0.11);
		vec3 c = paint * (0.55 + 0.65 * g.r) * (0.80 + 0.40 * f.g);
		float side = 1.0 - smoothstep(0.4, 0.7, abs(wn.y));
		c *= 1.0 - 0.5 * texture(grunge, vec2(dot(wp.xz, vec2(1.0)), wp.y) / 9.0).b * side;
		float r = smoothstep(1.02 - COLOR.a, 1.16 - COLOR.a, f.a * 0.38 + g.r * 0.52 + h.r * 0.18);
		vec3 rust = mix(vec3(0.050, 0.020, 0.011), vec3(0.235, 0.078, 0.024), smoothstep(0.2, 0.8, f.r * 0.6 + h.g * 0.4));
		float rough = 0.62;
		if (ground) {
			// Oil, water and the ghosts of old leaks.
			float oil = smoothstep(0.62, 0.74, texture(grunge, uv / 5.3 + 0.6).r * 0.8 + 0.25 * f.r);
			c = mix(c, c * 0.30, oil * 0.75); c = mix(c, rust, r * 0.62);
			float pud = smoothstep(0.60 - 0.12 * wet, 0.66 - 0.10 * wet, texture(grunge, uv / 13.0 + 0.23).r) * (wn.y > 0.98 ? 1.0 : 0.0);
			rough = mix(0.50 - 0.12 * f.r, 0.30, max(oil, wet * 0.6)); c *= 1.0 - 0.35 * max(pud, wet * 0.6); rough = mix(rough, 0.05, pud * (0.6 + 0.4 * wet));
			SPECULAR = 0.5;
		} else { c = mix(c, rust, r * 0.85); rough = mix(0.55, 0.88, r); }
		vec3 l = texture(light, UV2).rgb; l *= l * power;
		ALBEDO = c; ROUGHNESS = rough; EMISSION = c * l * key;
	}
	FOG = vec4(0.0);
}
