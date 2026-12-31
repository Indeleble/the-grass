// The water inside an irrigation ditch (story obras-hidraulicas 017h): a ribbon along its trace (017g) raised to the
// level of the cells of its chain and cut, pixel by pixel, against the shape the terrain carves (ADR-0017 D5).
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back;
// Where two ditches meet their ribbons overlap by the margin of the mesh: only the first one paints a pixel, or there
// would be a patch of double water. Not the value of plan_fill.gdshader, whose plans are drawn over the water.
stencil_mode read, write, compare_not_equal, 2;

#include "res://Water/water_look.gdshaderinc"
#include "res://Terrain/ditch_field.gdshaderinc"

varying vec2 world_xz;
varying float level_m;
varying flat float is_drawn;

// The level at a corner: that of the two cells of the chain it lies between. A cell whose ground lies a whole ditch
// below the bed here is not one of the ditch but the hole of a mouth, a river or a trench: the other cell's level goes
// on.
float chain_level(ivec2 from_cell, ivec2 to_cell, float weight, float bed) {
	vec2 from_texel = texelFetch(surface, from_cell, 0).rg;
	vec2 to_texel = texelFetch(surface, to_cell, 0).rg;
	float lowest_ground = bed - ditch_depth_m();
	bool is_from_hole = from_texel.r - from_texel.g < lowest_ground;
	bool is_to_hole = to_texel.r - to_texel.g < lowest_ground;
	if (is_from_hole && !is_to_hole) {
		return to_texel.r;
	}
	if (is_to_hole && !is_from_hole) {
		return from_texel.r;
	}
	return mix(from_texel.r, to_texel.r, weight);
}

// Technical tolerance: ground this little under the bed of the ditch is still the bed.
const float BED_SLACK_M = 0.05;

// The ground of the cells as it is drawn, between their centres.
float ground_at(vec2 xz) {
	vec2 position = xz / cell_side_m - 0.5;
	ivec2 base = ivec2(floor(position));
	vec2 fraction = position - vec2(base);
	float heights[4];
	for (int corner = 0; corner < 4; corner++) {
		ivec2 cell = clamp(base + ivec2(corner & 1, corner >> 1), ivec2(0), map_cells - ivec2(1));
		vec2 texel = texelFetch(surface, cell, 0).rg;
		heights[corner] = texel.r - texel.g;
	}
	return mix(mix(heights[0], heights[1], fraction.x), mix(heights[2], heights[3], fraction.x), fraction.y);
}

// Whether the ground drawn here lies under the ditch: the bank of a trench or of a river it opens into, where the
// ribbon would hang in the air. A trench is read from its field, since its cells lie lower than the ground drawn beside
// them.
bool is_over_a_hole(vec2 xz, float ditch_ground, float cell_ground, float bed) {
	vec4 dug = dug_field(xz);
	return dug_reaches(dug) ? dug_height(dug) < ditch_ground : cell_ground < bed - BED_SLACK_M;
}

void vertex() {
	world_xz = VERTEX.xz;
	// CUSTOM0: the two cells, as column and row. CUSTOM1: the point of the axis beside the corner, the weight and whether
	// this ribbon draws here.
	ivec2 from_cell = ivec2(CUSTOM0.xy);
	ivec2 to_cell = ivec2(CUSTOM0.zw);
	level_m = chain_level(from_cell, to_cell, CUSTOM1.z, ditch_field(CUSTOM1.xy).y);
	is_drawn = CUSTOM1.w;
	VERTEX.y = level_m;
	// The mesh has none: up, as that of the sheet.
	NORMAL = vec3(0.0, 1.0, 0.0);
}

void fragment() {
	vec4 field = ditch_field(world_xz);
	// Never past the drawn edge: what overflows is the sheet's.
	if (is_drawn < 0.5 || !ditch_reaches(field) || field.x > 0.0) {
		discard;
	}
	float ground = ditch_height(field);
	float depth = level_m - ground;
	float cell_ground = ground_at(world_xz);
	if (depth < drawn_min_depth_m || is_over_a_hole(world_xz, ground, cell_ground, field.y)) {
		discard;
	}
	// Where the sheet already draws over the ground there is, at a mouth, the ribbon leaves it the water. On the bank of a
	// river that ground may lie under the shape of the ditch.
	vec2 sheet = wet_level(world_xz);
	if (sheet.y > 0.0 && sheet.x > min(ground, cell_ground) && depth_at(world_xz) >= drawn_min_depth_m) {
		discard;
	}
	vec4 colour = water_colour(depth);
	ALBEDO = colour.rgb;
	ALPHA = colour.a;
}
