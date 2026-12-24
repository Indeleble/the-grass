// PROTOTIPO — NO PARA PRODUCCIÓN
// Pregunta: ¿se pueden ver rectas las diagonales (zanja, orillas, franjas de arena) sin cambiar las casillas de 2 m y sin engañar sobre lo que la simulación recorre?
// Fecha: 2026-12-24
//
// mode 0 = antes (como el juego hoy: triángulos entre centros de casilla, color bilineal)
// mode 1 = A (B-spline bicúbica de las casillas en el sombreador; sin datos nuevos)
// mode 2 = B (zanja a partir de la línea dibujada, campo de distancias; lo demás como antes)
// mode 3 = A+B (línea para lo dibujado, B-spline para lo generado)
uniform int mode = 0;
uniform float cell_m = 2.0;
uniform float map_cells = 128.0;
uniform float half_bed_m = 0.7;
uniform float half_top_m = 1.3;
uniform float sharpen = 6.0;
uniform bool carve = true;
uniform bool pixel_normals = true;
uniform float river_k = 0.12;
uniform sampler2D gen_tex : filter_linear, repeat_disable; // v2: r land without river nor ditches, g river bed spread outwards, b blurred mask of river cells
uniform sampler2D sim_tex : filter_linear, repeat_disable; // r height, g water depth, b water level (dilated), a unused
uniform sampler2D out_tex : filter_linear, repeat_disable; // r height with the drawn ditches filled, g bed height of the drawn ditches, b water level x a, a 1 where there is a level
uniform sampler2D smooth_tex : filter_linear, repeat_disable; // r height, g height with the ditches filled; both blurred on the CPU when blur > 0
uniform sampler2D cls_tex : filter_linear, repeat_disable; // one-hot: sand, plain, soil, dug
uniform sampler2D cls_out_tex : filter_linear, repeat_disable; // same without the dug class
uniform sampler2D sdf_tex : filter_linear, repeat_disable; // distance in metres to the nearest drawn line, 0.25 m per texel

float fetch_r(sampler2D t, ivec2 c) {
	return texelFetch(t, clamp(c, ivec2(0), ivec2(int(map_cells) - 1)), 0).r;
}

// The surface the game draws today: two triangles per square of cell centres.
float tri(sampler2D t, vec2 xz) {
	vec2 p = xz / cell_m - 0.5;
	vec2 i = floor(p);
	vec2 f = p - i;
	ivec2 c = ivec2(i);
	float h00 = fetch_r(t, c);
	float h10 = fetch_r(t, c + ivec2(1, 0));
	float h01 = fetch_r(t, c + ivec2(0, 1));
	float h11 = fetch_r(t, c + ivec2(1, 1));
	if (f.x + f.y < 1.0) {
		return h00 + f.x * (h10 - h00) + f.y * (h01 - h00);
	}
	return h11 + (1.0 - f.x) * (h01 - h11) + (1.0 - f.y) * (h10 - h11);
}

// Cubic B-spline with four bilinear taps.
vec4 bspline(sampler2D t, vec2 uv) {
	vec2 p = uv * map_cells - 0.5;
	vec2 i = floor(p);
	vec2 f = p - i;
	vec2 f2 = f * f;
	vec2 f3 = f2 * f;
	vec2 w0 = (1.0 - 3.0 * f + 3.0 * f2 - f3) / 6.0;
	vec2 w1 = (4.0 - 6.0 * f2 + 3.0 * f3) / 6.0;
	vec2 w2 = (1.0 + 3.0 * f + 3.0 * f2 - 3.0 * f3) / 6.0;
	vec2 w3 = f3 / 6.0;
	vec2 g0 = w0 + w1;
	vec2 g1 = w2 + w3;
	vec2 t0 = (i - 0.5 + w1 / g0) / map_cells;
	vec2 t1 = (i + 1.5 + w3 / g1) / map_cells;
	return g0.y * (g0.x * texture(t, vec2(t0.x, t0.y)) + g1.x * texture(t, vec2(t1.x, t0.y)))
		+ g1.y * (g0.x * texture(t, vec2(t0.x, t1.y)) + g1.x * texture(t, vec2(t1.x, t1.y)));
}

// 1 on the bed of a drawn ditch, 0 outside it, a straight bank in between.
float ditch_t(vec2 xz) {
	float d = texture(sdf_tex, xz / (cell_m * map_cells)).r;
	float t = clamp((half_top_m - d) / (half_top_m - half_bed_m), 0.0, 1.0);
	// v2: rounded lip and foot; the mesh follows a bank without kinks with less error.
	return mode == 4 ? t * t * (3.0 - 2.0 * t) : t;
}

// v2 (mode 4). The generated river: smooth land and smooth bed joined along the 0.5 contour of the blurred mask of its
// cells. The bank moves less than a cell and the bed keeps its depth (blurring the heights made the river look shallow).
float h_gen4(vec2 uv) {
	vec4 g = bspline(gen_tex, uv);
	return mix(g.r, g.g, smoothstep(0.5 - river_k, 0.5 + river_k, g.b));
}

// v2: the whole surface, with the drawn ditches. Evaluated per pixel for the shading and the water, so the look does
// not depend on the mesh being finer than the ditch.
float h_full4(vec2 xz) {
	vec2 uv = xz / (cell_m * map_cells);
	float hg = h_gen4(uv);
	float bed = texture(out_tex, uv).g;
	return min(hg, mix(hg, bed, ditch_t(xz)));
}

float h_vis(vec2 xz) {
	vec2 uv = xz / (cell_m * map_cells);
	if (mode == 4) {
		return carve ? h_full4(xz) : h_gen4(uv);
	}
	if (mode == 0) {
		return tri(sim_tex, xz);
	}
	if (mode == 1) {
		return bspline(smooth_tex, uv).r;
	}
	float outside = mode == 2 ? tri(out_tex, xz) : bspline(smooth_tex, uv).g;
	float bed = texture(out_tex, uv).g;
	return mix(outside, bed, ditch_t(xz));
}

const vec3 SAND = vec3(0.78, 0.68, 0.40);
const vec3 PLAIN = vec3(0.52, 0.50, 0.46);
const vec3 SOIL = vec3(0.40, 0.34, 0.24);
const vec3 DUG = vec3(0.24, 0.19, 0.14);

vec3 colour_vis(vec2 xz) {
	vec2 uv = xz / (cell_m * map_cells);
	vec4 w;
	if (mode == 0) {
		w = texture(cls_tex, uv);
	} else if (mode == 1) {
		w = pow(max(bspline(cls_tex, uv), vec4(0.0)), vec4(sharpen));
	} else if (mode == 2) {
		w = texture(cls_out_tex, uv);
	} else {
		w = pow(max(bspline(cls_out_tex, uv), vec4(0.0)), vec4(sharpen));
	}
	w /= (w.r + w.g + w.b + w.a + 1e-6);
	vec3 c = w.r * SAND + w.g * PLAIN + w.b * SOIL + w.a * DUG;
	if (mode >= 2) {
		c = mix(c, DUG, ditch_t(xz));
	}
	if (mode == 4) {
		c = mix(c, DUG, 0.6 * smoothstep(0.5 - river_k, 0.5 + river_k, bspline(gen_tex, uv).b));
	}
	return c;
}
