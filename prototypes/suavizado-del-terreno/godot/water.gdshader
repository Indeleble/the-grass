// PROTOTIPO — NO PARA PRODUCCIÓN
// Pregunta: ¿se pueden ver rectas las diagonales (zanja, orillas, franjas de arena) sin cambiar las casillas de 2 m y sin engañar sobre lo que la simulación recorre?
// Fecha: 2026-12-24
//
// mode 0: the rule of the game today (bilinear depth of the cells against a threshold).
// other modes: the sheet shows where its level is above the terrain that is drawn, so water and ground share one edge.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, unshaded;

#include "res://vis.gdshaderinc"

varying vec2 wxz;
varying float level;
varying float valid;

void vertex() {
	vec2 xz = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
	wxz = xz;
	ivec2 c = clamp(ivec2(floor(xz / cell_m)), ivec2(0), ivec2(int(map_cells) - 1));
	float l = texelFetch(sim_tex, c, 0).b;
	valid = l > -500.0 ? 1.0 : 0.0;
	if (mode != 0) {
		// Level between cell centres, weighted by the cells that have one: no step from one cell to the next.
		vec2 v = texture(out_tex, xz / (cell_m * map_cells)).ba;
		if (v.y > 0.01) {
			l = v.x / v.y;
		}
	}
	level = l;
	VERTEX.y = l;
}

void fragment() {
	if (valid < 0.999 || mode == 4) { // v2 paints the water in the terrain shader
		discard;
	}
	float a;
	if (mode == 0) {
		float depth = texture(sim_tex, wxz / (cell_m * map_cells)).g;
		if (depth < 0.02) {
			discard;
		}
		a = clamp((depth - 0.02) / 0.1, 0.0, 1.0);
	} else {
		float d = level - h_vis(wxz);
		if (d < 0.0) {
			discard;
		}
		a = clamp(d / 0.06, 0.0, 1.0);
	}
	ALBEDO = vec3(0.22, 0.42, 0.55);
	ALPHA = 0.85 * a;
}
