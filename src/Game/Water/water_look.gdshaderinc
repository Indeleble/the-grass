// The water as the solver gives it and how it looks (story obras-hidraulicas 017h), shared by the sheet of the rivers
// and trenches and by the ribbon of the ditches, so that both are of one colour and one knows where the other draws.
// Every design value arrives as a uniform from data/game/water_view.

// One texel per cell, x east and y south: red is the level of the surface and green that level less the bed of the
// cell, in metres (render 024): the depth of the water, but negative while the water is inside the ditch of the cell.
// Read texel by texel, never filtered: the view does not interpolate the solver (ADR-0010 D9), and a 32-bit float
// texture need not be filterable on every GPU.
#include "res://Terrain/ditch_field.gdshaderinc"

uniform highp sampler2D surface : filter_nearest, repeat_disable;
uniform ivec2 map_cells;
uniform float cell_side_m;

uniform float drawn_min_depth_m;
uniform float edge_fade_depth_m;
uniform vec3 shallow_colour : source_color;
uniform vec3 deep_colour : source_color;
uniform float deep_colour_depth_m;
uniform float shallow_opacity;
uniform float deep_opacity;

vec2 level_and_depth(ivec2 cell) {
	vec2 texel = texelFetch(surface, clamp(cell, ivec2(0), map_cells - ivec2(1)), 0).rg;
	// A ditch that holds its water paints a negative depth: for the sheet it is dry ground at the level of the cell, or
	// it would draw the shore of the water beside it back.
	return vec2(texel.r - min(texel.g, 0.0), max(texel.g, 0.0));
}

// Bilinear between cell centres, done by hand over four texels (see the sampler).
float depth_at(vec2 xz) {
	vec2 position = xz / cell_side_m - 0.5;
	vec2 base = floor(position);
	vec2 fraction = position - base;
	ivec2 cell = ivec2(base);
	float north = mix(level_and_depth(cell).g, level_and_depth(cell + ivec2(1, 0)).g, fraction.x);
	float south = mix(level_and_depth(cell + ivec2(0, 1)).g, level_and_depth(cell + ivec2(1, 1)).g, fraction.x);
	return mix(north, south, fraction.y);
}

// The level around a point from the wet cells only, of the four whose centres surround it: the same that depth_at
// reads. y is 0 where none is wet.
vec2 wet_level(vec2 xz) {
	vec2 position = xz / cell_side_m - 0.5;
	ivec2 base = ivec2(floor(position));
	vec2 fraction = position - vec2(base);
	vec2 sum = vec2(0.0);
	for (int dz = 0; dz <= 1; dz++) {
		for (int dx = 0; dx <= 1; dx++) {
			vec2 cell = level_and_depth(base + ivec2(dx, dz));
			if (cell.g >= drawn_min_depth_m) {
				// Never zero, so that one wet cell of the four gives its level over the whole square.
				vec2 weight = max(1.0 - abs(vec2(ivec2(dx, dz)) - fraction), vec2(0.001));
				sum += vec2(cell.r, 1.0) * (weight.x * weight.y);
			}
		}
	}
	return sum.y > 0.0 ? vec2(sum.x / sum.y, 1.0) : vec2(0.0);
}

// How far from the edge of a trench, in cells, one of the four around a point may be of those dug: a diagonal.
const float DUG_CELLS_REACH = 1.5;

// The ground that would be drawn here without the ditches: that of the cells, between their centres, and the shape of
// what has been dug. The cells of a trench lie at its bottom, lower than the ground drawn beside them: there, the
// highest.
float ground_without_ditches(vec2 xz) {
	vec2 position = xz / cell_side_m - 0.5;
	ivec2 base = ivec2(floor(position));
	vec2 fraction = position - vec2(base);
	vec4 heights;
	for (int corner = 0; corner < 4; corner++) {
		ivec2 cell = clamp(base + ivec2(corner & 1, corner >> 1), ivec2(0), map_cells - ivec2(1));
		vec2 texel = texelFetch(surface, cell, 0).rg;
		heights[corner] = texel.r - texel.g;
	}
	float land = mix(mix(heights.x, heights.y, fraction.x), mix(heights.z, heights.w, fraction.x), fraction.y);
	vec4 dug = dug_field(xz);
	if (!dug_reaches(dug)) {
		return land;
	}
	float highest = max(max(heights.x, heights.y), max(heights.z, heights.w));
	return min(dug.x < cell_side_m * DUG_CELLS_REACH ? highest : land, dug_height(dug));
}

// Whether a point is in the mouth of a ditch: where its shape lies under that ground. A ditch deeper than its bank is
// drawn opens wider than its own width.
bool is_in_a_mouth(vec4 ditch, float ground) {
	return ditch_reaches(ditch) && ditch_height(ditch) < ground;
}

// Whether the water in the mouth of a ditch is that of the sheet, which floods the ground there would be: at the
// opening into a river or a trench. Elsewhere in a mouth it is the ribbon's.
bool is_flooded_by_the_sheet(vec2 xz, float ground) {
	vec2 sheet = wet_level(xz);
	return sheet.y > 0.0 && sheet.x > ground && depth_at(xz) >= drawn_min_depth_m;
}

// Colour and opacity of water this deep. Transparent just at the least drawn depth.
vec4 water_colour(float depth) {
	float shore = clamp((depth - drawn_min_depth_m) / edge_fade_depth_m, 0.0, 1.0);
	float deep = clamp(depth / deep_colour_depth_m, 0.0, 1.0);
	return vec4(mix(shallow_colour, deep_colour, deep), mix(shallow_opacity, deep_opacity, deep) * shore);
}
