using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.MapGeneration;

internal enum CorrectionKind : byte
{
    HeightClip,
    Outcrop,
    Drainage,

    /// <summary>The cell becomes rock; its delta is 0.</summary>
    RockMark,
}

/// <summary>A row of the correction log (ADR-0009 D8). The delta is in units of height.</summary>
internal readonly record struct Correction(int Cell, int Delta, CorrectionKind Kind);

/// <summary>The rows of the finishing, one per cell and kind, ordered by cell and then by kind.</summary>
internal static class CorrectionLog
{
    /// <summary>The rows there were, with one more for each cell whose height has changed.</summary>
    /// <param name="rows">Already in order.</param>
    public static IReadOnlyList<Correction> Add(
        IReadOnlyList<Correction> rows, ReadOnlySpan<int> before, ReadOnlySpan<int> after, CorrectionKind kind)
    {
        var all = new List<Correction>(rows.Count);
        var next = 0;
        for (var cell = 0; cell < before.Length; cell++)
        {
            while (next < rows.Count && (rows[next].Cell, rows[next].Kind).CompareTo((cell, kind)) < 0)
            {
                all.Add(rows[next++]);
            }

            if (after[cell] != before[cell])
            {
                all.Add(new Correction(cell, after[cell] - before[cell], kind));
            }
        }

        while (next < rows.Count)
        {
            all.Add(rows[next++]);
        }

        return all;
    }
}
