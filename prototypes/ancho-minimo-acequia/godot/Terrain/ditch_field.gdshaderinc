// PROTOTYPE, NOT FOR PRODUCTION (historia obras-hidraulicas 042). The field of the ditches in three ways, chosen with
// DITCH_MODE: 0 = today (distance to the edge, 017e); 1 = option A as written (signed distance to the axis, half the width,
// depth and bed, mixed between the four samples); 2 = A with the way the axis runs in place of the depth, where each sample
// is a straight piece of ditch and the pieces of different ditches are joined, never mixed.
#include "res://Terrain/dug_field.gdshaderinc"

#ifndef DITCH_MODE
#define DITCH_MODE 2
#endif

uniform highp sampler2D ditch_indirection : filter_nearest, repeat_disable;
uniform float ditch_chunk_side_m = 0.0;
uniform float ditch_sample_m = 0.25;
uniform float ditch_margin_m = 1.0;
uniform int ditch_ray_steps_max = 0;
#if DITCH_MODE == 0
uniform highp sampler2DArray ditch_layers : filter_nearest, repeat_disable;
uniform float ditch_bank_slope = 2.0;
uniform float ditch_toe_m = 0.15;
uniform float ditch_ray_advance_max_m = 0.1;
#else
uniform highp usampler2DArray ditch_layers : filter_nearest, repeat_disable;
uniform float ditch_toe_max_m = 0.15;
uniform float ditch_toe_share = 0.3;
uniform float ditch_advance_share = 0.25;
#endif

struct DitchAt {
 bool near;
 float edge;     // to the drawn edge, negative inside
 float toe;      // how far inside it the bank starts
 float height;   // of the drawn ground
 float bank;     // how steep the bank is where the point is
 float advance;  // most a step may go over the map
 float speck;    // a pixel this wide shows no relief
 vec2 rise;      // of the drawn ground along x and z
};

DitchAt no_ditch() {
 return DitchAt(false, 1e3, 0.0, 1e6, 0.0, 1e6, 1e6, vec2(0.0));
}

// Whether the tile over a point has any ditch.
bool ditch_tile_at(vec2 world) {
 if (ditch_chunk_side_m <= 0.0) {
  return false;
 }
 ivec2 chunk = ivec2(floor(world / ditch_chunk_side_m));
 return all(greaterThanEqual(chunk, ivec2(0))) && all(lessThan(chunk, textureSize(ditch_indirection, 0)))
   && texelFetch(ditch_indirection, chunk, 0).r > 0.5;
}

#if DITCH_MODE == 0

DitchAt ditch_at(vec2 world, float land) {
 vec4 field = carved_field(ditch_layers, ditch_indirection, world, ditch_chunk_side_m, ditch_sample_m, ditch_margin_m,
   ditch_bank_slope, ditch_toe_m);
 if (ditch_chunk_side_m <= 0.0 || field.x >= ditch_margin_m - DUG_MARGIN_SLACK_M) {
  return no_ditch();
 }
 return DitchAt(true, field.x, ditch_toe_m, field.y + max(0.0, field.x + ditch_toe_m) * ditch_bank_slope, ditch_bank_slope,
   max(ditch_ray_advance_max_m, abs(field.x)), ditch_toe_m * ditch_bank_slope, field.zw);
}

#else

// The bank goes from the bed to the land, whatever the depth: so the edge lies where the ditch is as wide as it was dug.
DitchAt ditch_profile(float edge, float half_width, float bed, float land, vec2 outwards, vec2 bed_rise) {
 float toe = min(ditch_toe_max_m, ditch_toe_share * 2.0 * half_width);
 float bank = max(land - bed, 0.0) / toe;
 float height = bed >= land ? 1e6 : edge >= 0.0 ? land + edge : bed + max(0.0, edge + toe) * bank;
 return DitchAt(true, edge, toe, height, edge < 0.0 ? bank : 0.0, max(ditch_advance_share * 2.0 * half_width, abs(edge)),
   min(land - bed, 2.0 * half_width), edge > -toe ? outwards * bank : bed_rise);
}

DitchAt ditch_at(vec2 world, float land) {
 if (ditch_chunk_side_m <= 0.0) {
  return no_ditch();
 }
 ivec2 chunk = ivec2(floor(world / ditch_chunk_side_m));
 if (any(lessThan(chunk, ivec2(0))) || any(greaterThanEqual(chunk, textureSize(ditch_indirection, 0)))) {
  return no_ditch();
 }
 vec2 entry = texelFetch(ditch_indirection, chunk, 0).rg;
 int layer = int(entry.r + 0.5) - 1;
 if (layer < 0) {
  return no_ditch();
 }
 vec2 local = (world - vec2(chunk) * ditch_chunk_side_m) / ditch_sample_m;
 ivec2 corner = clamp(ivec2(floor(local)), ivec2(0), ivec2(textureSize(ditch_layers, 0).x - 2));
 vec2 f = clamp(local - vec2(corner), vec2(0.0), vec2(1.0));
 uvec4 a = texelFetch(ditch_layers, ivec3(corner, layer), 0);
 uvec4 b = texelFetch(ditch_layers, ivec3(corner + ivec2(1, 0), layer), 0);
 uvec4 c = texelFetch(ditch_layers, ivec3(corner + ivec2(0, 1), layer), 0);
 uvec4 d = texelFetch(ditch_layers, ivec3(corner + ivec2(1, 1), layer), 0);
 vec4 mixing = vec4((1.0 - f.x) * (1.0 - f.y), f.x * (1.0 - f.y), (1.0 - f.x) * f.y, f.x * f.y);
 vec4 axis = (vec4(uvec4(a.r, b.r, c.r, d.r)) - 32768.0) * 0.0001;
 vec4 bed = vec4(uvec4(a.a, b.a, c.a, d.a)) * 0.0005 + entry.g;

#if DITCH_MODE == 1

 if (a.g == 0u || b.g == 0u || c.g == 0u || d.g == 0u) {
  return no_ditch();
 }
 float s = dot(mixing, axis);
 float half_width = dot(mixing, vec4(uvec4(a.g, b.g, c.g, d.g))) * 0.001;
 vec2 along = vec2(mix(axis.y - axis.x, axis.w - axis.z, f.y), mix(axis.z - axis.x, axis.w - axis.y, f.x)) / ditch_sample_m;
 vec2 bed_rise = vec2(mix(bed.y - bed.x, bed.w - bed.z, f.y), mix(bed.z - bed.x, bed.w - bed.y, f.x)) / ditch_sample_m;
 return ditch_profile(abs(s) - half_width, half_width, dot(mixing, bed), land, along * sign(s), bed_rise);

#else

 uvec4 shape = uvec4(a.b, b.b, c.b, d.b);
 uvec4 cm = shape & uvec4(127u);
 if (cm == uvec4(0u)) {
  // Nothing is drawn here, but the nearest sample may tell how far a ditch is.
  uvec4 closeness = shape >> uvec4(8u);
  uint closest = max(max(closeness.x, closeness.y), max(closeness.z, closeness.w));
  DitchAt none = no_ditch();
  if (closest > 0u) {
   none.near = true;
   none.advance = max(0.1, ditch_margin_m + 0.01 - float(closest) * 0.01 - 1.42 * ditch_sample_m);
  }
  return none;
 }
 uvec4 way = uvec4(a.g, b.g, c.g, d.g);
 uvec4 slot = way >> uvec4(14u);
 // The normal of the axis, kept as a turn around a diamond: no sine needed.
 vec4 turn = vec4(way & uvec4(16383u)) / 4096.0;
 vec4 nx = abs(turn - 2.0) - 1.0;
 vec4 ny = mix(abs(turn - 3.0) - 1.0, 1.0 - abs(turn - 1.0), lessThanEqual(turn, vec4(2.0)));
 vec4 size = inversesqrt(nx * nx + ny * ny);
 nx *= size;
 ny *= size;
 vec4 qx = (vec4(f.x) - vec4(0.0, 1.0, 0.0, 1.0)) * ditch_sample_m;
 vec4 qy = (vec4(f.y) - vec4(0.0, 0.0, 1.0, 1.0)) * ditch_sample_m;
 axis += nx * qx + ny * qy;
 // How far past the end of its ditch the point is; well before it where the sample is far from both ends.
 vec4 past = vec4(shape >> uvec4(8u)) * 0.005 - 0.605 + ny * qx - nx * qy;
 vec4 is_there = vec4(greaterThan(cm, uvec4(0u)));

 DitchAt best = no_ditch();
 for (int first = 0; first < 4; first++) {
  if (cm[first] == 0u || (first > 0 && slot[first] == slot[0] && cm[0] > 0u) || (first > 1 && slot[first] == slot[1] && cm[1] > 0u)
    || (first > 2 && slot[first] == slot[2] && cm[2] > 0u)) {
   continue;
  }
  // The samples of one ditch are mixed; each already says where the axis is from the point, so any share of them will do.
  vec4 share = (mixing + 1e-4) * is_there * vec4(equal(slot, uvec4(slot[first])));
  share /= share.x + share.y + share.z + share.w;
  vec4 same_way = share * sign(nx * nx[first] + ny * ny[first] + 1e-5);
  float s = dot(same_way, axis);
  vec2 normal = vec2(dot(same_way, nx), dot(same_way, ny));
  float end = dot(share, past);
  vec2 end_way = vec2(dot(share, ny), -dot(share, nx));
  float half_width = float(cm[first]) * 0.005;
  bool is_round = (shape[first] & 128u) != 0u;
  float edge = abs(s) - half_width;
  vec2 outwards = normal * sign(s);
  if (is_round && end > 0.0) {
   float from_end = length(vec2(s, end));
   edge = from_end - half_width;
   outwards = (normal * s + end_way * end) / max(from_end, 1e-4);
  } else if (!is_round && end > edge) {
   edge = end;
   outwards = end_way;
  }
  DitchAt here = ditch_profile(edge, half_width, dot(share, bed), land, outwards, vec2(0.0));
  if (here.height < best.height) {
   float advance = min(best.advance, here.advance);
   best = here;
   best.advance = advance;
  } else {
   best.advance = min(best.advance, here.advance);
   best.near = true;
  }
 }
 return best;

#endif
}

#endif
