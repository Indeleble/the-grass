#version 450

// The summary of every chunk at the end of a step (hydrology 029c), a copy of WaterChunkSummarizer of the twin in
// integers only: no float touches the water, so the summary is the one the twin makes of the exported state
// (CA-HID029c-1). Every chunk is summed at every step: an inactive one holds the films it was left with, which is
// what the twin keeps for it (CA-HID029c-3).
//
// It also counts what makes the state invalid (CA-HID029c-6, D42): cells with negative water, faces with a flow
// that is not finite, and cells whose bed plus water does not fit the int32 surface of the core. The flows of the
// channels are counted too, by the records of the chunk: nothing in the core would stop one that is not finite.
//
// The deepest water over the floor of a ditch (ADR-0020 D4) sets the substeps of the channels in the planner.
//
// One thread per chunk: no thread writes what another writes, but for the counters of the header.

layout(local_size_x = 64, local_size_y = 1, local_size_z = 1) in;

// The state of the copy that holds it between substeps, and the bed (the bindings of water_step.glsl).
layout(set = 0, binding = 0, std430) restrict readonly buffer Water { int water[]; };
layout(set = 0, binding = 1, std430) restrict readonly buffer Flow { float flow[]; };
layout(set = 0, binding = 2, std430) restrict readonly buffer Bed { int bed[]; };

// The header (negative cells, faces not finite, the overflows of the sources, surfaces beyond int32, channels not
// finite), then six words per chunk: volume low and high (D41), wet cells, deepest film, highest surface and deepest
// water over the floor of a ditch.
layout(set = 0, binding = 3, std430) restrict buffer Summary { uint summary[]; };

// The channels, as water_step.glsl has them: the header of each chunk, a flow per record and side in the copy that
// holds the state, and the records.
layout(set = 1, binding = 0, std430) restrict readonly buffer ChannelHeaders { uint channel_headers[]; };
layout(set = 1, binding = 1, std430) restrict readonly buffer ChannelFlow { float channel_flow[]; };
layout(set = 1, binding = 2, std430) restrict readonly buffer ChannelTable { uint channel_table[]; };

layout(push_constant, std430) uniform Grid
{
    uint chunk_count;
    uint width;
    uint chunk_side;
    uint chunks_x;

    // WaterKernelCoefficients.UnitsPerElevationUnit: water units of depth in one unit of elevation.
    uint units_per_elevation_unit;
    uint cell_side_cm;
    uint padding_2;
    uint padding_3;
} grid;

const uint NEGATIVE_CELLS = 0u;
const uint FACES_NOT_FINITE = 1u;
const uint SURFACES_BEYOND_INT32 = 3u;
const uint CHANNELS_NOT_FINITE = 4u;
const uint HEADER_WORDS = 5u;
const uint CHUNK_WORDS = 6u;
const int INT32_MAX = 2147483647;

// The header of the channels of a chunk (GpuChannelRecords of the twin): the base of its records and their mask.
const uint CHANNEL_HEADER_WORDS = 12u;
const uint MASK_WORD = 1u;
const uint MASK_WORDS = 8u;
const uint PREFIX_WORD = 9u;

// The record of a cell (ChannelRecordFormat of the twin).
const uint RECORD_WORDS = 4u;
const uint NO_RECORD = 0xFFFFFFFFu;
const uint LENGTH_BITS = 9u;
const uint LENGTH_MASK = 511u;
const uint DEPTH_SHIFT = 10u;
const uint AREA_HIGH_MASK = 1023u;

// The counters of one chunk, added to the header once.
struct Faults
{
    uint negative;
    uint not_finite;
    uint beyond;
};

bool is_not_finite(float value)
{
    return isnan(value) || isinf(value);
}

void count_faults(uint cell, inout Faults faults)
{
    int units = water[cell];
    faults.negative += units < 0 ? 1u : 0u;
    faults.beyond += bed[cell] > 0 && units > INT32_MAX - bed[cell] ? 1u : 0u;
    for (uint face = cell * 2u; face < cell * 2u + 2u; face++)
    {
        faults.not_finite += is_not_finite(flow[face]) ? 1u : 0u;
    }
}

uint channels_not_finite(uint chunk)
{
    uint header = chunk * CHANNEL_HEADER_WORDS;
    uint records = 0u;
    for (uint word = 0u; word < MASK_WORDS; word++)
    {
        records += uint(bitCount(channel_headers[header + MASK_WORD + word]));
    }

    uint first = channel_headers[header] * 2u;
    uint count = 0u;
    for (uint slot = first; slot < first + records * 2u; slot++)
    {
        count += is_not_finite(channel_flow[slot]) ? 1u : 0u;
    }

    return count;
}

// The record of a cell, or NO_RECORD: its bit in the mask of its chunk, counted from the base of the chunk.
uint record_of(uint chunk, uint local)
{
    uint header = chunk * CHANNEL_HEADER_WORDS;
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

// DitchLevel.Surface less the floor of the ditch, in water units: the water fills the ditch first and then the whole
// cell. In uint, as the drop plus the water may not fit int32.
uint depth_in_ditch(uint water_units, uint record)
{
    uint at = record * RECORD_WORDS;
    uint drop = (channel_table[at] >> DEPTH_SHIFT) * grid.units_per_elevation_unit;
    uint area = ((channel_table[at] & AREA_HIGH_MASK) << LENGTH_BITS)
        | ((channel_table[at + 3u] >> (2u * LENGTH_BITS)) & LENGTH_MASK);
    uint cell_area = grid.cell_side_cm * grid.cell_side_cm;
    uint capacity = mul_div(area, drop, cell_area, cell_area - 1u);
    return water_units > capacity
        ? drop + (water_units - capacity)
        : min(drop, mul_div(water_units, cell_area, max(area, 1u), 0u));
}

// Depths round up, so that a film never reads as dry; in uint, as water + 3 may not fit int32.
uint rounded_up(uint water_units)
{
    return (water_units + grid.units_per_elevation_unit - 1u) / grid.units_per_elevation_unit;
}

void main()
{
    uint chunk = gl_GlobalInvocationID.x;
    if (chunk >= grid.chunk_count)
    {
        return;
    }

    uint first = (chunk / grid.chunks_x) * grid.chunk_side * grid.width + (chunk % grid.chunks_x) * grid.chunk_side;
    uvec2 volume = uvec2(0u);
    uint wet = 0u;
    uint deepest = 0u;
    int highest = 0;
    uint deepest_in_ditch = 0u;
    Faults faults = Faults(0u, 0u, 0u);
    for (uint row = 0u; row < grid.chunk_side; row++)
    {
        for (uint column = 0u; column < grid.chunk_side; column++)
        {
            uint cell = first + row * grid.width + column;
            count_faults(cell, faults);
            int units = water[cell];
            if (units <= 0)
            {
                continue;
            }

            uint depth = rounded_up(uint(units));
            int surface = bed[cell] / int(grid.units_per_elevation_unit) + int(depth);
            highest = wet == 0u || surface > highest ? surface : highest;
            deepest = max(deepest, depth);
            wet++;
            uint low = volume.x + uint(units);
            volume.y += low < volume.x ? 1u : 0u;
            volume.x = low;
            uint record = record_of(chunk, row * grid.chunk_side + column);
            if (record != NO_RECORD)
            {
                deepest_in_ditch = max(deepest_in_ditch, rounded_up(depth_in_ditch(uint(units), record)));
            }
        }
    }

    uint at = HEADER_WORDS + chunk * CHUNK_WORDS;
    summary[at] = volume.x;
    summary[at + 1u] = volume.y;
    summary[at + 2u] = wet;
    summary[at + 3u] = deepest;
    summary[at + 4u] = uint(highest);
    summary[at + 5u] = deepest_in_ditch;
    if (faults.negative > 0u)
    {
        atomicAdd(summary[NEGATIVE_CELLS], faults.negative);
    }

    if (faults.not_finite > 0u)
    {
        atomicAdd(summary[FACES_NOT_FINITE], faults.not_finite);
    }

    if (faults.beyond > 0u)
    {
        atomicAdd(summary[SURFACES_BEYOND_INT32], faults.beyond);
    }

    uint channels = channels_not_finite(chunk);
    if (channels > 0u)
    {
        atomicAdd(summary[CHANNELS_NOT_FINITE], channels);
    }
}
