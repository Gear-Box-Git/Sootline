shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, shadows_disabled, fog_disabled;
void fragment() { vec2 d = UV * 2.0 - 1.0; float k = max(0.0, 1.0 - length(d)); ALBEDO = mix(vec3(1.0, 0.45, 0.08), vec3(1.0, 0.93, 0.75), k) * COLOR.rgb * 5.0; ALPHA = k * COLOR.a; }
