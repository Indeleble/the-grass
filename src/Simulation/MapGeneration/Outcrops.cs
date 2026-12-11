using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>A cell of an outcrop and the height, in units, the ground would have there without it.</summary>
internal readonly record struct OutcropCell(int Cell, int Base);

/// <summary>A relief of rock over its base (rule 4). The cells and their base never change again.</summary>
internal sealed record Outcrop(IReadOnlyList<OutcropCell> Cells, Volume Volume);

/// <summary>How many units of height an outcrop adds to a cell.</summary>
internal readonly record struct DomeCell(int Cell, int Rise);

/// <summary>Where the outcrops go and what shape they have; the start one is the first.</summary>
internal static class Outcrops
{
    /// <summary>The volume of rock of one unit of height over one cell.</summary>
    public const long CubicCentimetresPerUnit = 400;

    public static IReadOnlyList<IReadOnlyList<DomeCell>> Place(
        MapSkeleton skeleton, MapGenerationData data, MapRelief relief, Rolls rolls) =>
        throw new NotImplementedException();
}
