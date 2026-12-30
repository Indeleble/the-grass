// The surface of the water (render 026): a sheet raised to the level of the solver's texture, coloured and faded by
// the depth read per pixel. It only reads the texture (ADR-0010 D9); every design value arrives as a uniform from
// data/game/water_view.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back;

// One texel per cell, x east and y south: red is the level of the surface and green that level less the bed of the
// cell, in metres (render 024): the depth of the water, but negative while the water is inside the ditch of the cell.
// Read texel by texel, never filtered: the view does not interpolate the solver (ADR-0010 D9), and a 32-bit float
// texture need not be filterable on every GPU.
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

// How far, in cells, a dry vertex looks for water to take its level from. WaterSurfaceView sets it to the distance between
// vertices: a pixel reads only the cells of the square of vertices it lies in, and those are within that distance of each
// corner, so every corner of a square that shows water has found it, and none leans on dry ground. Only on the bank of a
// trench does a pixel look further, and there so do the corners (see dug_shore_level).
uniform int shore_reach_cells;

varying vec2 world_xz;
// 1 where the vertex has water within its reach; a triangle with none at all is dropped before any read.
varying float near_water;

vec2 level_and_depth(ivec2 cell) {
	vec2 texel = texelFetch(surface, clamp(cell, ivec2(0), map_cells - ivec2(1)), 0).rg;
	// A ditch that holds its water paints a negative depth: for the sheet it is dry ground at the level of the cell, or
	// it would draw the shore of the water beside it back.
	return vec2(texel.r - min(texel.g, 0.0), max(texel.g, 0.0));
}

// What has been dug with a shape (suavizado 007b): the terrain carves it from the same field.
#include "res://Terrain/dug_field.gdshaderinc"

// Technical tolerances and blends: ground of the cells this little under the bottom of a shape is that bottom; the two
// depths pass into one another over these widths, or a line would show where one takes over from the other.
const float DUG_BED_SLACK_M = 0.05;
const float DUG_BED_BLEND_M = 0.25;
const float DUG_EDGE_BLEND_M = 0.5;

// The level around a point from the wet cells only, of the four whose centres surround it: the same that depth_at reads.
// y is 0 where none is wet.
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

// What a trench holds, in y of its level: its water or nothing found, as wet_level gives them, or dry.
const float DUG_WET = 1.0;
const float DUG_UNKNOWN = 0.0;
const float DUG_DRY = -1.0;

// What a trench holds at a point inside it, whose bottom is given. A dry cell at the bottom, of the four around, says that
// water has not reached it, whatever the cells of another trench beside it hold.
vec2 dug_water_at(vec2 xz, float bottom) {
	vec2 own = level_and_depth(ivec2(floor(xz / cell_side_m)));
	if (own.g < drawn_min_depth_m) {
		ivec2 base = ivec2(floor(xz / cell_side_m - 0.5));
		for (int corner = 0; corner < 4; corner++) {
			vec2 cell = level_and_depth(base + ivec2(corner & 1, corner >> 1));
			if (cell.g < drawn_min_depth_m && cell.r < bottom + DUG_BED_SLACK_M) {
				return vec2(0.0, DUG_DRY);
			}
		}
	}
	return wet_level(xz);
}

// How far inside the drawn edge the water of a bank is looked for, in cells. Half a cell first, the axis of the narrowest
// trench, where one of the four cells around is always one of those dug; further in only for the corners of its ends, whose
// cells may not have been. Each inset goes in stretches short enough to see the ground between two trenches.
const float DUG_INSET_CELLS = 0.5;
const int DUG_INSETS = 3;
const int DUG_STRETCHES = 2;

// Steps down to the drawn edge: past the corner of an end, the distance is first the one to its line and then to its side.
const int DUG_DESCENTS = 2;

// The way up the bank at a point, away from the drawn edge; zero where the field is level. Read on both sides, or beside a
// crease of the field it would lean to one of them.
vec2 dug_uphill(vec2 xz) {
	vec2 along_x = vec2(dug_sample_m, 0.0);
	vec2 along_z = vec2(0.0, dug_sample_m);
	vec2 rise = vec2(
			dug_field(xz + along_x).x - dug_field(xz - along_x).x,
			dug_field(xz + along_z).x - dug_field(xz - along_z).x);
	float steepness = length(rise);
	return steepness > 0.0 ? rise / steepness : vec2(0.0);
}

// The level of the water of the trench a point lies in or on the bank of, straight down at its foot. It never leaves the
// trench it has entered: the next one may hold other water.
vec2 dug_foot_level(vec2 xz, float edge_distance) {
	vec2 edge = xz;
	vec2 uphill = vec2(0.0);
	for (int descent = 0; descent < DUG_DESCENTS; descent++) {
		uphill = dug_uphill(edge);
		edge -= uphill * max(0.0, edge_distance);
		edge_distance = dug_field(edge).x;
		if (edge_distance <= 0.0) {
			break;
		}
	}
	float stretch = DUG_INSET_CELLS * cell_side_m / float(DUG_STRETCHES);
	bool entered = edge_distance <= 0.0;
	for (int step_in = 1; step_in <= DUG_INSETS * DUG_STRETCHES; step_in++) {
		vec2 foot = edge - uphill * max(0.0, edge_distance + float(step_in) * stretch);
		vec4 field = dug_field(foot);
		bool inside = field.x <= 0.0;
		if (entered && !inside) {
			break;
		}
		entered = inside;
		if (inside && step_in % DUG_STRETCHES == 0) {
			vec2 level = dug_water_at(foot, field.y);
			if (level.y != DUG_UNKNOWN) {
				return level;
			}
		}
	}
	return vec2(0.0, DUG_UNKNOWN);
}

// Whether the water of the wet cell under a point is that of the point. Inside a trench it is, unless the ground between two
// lies on the way to the centre of the cell. On a bank, only where the cell was not dug: a dug one lies at the bottom, with
// its centre inside the drawn edge or, for a band askew to the cells, just past it.
bool is_own_water(vec2 xz, vec2 centre, float bed, float edge_distance) {
	if (edge_distance <= 0.0) {
		return dug_field(mix(xz, centre, 0.5)).x <= 0.0;
	}
	vec4 field = dug_field(centre);
	return field.x >= DUG_INSET_CELLS * cell_side_m || abs(bed - field.y) >= DUG_BED_SLACK_M;
}

// The level of the water over what is drawn at a point. A bank is drawn over cells that nobody dug and, in rock, that stand
// upright beside the trench, and also over cells of the next one: it takes the water of the trench at its foot. Not under
// water that was there undug, a river or a flood, which covers the bank with its own.
vec2 dug_level(vec2 xz, float edge_distance) {
	ivec2 cell = ivec2(floor(xz / cell_side_m));
	vec2 own = level_and_depth(cell);
	vec2 centre = (vec2(cell) + 0.5) * cell_side_m;
	if (own.g >= drawn_min_depth_m && is_own_water(xz, centre, own.r - own.g, edge_distance)) {
		return wet_level(xz);
	}
	vec2 level = dug_foot_level(xz, edge_distance);
	return level.y == DUG_UNKNOWN ? wet_level(xz) : level;
}

// Whether a square of the sheet with a corner here may show the bank of a trench: a tile covers all that its field reaches.
bool is_near_dug(vec2 xz) {
	float side = float(shore_reach_cells) * cell_side_m;
	return dug_layer_at(xz + vec2(-side, -side)) >= 0 || dug_layer_at(xz + vec2(side, -side)) >= 0
			|| dug_layer_at(xz + vec2(-side, side)) >= 0 || dug_layer_at(xz + vec2(side, side)) >= 0;
}

// The highest level of the wet cells of a square ring around one; y is 0 where none is wet.
vec2 highest_of_ring(ivec2 cell, int ring) {
	vec2 highest = vec2(0.0);
	for (int dz = -ring; dz <= ring; dz++) {
		int stride = abs(dz) == ring ? 1 : 2 * ring;
		for (int dx = -ring; dx <= ring; dx += stride) {
			vec2 neighbour = level_and_depth(cell + ivec2(dx, dz));
			if (neighbour.g >= drawn_min_depth_m) {
				highest = vec2(highest.y > 0.0 ? max(highest.x, neighbour.r) : neighbour.r, 1.0);
			}
		}
	}
	return highest;
}

// The nearest water of a trench whose bank a corner of the sheet may show: as far as a pixel of its square may look for it,
// the bank down to its foot and the cells around that. The nearest and no more, so that no other water tilts the sheet;
// of two as near, the highest, for the lowest would sink the sheet under the bank of the other and leave a hole in it.
vec2 dug_shore_level(ivec2 cell, float own_level) {
	float bank_cells = dug_margin_m / cell_side_m + float(DUG_INSETS) * DUG_INSET_CELLS;
	int reach = shore_reach_cells + int(ceil(bank_cells)) + 1;
	for (int ring = shore_reach_cells + 1; ring <= reach; ring++) {
		vec2 highest = highest_of_ring(cell, ring);
		if (highest.y > 0.0) {
			return highest;
		}
	}
	return vec2(own_level, 0.0);
}

// A dry cell gives the level of the ground: a shore vertex takes the lowest level of the wet cells around it instead, so
// the sheet does not climb the bank. The lowest and not the mean: beside a dyke or two channels, the mean would lift the
// low water or sink the high one, while the lowest can only tuck the shore under the ground, where it is not seen.
vec2 shore_level(ivec2 cell, float own_level) {
	float lowest = own_level;
	bool wet = false;
	for (int dz = -shore_reach_cells; dz <= shore_reach_cells; dz++) {
		for (int dx = -shore_reach_cells; dx <= shore_reach_cells; dx++) {
			vec2 neighbour = level_and_depth(cell + ivec2(dx, dz));
			if (neighbour.g >= drawn_min_depth_m) {
				lowest = wet ? min(lowest, neighbour.r) : neighbour.r;
				wet = true;
			}
		}
	}
	return vec2(lowest, wet ? 1.0 : 0.0);
}

// The level of a corner of the sheet over a dry cell; y is 0 where no water that its squares may show is near. On the bank
// of a trench, that of the trench: with two waters at hand, the other would sink the sheet under this bank.
vec2 dry_corner_level(ivec2 cell, vec2 xz, float own_level) {
	vec4 field = dug_field(xz);
	if (dug_reaches(field)) {
		vec2 foot = dug_foot_level(xz, field.x);
		if (foot.y == DUG_WET) {
			return foot;
		}
	}
	vec2 level = shore_level(cell, own_level);
	return level.y <= 0.0 && is_near_dug(xz) ? dug_shore_level(cell, own_level) : level;
}

void vertex() {
	world_xz = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
	// The centre of cell (x, z) is at (x + 0.5, z + 0.5) sides of a cell, as in Terrain3DView.
	ivec2 cell = ivec2(round(world_xz / cell_side_m - 0.5));
	vec2 own = level_and_depth(cell);
	vec2 level = own.g >= drawn_min_depth_m ? vec2(own.r, 1.0) : dry_corner_level(cell, world_xz, own.r);
	VERTEX.y = level.x;
	near_water = level.y;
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

void fragment() {
	// The terrain is drawn from half a cell in (its draw_offset_m, render 027, is always half a cell: the terrain draws the
	// cell centres), and the skirt starts there. Clip to the same square so no water lies beyond the drawn terrain
	// (render 040). Half a cell is tied to the terrain's offset; if that ever changes, pass it here as a uniform.
	vec2 clip_min_m = vec2(cell_side_m * 0.5);
	vec2 clip_max_m = vec2(map_cells) * cell_side_m - clip_min_m;
	if (near_water <= 0.0 || any(lessThan(world_xz, clip_min_m)) || any(greaterThan(world_xz, clip_max_m))) {
		discard;
	}

	float depth = depth_at(world_xz);
	// Where something is dug, the ground drawn is not that of the cells: there is water wherever the level around lies over
	// the drawn bank or bottom, also over a cell that was not dug. Past the drawn edge the bank rises over it, and the
	// ground, which writes its depth, hides the sheet.
	vec4 field = dug_field(world_xz);
	if (dug_reaches(field)) {
		vec2 level = dug_level(world_xz, field.x);
		if (level.y == DUG_DRY) {
			// Only what is carved under the water beside it: past the bank, the land keeps its shore.
			vec2 beside = wet_level(world_xz);
			depth = beside.y > 0.0 && dug_height(field) < beside.x ? 0.0 : depth;
		} else if (level.y == DUG_WET) {
			float drawn = level.x - dug_height(field);
			// Inside the drawn edge the depth is that over the drawn ground, or the steps of the cells would show in its colour.
			// Not where the cells stand lower than the bottom of the shape, as a river bed does, nor outside the edge, where the
			// land may be flooded: there the greatest of the two.
			float above_bed = level.x - depth - field.y;
			float inside = (1.0 - smoothstep(0.0, DUG_EDGE_BLEND_M, field.x))
					* smoothstep(-DUG_BED_SLACK_M - DUG_BED_BLEND_M, -DUG_BED_SLACK_M, above_bed);
			depth = mix(max(depth, drawn), drawn, inside);
		}
	}
	if (depth < drawn_min_depth_m) {
		discard;
	}

	// Transparent just at the least drawn depth. At the centre of a cell the depth is the cell's own, so there it shows
	// water if and only if it meets the threshold; between centres the shore follows the bilinear depth, without the
	// steps of the cells (CA-H026-3). "Not interpolating" (ADR-0010 D9) is about time, between steps, not about space.
	float shore = clamp((depth - drawn_min_depth_m) / edge_fade_depth_m, 0.0, 1.0);
	float deep = clamp(depth / deep_colour_depth_m, 0.0, 1.0);
	ALBEDO = mix(shallow_colour, deep_colour, deep);
	ALPHA = mix(shallow_opacity, deep_opacity, deep) * shore;
}
