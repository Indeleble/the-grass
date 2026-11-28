// PROTOTIPO DESECHABLE — NO PARA PRODUCCIÓN. Enfoques B y C: el terreno pinta el camino leyendo el campo de distancias con signo
// que calcula la simulación (textura de metros, negativo dentro). El shader no decide la forma: solo la colorea y le da borde irregular de vista.
// Con malla = true lo usa la malla de A, para que el color de la tierra sea idéntico en los tres enfoques.
shader_type spatial;
render_mode cull_disabled;

uniform bool malla = false;

uniform sampler2D sdf : filter_linear, repeat_disable;
uniform float marco = 72.0;
uniform vec2 origen = vec2(-36.0, -36.0);
uniform bool pintar = true;
uniform float ruido_borde = 0.12;
uniform vec3 tierra : source_color = vec3(0.47, 0.37, 0.26);

varying vec3 wp;

float hash21(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float vnoise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash21(i), hash21(i + vec2(1.0, 0.0)), f.x), mix(hash21(i + vec2(0.0, 1.0)), hash21(i + vec2(1.0, 1.0)), f.x), f.y);
}

void vertex() {
	wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec3 col = COLOR.rgb * (0.85 + 0.3 * vnoise(wp.xz * 0.6));
	if (pintar) {
		float d = texture(sdf, (wp.xz - origen) / marco).r;
		float n = vnoise(wp.xz * 1.7) * 0.6 + vnoise(wp.xz * 5.3) * 0.4;
		float dn = d + (n - 0.5) * 2.0 * ruido_borde;
		float cam = 1.0 - smoothstep(-0.10, 0.10, dn);
		float borde = smoothstep(-0.5, 0.0, dn);
		vec3 t = tierra * (0.9 + 0.2 * vnoise(wp.xz * 3.1));
		t = mix(t, t * 0.82, borde);
		col = mix(col, t, cam);
	}
	if (malla) {
		col = tierra * (0.9 + 0.2 * vnoise(wp.xz * 3.1));
	}
	ALBEDO = col;
	ROUGHNESS = 1.0;
}
