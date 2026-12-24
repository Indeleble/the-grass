// PROTOTIPO — NO PARA PRODUCCIÓN
// Pregunta: ¿se pueden ver rectas las diagonales (zanja, orillas, franjas de arena) sin cambiar las casillas de 2 m y sin engañar sobre lo que la simulación recorre?
// Fecha: 2026-12-24
shader_type spatial;
render_mode cull_disabled;

#include "res://vis.gdshaderinc"

varying vec2 wxz;

void vertex() {
	vec2 xz = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
	wxz = xz;
	VERTEX.y = h_vis(xz);
	float e = 0.25;
	float hx = h_vis(xz + vec2(e, 0.0)) - h_vis(xz - vec2(e, 0.0));
	float hz = h_vis(xz + vec2(0.0, e)) - h_vis(xz - vec2(0.0, e));
	NORMAL = normalize(vec3(-hx, 2.0 * e, -hz));
}

void fragment() {
	ALBEDO = colour_vis(wxz);
	if (mode == 4) {
		// v2: shading and water per pixel from the same surface function. The water is painted here, not as a second
		// sheet cut by the depth buffer: its edge no longer depends on how the mesh interpolates the bank.
		float h = h_full4(wxz);
		vec3 n = vec3(0.0, 1.0, 0.0);
		if (pixel_normals) {
			float e = 0.06;
			n = normalize(vec3(h - h_full4(wxz + vec2(e, 0.0)), e, h - h_full4(wxz + vec2(0.0, e))));
		}
		vec2 lv = texture(out_tex, wxz / (cell_m * map_cells)).ba;
		if (lv.y > 0.01) {
			float d = lv.x / lv.y - h;
			float a = smoothstep(0.0, 1.0, clamp(d / 0.06, 0.0, 1.0));
			ALBEDO = mix(ALBEDO, vec3(0.22, 0.42, 0.55) / 0.92, 0.85 * a);
			n = normalize(mix(n, vec3(0.0, 1.0, 0.0), a));
		}
		if (pixel_normals) {
			NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
		}
	}
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}
