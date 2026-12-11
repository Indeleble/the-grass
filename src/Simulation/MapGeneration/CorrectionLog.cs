using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.MapGeneration;

internal enum CorrectionKind : byte
{
    HeightClip,
    Drainage,
}

/// <summary>A row of the correction log (ADR-0009 D8). The delta is in units of height.</summary>
internal readonly record struct Correction(int Cell, int Delta, CorrectionKind Kind);

/// <summary>The rows of the finishing, one per cell and kind, ordered by cell and then by kind.</summary>
internal static class CorrectionLog
{
    public static IReadOnlyList<Correction> Add(
        IReadOnlyList<Correction> rows, ReadOnlySpan<int> before, ReadOnlySpan<int> after, CorrectionKind kind) =>
        throw new NotImplementedException();
}
