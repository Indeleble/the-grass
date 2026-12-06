// SPIKE — NO PARA PRODUCCIÓN / SP-8: stand-in water surface (draw cost only; the solver is not run here). Analytic sky reflection from global parameters (ADR-0019 D3) / 2026-12-06
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, specular_disabled, world_vertex_coords, shadows_disabled;
uniform sampler2D surface : filter_linear, repeat_disable; // R: surface height (m), G: depth (m)
uniform float size_m = 4000.0;
uniform vec3 sky_colour : source_color = vec3(0.62, 0.72, 0.85);
uniform vec3 deep_colour : source_color = vec3(0.05, 0.14, 0.18);
uniform float direct_energy = 1.0;
uniform float wave = 0.3;
varying float depth;
void vertex() {
	vec2 s = texture(surface, VERTEX.xz / size_m).rg;
	VERTEX.y = s.r;
	depth = s.g;
}
void fragment() {
	if (depth < 0.02) discard;
	float t = sin(dot(FRAGCOORD.xy, vec2(0.05, 0.07)) + TIME) * 0.02 * wave;
	float fres = pow(1.0 - clamp(dot(normalize(VIEW), NORMAL) + t, 0.0, 1.0), 4.0);
	ALBEDO = mix(deep_colour, sky_colour, 0.15 + 0.7 * fres);
	ROUGHNESS = 0.15;
	ALPHA = clamp(0.45 + depth * 0.4, 0.45, 0.9);
}
