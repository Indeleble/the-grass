using System;
using System.Collections.Generic;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What the column of a cell and the catalogue say about the banks that can stand there.</summary>
internal sealed class ColumnGround
{
    private readonly ITerrainReader _terrain;
    private readonly IReadOnlyList<Substrate> _substrates;

    public ColumnGround(ITerrainReader terrain, IReadOnlyList<Substrate> substrates)
    {
        _terrain = terrain;
        _substrates = substrates;
        FillAngleDeg = SmallestSoilAngle(substrates);
        FillRisePerM = RisePerM(FillAngleDeg);
    }

    /// <summary>The angle of any new fill: what will be brought is not known when the order is checked.
    /// </summary>
    public double FillAngleDeg { get; }

    /// <summary>In units of elevation per metre of run.</summary>
    public double FillRisePerM { get; }

    /// <summary>In units of elevation per metre of run; infinite for a vertical face.</summary>
    public static double RisePerM(double angleDeg) => Batter.IsVertical(angleDeg)
        ? double.PositiveInfinity
        : Batter.Tangent(angleDeg) * Elevation.UnitsPerMetre;

    /// <summary>The level a bank reaches going up through the strata of a column, never above its surface.
    /// </summary>
    /// <param name="from">In units of elevation, as the result.</param>
    /// <param name="runM">Horizontal distance the bank goes on for.</param>
    public double Climb(CellIndex cell, double from, double runM)
    {
        var column = _terrain.Column(cell);
        var level = from;
        while (TryLayerAbove(column, level, out var substrate, out var high))
        {
            var rise = RisePerM(AngleOf(substrate));
            if (!double.IsPositiveInfinity(rise))
            {
                if (level + (rise * runM) < high)
                {
                    return level + (rise * runM);
                }

                runM -= (high - level) / rise;
            }

            level = high;
        }

        return level;
    }

    /// <summary>The angle of the stratum a cut down to a level leaves in sight.</summary>
    public double ExposedAngleDeg(CellIndex cell, int level)
    {
        // Levels are whole units: the stratum that reaches the level is the first one above the unit below.
        TryLayerAbove(_terrain.Column(cell), level - 1, out var substrate, out _);

        return AngleOf(substrate);
    }

    /// <summary>The lowest layer of a column whose top is over a level.</summary>
    /// <returns>False if the level is at or over the surface; the layer is then the last one.</returns>
    private static bool TryLayerAbove(StrataColumnView column, double level, out byte substrate, out int high)
    {
        substrate = column.BottomSubstrate;
        high = column.BottomTop.Units;
        if (high > level)
        {
            return true;
        }

        if (column.TopLayerThickness > 0)
        {
            substrate = column.TopLayerSubstrate;
            high += column.TopLayerThickness;
            if (high > level)
            {
                return true;
            }
        }

        for (var depth = column.FillCount - 1; depth >= 0; depth--)
        {
            var fill = column.FillFromTop(depth);
            substrate = fill.Substrate;
            high += fill.Thickness;
            if (high > level)
            {
                return true;
            }
        }

        return false;
    }

    private double AngleOf(byte substrate) => _substrates[substrate].MaxBatterAngleDeg;

    private static double SmallestSoilAngle(IReadOnlyList<Substrate> substrates)
    {
        var smallest = double.PositiveInfinity;
        foreach (var substrate in substrates)
        {
            if (!substrate.IsRock)
            {
                smallest = Math.Min(smallest, substrate.MaxBatterAngleDeg);
            }
        }

        return smallest;
    }
}
