// PROTOTIPO — NO PARA PRODUCCIÓN
// Pregunta: aspecto de la acequia de 0,5 y 1 m. Fecha: 2026-12-29
uniform highp sampler2D campo : filter_nearest, repeat_disable;
uniform float muestra = 0.25;
uniform float talud = 2.0;

float suelo(vec2 w) { return -max(0.0, w.y - 64.0) * 0.02; }

// r: distancia más allá del pie del talud; g: cota del fondo; b: nivel del agua a lo largo del trazo.
vec3 texel(ivec2 c) { return texelFetch(campo, clamp(c, ivec2(0), textureSize(campo, 0) - 1), 0).rgb; }

// xy: distancia y fondo; zw: cómo sube el suelo dibujado en x y z.
vec4 leer(vec2 w, out float nivel) {
	vec2 local = w / muestra;
	ivec2 c = ivec2(floor(local));
	vec2 f = local - vec2(c);
	vec3 a = texel(c), b = texel(c + ivec2(1, 0)), d = texel(c + ivec2(0, 1)), e = texel(c + ivec2(1, 1));
	vec3 v = mix(mix(a, b, f.x), mix(d, e, f.x), f.y);
	vec3 en_x = mix(b - a, e - d, f.y);
	vec3 en_z = mix(d - a, e - b, f.x);
	float sube = v.x > 0.0 ? talud : 0.0;
	nivel = v.z;
	return vec4(v.xy, (vec2(en_x.x, en_z.x) * sube + vec2(en_x.y, en_z.y)) / muestra);
}

float altura(vec4 f) { return f.y + max(0.0, f.x) * talud; }
