shader_type spatial;
render_mode blend_add, depth_draw_never, cull_disabled, unshaded;

// Layer 2 of the 4-Layer Divyastra VFX Recipe:
// Ribbon trail with scrolling UV alpha-dissolve for Sudarshana Chakra, Khadga & arrows.

uniform vec4 trail_color : source_color = vec4(0.784, 0.353, 0.169, 1.0); // CopperFlame #C85A2B
uniform float intensity : hint_range(1.0, 6.0) = 2.6;
uniform float scroll_speed : hint_range(0.0, 8.0) = 3.0;
uniform float fade_edge : hint_range(0.05, 0.9) = 0.25;

void fragment() {
	float along = smoothstep(0.0, fade_edge, UV.x) * (1.0 - smoothstep(1.0 - fade_edge, 1.0, UV.x));
	float across = 1.0 - abs(UV.y * 2.0 - 1.0);
	float pulse = 0.75 + 0.25 * sin((UV.x * 12.0) - TIME * scroll_speed * 4.0);
	float mask = smoothstep(0.08, 0.9, along * across * pulse);

	ALBEDO = trail_color.rgb * intensity;
	ALPHA = mask;
}
