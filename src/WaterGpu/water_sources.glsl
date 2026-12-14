#version 450

// The sources of a step (hydrology 029d), a copy of WaterSources of the twin: integers only, so the result is the
// same bit for bit (ADR-0004). Three passes, with a barrier between them:
//   0. take: one thread per cell that is taken from; short water is shared within the cell.
//   1. arrive: one thread per destination cell; it adds its arrivals in the order of the twin.
//   2. rain: one thread per cell.
// No two threads of a pass write the same cell, so the order of the threads changes nothing.

layout(local_size_x = 64, local_size_y = 1, local_size_z = 1) in;

layout(set = 0, binding = 0, std430) restrict buffer Water { int water[]; };

// Per group: cell, first request, number of requests.
layout(set = 0, binding = 1, std430) restrict readonly buffer RequestGroups { uint request_groups[]; };

// Per request: units, index in served (the withdrawals first, then the transfers).
layout(set = 0, binding = 2, std430) restrict readonly buffer Requests { uint requests[]; };
layout(set = 0, binding = 3, std430) restrict buffer Served { uint served[]; };

// Per group: cell, first arrival, number of arrivals.
layout(set = 0, binding = 4, std430) restrict readonly buffer ArrivalGroups { uint arrival_groups[]; };

// Per arrival: index in served of the transfer that discharges here, or -1; and the units of anything else.
layout(set = 0, binding = 5, std430) restrict readonly buffer Arrivals { int arrivals[]; };
layout(set = 0, binding = 6, std430) restrict readonly buffer Rain { int rain[]; };
layout(set = 0, binding = 7, std430) restrict buffer Overflows { uint overflows; };

layout(push_constant, std430) uniform Pass
{
    uint pass_index;
    uint count;
    uint rain_count;
    uint unused;
} pass;

const uint TAKE = 0u;
const uint ARRIVE = 1u;
const uint INT32_MAX = 0x7FFFFFFFu;

// 64-bit unsigned integers as two words, x low and y high (D41: no shaderInt64).
uvec2 add64(uvec2 a, uvec2 b)
{
    uint carry;
    uint low = uaddCarry(a.x, b.x, carry);
    return uvec2(low, a.y + b.y + carry);
}

uvec2 sub64(uvec2 a, uvec2 b)
{
    uint borrow;
    uint low = usubBorrow(a.x, b.x, borrow);
    return uvec2(low, a.y - b.y - borrow);
}

bool less64(uvec2 a, uvec2 b)
{
    return a.y < b.y || (a.y == b.y && a.x < b.x);
}

uvec2 mul32x32(uint a, uint b)
{
    uint high;
    uint low;
    umulExtended(a, b, high, low);
    return uvec2(low, high);
}

// Long division, one bit at a time. The remainder stays below the divisor (< 2⁶³), so shifting it never overflows.
// The quotient of the share never exceeds the units of a request, so its low word is all of it.
uint div64(uvec2 dividend, uvec2 divisor)
{
    uvec2 remainder = uvec2(0u);
    uint quotient = 0u;
    for (int bit = 63; bit >= 0; bit--)
    {
        uint incoming = bit >= 32 ? (dividend.y >> uint(bit - 32)) & 1u : (dividend.x >> uint(bit)) & 1u;
        remainder = uvec2((remainder.x << 1) | incoming, (remainder.y << 1) | (remainder.x >> 31));
        if (!less64(remainder, divisor))
        {
            remainder = sub64(remainder, divisor);
            quotient |= bit < 32 ? 1u << uint(bit) : 0u;
        }
    }

    return quotient;
}

// (units × total) / requested, rounded down, as the long of the twin.
uint fraction(uint units, uint total, uvec2 requested)
{
    return div64(mul32x32(units, total), requested);
}

void take(uint group)
{
    uint cell = request_groups[group * 3u];
    uint first = request_groups[group * 3u + 1u];
    uint end = first + request_groups[group * 3u + 2u];

    uvec2 requested = uvec2(0u);
    for (uint r = first; r < end; r++)
    {
        requested = add64(requested, uvec2(requests[r * 2u], 0u));
    }

    uint held = uint(water[cell]);
    uint total = requested.y == 0u && requested.x < held ? requested.x : held;
    uint left = total;
    for (uint r = first; r < end && total > 0u; r++)
    {
        left -= fraction(requests[r * 2u], total, requested);
    }

    // Each request gets its fraction; the units left over go one by one in canonical order.
    for (uint r = first; r < end; r++)
    {
        uint units = requests[r * 2u];
        uint share = total == 0u ? 0u : fraction(units, total, requested);
        if (left > 0u && share < units)
        {
            share++;
            left--;
        }

        served[requests[r * 2u + 1u]] = share;
    }

    water[cell] = int(held - total);
}

// Both terms are never negative, so their sum fits a uint; beyond int32 it is flagged instead of wrapped
// (I2: what the solver does with the flag is hydrology 029c).
int add_checked(int held, uint units)
{
    uint sum = uint(held) + units;
    if (sum > INT32_MAX)
    {
        atomicAdd(overflows, 1u);
        return int(INT32_MAX);
    }

    return int(sum);
}

void arrive(uint group)
{
    uint cell = arrival_groups[group * 3u];
    uint first = arrival_groups[group * 3u + 1u];
    uint end = first + arrival_groups[group * 3u + 2u];

    int held = water[cell];
    for (uint a = first; a < end; a++)
    {
        int from_served = arrivals[a * 2u];
        uint units = from_served >= 0 ? served[from_served] : uint(arrivals[a * 2u + 1u]);
        held = add_checked(held, units);
    }

    water[cell] = held;
}

void fall(uint cell)
{
    int held = water[cell];
    for (uint r = 0u; r < pass.rain_count; r++)
    {
        held = add_checked(held, uint(rain[r]));
    }

    water[cell] = held;
}

void main()
{
    uint index = gl_GlobalInvocationID.x;
    if (index >= pass.count)
    {
        return;
    }

    if (pass.pass_index == TAKE)
    {
        take(index);
    }
    else if (pass.pass_index == ARRIVE)
    {
        arrive(index);
    }
    else
    {
        fall(index);
    }
}
