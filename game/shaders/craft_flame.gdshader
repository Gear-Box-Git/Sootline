shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
// One mesh holds every burner. CUSTOM0 = nozzle centre and radius. UV = (angle, distance along). UV2 = (kind, phase). Kinds: 0 flame, 1 white cone, 2 halo.
uniform vec3 colour : source_color = vec3(1., .6, .18);
uniform float throttle = 0.;
uniform float turbo = 0.;
varying flat float kind;
varying float facing;
varying float flick;

void vertex() {
	vec3 c = CUSTOM0.xyz; float r = CUSTOM0.w; kind = UV2.x; float ph = UV2.y;
	flick = .5 + .28 * sin(TIME * 47. + ph * 9.) + .22 * sin(TIME * 83. + ph * 23.);
	float power = throttle * (1. + .75 * turbo);
	if (kind > 1.5) {
		vec3 ctr = (MODELVIEW_MATRIX * vec4(c + vec3(0., 0., .06), 1.)).xyz; float dist = length(ctr);
		float size = r * (2.1 + .8 * turbo + .25 * flick) * (.55 + .45 * throttle) * (1. + clamp((dist - 25.) * .009, 0., 1.6));
		ctr -= normalize(ctr) * min(.25, dist * .1);
		POSITION = PROJECTION_MATRIX * vec4(ctr + vec3(UV - .5, 0.) * 2. * size, 1.);
		facing = clamp(dot(normalize(-ctr), normalize((MODELVIEW_MATRIX * vec4(0., 0., 1., 0.)).xyz)) * 1.6 + .25, 0., 1.);
	} else {
		float t = UV.y, a = UV.x * TAU;
		float len = r * (kind < .5 ? 11.5 + flick * 1.1 : 5.6 + flick * .7) * power * (kind < .5 ? 1. : 1. + .25 * turbo);
		float w = kind < .5 ? r * (.92 + .16 * turbo) * pow(1. - t, .62) * (1. + .16 * sin(t * 9. - TIME * 60. + ph)) * (1. - .12 * t) : r * .60 * (1. - t);
		vec3 p = c + vec3(cos(a) * w, sin(a) * w, t * len + (kind < .5 ? -.02 : -.10));
		// the tail whips a little
		p.x += sin(TIME * 31. + t * 5. + ph) * .05 * r * t * t * 4.; p.y += sin(TIME * 27. + t * 4. + ph * 2.) * .04 * r * t * t * 4.;
		VERTEX = p; vec3 nv = normalize((MODELVIEW_MATRIX * vec4(cos(a), sin(a), .08, 0.)).xyz); vec3 vv = normalize(-(MODELVIEW_MATRIX * vec4(p, 1.)).xyz);
		facing = abs(dot(nv, vv));
	}
}

void fragment() {
	float t = UV.y; vec3 c;
	if (kind > 1.5) {
		float d = length(UV - .5) * 2.; float g = pow(max(1. - d, 0.), 2.6);
		c = mix(colour, vec3(1.), smoothstep(.55, .95, g) * .8) * (g * 1.5 + smoothstep(.5, .3, d) * .22) * facing * (.18 + .82 * throttle);
	} else if (kind > .5) {
		c = mix(vec3(1.), colour, t * t * .45) * smoothstep(.0, .75, facing) * (1. - t * t) * 1.55 * smoothstep(0., .3, throttle);
	} else {
		vec3 deep = colour * colour; float body = pow(facing, 1.5);
		c = mix(mix(colour, vec3(1.), .18), deep, smoothstep(.1, .95, t)) * body * pow(1. - t, .8) * (.62 + .2 * flick + .35 * turbo) * smoothstep(0., .25, throttle);
		c *= .86 + .14 * sin(t * 26. - TIME * 70.);   // shock diamonds, just felt
	}
	ALBEDO = c; ALPHA = 1.;
}
