#version 450

// The surface of the water for the render (render 024): the level and the depth of every cell, in metres, painted
// from the copy of the water that holds the state and from the bed. It only reads the state: no buffer of the solver
// is written (CA-H024-3). Bed and water are added in integers and only the sum becomes a float, so the level is as
// exact as one float can hold it; the core rejects the cells whose sum does not fit int32.
//
// In a cell with a ditch (obras hidráulicas 012b) the level is that of the ditch (DitchLevel) and the depth is still
// the level less the bed of the cell: negative while the water is inside the ditch, so that the sheet of the view
// takes the ground beside it for dry.
//
// One thread per cell, x east and z south, as the texels of the texture.

layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;

layout(set = 0, binding = 0, std430) restrict readonly buffer Water { int water[]; };
layout(set = 0, binding = 1, std430) restrict readonly buffer Bed { int bed[]; };
layout(set = 0, binding = 2, rg32f) uniform restrict writeonly image2D surface;

// The channel table, as water_step.glsl has it.
layout(set = 0, binding = 3, std430) restrict readonly buffer ChannelHeaders { uint channel_headers[]; };
layout(set = 0, binding = 4, std430) restrict readonly buffer ChannelTable { uint channel_table[]; };

layout(push_constant, std430) uniform Grid
{
    uint width;
    uint height;

    // Water units of depth in one metre (1 / WaterKernelCoefficients.UnitDepthMetres).
    uint units_per_metre;

    // WaterKernelCoefficients.UnitsPerElevationUnit: water units of depth in one unit of elevation.
    uint units_per_elevation;
    uint cell_side_cm;
    uint chunk_side;
    uint chunks_x;
    uint padding;
} grid;

#include "water_ditch.glsl"

// The level of a cell: that of its ditch if it has one.
int surface_units(uvec2 texel, uint cell)
{
    uvec2 chunk = texel / grid.chunk_side;
    uvec2 local = texel % grid.chunk_side;
    uint record = record_at(chunk.y * grid.chunks_x + chunk.x, local.y * grid.chunk_side + local.x);

    if (record == NO_RECORD)
    {
        return bed[cell] + water[cell];
    }

    uint drop = ditch_drop(record, grid.units_per_elevation);
    return bed[cell] - int(drop) + int(depth_in_ditch(record, uint(water[cell]), drop, grid.cell_side_cm));
}

void main()
{
    uvec2 texel = gl_GlobalInvocationID.xy;
    if (texel.x >= grid.width || texel.y >= grid.height)
    {
        return;
    }

    uint cell = texel.y * grid.width + texel.x;
    int level = surface_units(texel, cell);
    float metre = float(grid.units_per_metre);
    imageStore(surface, ivec2(texel), vec4(float(level) / metre, float(level - bed[cell]) / metre, 0.0, 0.0));
}
