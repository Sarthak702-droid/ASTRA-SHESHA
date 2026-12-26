shader_type spatial;
render_mode blend_add, depth_draw_opaque, cull_back, unshaded;

// Layer 1 of the 4-Layer Divyastra VFX Recipe:
// White-hot core + Fresnel rim glow + TIME-scrolled noise distortion + smoothstep masks (branchless).

uniform vec4 core_color : source_color = vec4(1.0, 0.965, 0.898, 1.0); // LotusWhite #FFF6E5
uniform vec4 aura_color : source_color = vec4(0.957, 0.725, 0.259, 1.0); // MoltenGold #F4B942
uniform float energy_multiplier : hint_range(1.0, 8.0) = 3.2;
uniform float fresnel_power : hint_range(0.5, 8.0) = 2.6;
uniform float scroll_speed : hint_range(0.0, 5.0) = 1.4;
uniform float noise_scale : hint_range(1.0, 20.0) = 6.0;

float hash21(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

float value_noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	float a = hash21(i);
	float b = hash21(i + vec2(1.0, 0.0));
	float c = hash21(i + vec2(0.0, 1.0));
	float d = hash21(i + vec2(1.0, 1.0));
	return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}

void vertex() {
	float n = value_noise(UV * noise_scale + vec2(TIME * scroll_speed, -TIME * scroll_speed * 0.6));
	VERTEX += NORMAL * (n - 0.5) * 0.08;
}

void fragment() {
	float ndv = clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0);
	float fresnel = pow(1.0 - ndv, fresnel_power);

	vec2 uv_flow = UV * noise_scale + vec2(TIME * scroll_speed * 0.7, -TIME * scroll_speed);
	float n1 = value_noise(uv_flow);
	float n2 = value_noise(uv_flow * 2.1 - vec2(TIME * scroll_speed * 0.4, 0.0));
	float bands = smoothstep(0.25, 0.85, n1 * 0.6 + n2 * 0.4 + fresnel * 0.5);

	vec3 col = mix(core_color.rgb, aura_color.rgb, smoothstep(0.15, 0.9, fresnel + bands * 0.35));
	ALBEDO = col * energy_multiplier;
	ALPHA = clamp(0.35 + bands * 0.65, 0.0, 1.0);
}
