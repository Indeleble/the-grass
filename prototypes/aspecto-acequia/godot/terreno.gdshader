// PROTOTIPO — NO PARA PRODUCCIÓN
// Pregunta: aspecto de la acequia de 0,5 y 1 m. Fecha: 2026-12-29
// modo 0: terreno liso; 1: A pintada; 2: B hueco; 3: E tallada por píxel (copia de dug_paint); 4: C (lecho pintado).
shader_type spatial;
render_mode cull_disabled;
#include "res://campo.gdshaderinc"

uniform int modo = 0;
uniform bool rejilla = false;
uniform bool suavizar = true;
uniform vec3 color_suelo : source_color;
uniform vec3 color_zanja : source_color;
uniform vec3 agua_somera : source_color;
uniform int pasos_max = 64;
uniform float avance_max = 0.1;

varying vec3 mundo;

const float HIT = 0.01;
const float CAIDA_MIN = 0.02;

void vertex() { mundo = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

float azar(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
float ruido(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(azar(i), azar(i + vec2(1, 0)), f.x), mix(azar(i + vec2(0, 1)), azar(i + vec2(1, 1)), f.x), f.y);
}

float piso(vec4 f, float tierra) { return min(altura(f), tierra); }

float paso(vec4 f, float hueco, float cierre, vec3 rayo) {
	float avance = max(length(rayo.xz), CAIDA_MIN);
	float largo = avance_max / avance;
	float seguro = hueco / cierre;
	if (f.x >= 0.0) {
		return min(seguro, largo);
	}
	float al_pie = -f.x / avance;
	return min(max(seguro, min(hueco / max(-rayo.y, CAIDA_MIN), al_pie)), largo);
}

vec3 normal_pared(vec2 w, float tierra) {
	float n;
	vec2 x = vec2(muestra, 0.0), z = vec2(0.0, muestra);
	vec2 sube = vec2(
			piso(leer(w + x, n), tierra) - piso(leer(w - x, n), tierra),
			piso(leer(w + z, n), tierra) - piso(leer(w - z, n), tierra));
	return normalize(vec3(-sube.x, 2.0 * muestra, -sube.y));
}

void fragment() {
	// Jaspeado sin relación con la rejilla, para que el terreno no sea plano de color.
	vec3 color = color_suelo * (0.9 + 0.13 * ruido(mundo.xz * 0.7) + 0.07 * ruido(mundo.xz * 3.1));
	if (rejilla) {
		vec2 g = abs(fract(mundo.xz / 2.0 - 0.5) - 0.5) * 2.0;
		if (min(g.x, g.y) < 0.03) color *= 0.75;
	}
	vec3 normal = vec3(0.0, 1.0, 0.0);
	vec3 visto = mundo;
	float nivel;
	vec4 f = leer(mundo.xz, nivel);
	bool dentro = altura(f) < mundo.y - 0.001;
	DEPTH = FRAGCOORD.z;
	// Lejos, una acequia más estrecha que un píxel saldría a rayas: se le da color por la parte del píxel que ocupa.
	if (modo == 3 && suavizar && !dentro) {
		float pixel_borde = max(length(fwidth(mundo.xz)), 0.001);
		float hacia_dentro = (mundo.y - altura(f)) / talud;
		color = mix(color, color_zanja, clamp(0.5 + hacia_dentro / pixel_borde, 0.0, 1.0));
	}
	if (modo == 1 && dentro) {
		float pixel = max(length(fwidth(mundo.xz)), 0.001);
		float borde = clamp((mundo.y - altura(f)) * 0.5 / pixel, 0.0, 1.0);
		color = mix(color, color_zanja, borde);
		normal = normalize(vec3(-f.z, 1.0, -f.w));
		float calado = nivel - altura(f);
		if (calado > 0.0) {
			color = mix(color, agua_somera, clamp(calado / 0.05, 0.0, 1.0) * 0.6);
			normal = vec3(0.0, 1.0, 0.0);
			ROUGHNESS = 0.2;
		}
	} else if (modo == 2 && altura(f) < mundo.y - 0.03) {
		discard;
	} else if (modo == 4 && dentro) {
		color = color_zanja;
	} else if (modo == 3 && dentro) {
		vec3 rayo = normalize(PROJECTION_MATRIX[3][3] != 0.0 ? -INV_VIEW_MATRIX[2].xyz : (INV_VIEW_MATRIX * vec4(-VIEW, 0.0)).xyz);
		float pixel = 0.5 * (length(dFdx(mundo)) + length(dFdy(mundo)));
		float tierra = mundo.y;
		float cierre = max(-rayo.y, CAIDA_MIN) + talud * length(rayo.xz);
		vec3 en = mundo, arriba = mundo;
		float hueco = en.y - piso(f, tierra);
		for (int i = 0; i < pasos_max && hueco >= HIT; i++) {
			arriba = en;
			en += rayo * paso(f, hueco, cierre, rayo);
			f = leer(en.xz, nivel);
			hueco = en.y - piso(f, suelo(en.xz));
		}
		if (hueco < -HIT) {
			for (int i = 0; i < 6; i++) {
				vec3 medio = 0.5 * (arriba + en);
				vec4 alli = leer(medio.xz, nivel);
				if (medio.y - piso(alli, suelo(medio.xz)) < 0.0) {
					en = medio;
					f = alli;
				} else {
					arriba = medio;
				}
			}
		}
		visto = en;
		float tierra_aqui = suelo(en.xz);
		bool pared = length(f.zw) > 2.0 * talud;
		vec3 n = pared ? normal_pared(en.xz, tierra_aqui) : normalize(vec3(-f.z, 1.0, -f.w));
		float tapa = clamp((tierra_aqui - en.y) / max(pixel, 0.02), 0.0, 1.0);
		normal = normalize(mix(normal, n, tapa));
		color = mix(color, color_zanja, tapa);
		vec4 clip = PROJECTION_MATRIX * (VIEW_MATRIX * vec4(visto, 1.0));
		DEPTH = clip.z / clip.w;
	}
	ALBEDO = color;
	NORMAL = normalize(mat3(VIEW_MATRIX) * normal);
	LIGHT_VERTEX = (VIEW_MATRIX * vec4(visto, 1.0)).xyz;
}
