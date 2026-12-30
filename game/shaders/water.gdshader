shader_type spatial;
// The sea works out all its own light, so the renderer's light loops are left out.
render_mode cull_disabled, unshaded, shadows_disabled;
#include "water_air.gdshaderinc"
#include "water_field.gdshaderinc"

uniform sampler2D u_detail : filter_linear_mipmap_anisotropic, repeat_enable; // rg = ripple slope, b = lace, a = grain
uniform bool u_probe = false; // developer check: paints height as colour

varying vec3 v_world;

varying flat vec4 v_zone;
void vertex() {
	v_zone = soot_view_zone[soot_view(CAMERA_POSITION_WORLD)];
	// One mesh of nested rings, centred on whichever camera is drawing. Every split-screen view gets its own detail for free.
	float cell = UV.x, reach = UV.x * UV.y; vec2 eye = CAMERA_POSITION_WORLD.xz, phase = mod(u_origin + u_cell * 0.5, u_cell);
	vec2 centre = floor((eye - phase) / (2.0 * cell)) * 2.0 * cell + phase, g = VERTEX.xz;
	vec2 p = centre + g * cell, away = abs(p - eye);
	// Near its rim each ring melts into the next one's coarser grid, so levels never pop or crack.
	float melt = smoothstep(0.72, 0.93, max(away.x, away.y) / reach);
	p -= mod(g, 2.0) * cell * melt;
	VERTEX = vec3(p.x, water_height(p, distance(p, eye)), p.y);
	v_world = VERTEX; NORMAL = vec3(0.0, 1.0, 0.0);
}

void fragment() {
	vec2 p = v_world.xz; vec3 to_eye = CAMERA_POSITION_WORLD - v_world; float dist = length(to_eye); vec3 V = to_eye / dist;
	// Slope of the same surface, taken per pixel.
	float e = max(1.6, dist * 0.007);
	// Far water is a thin strip of screen where trails and small waves are below a pixel, so it is worked out with less.
	bool far = dist > 850.0; vec2 mid = grid_soft(p), xa = mid, xb = mid, za = mid, zb = mid; float near_grid = 1.0 - smoothstep(550.0, 850.0, dist);
	if (!far) { xa = grid_soft(p - vec2(e, 0)); xb = grid_soft(p + vec2(e, 0)); za = grid_soft(p - vec2(0, e)); zb = grid_soft(p + vec2(0, e)); }
	vec3 sw = swell_at(p, dist);
	float raw = (mid.x + sw.x) / u_cap, bend = (xa.x + xb.x + za.x + zb.x - 4.0 * mid.x) / (e * e);
	float squash = 1.0 - tanh(raw) * tanh(raw);
	vec2 slope = (vec2(xb.x - xa.x, zb.x - za.x) / (2.0 * e) * near_grid + sw.yz) * squash;
	vec4 wall = walls_at(p);
	if (wall.x > 0.02) slope += vec2(walls_at(p + vec2(0.4, 0)).x - walls_at(p - vec2(0.4, 0)).x, walls_at(p + vec2(0, 0.4)).x - walls_at(p - vec2(0, 0.4)).x) / 0.8;
	float steep = length(slope), high = u_cap * tanh(raw);

	// Ripples at three sizes, drifting apart. They fade with distance before they can shimmer.
	float t = u_time_s;
	vec4 d1 = texture(u_detail, p / 43.0 + vec2(0.011, 0.006) * t), d2 = texture(u_detail, p.yx / 13.7 + vec2(-0.021, 0.017) * t), d3 = texture(u_detail, p / 4.3 + vec2(0.05, -0.061) * t);
	vec2 r1 = d1.rg * 2.0 - 1.0, r2 = (d2.rg * 2.0 - 1.0).yx, r3 = d3.rg * 2.0 - 1.0;
	float slick = air_noise(p * 0.021 + t * 0.01) * 0.7 + air_noise(p * 0.007 + 40.0) * 0.5;
	float choppy = mix(0.35, 1.0, smoothstep(0.75, 0.45, slick));
	vec2 rip = (r1 * 0.075 + r2 * 0.075 + r3 * 0.06 * exp(-dist * 0.03)) * choppy * mix(1.0, 0.45, smoothstep(100.0, 900.0, dist));
	// Long low waves are hard to read at speed, so light treats open water as steeper than it is. Walls are steep enough.
	vec2 lean = slope * mix(3.3, 1.0, smoothstep(0.05, 0.6, wall.x)); lean /= sqrt(1.0 + dot(lean, lean) * 0.6);
	vec3 N = normalize(vec3(-lean.x - rip.x, 1.0, -lean.y - rip.y));
	if (dot(N, V) < 0.02) N = normalize(N + V * (0.02 - dot(N, V)) * 1.02);
	float nv = max(dot(N, V), 0.0);

	// Foam: fresh trails from the field, a thin line along sharp crests, and everything the wall tears loose.
	float lace = mix(texture(u_detail, p / 7.7 + r1 * 0.05).b, d2.b, 0.35), grain = mix(d3.a, d2.a, 0.5);
	lace = mix(lace, grain, wall.x > 0.05 ? smoothstep(0.2, 1.0, wall.x) : 0.25);
	// Low hills carry a little lace. Tall ones wear a bone crest that tears off down the back.
	// Height alone decides, or the grooves of single wakes would cut the foam into tape.
	float crest = smoothstep(0.35, 1.4, high) * smoothstep(0.0010, 0.0060, -bend) * 0.36 + smoothstep(1.7, 4.3, high) * 0.84;
	float cover = clamp(mid.y * 0.80 + crest, 0.0, 1.0);
	float wallness = 0.0, torn = 0.5;
	if (wall.x > 0.05) {
		wallness = smoothstep(0.4, 2.0, wall.x);
		// Streaks run down the face from the lip; the lip itself is solid.
		vec2 fall = vec2(wall.z * 0.085 + r1.x * 0.012, wall.x * 0.016 - t * 0.10);
		float veins = texture(u_detail, fall).a * 0.62 + texture(u_detail, fall * vec2(2.9, 2.1) + 0.37).a * 0.48;
		torn = veins;
		float lip = smoothstep(0.80 - 0.34 * veins, 0.97 - 0.12 * veins, wall.y);
		cover = max(cover, clamp(lip * 1.25 + (smoothstep(0.30, 0.95, wall.y) * 0.85 + smoothstep(0.22, 0.03, wall.y) * 0.45) * smoothstep(0.50, 0.80, veins), 0.0, 1.0) * wallness);
	}
	float foam = smoothstep(1.0 - cover, 1.35 - cover, lace * 0.62 + grain * 0.5) * smoothstep(0.02, 0.12, cover);
	foam = max(foam, smoothstep(0.72, 1.0, cover) * (0.62 + 0.38 * grain));

	// Body: near-black oil green, glassy green where low sun comes through a raised back.
	float through = pow(max(dot(-V, SUN), 0.0), 2.0) * 0.6 + 0.4;
	vec3 deep = vec3(0.010, 0.025, 0.020), glass = vec3(0.030, 0.105, 0.062);
	float raise = clamp(high * 0.20 + 0.10, 0.0, 0.85) * smoothstep(0.02, 0.35, steep + 0.1) + wallness * smoothstep(0.35, 1.0, wall.y + (torn - 0.5) * 0.5) * 0.95;
	vec3 body = mix(deep, glass, clamp(raise * through, 0.0, 1.0)) + vec3(0.030, 0.033, 0.022) * (1.0 - nv) * 0.6;
	vec3 R = reflect(-V, N); R.y = abs(R.y) + 0.015; R = normalize(R);
	float fres = 0.022 + 0.80 * pow(1.0 - nv, 4.6);
	vec3 mirror = min(air_sky(R, dist < 260.0 ? 3 : 2, v_zone), vec3(1.6));
	// Down in a trough the neighbouring hills stand in front of the low sky, so the water there mirrors dark water.
	float open = smoothstep(-0.02, 0.10, R.y + 0.045 * (high - 0.6)); mirror = mix(deep * 1.6 + mirror * 0.10, mirror, open);
	vec3 col = mix(body, mirror, fres) * mix(0.50, 1.0, smoothstep(-2.6, 0.8, high));
	// Hills read by their sides: a face that rises before the driver is dark at its foot and glows green where it is thin, a back lies under the open sky.
	float face = dot(slope, -V.xz / max(length(V.xz), 0.01)) * (1.0 - wallness) * smoothstep(1500.0, 500.0, dist), top = smoothstep(0.2, 3.6, high);
	float front = smoothstep(0.02, 0.16, face), back = smoothstep(0.02, 0.16, -face);
	col = col * (1.0 - 0.55 * front * (1.0 - top)) + vec3(0.052, 0.112, 0.062) * front * top * (1.0 - nv) * (1.0 - nv) * (0.35 + 1.3 * through) + smog_colour(vec3(0.0, 0.5, 0.0), v_zone) * back * (0.25 + 0.75 * top) * 0.55;

	// Oil film: thin interference colours in wandering patches, only where the water lies slick.
	float film = smoothstep(0.70, 0.95, slick + r1.x * 0.16) * (1.0 - foam) * exp(-dist * 0.006) * (1.0 - wallness * 0.6);
	if (film > 0.01) {
		float hue = air_noise(p * 0.11 + r1 * 0.8) * 2.6 + nv * 2.2;
		vec3 bow = 0.5 + 0.5 * cos(TAU * (hue + vec3(0.0, 0.33, 0.63)));
		bow = mix(vec3(dot(bow, vec3(0.333))), bow, 0.55);
		col += (bow - 0.42) * (film - 0.01) * (0.006 + 0.055 * fres);
	}

	// A wall is a cliff: black at its foot, streaked down its face, thin and lit only near the lip.
	col *= mix(1.0, mix(0.22, 1.15, smoothstep(0.15, 0.95, wall.y)) * (0.55 + 0.9 * torn), wallness);

	vec3 bone = mix(vec3(0.20, 0.25, 0.215), vec3(0.62, 0.61, 0.54), smoothstep(0.22, 0.75, mix(grain, torn, wallness * 0.6))) * mix(1.0, 0.95 + 0.45 * smoothstep(0.35, 0.95, wall.y), wallness);
	vec3 Nf = normalize(N + vec3(d3.r - 0.5, 0.0, d3.g - 0.5) * 1.6 + vec3(d2.r - 0.5, 0.0, d2.g - 0.5) * 1.2);
	vec3 lit = smog_colour(normalize(Nf + vec3(0.0, 0.35, 0.0)), v_zone) * 0.62 + vec3(0.55, 0.45, 0.28) * max(dot(Nf, SUN), 0.0) + 0.03;
	// Light also soaks through torn water, so a crest against the sun glows instead of going black.
	lit += vec3(0.42, 0.40, 0.27) * (0.25 + pow(max(dot(-V, SUN), 0.0), 2.0)) * (wallness * smoothstep(0.3, 1.0, wall.y) + 0.22);
	col = mix(col, bone * lit, foam);

	// Sun path: broken into sparks by the ripples.
	vec3 H = normalize(V + SUN); float nh = max(dot(N, H), 0.0);
	// Glints flicker where the finest ripples happen to face the sun.
	float glint = smoothstep(0.60, 0.86, d3.a * 0.55 + d2.a * 0.55 + sin(t * 3.0 + d1.a * 40.0) * 0.05);
	float spark = pow(nh, 300.0) * (0.5 + 5.0 * glint) + pow(nh, 36.0) * (0.05 + 0.55 * glint);
	col += vec3(1.0, 0.86, 0.58) * spark * (1.0 - foam * 0.85) * smoothstep(-0.02, 0.12, dot(N, SUN) + 0.05);

	// Burners light the sea as they light the road, and hulls darken it.
	vec3 ep, es; float shade; vec2 vh = normalize(-V.xz); craft_light(v_world, vec3(0.0, 1.0, 0.0), vh, max(V.y, 0.01), rip * vec2(0.9, 2.0), ep, es, shade);
	col = col * mix(1.0, shade, 0.7) + ep * mix(vec3(0.010, 0.016, 0.012), bone, foam) * 1.6 + es * (0.10 + fres) * (1.0 - foam * 0.7);

	ALBEDO = col + bone * foam * max(dot(N, SUN), 0.0) * vec3(0.42, 0.34, 0.22);
	FOG = vec4(smog_colour(vec3(-V.x, 0.0, -V.z), v_zone), air_fog(dist, v_zone));
	if (u_probe) { ALBEDO = vec3((v_world.y + 16.0) / 32.0, 0.0, 0.0); FOG = vec4(0.0); }
}
