// Derived from the shader that Terrain3D 1.1.0 generates for a default Terrain3DMaterial.
// Copyright (c) 2023-2026 Cory Petkovsek, Roope Palmroos, and Contributors. MIT License: addons/terrain_3d/LICENSE.txt
// Changed lines only:
//  1. the uniform `draw_offset_m` and the initial value of `displacement` in vertex();
//  2. the four smooth normals in the `bilerp` branch of fragment(), with four more height reads.
//  3. (story 020a) with `_background_mode` 0: vertices outside every region are dropped, the blend to `ground_level`
//     is skipped, and a missing north or west neighbour in the normals takes the height of the opposite neighbour.
//  4. (story 023b-2) the road uniforms and functions, and the ALBEDO line of fragment(), which paints the road over
//     the ground colour.
//  5. (story 032b) the grass uniforms and functions, which paint the grass between the ground colour and the road.
//  6. (suavizado 006) the uniforms and functions of what has been dug, and the end of fragment(): where dug, the colour,
//     the normal, the lit point and the depth of the pixel are those of the bank or the bottom. DEPTH is written for every pixel.
//  7. (story 017a) in the shadow pass, where nothing dug lies under the pixel, the normals and the paint are skipped.
//  8. (story render 046) with PLAIN_GROUND, fragment() does not blend the materials of Terrain3D.
//  9. (story 017e) the irrigation ditches are carved with what has been dug: the lowest of the two and the ground.
// Terrain3D ignores the position of its node, so the half cell of ADR-0017 D2 is added here, to the final vertex:
// heights, colour, control and normals are still read in texel space and move with the geometry. The generated normals
// are forward differences, which belong to the point half a cell further on: with them a crest is lit half a cell
// before its place. Central differences belong to the height point itself. The distant normal is left as generated.
// Consequence for code added to this shader: `v_vertex` is in texel space; its world position is v_vertex + offset.
// Terrain3D's own CPU queries (get_height, get_intersection) and its instancer know nothing of the offset.
// Upgrading Terrain3D means deriving this file again.
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx, skip_vertex_transform;

// TEMPORARY (story render 046): the ground has one white texture (Terrain3DView.ApplyPlainMaterial), so its materials are
// not blended, which saves 0.25 to 0.42 ms of GPU. Remove this line, and the branch it opens in fragment(), when the
// first real texture arrives: with it the shader would not show it. PlainGroundTests fails that day.
#define PLAIN_GROUND

uniform float draw_offset_m = 0.0;

// The road field (story 023b): TerrainRoadBinding sets all of these from data/game/terrain_view/. None has a default
// value; without them road_chunk_side_m is 0 and no road is painted.
uniform highp sampler2DArray road_layers : filter_nearest, repeat_disable;
uniform highp sampler2D road_indirection : filter_nearest, repeat_disable;
uniform float road_chunk_side_m;
uniform float road_cell_m;
uniform float road_margin_m;
uniform vec3 road_built_colour : source_color;
uniform float road_edge_width_m;
uniform float road_edge_shade_fraction;
uniform float road_in_works_fill_opacity_fraction;
uniform float road_in_works_edge_opacity_fraction;
uniform float road_edge_noise_m;
uniform float road_noise_wavelength_m;
uniform float road_surface_variation_fraction;

// The grass (story 032b): TerrainGreeneryBinding sets all of these from data/game/terrain_view/. One layer for each
// region, red the green cover and green the dry one (story 032). With grass_regions at zero no grass is painted.
uniform highp sampler2DArray grass_layers : filter_nearest, repeat_disable;
uniform ivec2 grass_regions;
uniform float grass_strength[256];
uniform vec3 grass_green_colour : source_color;
uniform vec3 grass_parched_colour : source_color;





































group_uniforms private;
uniform vec3 _target_pos = vec3(0.f);
uniform float _mesh_size = 48.f;
uniform float _subdiv = 1.f;
uniform float _tessellation_level = 0.f;
uniform uint _background_mode = 1u; 
uniform uint _mouse_layer = 0x80000000u; 
uniform float _vertex_spacing = 1.0;
uniform float _vertex_density = 1.0; 
uniform float _region_size = 1024.0;
uniform float _region_texel_size = 0.0009765625; 
uniform int _region_map_size = 32;
uniform int _region_map[1024];
uniform vec2 _region_locations[1024];


uniform float _texture_normal_depth_array[32];
uniform float _texture_ao_strength_array[32];
uniform float _texture_ao_affect_array[32];
uniform float _texture_roughness_mod_array[32];
uniform float _texture_uv_scale_array[32];
uniform vec2 _texture_detile_array[32];
uniform vec4 _texture_color_array[32];
uniform highp sampler2DArray _height_maps : repeat_disable;
uniform highp sampler2DArray _control_maps : repeat_disable;



uniform highp sampler2DArray _color_maps : source_color,  filter_linear_mipmap_anisotropic , repeat_disable;
uniform highp sampler2DArray _texture_array_albedo : source_color,  filter_linear_mipmap_anisotropic , repeat_enable;
uniform highp sampler2DArray _texture_array_normal : hint_normal,  filter_linear_mipmap_anisotropic , repeat_enable;
uniform vec3 _light_direction = vec3(0., 0., 0);
uniform vec3 _light_color : source_color = vec3(1.0, 1.0, .735);
group_uniforms;


group_uniforms general_uniforms;
uniform float ground_level : hint_range(-1000., 1000.) = 0.0;
uniform float region_blend : hint_range(.001, 1., 0.001) = 0.25;

uniform bool flat_terrain_normals = false;
uniform float distant_normal_scale : hint_range(1.0, 10.0, 0.1) = 2.0;
uniform float blend_sharpness : hint_range(0, 1) = 0.5;
group_uniforms;


group_uniforms mipmaps;
uniform float bias_distance : hint_range(0.0, 16384.0, 0.1) = 512.0;
uniform float mipmap_bias : hint_range(0.5, 1.5, 0.01) = 1.0;
uniform float depth_blur : hint_range(0.0, 35.0, 0.1) = 0.0;
group_uniforms;




struct material {
 vec4 albedo_height;
 vec4 normal_rough;
 float normal_map_depth;
 float ao;
 float ao_affect;
 float total_weight;
};

varying vec3 v_vertex;
varying float v_vertex_xz_dist;
varying vec3 v_camera_pos;









ivec3 get_index_coord(const vec2 uv) {
 vec2 r_uv = round(uv);
 ivec2 pos = ivec2(floor(r_uv * _region_texel_size)) + (_region_map_size / 2);
 int bounds = int(uint(pos.x | pos.y) < uint(_region_map_size));
 int map_val = _region_map[pos.y * _region_map_size + pos.x];
 int raw_index = map_val - 1;
 
 int is_region = bounds * int(raw_index >= 0) * int(raw_index <  1024 );
 
 int is_dummy = bounds * int(map_val < 0);
 int layer_index = is_region * raw_index
 + is_dummy * (map_val - 1)
 - (1 - is_region - is_dummy);
 return ivec3(ivec2(mod(r_uv, _region_size)), layer_index);
}




vec3 get_index_uv(const vec2 uv2) {
 ivec2 pos = ivec2(floor(uv2)) + (_region_map_size / 2);
 int bounds = int(uint(pos.x | pos.y) < uint(_region_map_size));
 int map_val = _region_map[pos.y * _region_map_size + pos.x];
 int raw_index = map_val - 1;
 int is_region = bounds * int(raw_index >= 0) * int(raw_index <  1024 );
 int is_dummy = bounds * int(map_val < 0);
 int layer_index = is_region * raw_index
 + is_dummy * (map_val - 1)
 - (1 - is_region - is_dummy);
 return vec3(uv2 - _region_locations[layer_index], float(layer_index));
}

float interpolated_height(vec2 pos) {
 const vec2 offsets = vec2(0, 1);
 vec2 index_id = floor(pos);
 ivec3 index[4];
 index[0] = get_index_coord(index_id + offsets.xy);
 index[1] = get_index_coord(index_id + offsets.yy);
 index[2] = get_index_coord(index_id + offsets.yx);
 index[3] = get_index_coord(index_id + offsets.xx);
 float h0 = texelFetch(_height_maps, index[0], 0).r;
 float h1 = texelFetch(_height_maps, index[1], 0).r;
 float h2 = texelFetch(_height_maps, index[2], 0).r;
 float h3 = texelFetch(_height_maps, index[3], 0).r;
 vec2 f = fract(pos);
 vec2 i = 1.0 - f;
 vec4 w = vec4(i.x * f.y, f.x * f.y, f.x * i.y, i.x * i.y);
 float h = h0 * w[0] + h1 * w[1] + h2 * w[2] + h3 * w[3];
 return h;
}


float check_region(const vec2 uv2) {
 ivec2 pos = ivec2(floor(uv2)) + (_region_map_size / 2);
 int bounds = int(uint(pos.x | pos.y) < uint(_region_map_size));
 int raw_index = _region_map[pos.y * _region_map_size + pos.x] - 1;
 int is_valid = bounds * int(raw_index >= 0) * int(raw_index <  1024 );
 return float(is_valid);
}


float get_region_blend(vec2 uv2) {
 uv2 -= 0.5011; 
 const vec2 offset = vec2(0.0, 1.0);
 float a = check_region(uv2 + offset.xy);
 float b = check_region(uv2 + offset.yy);
 float c = check_region(uv2 + offset.yx);
 float d = check_region(uv2 + offset.xx);
 vec2 blend_factor = vec2(2.0 + 126.0 * (1.0 - region_blend));
 vec2 f = clamp(fract(uv2), 1e-6, 1.0 - 1e-6);
 vec2 w = 1.0 / (1.0 + exp(blend_factor * log((1.0 - f) / f)));
 float blend = mix(mix(d, c, w.x), mix(a, b, w.x), w.y);
 return (1.0 - blend) * 2.0;
}


void vertex() {
 
 v_camera_pos = MAIN_CAM_INV_VIEW_MATRIX[3].xyz;

 
 v_vertex = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;

 
 v_vertex_xz_dist = length(v_vertex.xz - _target_pos.xz);

 
 float scale = MODEL_MATRIX[0][0];
 float inv_scale = 1.0 / scale;
 float max_xz = max(abs(v_vertex.x - _target_pos.x), abs(v_vertex.z - _target_pos.z));
 float vertex_lerp = smoothstep(0.0, 1.0, (max_xz * inv_scale - _mesh_size - 4.0) / (_mesh_size - 4.0));
 vec2 vertex_fract = fract(VERTEX.xz * 0.5) * 2.0;
 
 vec2 shift = (scale < _vertex_spacing / _subdiv + 1e-6) ? 
 
 mix(vertex_fract, vec2(vertex_fract.x, -vertex_fract.y),
 round(fract(round(mod(v_vertex.z * inv_scale, 4.0)) *
 round(mod(v_vertex.x * inv_scale, 4.0)) * 0.25))) :
 
 vertex_fract * round((fract(v_vertex.xz * 0.25 * inv_scale) - 0.5) * 4.0);
 vec2 start_pos = v_vertex.xz * _vertex_density;
 vec2 end_pos = (v_vertex.xz - shift * scale) * _vertex_density;
 v_vertex.xz -= shift * scale * vertex_lerp;

 
 UV = v_vertex.xz * _vertex_density;

 
 UV2 = fma(UV, vec2(_region_texel_size), vec2(0.5 * _region_texel_size));

 
 ivec3 v_region = get_index_coord(start_pos);
 uint control = floatBitsToUint(texelFetch(_control_maps, v_region, 0)).r;
 bool hole =  bool(control >>2u & 0x1u) ;

 vec3 displacement = vec3(draw_offset_m, 0., draw_offset_m);
 
 // Story 020a: with no background, a vertex outside every region is dropped (the skirt of the map starts there).
 bool outside = _background_mode == 0u && v_region.z < 0;
 if ( !(CAMERA_VISIBLE_LAYERS == _mouse_layer) && (hole || outside
 )){
 v_vertex.x = 0. / 0.;
 } else {
 
 float h;
 
 
 if (scale < _vertex_spacing) {
 h = interpolated_height(UV);
 } else {
 ivec3 coord_a = get_index_coord(start_pos);
 ivec3 coord_b = get_index_coord(end_pos);
 h = mix(texelFetch(_height_maps, coord_a, 0).r, texelFetch(_height_maps, coord_b, 0).r, vertex_lerp);
 }

 
 if (_background_mode != 0u) {
 h = mix(h, ground_level, smoothstep(0.0, 1.0, get_region_blend(UV * _region_texel_size)));
 }

 v_vertex.y = h;
 }

 
 
 VERTEX = (VIEW_MATRIX * vec4(v_vertex + displacement, 1.0)).xyz;
 NORMAL = normalize((MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
 BINORMAL = normalize((MODELVIEW_MATRIX * vec4(BINORMAL, 0.0)).xyz);
 TANGENT = normalize((MODELVIEW_MATRIX * vec4(TANGENT, 0.0)).xyz);
}





float random(in vec2 xy) {
 return fract(sin(dot(xy, vec2(12.9898, 78.233))) * 43758.5453);
}

vec2 rotate_vec2(const vec2 v, const vec2 cs) {
 return vec2(fma(cs.x, v.x, cs.y * v.y), fma(cs.x, v.y, -cs.y * v.x));
}


void accumulate_material(vec3 base_ddx, vec3 base_ddy, const mat3 TNB, const float weight, const ivec3 index,
 const uint control, const vec2 texture_weight, const ivec2 texture_id, const vec3 i_normal,
 float h, inout material mat) {

 
 vec3 i_vertex = v_vertex;

 
 float control_scale =  (0.9 - float(((control >>7u & 0x7u) + 3u) % 8u + 1u) * 0.1) ;
 base_ddx *= control_scale;
 base_ddy *= control_scale;
 i_vertex *= control_scale;
 h *= control_scale;

 
 vec2 i_pos = fma(_region_locations[index.z], vec2(_region_size), vec2(index.xy));
 i_pos *= _vertex_spacing * control_scale;

 
 vec2 i_uv = i_vertex.xz;
 vec4 i_dd = vec4(base_ddx.xz, base_ddy.xz);
 mat2 p_align = mat2(1.);

 
 float c_angle =  float(control >>10u & 0xFu) *  -0.392699081698724  ;
 vec2 c_cs_angle = vec2(cos(c_angle), sin(c_angle));
 i_uv = rotate_vec2(i_uv, c_cs_angle);
 i_pos = rotate_vec2(i_pos, c_cs_angle);

 
 float world_normal = 1.;
 
 
 
 float blend =  float(control >>14u & 0xFFu) *  0.003921568627450  ; 
 float sharpness = fma(60., blend_sharpness, 4.);


 
 if (blend < 1.0 
 ) {
 int id = texture_id[0];
 float id_w = texture_weight[0];
 float id_scale = _texture_uv_scale_array[id];
 vec4 id_dd = i_dd * id_scale;

 
 vec2 uv_center = floor(fma(i_pos, vec2(id_scale), vec2(0.5)));
 vec2 id_detile = fma(random(uv_center), 2.0, -1.0) * _texture_detile_array[id] * TAU;
 vec2 id_cs_angle = vec2(cos(id_detile.x), sin(id_detile.x));
 
 vec2 id_uv = rotate_vec2(fma(i_uv, vec2(id_scale), -uv_center), id_cs_angle) + uv_center + id_detile.y - 0.5;
 
 
 id_cs_angle = vec2(
 fma(id_cs_angle.x, c_cs_angle.x, -id_cs_angle.y * c_cs_angle.y),
 fma(id_cs_angle.y, c_cs_angle.x, id_cs_angle.x * c_cs_angle.y));
 
 id_dd.xy = rotate_vec2(id_dd.xy, id_cs_angle);
 id_dd.zw = rotate_vec2(id_dd.zw, id_cs_angle);

 vec4 alb = textureGrad(_texture_array_albedo, vec3(id_uv, float(id)), id_dd.xy, id_dd.zw);
 vec4 nrm = textureGrad(_texture_array_normal, vec3(id_uv, float(id)), id_dd.xy, id_dd.zw);
 alb.rgb *= _texture_color_array[id].rgb;
 nrm.a = clamp(nrm.a + _texture_roughness_mod_array[id], 0., 1.);
 
 nrm.xyz = fma(nrm.xzy, vec3(2.0), vec3(-1.0));
 float ao = length(nrm.xyz) * 2.0 - 1.0;
 ao = mix(ao * ao * _texture_ao_strength_array[id] + 1.0 - _texture_ao_strength_array[id], 1.0, alb.a * alb.a);
 nrm.xyz = normalize(nrm.xyz);
 nrm.xz = rotate_vec2(nrm.xz, id_cs_angle) * p_align;

 world_normal =  fma(TNB[0], vec3(nrm.x), fma(TNB[2], vec3(nrm.z), TNB[1] * vec3(nrm.y))) .y;

 float id_weight = exp2(sharpness * log2(weight + id_w + alb.a)) * weight;
 mat.albedo_height = fma(alb, vec4(id_weight), mat.albedo_height);
 mat.normal_rough = fma(nrm, vec4(id_weight), mat.normal_rough);
 mat.normal_map_depth = fma(_texture_normal_depth_array[id], id_weight, mat.normal_map_depth);
 mat.ao = fma(ao, id_weight, mat.ao);
 mat.ao_affect = fma(_texture_ao_affect_array[id], id_weight, mat.ao_affect);
 mat.total_weight += id_weight;
 }

 
 if (blend > 0.0 && texture_id[1] != texture_id[0]
 ) {
 int id = texture_id[1];
 float id_w = texture_weight[1];
 float id_scale = _texture_uv_scale_array[id];
 vec4 id_dd = i_dd * id_scale;

 
 vec2 uv_center = floor(fma(i_pos, vec2(id_scale), vec2(0.5)));
 vec2 id_detile = fma(random(uv_center), 2.0, -1.0) * _texture_detile_array[id] * TAU;
 vec2 id_cs_angle = vec2(cos(id_detile.x), sin(id_detile.x));
 
 vec2 id_uv = rotate_vec2(fma(i_uv, vec2(id_scale), -uv_center), id_cs_angle) + uv_center + id_detile.y - 0.5;
 
 
 id_cs_angle = vec2(
 fma(id_cs_angle.x, c_cs_angle.x, -id_cs_angle.y * c_cs_angle.y),
 fma(id_cs_angle.y, c_cs_angle.x, id_cs_angle.x * c_cs_angle.y));
 
 id_dd.xy = rotate_vec2(id_dd.xy, id_cs_angle);
 id_dd.zw = rotate_vec2(id_dd.zw, id_cs_angle);

 vec4 alb = textureGrad(_texture_array_albedo, vec3(id_uv, float(id)), id_dd.xy, id_dd.zw);
 vec4 nrm = textureGrad(_texture_array_normal, vec3(id_uv, float(id)), id_dd.xy, id_dd.zw);
 alb.rgb *= _texture_color_array[id].rgb;
 nrm.a = clamp(nrm.a + _texture_roughness_mod_array[id], 0., 1.);
 
 nrm.xyz = fma(nrm.xzy, vec3(2.0), vec3(-1.0));
 float ao = length(nrm.xyz) * 2.0 - 1.0;
 ao = mix(ao * ao * _texture_ao_strength_array[id] + 1.0 - _texture_ao_strength_array[id], 1.0, alb.a * alb.a);
 nrm.xyz = normalize(nrm.xyz);
 nrm.xz = rotate_vec2(nrm.xz, id_cs_angle) * p_align;

 float id_weight = exp2(sharpness * log2(weight + id_w + alb.a * clamp(world_normal, 0., 1.))) * weight;
 mat.albedo_height = fma(alb, vec4(id_weight), mat.albedo_height);
 mat.normal_rough = fma(nrm, vec4(id_weight), mat.normal_rough);
 mat.normal_map_depth = fma(_texture_normal_depth_array[id], id_weight, mat.normal_map_depth);
 mat.ao = fma(ao, id_weight, mat.ao);
 mat.ao_affect = fma(_texture_ao_affect_array[id], id_weight, mat.ao_affect);
 mat.total_weight += id_weight;
 }
}



float get_height(const ivec3 index, const vec2 index_id, const vec2 offset) {
 float height = texelFetch(_height_maps, index, 0).r;
 if (_background_mode != 0u) {
 float blend = get_region_blend(index_id * _region_texel_size + offset * _region_texel_size);
 height = mix(height, ground_level, smoothstep(0., 1., blend));
 }

 return height;
}

float get_height(const vec2 index_id, const vec2 offset) {
 return get_height(get_index_coord(index_id + offset), index_id, offset);
}

// Story 020a: a neighbour outside every region (past the north or west edge) takes the height of the fallback given
// (the opposite neighbour), so the slope across the edge is flat in the first cell. That matches the flat skirt beyond it
// and avoids the fall to the 0 the empty map would give.
float get_height_or(const vec2 index_id, const vec2 offset, float fallback) {
 ivec3 coord = get_index_coord(index_id + offset);
 if (coord.z < 0 && _background_mode == 0u) {
 return fallback;
 }
 return get_height(coord, index_id, offset);
}


// Road painting (story 023b-2). The shape of the noise is the one of the approved prototype geometria-uniones: two
// octaves for the edge (the second three times finer, with less weight) and a tone noise of its own. These ratios are
// part of the algorithm; the sizes a designer tunes are the uniforms.
// The values of RoadFieldKind in the second channel of a tile.
const float ROAD_KIND_BUILT = 1.0;
const float ROAD_KIND_IN_WORKS = 2.0;
const float ROAD_FINE_OCTAVE_RATIO = 3.0;
const float ROAD_FINE_OCTAVE_WEIGHT = 0.4;
const float ROAD_TONE_OCTAVE_RATIO = 2.0;
// A technical floor, so that a footprint of zero does not divide by zero.
const float ROAD_FOOTPRINT_MIN_M = 0.0001;

// Integer hash (no sine: it loses precision kilometres away from the origin).
float road_hash(ivec2 cell) {
 uvec2 q = uvec2(cell) * uvec2(1597334673u, 3812015801u);
 return float((q.x ^ q.y) * 1597334673u) * (1.0 / 4294967295.0);
}

// Value noise in [0, 1], faded to its mean where a pixel is as wide as its wavelength.
float road_noise(vec2 world, float wavelength, float footprint) {
 vec2 p = world / wavelength;
 ivec2 i = ivec2(floor(p));
 vec2 f = fract(p);
 f = f * f * (3.0 - 2.0 * f);
 float n = mix(mix(road_hash(i), road_hash(i + ivec2(1, 0)), f.x),
 mix(road_hash(i + ivec2(0, 1)), road_hash(i + ivec2(1, 1)), f.x), f.y);
 return mix(n, 0.5, clamp(footprint / wavelength, 0.0, 1.0));
}

// The signed distance to the road edge at a point of the simulation world, its gradient and how much of the road there
// is in works (0 to 1), below 0 without a road. The samples lie on the corners of the road cells (contract point 3) and
// are read one by one: the filter of the engine would mix the kinds. The works share is weighted only over the corners
// that have a road, so that its half line runs smooth between built and in works instead of in steps of a cell.
// Without a tile the distance is the margin.
void road_field(vec2 world, out float distance_m, out vec2 gradient, out float works) {
 distance_m = road_margin_m;
 gradient = vec2(0.0);
 works = -1.0;
 if (road_chunk_side_m <= 0.0) {
 return;
 }

 ivec2 chunk = ivec2(floor(world / road_chunk_side_m));
 if (any(lessThan(chunk, ivec2(0))) || any(greaterThanEqual(chunk, textureSize(road_indirection, 0)))) {
 return;
 }

 int layer = int(texelFetch(road_indirection, chunk, 0).r + 0.5) - 1;
 if (layer < 0) {
 return;
 }

 vec2 local = (world - vec2(chunk) * road_chunk_side_m) / road_cell_m;
 int last_cell = textureSize(road_layers, 0).x - 2;
 ivec2 corner = clamp(ivec2(floor(local)), ivec2(0), ivec2(last_cell));
 vec2 f = clamp(local - vec2(corner), vec2(0.0), vec2(1.0));
 vec2 s00 = texelFetch(road_layers, ivec3(corner, layer), 0).rg;
 vec2 s10 = texelFetch(road_layers, ivec3(corner + ivec2(1, 0), layer), 0).rg;
 vec2 s01 = texelFetch(road_layers, ivec3(corner + ivec2(0, 1), layer), 0).rg;
 vec2 s11 = texelFetch(road_layers, ivec3(corner + ivec2(1, 1), layer), 0).rg;
 distance_m = mix(mix(s00.x, s10.x, f.x), mix(s01.x, s11.x, f.x), f.y);
 gradient = vec2(mix(s10.x - s00.x, s11.x - s01.x, f.y), mix(s01.x - s00.x, s11.x - s10.x, f.x)) / road_cell_m;

 vec4 kinds = vec4(s00.y, s10.y, s01.y, s11.y);
 vec4 weights = vec4((1.0 - f.x) * (1.0 - f.y), f.x * (1.0 - f.y), (1.0 - f.x) * f.y, f.x * f.y);
 float with_road = dot(weights, step(vec4(ROAD_KIND_BUILT - 0.5), kinds));
 if (with_road > 0.0) {
 works = dot(weights, step(vec4(ROAD_KIND_IN_WORKS - 0.5), kinds)) / with_road;
 }
}

// The road over the ground colour: a fill with an irregular edge inside its width; in works, the same drawing as a
// ghost. Coverage is box filtered by the size of the pixel across the edge, never wider than the margin of the field
// (it saturates there); past that size the road fades instead, so that it does not flicker far away.
vec3 paint_road(vec3 ground, vec2 world) {
 float distance_m;
 vec2 gradient;
 float works;
 road_field(world, distance_m, gradient, works);
 // Derivatives are taken before any branch on the field, for every pixel.
 vec2 world_dx = dFdx(world);
 vec2 world_dy = dFdy(world);
 if (works < 0.0) {
 return ground;
 }

 float pixel_major = max(length(world_dx), length(world_dy));
 float pixel_minor = min(length(world_dx), length(world_dy));
 float across = abs(dot(gradient, world_dx)) + abs(dot(gradient, world_dy));
 float pixel_across = max(across, pixel_minor);
 float footprint = clamp(pixel_across, ROAD_FOOTPRINT_MIN_M, road_margin_m);
 // Too far from the edge for the noise or the pixel to reach: no noise to compute.
 if (distance_m >= road_edge_noise_m + 0.5 * footprint) {
 return ground;
 }

 float coarse = road_noise(world, road_noise_wavelength_m, pixel_major);
 float fine = road_noise(world, road_noise_wavelength_m / ROAD_FINE_OCTAVE_RATIO, pixel_major);
 float edge_noise = mix(coarse, fine, ROAD_FINE_OCTAVE_WEIGHT);
 float noisy_m = distance_m + (edge_noise - 0.5) * 2.0 * road_edge_noise_m;

 float coverage = clamp(0.5 - noisy_m / footprint, 0.0, 1.0);
 if (coverage <= 0.0) {
 return ground;
 }
 float fill_coverage = clamp(0.5 - (noisy_m + road_edge_width_m) / footprint, 0.0, 1.0);
 float edge_amount = (coverage - fill_coverage) / coverage;

 float tone = road_noise(world, road_noise_wavelength_m / ROAD_TONE_OCTAVE_RATIO, pixel_major);
 vec3 fill = road_built_colour * (1.0 + (tone - 0.5) * road_surface_variation_fraction);
 vec3 road = mix(fill, fill * road_edge_shade_fraction, edge_amount);

 // One pixel of soft step on the half line between built and in works.
 float in_works = clamp(0.5 + (works - 0.5) * road_cell_m / footprint, 0.0, 1.0);
 float ghost = mix(road_in_works_fill_opacity_fraction, road_in_works_edge_opacity_fraction, edge_amount);
 float opacity = coverage * mix(1.0, ghost, in_works) * min(1.0, road_margin_m / pixel_across);
 return mix(ground, road, opacity);
}

// Grass painting (story 032b). The sizes and contrasts of the two drawings (tufts of green, strands of straw) are part
// of how they are drawn, as the octave ratios of the road; colours and strength by cover come from data/. The sizes are
// such that the clumps still show at the normal height of play; the finer octaves fade with distance.
const float GRASS_CLUMP_M = 1.8;
const float GRASS_TUFT_M = 0.6;
const float GRASS_BLADE_M = 0.2;
const float GRASS_TUFT_WEIGHT = 0.45;
const float GRASS_BLADE_WEIGHT = 0.3;
// Value noise is soft: this much contrast gives the tufts an edge.
const float GRASS_SHARPNESS = 2.0;
const float GRASS_TUFT_RAGGEDNESS = 1.4;
const float GRASS_TONE_CONTRAST = 1.1;
// Straw lies in strands: long and thin, turned away from the grid.
const vec2 GRASS_STRAW_M = vec2(1.8, 0.45);
const float GRASS_STRAW_FINE_RATIO = 3.0;
const float GRASS_STRAW_FINE_WEIGHT = 0.35;
const vec2 GRASS_STRAW_TURN = vec2(0.866, 0.5);
const float GRASS_STRAW_GAP = 0.3;
const float GRASS_STRAW_TONE_CONTRAST = 0.8;
// How much the ground between tufts and strands is shaded: it keeps the texture on a ground of the same colour or grey,
// as straw on sand.
const float GRASS_SHADE = 0.35;
// Where a pixel is wider than a cell the cover is averaged over it, in full from this width on.
const float GRASS_FAR_CELLS = 2.0;
// The span of the strand noise over which straw goes from gap to strand.
const vec2 GRASS_STRAW_EDGE = vec2(0.4, 0.6);

// The strength of the green (x) and of the straw (y) of a cell. Both are read as they are: the green is painted over
// the straw, so it rules by its cover, and the straw shows where the green leaves room.
vec2 grass_cell(ivec2 cell) {
 int side = int(_region_size);
 ivec2 inside = clamp(cell, ivec2(0), grass_regions * side - 1);
 ivec2 region = inside / side;
 vec2 cover = texelFetch(grass_layers, ivec3(inside - region * side, region.y * grass_regions.x + region.x), 0).rg;
 float green = grass_strength[int(cover.r * 255.0 + 0.5)];
 float dry = grass_strength[int(cover.g * 255.0 + 0.5)];
 return vec2(green, dry);
}

// The cover around a point, by a quadratic B-spline over the nine cells nearest to it: a diagonal strip one or two
// cells wide keeps straight edges, where the plain blend of four cells draws beads and steps.
vec2 grass_amount(vec2 cell_uv) {
 ivec2 centre = ivec2(floor(cell_uv + 0.5));
 vec2 t = cell_uv - vec2(centre);
 vec2 before = 0.5 * (0.5 - t) * (0.5 - t);
 vec2 middle = 0.75 - t * t;
 vec2 after = 0.5 * (0.5 + t) * (0.5 + t);
 vec3 across = vec3(before.x, middle.x, after.x);
 vec3 down = vec3(before.y, middle.y, after.y);
 vec2 amount = vec2(0.0);
 for (int row = 0; row < 3; row++) {
 for (int column = 0; column < 3; column++) {
 amount += grass_cell(centre + ivec2(column - 1, row - 1)) * across[column] * down[row];
 }
 }
 return amount;
}

// Far away a pixel spans several cells: four spreads over it keep thin strips from flickering.
vec2 grass_amount_over(vec2 cell_uv, float cells_per_pixel) {
 float far = clamp((cells_per_pixel - 1.0) / (GRASS_FAR_CELLS - 1.0), 0.0, 1.0);
 if (far <= 0.0) {
 return grass_amount(cell_uv);
 }

 float spread = 0.25 * cells_per_pixel;
 vec2 averaged = 0.25 * (grass_amount(cell_uv + vec2(spread, spread)) + grass_amount(cell_uv + vec2(-spread, spread))
 + grass_amount(cell_uv + vec2(spread, -spread)) + grass_amount(cell_uv - vec2(spread, spread)));
 return far < 1.0 ? mix(grass_amount(cell_uv), averaged, far) : averaged;
}

// The grass over the ground colour.
vec3 paint_grass(vec3 ground, vec2 cell_uv, vec2 world) {
 // Derivatives are taken before any branch, for every pixel.
 float footprint = max(length(dFdx(world)), length(dFdy(world)));
 if (grass_regions.x <= 0) {
 return ground;
 }

 vec2 amount = grass_amount_over(cell_uv, footprint * _vertex_density);
 if (amount.x + amount.y <= 0.0) {
 return ground;
 }

 float clumps = mix(road_noise(world, GRASS_CLUMP_M, footprint), road_noise(world, GRASS_TUFT_M, footprint),
 GRASS_TUFT_WEIGHT);
 float tuft = mix(clumps, road_noise(world, GRASS_BLADE_M, footprint), GRASS_BLADE_WEIGHT) - 0.5;
 tuft = clamp(tuft * GRASS_SHARPNESS, -0.5, 0.5);

 vec2 turned = vec2(dot(world, GRASS_STRAW_TURN), dot(world, vec2(-GRASS_STRAW_TURN.y, GRASS_STRAW_TURN.x)));
 vec2 strands = turned / GRASS_STRAW_M;
 float strand_footprint = footprint / GRASS_STRAW_M.y;
 float strand = mix(road_noise(strands, 1.0, strand_footprint),
 road_noise(strands * GRASS_STRAW_FINE_RATIO, 1.0, strand_footprint * GRASS_STRAW_FINE_RATIO),
 GRASS_STRAW_FINE_WEIGHT);
 float straw_mask = smoothstep(GRASS_STRAW_EDGE.x, GRASS_STRAW_EDGE.y, strand);
 float straw_cover = amount.y * mix(GRASS_STRAW_GAP, 1.0, straw_mask);
 // The raggedness stays within the room on both sides, so the mean cover is the same near and far.
 float room = min(amount.x, 1.0 - amount.x);
 float green_cover = clamp(amount.x + tuft * GRASS_TUFT_RAGGEDNESS * room, 0.0, 1.0);

 vec3 straw = grass_parched_colour * (1.0 + (strand - 0.5) * GRASS_STRAW_TONE_CONTRAST);
 vec3 green = grass_green_colour * (1.0 + tuft * GRASS_TONE_CONTRAST);
 float shade = GRASS_SHADE * (amount.x * (0.5 - tuft) + amount.y * (1.0 - straw_mask));
 return mix(mix(ground * (1.0 - shade), straw, straw_cover), green, green_cover);
}

// What has been dug (suavizado 006; ADR-0017, note of 2026-12-28): the ground is uploaded without the trench, and the
// pixel follows the ray of the camera down to the bank or the bottom of the drawn shape. No water here: the sheet
// draws all of it.
#define DITCH_MODE 2
#include "res://Terrain/ditch_field.gdshaderinc"

// Prototype 042: what is a ditch in white and the rest in black, to measure the edge on a capture.
uniform bool ditch_mask = false;

uniform int dug_ray_steps_max = 0;
uniform vec3 dug_colour : source_color;

// Technical tolerances of the walk: a ray this close to the ground has arrived, and a ray flatter than this still
// advances.
const float DUG_HIT_M = 0.01;
const float DUG_FALL_MIN = 0.02;
const float DUG_LIP_MIN_M = 0.02;
// Halvings that find where a ray that went past a jump crossed it: from a step of metres down to centimetres.
const int DUG_BISECTIONS = 6;
// Most a step advances over the map: half a cell, so that a ray cannot jump over the narrowest block left undug.
const float DUG_ADVANCE_MAX_M = 1.0;
// Steeper than this many times the bank, the field is jumping and not climbing: between samples of a shape that holds, or
// of two that meet, the ground rises by the bank at most along each axis, so the root of 2 along both.
const float DUG_WALL_BANKS = 2.0;
// By a ditch a ray has also arrived when it is this much of a pixel above the ground: far away no more shows (story 017e).
const float DITCH_HIT_PIXELS = 0.25;

// Technical sizes of the walk of the sun into a ditch, which costs a field read a step: how far each goes over the map, and
// the most of them.
const float DITCH_SHADOW_STEP_M = 0.25;
const int DITCH_SHADOW_STEPS = 16;

// What the two fields say at a point: what has been dug and the irrigation ditches.
struct Carving {
 vec4 dug;
 DitchAt ditch;
};

Carving carving_at(vec2 world, float land) {
 return Carving(dug_field(world), ditch_at(world, land));
}

bool carving_is_ditch(Carving carving) {
 return carving.ditch.height < dug_height(carving.dug);
}

float carving_height(Carving carving) {
 return min(dug_height(carving.dug), carving.ditch.height);
}

// The ground the ray meets at a point: the lowest of the drawn shapes and the land.
float carving_floor(Carving carving, float land) {
 return min(carving_height(carving), land);
}

// How far the ray can go from a point `gap` above the ground. Along one shape it never passes through: the bank is no
// steeper than its slope, so gap / (fall + slopes x advance) is safe, and the flat bottom does not rise before the toe, so a
// grazing ray takes longer steps there. Where the bottom changes between two shapes, or a shape stops holding, the ground
// can rise sooner than this tells: the ray may end below it, and dug_paint then goes back to where it crossed. Hence no
// step is longer than DUG_ADVANCE_MAX_M, nor than what a ditch nearby allows.
float carving_step(Carving carving, float gap, vec3 ray, float land_steepness) {
 float bank = max(dug_bank_slope, carving.ditch.bank);
 float closing = max(-ray.y, DUG_FALL_MIN) + (bank + land_steepness) * length(ray.xz);
 bool is_ditch = carving_is_ditch(carving);
 float distance_m = is_ditch ? carving.ditch.edge : carving.dug.x;
 float toe = is_ditch ? carving.ditch.toe : dug_toe_m;
 float advance = max(length(ray.xz), DUG_FALL_MIN);
 float longest = min(DUG_ADVANCE_MAX_M, carving.ditch.advance) / advance;
 float safe = gap / closing;
 if (distance_m >= -toe) {
  return min(safe, longest);
 }
 float to_toe = (-distance_m - toe) / advance;
 return min(max(safe, min(gap / max(-ray.y, DUG_FALL_MIN), to_toe)), longest);
}

float carving_hit_m(Carving carving, float across_m) {
 return carving.ditch.near ? max(DUG_HIT_M, across_m * DITCH_HIT_PIXELS) : DUG_HIT_M;
}

// The normal where the field jumps, from the heights one sample to each side: nearly level at a wall, and the same
// whatever the camera looks at. `land` is the height of the uploaded ground at the point and `land_slope` how it goes on around it.
vec3 dug_wall_normal(vec2 world, float sample_m, float land, vec2 land_slope) {
 vec2 x = vec2(sample_m, 0.0);
 vec2 z = vec2(0.0, sample_m);
 vec2 turn = land_slope * sample_m;
#if DITCH_MODE == 0
 vec2 rise = vec2(
 carving_floor(carving_at(world + x, land + turn.x), land + turn.x) - carving_floor(carving_at(world - x, land - turn.x), land - turn.x),
 carving_floor(carving_at(world + z, land + turn.y), land + turn.y) - carving_floor(carving_at(world - z, land - turn.y), land - turn.y));
#else
 // Prototype 042: only what has been dug has walls, so the ditches are not read here.
 vec2 rise = vec2(
 min(dug_height(dug_field(world + x)), land + turn.x) - min(dug_height(dug_field(world - x)), land - turn.x),
 min(dug_height(dug_field(world + z)), land + turn.y) - min(dug_height(dug_field(world - z)), land - turn.y));
#endif
 return normalize(vec3(-rise.x, 2.0 * sample_m, -rise.y));
}

// A wall is told by the field at the point, never by how the ray came to it: its slope would then change with the camera.
vec3 carving_normal(Carving carving, vec2 world, float land, vec2 land_slope) {
 bool is_ditch = carving_is_ditch(carving);
#if DITCH_MODE != 0
 if (is_ditch) {
  return normalize(vec3(-carving.ditch.rise.x, 1.0, -carving.ditch.rise.y));
 }
#endif
 vec4 field = is_ditch ? vec4(0.0, 0.0, carving.ditch.rise) : carving.dug;
 float bank = is_ditch ? carving.ditch.bank : dug_bank_slope;
 if (!(is_ditch || dug_reaches(field)) || length(field.zw) > DUG_WALL_BANKS * bank) {
  return dug_wall_normal(world, is_ditch ? ditch_sample_m : dug_sample_m, land, land_slope);
 }
 return normalize(vec3(-field.z, 1.0, -field.w));
}

#if DITCH_MODE == 0
// Where the ray that enters the uploaded ground at `seen` meets the drawn shapes; `carving` enters as that of the entry
// and leaves as that of the point met. `land_slope` is how the uploaded ground goes on from the entry.
vec3 carving_walk(vec3 seen, vec3 ray, vec2 land_slope, float across_m, inout Carving carving) {
 float lid = seen.y;
 vec2 start = seen.xz;
 vec3 at = seen;
 vec3 above = seen;
 float gap = at.y - carving_floor(carving, lid);
 float hit = carving_hit_m(carving, across_m);
 int steps = dug_ray_steps_max;
 for (int i = 0; i < steps || (i < ditch_ray_steps_max && carving.ditch.near); i++) {
  if (gap < hit) {
   break;
  }
  above = at;
  at += ray * carving_step(carving, gap, ray, length(land_slope));
  float land = lid + dot(land_slope, at.xz - start);
  carving = carving_at(at.xz, land);
  gap = at.y - carving_floor(carving, land);
  hit = carving_hit_m(carving, across_m);
 }

 bool is_by_ditch = carving.ditch.near;
 // Out of steps by a ditch, along its bed or its bank: down to the ground, never a point in the air.
 if (is_by_ditch && gap >= hit) {
  at.y -= gap;
  gap = 0.0;
 }

 // Past the ground, at a wall or where the bottom changes: back to where the ray crossed it. By a ditch, whose tolerance
 // grows with the pixel, also when it is only a little past.
 if (gap < (is_by_ditch ? 0.0 : -hit)) {
  for (int i = 0; i < DUG_BISECTIONS; i++) {
   vec3 middle = 0.5 * (above + at);
   float land = lid + dot(land_slope, middle.xz - start);
   Carving there = carving_at(middle.xz, land);
   float there_gap = middle.y - carving_floor(there, land);
   if (there_gap < 0.0) {
    at = middle;
    carving = there;
   } else {
    above = middle;
   }
  }
 }
 return at;
}

#else
// carving_step where there are no ditches.
float dug_step(vec4 dug, float gap, vec3 ray, float land_steepness) {
 float closing = max(-ray.y, DUG_FALL_MIN) + (dug_bank_slope + land_steepness) * length(ray.xz);
 float advance = max(length(ray.xz), DUG_FALL_MIN);
 float longest = DUG_ADVANCE_MAX_M / advance;
 float safe = gap / closing;
 if (dug.x >= -dug_toe_m) {
  return min(safe, longest);
 }
 return min(max(safe, min(gap / max(-ray.y, DUG_FALL_MIN), (-dug.x - dug_toe_m) / advance)), longest);
}

// Where the ray that enters the uploaded ground at `seen` meets the drawn shapes; `carving` enters as that of the entry
// and leaves as that of the point met. `land_slope` is how the uploaded ground goes on from the entry.
vec3 carving_walk(vec3 seen, vec3 ray, vec2 land_slope, float across_m, inout Carving carving) {
 float lid = seen.y;
 vec2 start = seen.xz;
 vec3 at = seen;
 vec3 above = seen;
 float gap = at.y - carving_floor(carving, lid);
 float hit = carving_hit_m(carving, across_m);
 int steps = dug_ray_steps_max;
 int i = 0;
 // Prototype 042: over the tiles without ditches the ray follows what has been dug and nothing else, which spares the
 // code of the ditches where there are none.
 bool has_ditches = ditch_tile_at(start);
 vec4 dug = carving.dug;
 for (; i < steps && !has_ditches && gap >= hit; i++) {
  above = at;
  at += ray * dug_step(dug, gap, ray, length(land_slope));
  dug = dug_field(at.xz);
  gap = at.y - min(dug_height(dug), lid + dot(land_slope, at.xz - start));
  has_ditches = ditch_tile_at(at.xz);
 }
 if (!has_ditches) {
  if (gap < -hit) {
   for (int n = 0; n < DUG_BISECTIONS; n++) {
    vec3 middle = 0.5 * (above + at);
    vec4 there = dug_field(middle.xz);
    if (middle.y < min(dug_height(there), lid + dot(land_slope, middle.xz - start))) {
     at = middle;
     dug = there;
    } else {
     above = middle;
    }
   }
  }
  carving = Carving(dug, no_ditch());
  return at;
 }
 if (i > 0) {
  float land = lid + dot(land_slope, at.xz - start);
  carving = carving_at(at.xz, land);
  gap = at.y - carving_floor(carving, land);
  hit = carving_hit_m(carving, across_m);
 }
 for (; i < steps || (i < ditch_ray_steps_max && carving.ditch.near); i++) {
  if (gap < hit) {
   break;
  }
  above = at;
  at += ray * carving_step(carving, gap, ray, length(land_slope));
  float land = lid + dot(land_slope, at.xz - start);
  carving = carving_at(at.xz, land);
  gap = at.y - carving_floor(carving, land);
  hit = carving_hit_m(carving, across_m);
 }

 bool is_by_ditch = carving.ditch.near;
 // Out of steps by a ditch, along its bed or its bank: down to the ground, never a point in the air.
 if (is_by_ditch && gap >= hit) {
  at.y -= gap;
  gap = 0.0;
 }

 // Past the ground, at a wall or where the bottom changes: back to where the ray crossed it. By a ditch, whose tolerance
 // grows with the pixel, also when it is only a little past.
 if (gap < (is_by_ditch ? 0.0 : -hit)) {
  for (int i = 0; i < DUG_BISECTIONS; i++) {
   vec3 middle = 0.5 * (above + at);
   float land = lid + dot(land_slope, middle.xz - start);
   Carving there = carving_at(middle.xz, land);
   float there_gap = middle.y - carving_floor(there, land);
   if (there_gap < 0.0) {
    at = middle;
    carving = there;
   } else {
    above = middle;
   }
  }
 }
 return at;
}

#endif

// Where the sun that enters a ditch ends in its shadow maps. The ground around the mouth casts the whole shadow of a ditch,
// so any end under the ground will do, and nothing looks for the exact one: never above it, or the ditch would shade
// itself, and no further than a step, or the light would go through to a ditch beside.
vec3 ditch_shadow_walk(vec3 seen, vec3 ray, vec2 land_slope, Carving carving) {
 float fall = max(-ray.y, DUG_FALL_MIN);
 float longest = DITCH_SHADOW_STEP_M / max(length(ray.xz), DUG_FALL_MIN);
 vec3 at = seen;
 float gap = at.y - carving_floor(carving, seen.y);
 for (int i = 0; i < DITCH_SHADOW_STEPS && gap >= 0.0; i++) {
  at += ray * min((gap + DUG_HIT_M) / fall, longest);
  float land = seen.y + dot(land_slope, at.xz - seen.xz);
  gap = at.y - carving_floor(carving_at(at.xz, land), land);
 }
 return gap >= 0.0 ? at + ray * (gap + DUG_HIT_M) / fall : at;
}

// True where the pixel is dug: then `seen` enters as the point of the uploaded ground and leaves as the point seen, with
// the colour and the normal (world) of what is there, and whether it is a ditch. `pixel_m` is what a pixel covers of the ground and `across_m` what
// it covers across the ray, which a grazing one does not stretch.
bool dug_paint(Carving carving, bool is_shadow, inout vec3 seen, vec3 ray, vec3 land_normal, float pixel_m, float across_m,
  inout vec3 colour, out vec3 normal, out bool is_ditch) {
 normal = land_normal;
 is_ditch = false;
 float lid = seen.y;
 // A pixel as wide as a ditch is deep shows no bank of it: only its colour, over the part of the pixel inside its
 // edge, with no ray and no depth of its own.
 if (carving.ditch.near && dug_height(carving.dug) >= lid && across_m >= carving.ditch.speck) {
  colour = mix(colour, dug_colour, clamp(0.5 - carving.ditch.edge / across_m, 0.0, 1.0));
  return false;
 }
 if (carving_height(carving) >= lid) {
  return false;
 }

 vec2 start = seen.xz;
 vec2 land_slope = -land_normal.xz / max(land_normal.y, 0.2);
 if (is_shadow && carving_is_ditch(carving)) {
  seen = ditch_shadow_walk(seen, ray, land_slope, carving);
  return true;
 }
 vec3 at = carving_walk(seen, ray, land_slope, across_m, carving);
 is_ditch = carving_is_ditch(carving);
 seen = at;
 float land_here = lid + dot(land_slope, at.xz - start);
 vec3 dug_normal = carving_normal(carving, at.xz, land_here, land_slope);
 // One pixel of soft lip: what is seen at the height of the land is still land.
 float cover = clamp((land_here - at.y) / max(pixel_m, DUG_LIP_MIN_M), 0.0, 1.0);
 normal = normalize(mix(land_normal, dug_normal, cover));
 colour = mix(colour, dug_colour, cover);
 return true;
}

void fragment() {

 vec2 uv = UV;
 vec2 uv2 = UV2;
 
 
 vec3 region_uv = get_index_uv(uv2);
 const vec3 offsets = vec3(0, 1, 2);
 vec2 index_id = floor(uv);
 vec2 weight = min(fract(uv), 1.0 - 1e-7);
 vec2 invert = 1.0 - weight;
 vec4 weights = vec4(
 invert.x * weight.y, 
 weight.x * weight.y, 
 weight.x * invert.y, 
 invert.x * invert.y 
 );

 ivec3 index[4];
 
 
 
 
 
 
 index[3] = get_index_coord(index_id + offsets.xx); 
 bool idx_fast = index[3].z >= 0 && max(index[3].x, index[3].y) < int(_region_size) - 2;
 if (idx_fast) {
 index[0] = index[3] + ivec3(0, 1, 0); 
 index[1] = index[3] + ivec3(1, 1, 0); 
 index[2] = index[3] + ivec3(1, 0, 0); 
 } else {
 index[0] = get_index_coord(index_id + offsets.xy);
 index[1] = get_index_coord(index_id + offsets.yy);
 index[2] = get_index_coord(index_id + offsets.yx);
 }
 
 vec3 base_ddx = dFdxCoarse(v_vertex);
 vec3 base_ddy = dFdyCoarse(v_vertex);
 
 
 float region_mip = log2(max(length(base_ddx.xz), length(base_ddy.xz)) * _vertex_density);
 bool bilerp = region_mip < 4.0 && any(greaterThan(ivec4(index[0].z, index[1].z, index[2].z, index[3].z), ivec4(-1)));

 
 vec3 index_normal[4];
 float h[4];
 
 float u = 0.0;
 float v = 0.0;


 // Story 017a: the shadow maps only take the depth. It differs from that of the uploaded ground only where something is
 // dug under the pixel, so elsewhere their pass reads no heights and paints nothing. The body keeps the indentation of
 // the generated shader.
 vec2 ground_world = v_vertex.xz + vec2(draw_offset_m);
 Carving entry = carving_at(ground_world, v_vertex.y);
 bool is_needed = !IN_SHADOW_PASS || carving_height(entry) < v_vertex.y;
 vec3 w_normal = vec3(0.0, 1.0, 0.0);
 if (is_needed) {
 h[3] = get_height(index[3], index_id, offsets.xx); 
 h[2] = get_height(index[2], index_id, offsets.yx); 
 h[0] = get_height(index[0], index_id, offsets.xy); 
 index_normal[3] = normalize(vec3(h[3] - h[2] + u, _vertex_spacing, h[3] - h[0] + v));

 
 w_normal = index_normal[3];

 
 float bias = mix(mipmap_bias,
 depth_blur + 1.,
 smoothstep(0.0, 1.0, (v_vertex_xz_dist - bias_distance) *  0.0009765625 ));
 base_ddx *= bias;
 base_ddy *= bias;

 
 vec4 color_map = region_uv.z > -1.0 ? textureLod(_color_maps, region_uv, region_mip) :  vec4(1.0, 1.0, 1.0, 0.5) ;

 
 if (bilerp) {
 
 vec4 col_map[4];
 col_map[3] = index[3].z > -1 ? texelFetch(_color_maps, index[3], 0) :  vec4(1.0, 1.0, 1.0, 0.5) ;
 
 col_map[0] = index[0].z > -1 ? texelFetch(_color_maps, index[0], 0) :  vec4(1.0, 1.0, 1.0, 0.5) ;
 col_map[1] = index[1].z > -1 ? texelFetch(_color_maps, index[1], 0) :  vec4(1.0, 1.0, 1.0, 0.5) ;
 col_map[2] = index[2].z > -1 ? texelFetch(_color_maps, index[2], 0) :  vec4(1.0, 1.0, 1.0, 0.5) ;

 color_map =
 col_map[0] * weights[0] +
 col_map[1] * weights[1] +
 col_map[2] * weights[2] +
 col_map[3] * weights[3] ;
 



 
 
 
 
 h[1] = get_height(index[1], index_id, offsets.yy); 

 ivec3 i4, i5, i6, i7;
 if (idx_fast) {
 i4 = index[3] + ivec3(1, 2, 0); 
 i5 = index[3] + ivec3(2, 1, 0); 
 i6 = index[3] + ivec3(2, 0, 0); 
 i7 = index[3] + ivec3(0, 2, 0); 
 } else {
 i4 = get_index_coord(index_id + offsets.yz);
 i5 = get_index_coord(index_id + offsets.zy);
 i6 = get_index_coord(index_id + offsets.zx);
 i7 = get_index_coord(index_id + offsets.xz);
 }

 float h_4 = get_height(i4, index_id, offsets.yz);
 float h_5 = get_height(i5, index_id, offsets.zy);
 float h_6 = get_height(i6, index_id, offsets.zx);
 float h_7 = get_height(i7, index_id, offsets.xz);

 
 float h_west_0 = get_height_or(index_id, vec2(-1.0, 0.0), h[2]);
 float h_west_1 = get_height_or(index_id, vec2(-1.0, 1.0), h[1]);
 float h_north_0 = get_height_or(index_id, vec2(0.0, -1.0), h[0]);
 float h_north_1 = get_height_or(index_id, vec2(1.0, -1.0), h[1]);
 float two_cells = 2.0 * _vertex_spacing;
 index_normal[3] = normalize(vec3(h_west_0 - h[2] + u, two_cells, h_north_0 - h[0] + v));
 index_normal[0] = normalize(vec3(h_west_1 - h[1] + u, two_cells, h[3] - h_7 + v));
 index_normal[1] = normalize(vec3(h[0] - h_5 + u, two_cells, h[2] - h_4 + v));
 index_normal[2] = normalize(vec3(h[3] - h_6 + u, two_cells, h_north_1 - h[1] + v));

 
 w_normal =
 index_normal[0] * weights[0] +
 index_normal[1] * weights[1] +
 index_normal[2] * weights[2] +
 index_normal[3] * weights[3] ;
 }

 vec3 w_tangent = normalize(cross(w_normal, vec3(0.0, 0.0, 1.0)));
 vec3 w_binormal = normalize(cross(w_normal, w_tangent));
 mat3 TNB = mat3(w_tangent, w_normal, w_binormal);

 
 if (flat_terrain_normals) {
 NORMAL = normalize(cross(dFdyCoarse(VERTEX), dFdxCoarse(VERTEX)));
 TANGENT = normalize(cross(NORMAL, VIEW_MATRIX[2].xyz));
 BINORMAL = normalize(cross(NORMAL, TANGENT));
 } else {
 NORMAL = mat3(VIEW_MATRIX) * w_normal;
 TANGENT = mat3(VIEW_MATRIX) * w_tangent;
 BINORMAL = mat3(VIEW_MATRIX) * w_binormal;
 }

 
 
#ifdef PLAIN_GROUND
 // What accumulate_material() gives with one white texture and no normal map, with one read instead of up to eight.
 vec4 nrm = textureLod(_texture_array_normal, vec3(0.5, 0.5, 0.0), 0.0);
 nrm.a = clamp(nrm.a + _texture_roughness_mod_array[0], 0., 1.);
 nrm.xyz = normalize(fma(nrm.xzy, vec3(2.0), vec3(-1.0)));
 material mat = material(vec4(_texture_color_array[0].rgb, 1.0), nrm, _texture_normal_depth_array[0], 1.0, _texture_ao_affect_array[0], 1.0);
#else
 uvec4 control = uvec4(floatBitsToUint(texelFetch(_control_maps, index[3], 0).r));
 if (bilerp) {
 control = uvec4(
 floatBitsToUint(texelFetch(_control_maps, index[0], 0).r),
 floatBitsToUint(texelFetch(_control_maps, index[1], 0).r),
 floatBitsToUint(texelFetch(_control_maps, index[2], 0).r),
 control[3]);
 }


 
 
 
 ivec4 t_id[2] = {ivec4(control >> uvec4(27u) & uvec4(0x1Fu)),
 ivec4(control >> uvec4(22u) & uvec4(0x1Fu))};
 ivec2 texture_ids[4] = ivec2[4](
 ivec2(t_id[0].x, t_id[1].x),
 ivec2(t_id[0].y, t_id[1].y),
 ivec2(t_id[0].z, t_id[1].z),
 ivec2(t_id[0].w, t_id[1].w));

 
 vec4 weights_id_1 = vec4(control >> uvec4(14u) & uvec4(0xFFu)) *  0.003921568627450 ;
 vec4 weights_id_0 = 1.0 - weights_id_1;
 vec2 t_weights[4] = vec2[4](
 vec2(weights_id_0[0], weights_id_1[0]),
 vec2(weights_id_0[1], weights_id_1[1]),
 vec2(weights_id_0[2], weights_id_1[2]),
 vec2(weights_id_0[3], weights_id_1[3]));
 
 if (bilerp) {
 t_weights = {vec2(0), vec2(0), vec2(0), vec2(0)};
 weights_id_0 *= weights;
 weights_id_1 *= weights;
 for (int i = 0; i < 4; i++) {
 vec2 w_0 = vec2(weights_id_0[i]);
 vec2 w_1 = vec2(weights_id_1[i]);
 ivec2 id_0 = texture_ids[i].xx;
 ivec2 id_1 = texture_ids[i].yy;
 t_weights[0] += fma(w_0, vec2(equal(texture_ids[0], id_0)), w_1 * vec2(equal(texture_ids[0], id_1)));
 t_weights[1] += fma(w_0, vec2(equal(texture_ids[1], id_0)), w_1 * vec2(equal(texture_ids[1], id_1)));
 t_weights[2] += fma(w_0, vec2(equal(texture_ids[2], id_0)), w_1 * vec2(equal(texture_ids[2], id_1)));
 t_weights[3] += fma(w_0, vec2(equal(texture_ids[3], id_0)), w_1 * vec2(equal(texture_ids[3], id_1)));
 }
 }

 
 material mat = material(vec4(0.0), vec4(0.0), 0., 0., 0., 0.);

 
 accumulate_material(base_ddx, base_ddy, TNB, weights[3], index[3], control[3], t_weights[3],
 texture_ids[3], index_normal[3], h[3], mat);

 
 if (bilerp) {
 accumulate_material(base_ddx, base_ddy, TNB, weights[2], index[2], control[2], t_weights[2],
 texture_ids[2], index_normal[2], h[2], mat);
 accumulate_material(base_ddx, base_ddy, TNB, weights[1], index[1], control[1], t_weights[1],
 texture_ids[1], index_normal[1], h[1], mat);
 accumulate_material(base_ddx, base_ddy, TNB, weights[0], index[0], control[0], t_weights[0],
 texture_ids[0], index_normal[0], h[0], mat);
 }

 
#endif
 float weight_inv = 1.0 / max(mat.total_weight, 1e-8);
 mat.albedo_height *= weight_inv;
 mat.normal_rough *= weight_inv;
 mat.normal_map_depth *= weight_inv;
 mat.ao *= weight_inv;
 mat.ao_affect *= weight_inv;

 vec3 normal_map = fma(normalize(mat.normal_rough.xzy), vec3(0.5), vec3(0.5));
 float distant_normal_amplifier = clamp(max(length(base_ddx.xz), length(base_ddy.xz)), 1., distant_normal_scale);
 mat.normal_map_depth *= distant_normal_amplifier;

 
 
 float wetness = fma(color_map.a, -2., 1.);
 float roughness = clamp(mat.normal_rough.a - wetness, 0., 1.);
 
 
 float terrain_facing_light = clamp(dot(w_normal, normalize(_light_direction)), 0.0, 1.0);
 float specular = 1. - mat.normal_rough.a;
 specular *= mix(0.0, 1.0, terrain_facing_light);
 specular = clamp(specular + wetness, 0., 1.);

 
 ALBEDO = paint_road(paint_grass(mat.albedo_height.rgb * color_map.rgb, uv, ground_world), ground_world);
 ROUGHNESS = roughness;
 SPECULAR = specular;
 
 NORMAL_MAP = normal_map;
 NORMAL_MAP_DEPTH = mat.normal_map_depth;
 AO = clamp(mat.ao, 0., 1.);
 AO_LIGHT_AFFECT = mat.ao_affect;
 }

 DEPTH = FRAGCOORD.z;
 vec3 seen = vec3(ground_world.x, v_vertex.y, ground_world.y);
 vec3 seen_colour = ALBEDO;
 vec3 seen_normal;
 float pixel_x_m = length(dFdx(seen));
 float pixel_y_m = length(dFdy(seen));
 float pixel_m = 0.5 * (pixel_x_m + pixel_y_m);
 // With an orthogonal camera (the shadow maps of the sun) every ray goes its way: VIEW still points at its origin.
 vec3 ray = PROJECTION_MATRIX[3][3] != 0.0 ? -INV_VIEW_MATRIX[2].xyz : (INV_VIEW_MATRIX * vec4(-VIEW, 0.0)).xyz;
 bool is_ditch;
 bool is_dug = dug_paint(entry, IN_SHADOW_PASS, seen, normalize(ray), w_normal, pixel_m, min(pixel_x_m, pixel_y_m), seen_colour,
   seen_normal, is_ditch);
 // Far from a ditch only the colour changes.
 ALBEDO = seen_colour;
 if (is_dug) {
 vec3 view_normal = normalize(mat3(VIEW_MATRIX) * seen_normal);
 NORMAL_MAP_DEPTH = 0.0;
 if (is_ditch) {
 // The shadow is looked for at a point moved along NORMAL (the normal bias of the light), as far as a ditch is wide: along
 // that of a bank it falls in the shade across it, in specks. So NORMAL stays that of the land, and the normal map,
 // which only the light reads, brings that of the bank.
 NORMAL_MAP = vec3(0.5 + 0.5 * dot(view_normal, TANGENT), 0.5 + 0.5 * dot(view_normal, BINORMAL), 1.0);
 NORMAL_MAP_DEPTH = 1.0;
 } else {
 NORMAL = view_normal;
 }
 // Lit and shaded where it is seen, not on the uploaded ground.
 LIGHT_VERTEX = (VIEW_MATRIX * vec4(seen, 1.0)).xyz;
 vec4 clip = PROJECTION_MATRIX * (VIEW_MATRIX * vec4(seen, 1.0));
 DEPTH = clip.z / clip.w;
 }

 if (ditch_mask) {
 ALBEDO = vec3(0.0);
 SPECULAR = 0.0;
 EMISSION = vec3(is_dug && is_ditch ? 1.0 : 0.0);
 }
}
