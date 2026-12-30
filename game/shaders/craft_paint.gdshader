shader_type spatial;
// One material per craft. COLOR.r carries the slot (see tools/art/craft_kit.py), .g edge wear, .b occlusion, .a heat.
uniform sampler2D masks : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D bumps : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D numbers : filter_linear_mipmap_anisotropic, repeat_disable;
uniform vec3 paint : source_color = vec3(.647, .192, .11);
uniform vec3 trim : source_color = vec3(.85, .81, .73);
uniform vec3 visor : source_color = vec3(1., .85, .35);
uniform vec3 flame : source_color = vec3(1., .6, .18);
uniform vec3 number_colour : source_color = vec3(.88, .84, .75);
uniform int number_cell = 0;
/// Pattern of an earned paint, by its place in Paints.All. 0 is plain.
uniform int livery = 0;
/// 0 fresh from the yard, 1 a wreck that still runs.
uniform float age : hint_range(0., 1.) = .5;
/// 0 full hull, 1 about to wreck.
uniform float damage : hint_range(0., 1.) = 0.;
uniform float wetness : hint_range(0., 1.) = .55;
/// Another craft's paint. rgb colour, a strength.
uniform vec4 scar_left : source_color = vec4(0.);
uniform vec4 scar_right : source_color = vec4(0.);
uniform float throttle = 0.;
uniform float charge = 0.;
uniform float blink = 0.;
/// In a race: a craft that comes right up to the eye dissolves instead of filling the view.
uniform float near_fade = 0.;
instance uniform vec3 part_offset = vec3(0.);

varying flat int slot;
varying vec3 cpos;
varying vec3 cnorm;

const vec3 PRIMER = vec3(.150, .185, .160);
const vec3 RUST = vec3(.205, .062, .020);
const vec3 RUST_DARK = vec3(.050, .021, .011);

float edge(float d, float w) { return smoothstep(-w, w, d); }                       // 1 where d > 0
float strip(float v, float half_width, float w) { return edge(half_width - abs(v), w); }
/// How much trim colour the livery puts here. p is craft space, nose at -Z.
float pattern(vec3 p, vec3 n, float r, float w) {
	w = max(w * .6, .003); float side = abs(n.y) > .6 ? p.x : p.y; r -= .5;
	switch (livery) {
		case 1: return max(edge(-2.25 - p.z, w), strip(p.z - 1.95, .16, w));                                               // soot black: hot nose and tail
		case 2: return edge(-.02 + r * .10 - p.y, w * 2.);                                                                  // bone and rust: rust from the sills up
		case 3: return max(strip(p.z + 1.75, .22, w), max(strip(p.z + 1.32, .07, w), strip(p.z - .95, .16, w)));             // lamp yellow: black hoops
		case 4: return max(strip(p.x, .15, w) * edge(n.y - .5, .1), strip(p.z - .62, .20, w));                               // clinic white: blue spine and cuff
		case 5: return edge(.30 - fract((p.z + abs(p.x) * 1.1) * .46), w * .46);                                            // return to sender: arrows pointing back
		case 6: { float z = abs(fract(p.z * 1.1) - .5) * .56 - .14; return strip(p.y - .10 - z, .055, w); }                   // storm green: a bolt down each flank
		case 7: return edge(.25 - abs(fract((p.z + side) * .95) - .5), w);                                                  // hazard stripe
		case 8: return max(strip(p.y - .20, .022, w), max(strip(p.y - .12, .022, w), strip(abs(p.x) - .22, .018, w) * edge(n.y - .5, .1)));   // oil teal: coach lines
		case 9: return edge(.03 + .05 * sin(p.z * 5.) - p.y, w);                                                            // low tide: a water line
		case 10: { vec2 c = floor(vec2(p.z * 1.7, side * 3.2)); return step(.60, fract(sin(dot(c, vec2(12.99, 78.23))) * 437.5)); }   // bare primer: patched in odd tins
		case 11: return edge(sin(p.z * 2.1 + side * 2.4 + 1.) + .7 * sin(p.z * 3.7 - side * 4.1) + r * .5 - .35, w * 4.);       // magpie: pied
		case 12: return strip(p.z + 1.45 + p.y * .9, .34, w * 1.5);                                                         // white flag: one green sash
		case 13: return edge(.07 - abs(fract(side * 4.2) - .5), w * 4.) * .85;                                              // the long bench: planks
		case 14: return edge(.17 - abs(fract((p.z + side * 1.4) * 2.6) - .5), w * 2.6) * max(strip(p.z + 1.75, .55, w), strip(p.z - .55, .42, w));   // seven to one: claw marks
		case 15: return max(strip(p.y - .10, .065, w), strip(p.x, .075, w) * edge(n.y - .5, .1));                             // soot line: one line, nose to tail
		case 16: return mod(floor(p.z * 5.) + floor(side * 5. + .5), 2.) * max(edge(p.z - .75, w), edge(-2.35 - p.z, w));      // unlicensed: a stolen flag
	}
	return 0.;
}

void vertex() {
	slot = int(COLOR.r * 255. / 8. + .5);
	cpos = VERTEX + part_offset; cnorm = NORMAL;
}

void fragment() {
	if (near_fade > .5 && !IN_SHADOW_PASS && -VERTEX.z < 3.0 + 2.6 * fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(.06711056, .00583715))))) discard;
	vec4 m = texture(masks, UV * .42);
	vec4 f = texture(masks, UV * 1.7 + vec2(.31, .77));
	vec3 n = texture(bumps, UV * .55).xyz;
	float wear = COLOR.g, ao = COLOR.b, heat = COLOR.a;
	vec3 emit = vec3(0.);
	vec3 base; float rough = .42, metal = 0., coated = 1., depth = .55;
	float cover = mix(.05, .23, age);           // how much of the surface has lost its paint
	if (slot == 0) base = mix(paint, trim, livery > 0 ? pattern(cpos, cnorm, m.r, fwidth(cpos.z) + fwidth(cpos.y)) : 0.);
	else if (slot == 1) base = trim;
	else if (slot == 2) { base = mix(vec3(.052, .049, .046), vec3(.105, .088, .074), m.b); rough = .46; metal = .55; cover *= 1.25; }
	else if (slot == 3) { base = vec3(.018, .017, .016) * (.7 + .8 * m.b); rough = .72; coated = 0.; depth = .25; }
	else if (slot == 4) { base = vec3(.36, .33, .29) * (.55 + .5 * m.a + .25 * f.r); rough = .34; metal = .8; cover *= .8; }
	else if (slot == 5) {                         // burnt steel: grey, straw, copper, blue, then soot black at the lip
		vec3 cold = vec3(.20, .175, .155), straw = vec3(.36, .235, .115), copper = vec3(.36, .13, .055), blue = vec3(.085, .10, .17), black = vec3(.022, .019, .018);
		float h = clamp(heat + (m.r - .5) * .22, 0., 1.);
		base = mix(cold, straw, smoothstep(.12, .35, h)); base = mix(base, copper, smoothstep(.36, .58, h)); base = mix(base, blue, smoothstep(.62, .76, h)); base = mix(base, black, smoothstep(.86, .99, h));
		base *= .7 + .6 * f.a + .2 * m.b; rough = mix(.34, .62, h); metal = .75; coated = 0.;
		emit = flame * flame * pow(heat, 7.) * (.10 + 1.1 * throttle) * (1. - .5 * float(heat < .97));
	}
	else if (slot == 6) { base = vec3(.030, .024, .020) * (.8 + .7 * m.b); rough = .36; cover *= 1.05; }
	else if (slot == 7) { float s = step(.5, fract((cpos.z * .8 + cpos.y + cpos.x * .8) * 4.2)); base = mix(vec3(.022, .021, .020), vec3(.64, .38, .040), s); }
	else if (slot == 8) base = vec3(.62, .55, .43);
	else if (slot == 9) base = PRIMER * 1.25;
	else if (slot == 10) { base = vec3(.010); rough = .85; coated = 0.; depth = .1; }
	else if (slot == 11) base = vec3(.46, .075, .032);
	else {                                        // lights
		base = vec3(.02); rough = .25; coated = 0.; depth = 0.;
		if (slot == 12) emit = visor * visor * 2.4;
		else if (slot == 13) emit = vec3(1., .95, .84) * 5.;
		else if (slot == 14) emit = mix(flame, vec3(1.), .10 + .10 * throttle) * (.25 + 1.5 * throttle);
		else if (slot == 15) emit = flame * (.5 + 1.3 * throttle);
		else if (slot == 16) { base = vec3(.13, .11, .24); rough = .16; emit = mix(vec3(.30, .26, .55) * (.05 + .5 * pow(1. - clamp(dot(NORMAL, VIEW), 0., 1.), 2.)), vec3(.80, .84, 1.) * 7., charge); }   // violet glass, dark until the storm fills it
		else emit = vec3(1., .085, .035) * 2.2;
	}
	float lamps = float(slot >= 12);

	// stencilled number, worn by the same chips as the paint
	if (all(greaterThan(UV2, vec2(.01))) && all(lessThan(UV2, vec2(.99))) && (slot == 0 || slot == 1 || slot == 6)) {
		vec2 cell = vec2(float(number_cell % 4), float(number_cell / 4));
		float d = textureLod(numbers, (cell + UV2) * vec2(.25, .5), 0.).r; float w = max(fwidth(UV2.x) * 2.7, .02);
		float ink = smoothstep(.5 - w, .5 + w, d) * smoothstep(.10, .26, f.r * .6 + m.b * .5);
		base = mix(base, slot == 1 ? vec3(.03) : number_colour, ink * .94);
	}

	// sun-bleach and hand-mixed colour, then grime collecting in the corners and running down
	base *= mix(1., .80 + .38 * m.b, coated);
	float up = smoothstep(.2, .9, cnorm.y);
	base = mix(base, base * 1.12 + .012, up * coated * .6);
	float grime = clamp((1. - ao) * 1.15 + smoothstep(.52, .98, m.b) * .34 + smoothstep(.1, -.9, cnorm.y) * .22, 0., 1.) * (1. - lamps);
	base = mix(base, vec3(.026, .021, .017), grime * (.40 + .30 * age));
	rough += grime * .22;

	// paint, then a lip of primer, then rust, then dark pits
	float t = cover * (.55 + .9 * (1. - ao)) + wear * mix(.18, .52, age) + damage * .16;
	float hgt = m.r + (f.r - .5) * .13;
	float soft = .012 + fwidth(hgt) * .7;
	float chip = (1. - smoothstep(t - soft, t + soft, hgt)) * coated;
	float lip = (smoothstep(t + soft * 3.5, t + soft, hgt) - chip) * coated;
	float tr = t * .66; float rust = (1. - smoothstep(tr - soft * 1.5, tr + soft * 1.5, hgt + (m.g - .5) * .05)) * coated;
	vec3 rusty = mix(RUST_DARK, RUST, smoothstep(.15, .85, m.g * .65 + f.g * .5)); rusty = mix(rusty, vec3(.30, .125, .042), smoothstep(.80, 1., f.g) * .6);
	base = mix(base, base * 1.35 + .02, max(lip, 0.) * .55);
	base = mix(base, slot == 2 || slot == 4 || slot == 6 ? rusty : PRIMER * (.75 + .5 * f.g), chip); base = mix(base, rusty, rust);
	// bright metal where edges rub
	float rub = smoothstep(.62, .95, wear) * smoothstep(.55, .85, f.a * .6 + m.a * .5 + .25 * f.r) * coated; base = mix(base, vec3(.42, .38, .33), rub * .75);
	rough = mix(rough, .82, max(chip * .6, rust)); metal = mix(metal, .0, max(chip, rust)); metal = mix(metal, .85, rub * .7); rough = mix(rough, .38, rub);
	n.xy = mix(vec2(.5), n.xy, depth + .5 * chip);

	// scars: another craft's paint dragged along the flank, with bare metal under the worst of it
	vec4 sc = cnorm.x < 0. ? scar_left : scar_right;
	if (sc.a > .001 && lamps < .5) {
		float zone = smoothstep(.30, .75, abs(cnorm.x)) * smoothstep(.35, .7, abs(cpos.x)) * smoothstep(-.75, -.35, cpos.y) * smoothstep(1.35, .8, cpos.y);
		vec4 s1 = texture(masks, vec2(cpos.z * .10 + .17, cpos.y * .46 + sign(cnorm.x) * .23)); vec4 s2 = texture(masks, vec2(cpos.z * .24, cpos.y * 1.35 + .4));
		float patchy = texture(masks, vec2(cpos.z * .13 + .6, cpos.y * .2 + .1)).r;
		float drag = s1.a * .7 + s2.a * .4 + patchy * .75;
		float k = zone * smoothstep(1.03 - sc.a * .62, 1.15 - sc.a * .62, drag);
		float gouge = zone * smoothstep(1.44 - sc.a * .42, 1.54 - sc.a * .42, drag + f.a * .1);
		base = mix(base, sc.rgb * (.75 + .5 * f.r), k * .92); base = mix(base, vec3(.40, .36, .31), gouge * .8);
		rough = mix(rough, .55, k); metal = mix(metal * (1. - k), .8, gouge);
	}

	// soot and blisters as the hull goes
	float soot = smoothstep(1.05 - damage * .95, 1.35 - damage * .75, m.b * .55 + f.r * .28 + smoothstep(-1., 2.4, cpos.z) * .45) * damage * (1. - lamps);
	base = mix(base, vec3(.010, .009, .008), soot * .88); rough = mix(rough, .92, soot);
	emit += vec3(1., .22, .03) * smoothstep(.72, 1., damage) * smoothstep(.93, .99, f.g) * soot * 1.4;

	// rain: a thin film that darkens, sharpens the lights and beads on top
	float film = wetness * (.35 + .65 * up) * (1. - lamps) * (1. - soot * .5);
	base *= 1. - film * .16 * (.4 + rough); rough = mix(rough, .10 + .20 * m.g, film * .62);
	n.xy = mix(n.xy, vec2(.5), film * .35);

	ALBEDO = base; ROUGHNESS = clamp(rough, .07, 1.); METALLIC = metal; SPECULAR = .5;
	NORMAL_MAP = n; NORMAL_MAP_DEPTH = 1.1;
	AO = ao; AO_LIGHT_AFFECT = .35;
	// a breath of its own colour at the rim keeps a rival readable against dark road
	float rim = pow(1. - clamp(dot(NORMAL, VIEW), 0., 1.), 3.);
	emit += (slot <= 1 ? base : paint * .25) * rim * .16 * (1. - lamps);
	emit += vec3(.95, .90, .78) * blink * (.10 + .9 * rim) * (1. - lamps);
	// a storm charge crawls over the whole craft, borrowed parts too
	if (charge > .01) { float crawl = pow(1. - abs(sin(cpos.z * 3.1 + cpos.y * 4.7 + cpos.x * 2.3 + m.r * 5. - TIME * 6.)), 14.); emit += vec3(.60, .66, 1.) * charge * (rim * .28 + crawl * (.18 + wear * .9)) * (1. - lamps); }
	EMISSION = emit;
}
