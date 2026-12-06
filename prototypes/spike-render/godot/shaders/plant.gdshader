// SPIKE — NO PARA PRODUCCIÓN / SP-8: plant lots (ADR-0018 D2): per-instance custom data (stress, fraction, fruit, hash), wind sway, impostor cut-out / 2026-12-06
shader_type spatial;
render_mode cull_disabled;
uniform vec3 base_colour : source_color = vec3(0.25, 0.42, 0.18);
uniform vec3 dry_colour : source_color = vec3(0.55, 0.5, 0.3);
uniform bool impostor = false;
uniform float wind = 0.3;
uniform float wetness = 0.0;
varying vec4 custom;
void vertex() {
	custom = INSTANCE_CUSTOM;
	float sway = sin(TIME * 1.7 + custom.w * 6.283) * wind * 0.05 * max(VERTEX.y, 0.0);
	VERTEX.x += sway;
}
void fragment() {
	if (impostor) {
		vec2 q = UV * 2.0 - 1.0;
		float crown = length(vec2(q.x, (q.y + 0.25) * 1.3));
		bool trunk = abs(q.x) < 0.08 && q.y > 0.3;
		if (crown > 0.75 && !trunk) discard;
	}
	vec3 c = mix(base_colour, dry_colour, custom.x) * (0.85 + 0.3 * custom.w);
	if (custom.z > 0.5) c = mix(c, vec3(0.7, 0.15, 0.3), 0.25);
	ALBEDO = c * (1.0 - 0.3 * wetness);
	ROUGHNESS = 0.85;
}
