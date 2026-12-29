// PROTOTIPO — NO PARA PRODUCCIÓN
// Pregunta: aspecto de la acequia de 0,5 y 1 m. Fecha: 2026-12-29
// La lámina. Nivel: 0 = por celdas de 2 m, interpolado entre centros mojados como water_surface.gdshader; 1 = a lo largo del trazo.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled;
#include "res://campo.gdshaderinc"

uniform highp sampler2D celdas : filter_nearest, repeat_disable;
uniform bool por_trazo = true;
uniform bool sobre_el_suelo = false;
uniform bool mascara = false;
uniform vec3 somera : source_color;
uniform vec3 honda : source_color;
varying vec3 mundo;

float nivel_celdas(vec2 xz) {
	vec2 p = xz / 2.0 - 0.5;
	ivec2 base = ivec2(floor(p));
	vec2 fr = p - vec2(base);
	vec2 suma = vec2(0.0);
	for (int dz = 0; dz <= 1; dz++) {
		for (int dx = 0; dx <= 1; dx++) {
			vec2 c = texelFetch(celdas, clamp(base + ivec2(dx, dz), ivec2(0), textureSize(celdas, 0) - 1), 0).rg;
			if (c.g > 0.5) {
				vec2 peso = max(1.0 - abs(vec2(ivec2(dx, dz)) - fr), vec2(0.001));
				suma += vec2(c.r, 1.0) * (peso.x * peso.y);
			}
		}
	}
	return suma.y > 0.0 ? suma.x / suma.y : -100.0;
}

float nivel_en(vec2 xz) {
	float trazo;
	vec4 f = leer(xz, trazo);
	if (sobre_el_suelo) {
		return trazo > -50.0 ? suelo(xz) + 0.04 : -100.0;
	}
	return por_trazo ? trazo : nivel_celdas(xz);
}

void vertex() {
	mundo = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float n = nivel_en(mundo.xz);
	mundo.y = n > -50.0 ? n : suelo(mundo.xz) - 0.5;
	VERTEX.y = mundo.y;
}

void fragment() {
	float trazo;
	vec4 f = leer(mundo.xz, trazo);
	float n = nivel_en(mundo.xz);
	float tierra = suelo(mundo.xz);
	float fondo = sobre_el_suelo ? tierra : min(altura(f), tierra);
	float calado = n - fondo;
	if (calado < 0.008 || n < -50.0 || altura(f) >= tierra) {
		discard;
	}
	float hondo = clamp(calado / 1.5, 0.0, 1.0);
	float orilla = clamp((calado - 0.008) / 0.05, 0.0, 1.0);
	ALBEDO = mix(somera, honda, hondo);
	ALPHA = mix(0.45, 0.9, hondo) * (sobre_el_suelo ? 1.6 : orilla);
	ROUGHNESS = 0.15;
	NORMAL = normalize(mat3(VIEW_MATRIX) * vec3(0.0, 1.0, 0.0));
	if (mascara) {
		ALBEDO = vec3(0.0);
		EMISSION = vec3(1.0, 0.0, 1.0);
		SPECULAR = 0.0;
		ALPHA = 1.0;
	}
}
