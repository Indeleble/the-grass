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
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}
