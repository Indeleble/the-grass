// What the core, the summary and the surface of the water read of the channel table (GpuChannelRecords and
// ChannelRecordFormat of the twin): the record of a cell and the level of the water in its ditch (DitchLevel). Not a
// shader on its own: GpuCompute puts it where a shader includes it, after it declares channel_headers and
// channel_table.

const uint CHANNEL_HEADER_WORDS = 12u;
const uint RECORD_WORDS = 4u;
const uint MASK_WORD = 1u;
const uint PREFIX_WORD = 9u;
const uint NO_RECORD = 0xFFFFFFFFu;
const uint LENGTH_BITS = 9u;
const uint LENGTH_MASK = 511u;
const uint DEPTH_SHIFT = 10u;
const uint AREA_HIGH_MASK = 1023u;

// The record of a cell, or NO_RECORD: its bit in the mask of its chunk, counted from the base of the chunk.
uint record_at(uint chunk, uint local)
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

// The drop from the bed of the cell to the floor of its ditch, in water units.
uint ditch_drop(uint record, uint units_per_elevation)
{
    return (channel_table[record * RECORD_WORDS] >> DEPTH_SHIFT) * units_per_elevation;
}

// The surface in plan of the ditch, in cm².
uint ditch_area(uint record)
{
    uint at = record * RECORD_WORDS;
    return ((channel_table[at] & AREA_HIGH_MASK) << LENGTH_BITS)
        | ((channel_table[at + 3u] >> (2u * LENGTH_BITS)) & LENGTH_MASK);
}

// DitchLevel.Capacity: the water that fits in the ditch, rounded up.
uint ditch_capacity(uint record, uint drop, uint cell_side_cm)
{
    uint cell_area = cell_side_cm * cell_side_cm;
    return mul_div(ditch_area(record), drop, cell_area, cell_area - 1u);
}

// DitchLevel.Surface less the floor of the ditch, in water units: the water fills the ditch first and then the whole
// cell; all in whole numbers. In uint, as the drop plus the water may not fit int32.
uint depth_in_ditch(uint record, uint water_units, uint drop, uint cell_side_cm)
{
    uint capacity = ditch_capacity(record, drop, cell_side_cm);
    return water_units > capacity
        ? drop + (water_units - capacity)
        : min(drop, mul_div(water_units, cell_side_cm * cell_side_cm, max(ditch_area(record), 1u), 0u));
}

// DitchLevel.Surface: the floor of the ditch plus the water over it.
int ditched_surface(int cell_bed, int water_units, uint record, uint units_per_elevation, uint cell_side_cm)
{
    uint drop = ditch_drop(record, units_per_elevation);
    return cell_bed - int(drop) + int(depth_in_ditch(record, uint(water_units), drop, cell_side_cm));
}
