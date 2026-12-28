#version 450

// The core of a substep (hydrology 029b), a copy of CpuWaterSolver, ActiveChunks, FaceMoves, SurfaceFlux and
// FaceCarry of the twin. The dynamics run in float, within the tolerance of ADR-0001; the water, the units that
// cross a face, the remainder and the outflow are integers and are never rounded (D20, D40, D41). It holds no
// number of the core: they all come from WaterKernelCoefficients (B1).
//
// The passes of one substep, with a barrier between them; the first four only at a refresh of the activation:
//   0. reset   (one thread per chunk): no chunk holds water yet.
//   1. holds   (per cell): a chunk active before the refresh adds the reach of each cell above a film.
//   2. activate (per chunk): active if the water of a chunk of its 3 × 3 reaches it, or one has inputs; still
//      if it stops being.
//   3. still   (per cell): a chunk that stops being active keeps its water in both copies and its faces go still.
//   4. move    (per cell of an active chunk): the flow, the units and the remainder of its east and south faces.
//   5. apply   (per cell of an active chunk): what its four faces moved.
//   6. drain   (per outlet): empties it after the movements and adds what left to its own two words.
// Pass 7 is the carry alone, for the harness. The units of a face are written once, by the cell that owns it, and
// read by both of its cells: the balance is exact by construction (the two passes of the twin, CA-HID029b-4).

layout(local_size_x = 64, local_size_y = 1, local_size_z = 1) in;

// Set 0: the state. Two sets swap the copies at the end of each substep. Only the still pass writes the copy
// being read: a still face has to be still in both.
layout(set = 0, binding = 0, std430) restrict readonly buffer WaterNow { int water_now[]; };
layout(set = 0, binding = 1, std430) restrict buffer WaterNext { int water_next[]; };
layout(set = 0, binding = 2, std430) restrict buffer FlowNow { float flow_now[]; };
layout(set = 0, binding = 3, std430) restrict writeonly buffer FlowNext { float flow_next[]; };
layout(set = 0, binding = 4, std430) restrict buffer RemainderNow { int remainder_now[]; };
layout(set = 0, binding = 5, std430) restrict writeonly buffer RemainderNext { int remainder_next[]; };
layout(set = 0, binding = 6, std430) restrict readonly buffer Bed { int bed[]; };

// Per face, positive towards the east or the south; the donor cap of the carry in pass 7.
layout(set = 0, binding = 7, std430) restrict buffer Moves { int moves[]; };

// Per chunk: ACTIVE, and STILLED from the refresh that stopped it until the next one.
layout(set = 0, binding = 8, std430) restrict buffer ChunkState { uint chunk_state[]; };

// Per chunk: the reach of its water, one bit per chunk of its 3 × 3 (ActiveChunks.Toward), set by its cells.
layout(set = 0, binding = 9, std430) restrict buffer ChunkMarks { uint chunk_marks[]; };

// Set 1: the step.
layout(set = 1, binding = 0, std430) restrict readonly buffer Coefficients
{
    int width;
    int height;
    int chunk_side;
    int chunks_x;
    int chunks_z;
    int film_units;
    int donor_share;
    int remainder_scale;
    int activation_reach;
    int alike_sheet_ratio;
    float substep_seconds;
    float theta;
    float friction_factor;
    float gravity;
    float unit_depth_metres;
    float cell_side_metres;
    float units_per_cubic_metre;
    float cube_root_limit;
    float shallower_sheet_weight;
} k;

// Per chunk: INPUTS (its chunk has an entry of the step, for substep 0) and OUTLETS (for every refresh).
layout(set = 1, binding = 1, std430) restrict readonly buffer ChunkInputs { uint chunk_inputs[]; };
layout(set = 1, binding = 2, std430) restrict readonly buffer Outlets { uint outlets[]; };

// Per outlet, what left in the step as a 64-bit unsigned integer: x low, y high (D41).
layout(set = 1, binding = 3, std430) restrict buffer Outflow { uvec2 outflow[]; };

layout(push_constant, std430) uniform Pass
{
    uint pass_index;
    uint count;
    uint substep;
    uint every_chunk;
} pass;

const uint RESET = 0u;
const uint HOLDS = 1u;
const uint ACTIVATE = 2u;
const uint STILL = 3u;
const uint MOVE = 4u;
const uint APPLY = 5u;
const uint DRAIN = 6u;

const uint ACTIVE = 1u;
const uint STILLED = 2u;
// ActiveChunks.WholeBlock: the nine bits of a reach.
const uint WHOLE_BLOCK = 511u;
const uint INPUTS = 1u;
const uint OUTLETS = 2u;

uint chunk_of(uint cell)
{
    uint x = cell % uint(k.width);
    uint z = cell / uint(k.width);
    return (z / uint(k.chunk_side)) * uint(k.chunks_x) + x / uint(k.chunk_side);
}

bool is_active(uint cell)
{
    return (chunk_state[chunk_of(cell)] & ACTIVE) != 0u;
}

// FaceCarry.Apply: the movement split into whole units and a fraction of 2⁻³⁰ added to the remainder in int32.
// The fraction is exact: a float minus its truncation, times a power of two. The division truncates towards zero,
// as in C#, without relying on the sign rules of the integer division of GLSL.
ivec2 carry(float movement, int remainder, int cap)
{
    int whole = int(movement);
    precise float below_one = movement - float(whole);
    int fraction = int(below_one * float(k.remainder_scale));
    int sum = remainder + fraction;
    int carried = sum >= 0 ? sum / k.remainder_scale : -((-sum) / k.remainder_scale);
    int units = whole + carried;
    if (abs(units) > cap)
    {
        return ivec2(sign(units) * cap, 0);
    }

    return ivec2(units, sum - carried * k.remainder_scale);
}

// SurfaceFlux.CubeRoot.
float cube_root(float value)
{
    float scale = 1.0;
    while (value > k.cube_root_limit)
    {
        value /= k.cube_root_limit;
        scale *= 2.0;
    }

    return scale * pow(value, 1.0 / 3.0);
}

// SurfaceFlux.DepthUnits: the sheet over the face between two cells.
int sheet_units(uint from, uint to)
{
    return max(bed[from] + water_now[from], bed[to] + water_now[to]) - max(bed[from], bed[to]);
}

// FaceMoves.Mixed: whole between sheets alike, a small part from a shallower one and nothing from a deeper one. A
// sheet times the ratio fits an int: it would take one of 26 km not to.
float mixed_flow(float own, float flow, int neighbour_units, int own_units)
{
    if (neighbour_units > own_units * k.alike_sheet_ratio)
    {
        return own;
    }

    bool alike = neighbour_units * k.alike_sheet_ratio >= own_units;
    return alike ? flow : own + k.shallower_sheet_weight * (flow - own);
}

// FaceMoves.NeighbourFlow: the mean old flow of the faces before and after this one, each as far as its sheet is
// like the one of this face; at a border, its own.
float neighbour_flow(uint cell, uint other, uint direction, int depth_units)
{
    uint face = cell * 2u + direction;
    float own = flow_now[face];
    uint stride = direction == 0u ? 1u : uint(k.width);
    uint along = direction == 0u ? cell % uint(k.width) : cell / uint(k.width);
    uint span = direction == 0u ? uint(k.width) : uint(k.height);
    precise float before = along > 0u
        ? mixed_flow(own, flow_now[(cell - stride) * 2u + direction], sheet_units(cell - stride, cell), depth_units)
        : own;
    precise float after = along + 2u < span
        ? mixed_flow(own, flow_now[other * 2u + direction], sheet_units(other, other + stride), depth_units)
        : own;
    return 0.5 * (before + after);
}

// SurfaceFlux.Move with Flow and Transport, from the first side (west or north) to the second. The differences
// of level are taken in integers first: bed × 4 + water does not fit the 24 bits of a float.
void move_face(uint cell, uint other, uint direction)
{
    uint face = cell * 2u + direction;
    int water_from = water_now[cell];
    int water_to = water_now[other];
    int surface_from = bed[cell] + water_from;
    int surface_to = bed[other] + water_to;
    int depth_units = max(surface_from, surface_to) - max(bed[cell], bed[other]);
    if (depth_units <= k.film_units)
    {
        moves[face] = 0;
        flow_next[face] = 0.0;
        remainder_next[face] = 0;
        return;
    }

    precise float depth = float(depth_units) * k.unit_depth_metres;
    precise float slope = float(surface_to - surface_from) * k.unit_depth_metres / k.cell_side_metres;
    float old_flow = flow_now[face];
    precise float carried = k.theta * old_flow + (1.0 - k.theta) * neighbour_flow(cell, other, direction, depth_units);
    precise float driven = carried - k.gravity * depth * k.substep_seconds * slope;
    precise float friction = k.friction_factor * abs(old_flow) / (depth * depth * cube_root(depth));
    precise float flow = driven / (1.0 + friction);

    int donor = flow > 0.0 ? water_from : water_to;
    precise float cap = float(donor) * k.unit_depth_metres * k.cell_side_metres
        / (float(k.donor_share) * k.substep_seconds);
    flow = max(-cap, min(flow, cap));

    precise float movement = flow * k.cell_side_metres * k.substep_seconds * k.units_per_cubic_metre;
    ivec2 moved = carry(movement, remainder_now[face], donor / k.donor_share);
    moves[face] = moved.x;
    flow_next[face] = flow;
    remainder_next[face] = moved.y;
}

// A border face moves nothing and keeps nothing.
void still_face(uint face)
{
    moves[face] = 0;
    flow_next[face] = 0.0;
    remainder_next[face] = 0;
}

void move(uint cell)
{
    if (!is_active(cell))
    {
        return;
    }

    uint x = cell % uint(k.width);
    uint z = cell / uint(k.width);
    if (x + 1u < uint(k.width)) move_face(cell, cell + 1u, 0u); else still_face(cell * 2u);
    if (z + 1u < uint(k.height)) move_face(cell, cell + uint(k.width), 1u); else still_face(cell * 2u + 1u);
}

// CpuWaterSolver.ApplyMoves: what a face takes from one cell is the same whole number it gives the other.
void apply(uint cell)
{
    if (!is_active(cell))
    {
        return;
    }

    int water = water_now[cell] - moves[cell * 2u] - moves[cell * 2u + 1u];
    water += cell % uint(k.width) > 0u ? moves[(cell - 1u) * 2u] : 0;
    water += cell >= uint(k.width) ? moves[(cell - uint(k.width)) * 2u + 1u] : 0;
    water_next[cell] = water;
}

// WaterSources.Drain: each outlet is a distinct cell, so no two threads write the same words.
void drain(uint outlet)
{
    uint cell = outlets[outlet];
    uint left = uint(water_next[cell]);
    water_next[cell] = 0;
    uint carry_out;
    uint low = uaddCarry(outflow[outlet].x, left, carry_out);
    outflow[outlet] = uvec2(low, outflow[outlet].y + carry_out);
}

// ActiveChunks.Toward: the bit of the chunk so many columns and rows away, each from -1 to 1.
uint toward(int columns, int rows)
{
    return 1u << uint((rows + 1) * 3 + columns + 1);
}

// ActiveChunks.ReachOfCells: its own chunk, and each neighbour with a cell no more than the reach away in rows
// plus columns; the nearest cell of a neighbour is one beyond the border.
uint reach_of(uint cell)
{
    int column = int(cell % uint(k.width)) % k.chunk_side;
    int row = int(cell / uint(k.width)) % k.chunk_side;
    int columns[3] = int[3](column + 1, 0, k.chunk_side - column);
    int rows[3] = int[3](row + 1, 0, k.chunk_side - row);
    uint reach = 0u;
    for (int dz = -1; dz <= 1; dz++)
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            reach |= columns[dx + 1] + rows[dz + 1] <= k.activation_reach ? toward(dx, dz) : 0u;
        }
    }

    return reach;
}

// ActiveChunks.Refresh, pass 1: only the chunks that were active look at their water (CpuWaterSolver.ReachOf).
void holds(uint cell)
{
    uint chunk = chunk_of(cell);
    if ((chunk_state[chunk] & ACTIVE) == 0u)
    {
        return;
    }

    if (pass.every_chunk != 0u)
    {
        atomicOr(chunk_marks[chunk], WHOLE_BLOCK);
    }
    else if (water_now[cell] > k.film_units)
    {
        atomicOr(chunk_marks[chunk], reach_of(cell));
    }
}

// ActiveChunks.Refresh, pass 2: active if the water of a chunk of its 3 × 3 reaches it, or one has inputs. The
// inputs of the step count at substep 0; the outlets, at every refresh.
void activate(uint chunk)
{
    uint wanted = pass.substep == 0u ? INPUTS : OUTLETS;
    int x = int(chunk) % k.chunks_x;
    int z = int(chunk) / k.chunks_x;
    bool wanted_now = false;
    for (int row = max(0, z - 1); row <= min(k.chunks_z - 1, z + 1); row++)
    {
        for (int column = max(0, x - 1); column <= min(k.chunks_x - 1, x + 1); column++)
        {
            uint neighbour = uint(row * k.chunks_x + column);
            bool reached = (chunk_marks[neighbour] & toward(x - column, z - row)) != 0u;
            wanted_now = wanted_now || reached || (chunk_inputs[neighbour] & wanted) != 0u;
        }
    }

    bool was = (chunk_state[chunk] & ACTIVE) != 0u;
    chunk_state[chunk] = wanted_now ? ACTIVE : was ? STILLED : 0u;
}

// CpuWaterSolver.StillCell: the water of the cell in both copies, its two faces still in both (D19).
void still(uint cell)
{
    if ((chunk_state[chunk_of(cell)] & STILLED) == 0u)
    {
        return;
    }

    water_next[cell] = water_now[cell];
    for (uint face = cell * 2u; face < cell * 2u + 2u; face++)
    {
        moves[face] = 0;
        flow_now[face] = 0.0;
        flow_next[face] = 0.0;
        remainder_now[face] = 0;
        remainder_next[face] = 0;
    }
}

// Pass 7, for the harness only: the movement in the old flow, the remainder in the old remainder and the cap in
// the moves; the units go back to the moves and the remainder to the next copy.
void probe_carry(uint face)
{
    ivec2 moved = carry(flow_now[face], remainder_now[face], moves[face]);
    moves[face] = moved.x;
    remainder_next[face] = moved.y;
}

void main()
{
    uint index = gl_GlobalInvocationID.x;
    if (index >= pass.count)
    {
        return;
    }

    switch (pass.pass_index)
    {
        case RESET: chunk_marks[index] = 0u; break;
        case HOLDS: holds(index); break;
        case ACTIVATE: activate(index); break;
        case STILL: still(index); break;
        case MOVE: move(index); break;
        case APPLY: apply(index); break;
        case DRAIN: drain(index); break;
        default: probe_carry(index); break;
    }
}
