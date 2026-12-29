shader_type spatial;
render_mode blend_premul_alpha, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
// One mesh holds every burner. CUSTOM0 = nozzle centre and radius. UV = (angle, distance along). UV2 = (kind, phase). Kinds: 0 flame, 1 white cone, 2 nozzle disc, ring and halo.
uniform vec3 colour : source_color = vec3(1., .6, .18);
uniform float throttle = 0.;
uniform float turbo = 0.;
varying flat float kind;
varying float facing;
varying float flick;
varying float vdist;

void vertex() {
	vec3 c = CUSTOM0.xyz; float r = CUSTOM0.w; kind = UV2.x; float ph = UV2.y;
	flick = .5 + .28 * sin(TIME * 47. + ph * 9.) + .22 * sin(TIME * 83. + ph * 23.);
	float power = throttle * (1. + .75 * turbo);
	if (kind > 1.5) {
		vec3 ctr = (MODELVIEW_MATRIX * vec4(c + vec3(0., 0., .06), 1.)).xyz; float dist = length(ctr); vdist = dist;
		float size = r * (2.3 + .25 * turbo + .10 * flick) * (.55 + .45 * throttle) * (1. + clamp((dist - 14.) * .018, 0., 3.2));
		ctr -= normalize(ctr) * min(.25, dist * .1);
		POSITION = PROJECTION_MATRIX * vec4(ctr + vec3(UV - .5, 0.) * 2. * size, 1.);
		facing = clamp(dot(normalize(-ctr), normalize((MODELVIEW_MATRIX * vec4(0., 0., 1., 0.)).xyz)) * 2.2 + .15, 0., 1.);
	} else {
		float t = UV.y, a = UV.x * TAU;
		float len = r * (kind < .5 ? 15. + flick * 1.4 : 5.2 + flick * .7) * power * (kind < .5 ? 1. : 1. + .25 * turbo);
		float w = kind < .5 ? r * (.92 + .16 * turbo) * pow(1. - t, .62) * (1. + .16 * sin(t * 9. - TIME * 60. + ph)) * (1. - .12 * t) : r * .50 * (1. - t);
		vec3 p = c + vec3(cos(a) * w, sin(a) * w, t * len + (kind < .5 ? -.02 : -.10));
		// the tail whips a little
		p.x += sin(TIME * 31. + t * 5. + ph) * .05 * r * t * t * 4.; p.y += sin(TIME * 27. + t * 4. + ph * 2.) * .04 * r * t * t * 4.;
		VERTEX = p; POSITION = PROJECTION_MATRIX * MODELVIEW_MATRIX * vec4(p, 1.); vec3 nv = normalize((MODELVIEW_MATRIX * vec4(cos(a), sin(a), .08, 0.)).xyz); vec3 vv = normalize(-(MODELVIEW_MATRIX * vec4(p, 1.)).xyz);
		facing = abs(dot(nv, vv));
	}
}

void fragment() {
	float t = UV.y; vec3 c;
	if (kind > 1.5) {
		float d = length(UV - .5) * 2.; float disc = 1. - smoothstep(.36, .42, d), ring = exp(-pow((d - .425) / .05, 2.)), g = pow(max(1. - d, 0.), 2.4);
		float far = smoothstep(16., 60., vdist); vec3 rich = pow(colour, vec3(1.35));
		c = rich * g * mix(.30, 1.5, far) + mix(rich, vec3(1., .90, .70), .22 * (1. - smoothstep(.0, .36, d))) * disc * mix(.20, 1.0, far) + mix(mix(rich, colour, .5), vec3(1.2, .20, .04), far * .8) * ring * mix(.95, 1.6, far) /* far craft wear a red tail ring round their own colour */;
		c *= facing * (.22 + .78 * throttle);
	} else if (kind > .5) {
		c = mix(vec3(1., .95, .86), colour, smoothstep(.15, 1., t) * .8) * smoothstep(.0, .75, facing) * (1. - t * t) * 1.05 * smoothstep(0., .3, throttle);
	} else {
		vec3 deep = pow(colour, vec3(1.9)) * vec3(1.15, .95, 1.); vec3 hot = pow(colour, vec3(1.1)); float body = pow(facing, 1.5);
		c = mix(hot, deep, smoothstep(.0, .6, t)) * body * pow(1. - t, .8) * (1.05 + .25 * flick + .35 * turbo) * smoothstep(0., .25, throttle);
		c *= .86 + .14 * sin(t * 26. - TIME * 70.);   // shock diamonds, just felt
	}
	ALBEDO = c; ALPHA = clamp(max(c.r, max(c.g, c.b)) * (kind > 1.5 ? .25 : .72), 0., 1.);   // covers a little of what is behind, so flames still read over a bright wet road
}
