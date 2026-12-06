// SPIKE — NO PARA PRODUCCIÓN / SP-8: overlay mesh per view chunk (ADR-0017 D10) reading an index/class texture: contour of zones and islands (ADR-0018 D6) or layer fill (D8) / 2026-12-06
shader_type spatial;
render_mode unshaded, fog_disabled, cull_disabled, depth_draw_never, blend_mix, world_vertex_coords, shadows_disabled;
uniform sampler2D heights : filter_nearest, repeat_disable; // replica heights (m), one texel per cell
uniform sampler2D index_tex : filter_nearest, repeat_disable; // R8: index or class per sample
uniform sampler2D palette : filter_nearest, source_color;
uniform float cell = 2.0;
uniform float k = 1.0; // cells per sample (grouping level F2)
uniform bool fill = false;
uniform float line_px = 2.0;
varying vec3 wpos;
void vertex() {
	ivec2 c = ivec2(floor(VERTEX.xz / cell));
	VERTEX.y = texelFetch(heights, c, 0).r + 0.25;
	wpos = VERTEX;
}
float idx(ivec2 s) { return texelFetch(index_tex, s, 0).r; }
void fragment() {
	vec2 g = wpos.xz / (cell * k);
	ivec2 s = ivec2(floor(g));
	float me = idx(s);
	if (fill) {
		vec3 c = texture(palette, vec2((me * 255.0 + 0.5) / 8.0, 0.5)).rgb;
		float stripe = mod(floor((FRAGCOORD.x - FRAGCOORD.y) / 6.0), 2.0);
		ALBEDO = c * (0.85 + 0.15 * stripe);
		ALPHA = 0.55;
	} else {
		vec2 f = fract(g);
		vec2 w = fwidth(g) * line_px;
		float line = 0.0;
		if (f.x < w.x && idx(s + ivec2(-1, 0)) != me) line = 1.0;
		if (f.x > 1.0 - w.x && idx(s + ivec2(1, 0)) != me) line = 1.0;
		if (f.y < w.y && idx(s + ivec2(0, -1)) != me) line = 1.0;
		if (f.y > 1.0 - w.y && idx(s + ivec2(0, 1)) != me) line = 1.0;
		if (line < 0.5) discard;
		ALBEDO = vec3(1.0, 0.25, 0.2);
		ALPHA = 1.0;
	}
}
