// The field of what has been dug (suavizado 006; ADR-0017, note of 2026-12-28), shared by the terrain, which carves it,
// and by the sheet of water, which is cut against the same shape. DugTileTextures sets these from data/game/terrain_view/;
// a chunk side of 0 means no field. One tile per view chunk with something dug near it, samples on the corners, read one by
// one. r: signed distance in metres to the drawn edge (negative inside, the margin where nothing reaches); g: height of its
// bottom in metres.
#ifndef DUG_FIELD_INCLUDED
#define DUG_FIELD_INCLUDED

uniform highp sampler2DArray dug_layers : filter_nearest, repeat_disable;
uniform highp sampler2D dug_indirection : filter_nearest, repeat_disable;
uniform float dug_chunk_side_m = 0.0;
uniform float dug_sample_m = 0.5;
uniform float dug_margin_m = 6.0;
uniform float dug_bank_slope = 1.0;
uniform float dug_toe_m = 0.3;

// A technical tolerance: a distance this close to the margin is "nothing here".
const float DUG_MARGIN_SLACK_M = 0.01;

// The layer of the tile of a field over a point, or -1 where there is none. The irrigation ditches have a field of the
// same shape (ditch_field.gdshaderinc), so these two take theirs.
int carved_layer_at(highp sampler2D indirection, float chunk_side_m, vec2 world) {
 if (chunk_side_m <= 0.0) {
  return -1;
 }
 ivec2 chunk = ivec2(floor(world / chunk_side_m));
 if (any(lessThan(chunk, ivec2(0))) || any(greaterThanEqual(chunk, textureSize(indirection, 0)))) {
  return -1;
 }
 return int(texelFetch(indirection, chunk, 0).r + 0.5) - 1;
}

// Distance, bottom and how the drawn ground rises along x and z: with the bottom, which changes where two shapes meet, and
// from the toe up also with the distance. The margin where there is no tile.
vec4 carved_field(highp sampler2DArray layers, highp sampler2D indirection, vec2 world, float chunk_side_m, float sample_m,
  float margin_m, float bank_slope, float toe_m) {
 int layer = carved_layer_at(indirection, chunk_side_m, world);
 if (layer < 0) {
  return vec4(margin_m, 0.0, 0.0, 0.0);
 }
 ivec2 chunk = ivec2(floor(world / chunk_side_m));
 vec2 local = (world - vec2(chunk) * chunk_side_m) / sample_m;
 ivec2 corner = clamp(ivec2(floor(local)), ivec2(0), ivec2(textureSize(layers, 0).x - 2));
 vec2 f = clamp(local - vec2(corner), vec2(0.0), vec2(1.0));
 vec2 s00 = texelFetch(layers, ivec3(corner, layer), 0).rg;
 vec2 s10 = texelFetch(layers, ivec3(corner + ivec2(1, 0), layer), 0).rg;
 vec2 s01 = texelFetch(layers, ivec3(corner + ivec2(0, 1), layer), 0).rg;
 vec2 s11 = texelFetch(layers, ivec3(corner + ivec2(1, 1), layer), 0).rg;
 vec2 value = mix(mix(s00, s10, f.x), mix(s01, s11, f.x), f.y);
 vec2 along_x = mix(s10 - s00, s11 - s01, f.y);
 vec2 along_z = mix(s01 - s00, s11 - s10, f.x);
 float bank = value.x > -toe_m ? bank_slope : 0.0;
 vec2 rise = (vec2(along_x.x, along_z.x) * bank + vec2(along_x.y, along_z.y)) / sample_m;
 return vec4(value, rise);
}

int dug_layer_at(vec2 world) {
 return carved_layer_at(dug_indirection, dug_chunk_side_m, world);
}

vec4 dug_field(vec2 world) {
 return carved_field(dug_layers, dug_indirection, world, dug_chunk_side_m, dug_sample_m, dug_margin_m, dug_bank_slope,
   dug_toe_m);
}

bool dug_reaches(vec4 field) {
 return field.x < dug_margin_m - DUG_MARGIN_SLACK_M;
}

// Bottom, then a straight bank up from its toe.
float dug_height(vec4 field) {
 return dug_reaches(field) ? field.y + max(0.0, field.x + dug_toe_m) * dug_bank_slope : 1e6;
}

#endif
