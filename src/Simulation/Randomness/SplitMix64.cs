namespace TheGrass.Simulation.Randomness;

/// <summary>Index mix of a keyed roll: the output of the public SplitMix64 generator (ADR-0005).</summary>
public static class SplitMix64
{
    // Constants and shifts below are those of Vigna's splitmix64.c, not tunable values.
    private const ulong Gamma = 0x9E3779B97F4A7C15UL;
    private const ulong Multiplier1 = 0xBF58476D1CE4E5B9UL;
    private const ulong Multiplier2 = 0x94D049BB133111EBUL;

    /// <summary>Output number <paramref name="index"/> (from 0) of the sequence that starts at <paramref name="state"/>.</summary>
    public static ulong Output(ulong state, uint index)
    {
        unchecked
        {
            var mixed = state + (((ulong)index + 1) * Gamma);
            mixed = (mixed ^ (mixed >> 30)) * Multiplier1;
            mixed = (mixed ^ (mixed >> 27)) * Multiplier2;
            return mixed ^ (mixed >> 31);
        }
    }
}
