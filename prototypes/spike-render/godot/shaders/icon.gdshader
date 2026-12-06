// SPIKE — NO PARA PRODUCCIÓN / SP-8: world marks and icons of fixed size on screen, unshaded, no fog (ADR-0018 D7, ADR-0019 D7). Critical marks: second pass without depth test, dashed, only where the first was hidden / 2026-12-06
shader_type spatial;
render_mode unshaded, fog_disabled, cull_disabled, depth_draw_never, blend_mix, shadows_disabled;
uniform float size_px = 16.0;
uniform vec4 colour : source_color = vec4(1.0, 0.8, 0.1, 1.0);
uniform bool occluded_pass = false;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest;
void vertex() {
	vec4 clip = PROJECTION_MATRIX * (MODELVIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0));
	clip.xy += VERTEX.xy * size_px * 2.0 / VIEWPORT_SIZE * clip.w;
	POSITION = clip;
}
void fragment() {
	vec2 q = UV * 2.0 - 1.0;
	float r = length(q);
	if (r > 1.0) discard;
	vec3 c = colour.rgb;
	if (occluded_pass) {
		float scene = texture(depth_tex, SCREEN_UV).r;
		if (FRAGCOORD.z >= scene) discard; // reversed-z: visible fragment already drawn by the normal pass
		if (mod(floor((FRAGCOORD.x + FRAGCOORD.y) / 4.0), 2.0) < 1.0) discard; // dashed
	}
	ALBEDO = r > 0.75 ? vec3(0.05) : c;
	ALPHA = 1.0;
}
