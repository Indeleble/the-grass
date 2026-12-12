using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>The ground the valley settles on: the bed of every cell and the cells meant for water.</summary>
/// <param name="Bed">The effective bed of every cell.</param>
/// <param name="Channel">The cells of the river channel.</param>
/// <param name="Pond">The cells of the start pond.</param>
/// <param name="Entries">The cells of the channel where the river comes in.</param>
/// <param name="Exits">The cells of the channel where it goes out of the map.</param>
internal sealed record SettlingValley(
    GridShape Shape,
    IReadOnlyList<Elevation> Bed,
    IReadOnlyList<CellIndex> Channel,
    IReadOnlyList<CellIndex> Pond,
    IReadOnlyList<CellIndex> Entries,
    IReadOnlyList<CellIndex> Exits);

/// <summary>The river the valley settles with (hydrology rule 16).</summary>
/// <param name="ManningN">Manning n of channel and floodplain while settling, in s/m^(1/3).</param>
/// <param name="VisibleMinDepthM">The least depth that is seen as water.</param>
internal sealed record SettlingRiver(Ratio InflowM3PerS, Ratio ManningN, double VisibleMinDepthM);

/// <summary>The water the settlement starts from, without running the solver (ADR-0001 D12).</summary>
internal static class WaterSettlingStart
{
    // Universal: 0.1 L over a cell is 0.025 mm of sheet, and a unit of elevation is 0.1 mm.
    private const int UnitsPerElevationUnit = 4;
    private const int UnitsPerMetre = UnitsPerElevationUnit * 10_000;

    // Digits kept before rounding the visible depth up, so that 0.05 m is exactly 2000 units.
    private const int RoundingDigits = 6;

    /// <summary>
    /// The depressions of the channel and of the pond full to their spill level, the regime sheet of the river on
    /// top of the channel and of the depressions it runs through, and at least the visible depth on every cell of
    /// channel and pond. The solver days that follow complete it.
    /// </summary>
    /// <exception cref="ArgumentException">A channel that does not join its entries to its exits.</exception>
    public static WaterState Build(SettlingValley valley, SettlingRiver river)
    {
        ArgumentNullException.ThrowIfNull(valley);
        ArgumentNullException.ThrowIfNull(river);

        var regime = (int)Math.Round(ChannelSteadyDepth.Metres(valley, river) * UnitsPerMetre);
        var levels = DepressionFill.SpillLevels(valley.Shape, valley.Bed, valley.Exits);
        var units = new int[valley.Shape.CellCount];

        Fill(units, valley, levels, DepressionFill.Depressions(valley.Shape, valley.Bed, levels, valley.Pond));
        var onRiver = DepressionFill.Depressions(valley.Shape, valley.Bed, levels, valley.Channel);
        Fill(units, valley, levels, onRiver);
        AddRegime(units, valley, onRiver, regime);
        RaiseToVisible(units, valley, river.VisibleMinDepthM);

        return StateOf(valley.Shape, units);
    }

    private static void Fill(int[] units, SettlingValley valley, int[] levels, bool[] wet)
    {
        for (var cell = 0; cell < units.Length; cell++)
        {
            if (wet[cell])
            {
                units[cell] = checked((levels[cell] - valley.Bed[cell].Units) * UnitsPerElevationUnit);
            }
        }
    }

    private static void AddRegime(int[] units, SettlingValley valley, bool[] onRiver, int regime)
    {
        var river = (bool[])onRiver.Clone();
        foreach (var cell in valley.Channel)
        {
            river[cell.Value] = true;
        }

        for (var cell = 0; cell < units.Length; cell++)
        {
            if (river[cell])
            {
                units[cell] = checked(units[cell] + regime);
            }
        }
    }

    private static void RaiseToVisible(int[] units, SettlingValley valley, double visibleMinDepthM)
    {
        var visible = (int)Math.Ceiling(Math.Round(visibleMinDepthM * UnitsPerMetre, RoundingDigits));
        foreach (var cells in new[] { valley.Channel, valley.Pond })
        {
            foreach (var cell in cells)
            {
                units[cell.Value] = Math.Max(units[cell.Value], visible);
            }
        }
    }

    private static WaterState StateOf(GridShape shape, int[] units)
    {
        var state = new WaterState(shape);
        for (var cell = 0; cell < units.Length; cell++)
        {
            state.SetWater(new CellIndex(cell), units[cell]);
        }

        return state;
    }
}
