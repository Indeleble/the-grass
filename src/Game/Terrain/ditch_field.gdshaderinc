// The field of the irrigation ditches (story obras-hidraulicas 017e; ADR-0017 D5): the same shape as that of what has been
// dug, with the signed distance to the drawn edge of a ditch and the height of its bed. DugTileTextures sets these from
// data/game/terrain_view/; every uniform starts with "ditch_", as Terrain3DView.ShareDitches gives them all to whoever is
// cut against the same shape. A chunk side of 0 means no field.
#include "res://Terrain/dug_field.gdshaderinc"

uniform highp sampler2DArray ditch_layers : filter_nearest, repeat_disable;
uniform highp sampler2D ditch_indirection : filter_nearest, repeat_disable;
uniform float ditch_chunk_side_m = 0.0;
uniform float ditch_sample_m = 0.25;
uniform float ditch_margin_m = 1.0;
uniform float ditch_bank_slope = 2.0;
uniform float ditch_toe_m = 0.15;
uniform int ditch_ray_steps_max = 0;
uniform float ditch_ray_advance_max_m = 0.1;

vec4 ditch_field(vec2 world) {
 return carved_field(ditch_layers, ditch_indirection, world, ditch_chunk_side_m, ditch_sample_m, ditch_margin_m,
   ditch_bank_slope, ditch_toe_m);
}

bool ditch_reaches(vec4 field) {
 return ditch_chunk_side_m > 0.0 && field.x < ditch_margin_m - DUG_MARGIN_SLACK_M;
}

float ditch_height(vec4 field) {
 return ditch_reaches(field) ? field.y + max(0.0, field.x + ditch_toe_m) * ditch_bank_slope : 1e6;
}

// What a ditch is deep: its bank rises this much from the toe to the drawn edge.
float ditch_depth_m() {
 return ditch_toe_m * ditch_bank_slope;
}

// Most a step may advance over the map near a ditch, so that a ray cannot jump over one nor over the ground beside it: as
// far as the edge is, inside or outside, and the advance of the data close to it. No limit where no ditch reaches.
float ditch_advance_max_m(vec4 field) {
 return ditch_reaches(field) ? max(ditch_ray_advance_max_m, abs(field.x)) : 1e6;
}
