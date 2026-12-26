shader_type spatial;
render_mode cull_front, unshaded;

// Stylized inverted-hull silhouette outline to pair with Toon StandardMaterial3D.

uniform vec4 outline_color : source_color = vec4(0.086, 0.078, 0.098, 1.0); // AbyssCharcoal #161419
uniform float outline_width : hint_range(0.0, 0.1) = 0.025;

void vertex() {
	VERTEX += NORMAL * outline_width;
}

void fragment() {
	ALBEDO = outline_color.rgb;
}
