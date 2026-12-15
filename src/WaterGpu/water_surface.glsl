#version 450

// The surface of the water for the render (render 024): the level and the depth of every cell, in metres, painted
// from the copy of the water that holds the state and from the bed. It only reads the state: no buffer of the solver
// is written (CA-H024-3). Bed and water are added in integers and only the sum becomes a float, so the level is as
// exact as one float can hold it; the core rejects the cells whose sum does not fit int32.
//
// One thread per cell, x east and z south, as the texels of the texture.

layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;

layout(set = 0, binding = 0, std430) restrict readonly buffer Water { int water[]; };
layout(set = 0, binding = 1, std430) restrict readonly buffer Bed { int bed[]; };
layout(set = 0, binding = 2, rg32f) uniform restrict writeonly image2D surface;

layout(push_constant, std430) uniform Grid
{
    uint width;
    uint height;

    // Water units of depth in one metre (1 / WaterKernelCoefficients.UnitDepthMetres).
    uint units_per_metre;
    uint padding;
} grid;

void main()
{
    uvec2 texel = gl_GlobalInvocationID.xy;
    if (texel.x >= grid.width || texel.y >= grid.height)
    {
        return;
    }

    uint cell = texel.y * grid.width + texel.x;
    int depth = water[cell];
    float metre = float(grid.units_per_metre);
    imageStore(surface, ivec2(texel), vec4(float(bed[cell] + depth) / metre, float(depth) / metre, 0.0, 0.0));
}
