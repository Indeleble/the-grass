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
//
// Ditches (ADR-0020 D1 and D3; DitchLevel, ChannelFlux and FaceMoves of the twin): only a chunk whose header says it
// has one near looks for records. There the surface of a cell is that of its ditch, and a face with a row also
// carries the flow of its channel; the units of both cross in the same entry of the moves.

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
    int units_per_elevation;
    int cell_side_cm;
    float substep_seconds;
    float theta;
    float friction_factor;
    float gravity;
    float unit_depth_metres;
    float cell_side_metres;
    float units_per_cubic_metre;
    float cube_root_limit;
} k;

// Per chunk: INPUTS (its chunk has an entry of the step, for substep 0) and OUTLETS (for every refresh).
layout(set = 1, binding = 1, std430) restrict readonly buffer ChunkInputs { uint chunk_inputs[]; };
layout(set = 1, binding = 2, std430) restrict readonly buffer Outlets { uint outlets[]; };

// Per outlet, what left in the step as a 64-bit unsigned integer: x low, y high (D41).
layout(set = 1, binding = 3, std430) restrict buffer Outflow { uvec2 outflow[]; };

// Set 2: the channels, as GpuChannelRecords packs them: a header of 12 words per chunk (base of its records, mask of
// its cells, counts before each word of the mask, flags) and 4 words per cell with a ditch. The flow and the remainder
// of the channel have a slot per record and side; two copies that follow those of the water.
layout(set = 2, binding = 0, std430) restrict readonly buffer ChannelHeaders { uint channel_headers[]; };
layout(set = 2, binding = 1, std430) restrict readonly buffer ChannelTable { uint channel_table[]; };
layout(set = 2, binding = 2, std430) restrict buffer ChannelFlowNow { float channel_flow_now[]; };
layout(set = 2, binding = 3, std430) restrict writeonly buffer ChannelFlowNext { float channel_flow_next[]; };
layout(set = 2, binding = 4, std430) restrict buffer ChannelRemainderNow { int channel_remainder_now[]; };
layout(set = 2, binding = 5, std430) restrict writeonly buffer ChannelRemainderNext { int channel_remainder_next[]; };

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

// The layout of the header and the record (GpuChannelRecords and ChannelRecordFormat of the twin).
const uint HEADER_WORDS = 12u;
const uint RECORD_WORDS = 4u;
const uint MASK_WORD = 1u;
const uint PREFIX_WORD = 9u;
const uint FLAGS_WORD = 11u;
const uint NEAR_FLAG = 1u;
const uint NO_RECORD = 0xFFFFFFFFu;
const uint LENGTH_BITS = 9u;
const uint LENGTH_MASK = 511u;
const uint DEPTH_SHIFT = 10u;
const uint AREA_HIGH_MASK = 1023u;
const uint SHUT_SHIFT = 27u;
// A unit conversion, not a design value.
const float CM_PER_METRE = 100.0;
const int NO_CAP = 2147483647;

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

// FaceMoves.LeavingSideways: what leaves a cell through its two faces across a direction, less what comes in.
float leaving_sideways(uint cell, uint direction)
{
    uint across = 1u - direction;
    bool is_first = across == 0u ? cell % uint(k.width) == 0u : cell < uint(k.width);
    uint previous = cell - (across == 0u ? 1u : uint(k.width));
    float entering = is_first ? 0.0 : flow_now[previous * 2u + across];
    return flow_now[cell * 2u + across] - entering;
}

// One side of a face (FaceSide): the surface of its cell, or that of its ditch.
struct Side
{
    int surface;
    int bed;
    int water;
};

Side plain_side(uint cell)
{
    return Side(bed[cell] + water_now[cell], bed[cell], water_now[cell]);
}

bool has_ditch_near(uint chunk)
{
    return (channel_headers[chunk * HEADER_WORDS + FLAGS_WORD] & NEAR_FLAG) != 0u;
}

// The record of a cell, or NO_RECORD: its bit in the mask of its chunk, counted from the base of the chunk.
uint record_of(uint cell)
{
    uint header = chunk_of(cell) * HEADER_WORDS;
    uint side = uint(k.chunk_side);
    uint local = (cell / uint(k.width) % side) * side + cell % uint(k.width) % side;
    uint word = local / 32u;
    uint bit = 1u << (local % 32u);
    uint mask = channel_headers[header + MASK_WORD + word];
    if ((mask & bit) == 0u)
    {
        return NO_RECORD;
    }

    uint before = (channel_headers[header + PREFIX_WORD + word / 4u] >> (8u * (word % 4u))) & 255u;
    return channel_headers[header] + before + uint(bitCount(mask & (bit - 1u)));
}

// a × b / divisor, rounded down, or up with round_up = divisor − 1. The product does not fit 32 bits: it is built in
// two words and divided in three steps. It needs a divisor up to 2²⁰ and a quotient that fits 32 bits.
uint mul_div(uint a, uint b, uint divisor, uint round_up)
{
    uint high;
    uint low;
    umulExtended(a, b, high, low);
    uint carry_out;
    low = uaddCarry(low, round_up, carry_out);
    high += carry_out;

    uint part = (high << 11) | (low >> 21);
    uint quotient = part / divisor;
    part = ((part % divisor) << 11) | ((low >> 10) & 2047u);
    quotient = (quotient << 11) + part / divisor;
    part = ((part % divisor) << 10) | (low & 1023u);
    return (quotient << 10) + part / divisor;
}

// The drop from the bed of the cell to the floor of its ditch, in water units.
int ditch_drop(uint record)
{
    return int(channel_table[record * RECORD_WORDS] >> DEPTH_SHIFT) * k.units_per_elevation;
}

// DitchLevel.Surface: the water fills the ditch first and then the whole cell; all in whole numbers.
int ditched_surface(int cell_bed, int water, uint record)
{
    uint at = record * RECORD_WORDS;
    uint drop = uint(ditch_drop(record));
    uint area = ((channel_table[at] & AREA_HIGH_MASK) << LENGTH_BITS)
        | ((channel_table[at + 3u] >> (2u * LENGTH_BITS)) & LENGTH_MASK);
    uint cell_area = uint(k.cell_side_cm * k.cell_side_cm);
    int capacity = int(mul_div(area, drop, cell_area, cell_area - 1u));
    if (water > capacity)
    {
        return cell_bed + (water - capacity);
    }

    return min(cell_bed, cell_bed - int(drop) + int(mul_div(uint(water), cell_area, max(area, 1u), 0u)));
}

Side ditched_side(uint cell, uint record)
{
    Side side = plain_side(cell);
    if (record != NO_RECORD)
    {
        side.surface = ditched_surface(side.bed, side.water, record);
    }

    return side;
}

// FaceMoves.PushesUpABank: the diffusion never takes water out of a cell whose surface is not above the bed of the
// other.
bool pushes_up_a_bank(float push, Side from, Side to)
{
    return push > 0.0 ? from.surface <= to.bed : to.surface <= from.bed;
}

// FaceMoves.NeighbourFlow: the flow the diffusion mixes with the old one of the face, each neighbour face with what
// its cell sends sideways; at a border, its own.
float neighbour_flow(uint cell, uint other, uint direction, Side from, Side to)
{
    uint face = cell * 2u + direction;
    float own = flow_now[face];
    uint stride = direction == 0u ? 1u : uint(k.width);
    uint along = direction == 0u ? cell % uint(k.width) : cell / uint(k.width);
    uint span = direction == 0u ? uint(k.width) : uint(k.height);
    float before = along > 0u ? flow_now[(cell - stride) * 2u + direction] - leaving_sideways(cell, direction) : own;
    float after = along + 2u < span ? flow_now[other * 2u + direction] + leaving_sideways(other, direction) : own;
    float push = 0.5 * (before + after) - own;
    return pushes_up_a_bank(push, from, to) ? own : own + push;
}

bool is_film(int depth_units)
{
    return depth_units <= k.film_units;
}

int sheet_depth(Side from, Side to)
{
    return max(from.surface, to.surface) - max(from.bed, to.bed);
}

// SurfaceFlux.Inertial: the local-inertial flow with semi-implicit friction, for the sheet and for a channel. The
// friction of the bed is multiplied by walls, 1 for the sheet.
float inertial(float carried, float old_flow, int depth_units, float slope, float walls)
{
    precise float depth = float(depth_units) * k.unit_depth_metres;
    precise float driven = carried - k.gravity * depth * k.substep_seconds * slope;
    precise float friction = k.friction_factor * abs(old_flow) * walls / (depth * depth * cube_root(depth));
    precise float flow = driven / (1.0 + friction);
    return flow;
}

// SurfaceFlux.SheetFlow. The differences of level are taken in integers first: bed × 4 + water does not fit the
// 24 bits of a float.
float sheet_flow(uint cell, uint other, uint direction, Side from, Side to, int depth_units)
{
    precise float slope = float(to.surface - from.surface) * k.unit_depth_metres / k.cell_side_metres;
    float old_flow = flow_now[cell * 2u + direction];
    precise float carried = k.theta * old_flow + (1.0 - k.theta) * neighbour_flow(cell, other, direction, from, to);
    return inertial(carried, old_flow, depth_units, slope, 1.0);
}

// SurfaceFlux.ChannelFlow: what the walls of a rectangular section add to the friction of its bed,
// ((width + 2 × wall) / width)^(4/3), with the wall wet up to the surface or up to the ground, whichever is lower, and
// none if the bed is above the ground. The width and the wetted perimeter are taken in whole water units, as in the
// twin: a centimetre is 100 units of elevation.
float wall_factor(uint width_cm, int bed_units, int depth_units)
{
    int wall = min(depth_units, max(0, bed_units * k.units_per_elevation));
    int width = int(width_cm) * k.units_per_elevation * 100;
    precise float ratio = float(width + 2 * wall) / float(width);
    precise float walls = ratio * cube_root(ratio);
    return walls;
}

// SurfaceFlux.Move with Flow and Transport, from the first side (west or north) to the second.
void move_face(uint cell, uint other, uint direction, Side from, Side to)
{
    uint face = cell * 2u + direction;
    int depth_units = sheet_depth(from, to);
    if (is_film(depth_units))
    {
        moves[face] = 0;
        flow_next[face] = 0.0;
        remainder_next[face] = 0;
        return;
    }

    float flow = sheet_flow(cell, other, direction, from, to, depth_units);
    int donor = flow > 0.0 ? from.water : to.water;
    precise float cap = float(donor) * k.unit_depth_metres * k.cell_side_metres
        / (float(k.donor_share) * k.substep_seconds);
    flow = max(-cap, min(flow, cap));

    precise float movement = flow * k.cell_side_metres * k.substep_seconds * k.units_per_cubic_metre;
    ivec2 moved = carry(movement, remainder_now[face], donor / k.donor_share);
    moves[face] = moved.x;
    flow_next[face] = flow;
    remainder_next[face] = moved.y;
}

// Of the water of the cell that a movement of this sign leaves (ChannelFlux.Quarter).
int quarter(bool forwards, Side from, Side to)
{
    return (forwards ? from.water : to.water) / k.donor_share;
}

// ChannelFlux.Move: the sheet takes the side of the cell less the width of the channel; the channel, a rectangular
// section with its bed below the elevation of the face and the same free surface, over its own length.
void move_channelled_face(uint cell, uint other, uint direction, Side from, Side to, uint record)
{
    uint face = cell * 2u + direction;
    uint slot = record * 2u + direction;
    uint row = channel_table[record * RECORD_WORDS + 1u + direction];
    float width = float(row & 0xFFFFu) / CM_PER_METRE;
    float length_metres = float((channel_table[record * RECORD_WORDS + 3u] >> (LENGTH_BITS * direction))
        & LENGTH_MASK) / CM_PER_METRE;
    float sheet_width = k.cell_side_metres - width;
    int over_ground = sheet_depth(from, to);
    int over_bed = max(from.surface, to.surface)
        - (min(from.bed, to.bed) - int(row >> 16) * k.units_per_elevation);

    bool sheet_flows = !is_film(over_ground);
    bool channel_flows = !is_film(over_bed);
    float sheet = sheet_flows ? sheet_flow(cell, other, direction, from, to, over_ground) : 0.0;
    float along = 0.0;
    if (channel_flows)
    {
        precise float slope = float(to.surface - from.surface) * k.unit_depth_metres / length_metres;
        float walls = wall_factor(row & 0xFFFFu, int(row >> 16), over_bed);
        along = inertial(channel_flow_now[slot], channel_flow_now[slot], over_bed, slope, walls);
    }

    // The quarter of the donor is for the two flows together.
    precise float discharge = sheet * sheet_width + along * width;
    precise float most = float(quarter(discharge > 0.0, from, to)) * k.unit_depth_metres * k.cell_side_metres
        * k.cell_side_metres / k.substep_seconds;
    if (abs(discharge) > most)
    {
        float share = most / abs(discharge);
        sheet *= share;
        along *= share;
    }

    precise float sheet_movement = sheet * sheet_width * k.substep_seconds * k.units_per_cubic_metre;
    precise float channel_movement = along * width * k.substep_seconds * k.units_per_cubic_metre;
    ivec2 sheet_moved = sheet_flows ? carry(sheet_movement, remainder_now[face], NO_CAP) : ivec2(0);
    ivec2 channel_moved = channel_flows ? carry(channel_movement, channel_remainder_now[slot], NO_CAP) : ivec2(0);

    // The whole units of both may still pass the quarter: the channel gives way, and keeps no remainder.
    int units = sheet_moved.x + channel_moved.x;
    int most_units = quarter(units > 0, from, to);
    if (abs(units) > most_units)
    {
        units = sign(units) * most_units;
        channel_moved = ivec2(units - sheet_moved.x, 0);
    }

    moves[face] = units;
    flow_next[face] = sheet;
    remainder_next[face] = sheet_moved.y;
    channel_flow_next[slot] = along;
    channel_remainder_next[slot] = channel_moved.y;
}

// A border face moves nothing and keeps nothing.
void still_face(uint face)
{
    moves[face] = 0;
    flow_next[face] = 0.0;
    remainder_next[face] = 0;
}

// FaceMoves.MoveDitchedFace. The channel of a face carries water unless there is no row, or its gate is shut (the
// GPU takes no conduits); then its slot is at rest.
void move_ditched_face(uint cell, uint other, uint direction, bool is_border, Side from, uint record)
{
    bool carries = record != NO_RECORD && channel_table[record * RECORD_WORDS + 1u + direction] != 0u
        && (channel_table[record * RECORD_WORDS + 3u] & (1u << (SHUT_SHIFT + direction))) == 0u;
    if (!is_border)
    {
        Side to = ditched_side(other, record_of(other));
        if (carries)
        {
            move_channelled_face(cell, other, direction, from, to, record);
            return;
        }

        move_face(cell, other, direction, from, to);
    }
    else
    {
        still_face(cell * 2u + direction);
    }

    if (record != NO_RECORD)
    {
        channel_flow_next[record * 2u + direction] = 0.0;
        channel_remainder_next[record * 2u + direction] = 0;
    }
}

void move(uint cell)
{
    if (!is_active(cell))
    {
        return;
    }

    bool has_east = cell % uint(k.width) + 1u < uint(k.width);
    bool has_south = cell / uint(k.width) + 1u < uint(k.height);
    uint east = cell + 1u;
    uint south = cell + uint(k.width);
    if (has_ditch_near(chunk_of(cell)))
    {
        uint record = record_of(cell);
        Side here = ditched_side(cell, record);
        move_ditched_face(cell, east, 0u, !has_east, here, record);
        move_ditched_face(cell, south, 1u, !has_south, here, record);
        return;
    }

    Side here = plain_side(cell);
    if (has_east) move_face(cell, east, 0u, here, plain_side(east)); else still_face(cell * 2u);
    if (has_south) move_face(cell, south, 1u, here, plain_side(south)); else still_face(cell * 2u + 1u);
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

// CpuWaterSolver.IsAboveFilmInItsDitch: a ditch is narrower than its cell, so less water than a film over the cell is
// a sheet in it that moves.
bool is_above_film_in_its_ditch(uint cell)
{
    if (water_now[cell] <= 0)
    {
        return false;
    }

    uint record = record_of(cell);
    return record != NO_RECORD
        && ditched_surface(bed[cell], water_now[cell], record) - bed[cell] + ditch_drop(record) > k.film_units;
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
    else if (water_now[cell] > k.film_units || (has_ditch_near(chunk) && is_above_film_in_its_ditch(cell)))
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

// CpuWaterSolver.StillChannel, of both faces of a record: a slot without a row is at rest already.
void still_channels(uint record)
{
    if (record == NO_RECORD)
    {
        return;
    }

    for (uint slot = record * 2u; slot < record * 2u + 2u; slot++)
    {
        channel_flow_now[slot] = 0.0;
        channel_flow_next[slot] = 0.0;
        channel_remainder_now[slot] = 0;
        channel_remainder_next[slot] = 0;
    }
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

    if (has_ditch_near(chunk_of(cell)))
    {
        still_channels(record_of(cell));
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
