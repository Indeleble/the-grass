// The water inside an irrigation ditch (story obras-hidraulicas 017h): a ribbon along its trace (017g) raised to the
// level of the cells of its chain and cut, pixel by pixel, against the shape the terrain carves (ADR-0017 D5).
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back;
// Where two ditches meet their ribbons overlap by the margin of the mesh: only the first one paints a pixel, or there
// would be a patch of double water. Not the value of plan_fill.gdshader, whose plans are drawn over the water.
stencil_mode read, write, compare_not_equal, 2;

#include "res://Water/water_look.gdshaderinc"

varying vec2 world_xz;
varying float level_m;
varying flat float is_drawn;
// How far from the axis, to one side or the other, and how far its own mouth goes.
varying float across_m;
varying float half_mouth_m;

// Whether a cell of the chain is not of the ditch but the hole of a mouth, a river or a trench: its ground lies a whole
// ditch below the bed here. The water inside a ditch is painted with a negative depth, so that cell is never a hole.
bool is_hole(vec2 texel, float bed) {
	return texel.g >= 0.0 && texel.r - texel.g < bed - ditch_depth_m();
}

// The level at a corner: that of the two cells of the chain it lies between, or that of the other where one is a hole.
float chain_level(ivec2 from_cell, ivec2 to_cell, float weight, float bed) {
	vec2 from_texel = texelFetch(surface, from_cell, 0).rg;
	vec2 to_texel = texelFetch(surface, to_cell, 0).rg;
	bool is_from_hole = is_hole(from_texel, bed);
	bool is_to_hole = is_hole(to_texel, bed);
	if (is_from_hole && !is_to_hole) {
		return to_texel.r;
	}
	if (is_to_hole && !is_from_hole) {
		return from_texel.r;
	}
	return mix(from_texel.r, to_texel.r, weight);
}

// Technical tolerance: a ribbon paints this little past its own mouth, for the bends of its mesh.
const float MOUTH_SLACK_M = 0.05;

void vertex() {
	world_xz = VERTEX.xz;
	// CUSTOM0: the two cells, as column and row. CUSTOM1: the point of the axis beside the corner, the weight and whether
	// this ribbon draws here.
	ivec2 from_cell = ivec2(CUSTOM0.xy);
	ivec2 to_cell = ivec2(CUSTOM0.zw);
	level_m = chain_level(from_cell, to_cell, CUSTOM1.z, ditch_field(CUSTOM1.xy).y);
	is_drawn = CUSTOM1.w;
	// The left corner of a section comes before the right one, both one sample of the field past the mouth.
	float half_width = distance(VERTEX.xz, CUSTOM1.xy);
	across_m = (VERTEX_ID & 1) == 0 ? -half_width : half_width;
	half_mouth_m = half_width - ditch_sample_m;
	VERTEX.y = level_m;
	// The mesh has none: up, as that of the sheet.
	NORMAL = vec3(0.0, 1.0, 0.0);
}

void fragment() {
	// Past its own mouth there may be that of another ditch, dry or with its own water.
	if (is_drawn < 0.5 || abs(across_m) > half_mouth_m + MOUTH_SLACK_M) {
		discard;
	}
	vec4 field = ditch_field(world_xz);
	float depth = level_m - ditch_height(field);
	float ground = ground_without_ditches(world_xz);
	// Out of the mouth is what overflows, which is the sheet's, and the hole the ditch opens into, over which the ribbon
	// would hang in the air.
	if (depth < drawn_min_depth_m || !is_in_a_mouth(field, ground) || is_flooded_by_the_sheet(world_xz, ground)) {
		discard;
	}
	vec4 colour = water_colour(depth);
	ALBEDO = colour.rgb;
	ALPHA = colour.a;
}
