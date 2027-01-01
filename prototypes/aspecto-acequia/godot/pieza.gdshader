// PROTOTIPO — NO PARA PRODUCCIÓN
// Pregunta: aspecto de la acequia de 0,5 y 1 m. Fecha: 2026-12-29
// La pieza de B (taludes y fondo) y los caballones de C: se quitan donde otro trazo ya ha excavado más.
shader_type spatial;
render_mode cull_disabled;
#include "res://campo.gdshaderinc"

uniform vec3 color : source_color;
uniform bool bordos = false;
varying vec3 mundo;

void vertex() { mundo = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

void fragment() {
	float nivel;
	vec4 f = leer(mundo.xz, nivel);
	if (bordos ? altura(f) < suelo(mundo.xz) - 0.02 : mundo.y > min(altura(f), suelo(mundo.xz)) + 0.012) {
		discard;
	}
	ALBEDO = color;
	vec3 n = normalize(cross(dFdy(VERTEX), dFdx(VERTEX)));
	NORMAL = dot(n, VIEW) < 0.0 ? -n : n;
}
