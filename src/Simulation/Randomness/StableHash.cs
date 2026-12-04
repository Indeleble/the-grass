using System;
using System.Text;

namespace TheGrass.Simulation.Randomness;

/// <summary>Stable hash of content ids, purposes and the seed text (ADR-0005).</summary>
public static class StableHash
{
    /// <summary>
    /// xxHash64, seed 0, of the UTF-8 bytes of the text exactly as given: nothing is normalized or
    /// trimmed here (ADR-0009 D7).
    /// </summary>
    public static ulong OfText(ReadOnlySpan<char> text)
    {
        var utf8 = new byte[Encoding.UTF8.GetByteCount(text)];
        Encoding.UTF8.GetBytes(text, utf8);
        return XxHash64.Hash(utf8, seed: 0);
    }
}
