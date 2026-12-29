shader_type spatial;
// Rocket bodies. Vertex alpha marks the parts that glow; the glow takes the instance colour.
render_mode cull_disabled, shadows_disabled;
varying flat vec3 glow;
varying vec4 paint;
void vertex() { paint = COLOR; glow = INSTANCE_CUSTOM.rgb; }
void fragment() { ALBEDO = paint.rgb; ROUGHNESS = 0.45; METALLIC = 0.35; EMISSION = glow * paint.a + paint.rgb * 0.12; }
