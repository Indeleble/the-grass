using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What the column of a cell and the catalogue say about the banks that can stand there.</summary>
internal sealed class ColumnGround
{
    private const double VerticalDeg = 90;
    private const double HalfTurnDeg = 180;

    private readonly ITerrainReader _terrain;
    private readonly IReadOnlyList<Substrate> _substrates;

    public ColumnGround(ITerrainReader terrain, IReadOnlyList<Substrate> substrates)
    {
        _terrain = terrain;
        _substrates = substrates;
        FillAngleDeg = SmallestSoilAngle(substrates);
    }

    /// <summary>The angle of any new fill: what will be brought is not known when the order is checked.
    /// </summary>
    public double FillAngleDeg { get; }

    public static bool IsVertical(double angleDeg) => angleDeg >= VerticalDeg;

    public static double Tangent(double angleDeg)
    {
        var radians = angleDeg * Math.PI / HalfTurnDeg;
        return DetMath.Sin(radians) / DetMath.Cos(radians);
    }

    /// <summary>The level a bank reaches going up through the strata of a column, never above its surface.
    /// </summary>
    /// <param name="from">In units of elevation, as the result.</param>
    /// <param name="runM">Horizontal distance the bank goes on for.</param>
    public double Climb(CellIndex cell, double from, double runM)
    {
        var column = _terrain.Column(cell);
        var level = from;
        var high = column.BottomTop.Units;
        if (Cross(column.BottomSubstrate, high, ref level, ref runM))
        {
            return level;
        }

        high += column.TopLayerThickness;
        if (Cross(column.TopLayerSubstrate, high, ref level, ref runM))
        {
            return level;
        }

        for (var depth = column.FillCount - 1; depth >= 0; depth--)
        {
            var fill = column.FillFromTop(depth);
            high += fill.Thickness;
            if (Cross(fill.Substrate, high, ref level, ref runM))
            {
                return level;
            }
        }

        return Math.Max(level, high);
    }

    /// <summary>The angle of the stratum a cut down to a level leaves in sight.</summary>
    public double ExposedAngleDeg(CellIndex cell, int level)
    {
        var column = _terrain.Column(cell);
        var high = column.BottomTop.Units;
        if (level <= high)
        {
            return AngleOf(column.BottomSubstrate);
        }

        high += column.TopLayerThickness;
        if (level <= high)
        {
            return AngleOf(column.TopLayerSubstrate);
        }

        var depth = column.FillCount - 1;
        for (; depth > 0; depth--)
        {
            high += column.FillFromTop(depth).Thickness;
            if (level <= high)
            {
                break;
            }
        }

        return AngleOf(column.FillFromTop(Math.Max(depth, 0)).Substrate);
    }

    private double AngleOf(byte substrate) => _substrates[substrate].MaxBatterAngleDeg;

    /// <summary>Takes the bank through one stratum.</summary>
    /// <returns>True if the run ends inside it.</returns>
    private bool Cross(byte substrate, int high, ref double level, ref double runM)
    {
        if (level >= high)
        {
            return false;
        }

        var angle = AngleOf(substrate);
        if (!IsVertical(angle))
        {
            var unitsPerRunM = Tangent(angle) * Elevation.UnitsPerMetre;
            if (level + (unitsPerRunM * runM) < high)
            {
                level += unitsPerRunM * runM;
                return true;
            }

            runM -= (high - level) / unitsPerRunM;
        }

        level = high;
        return false;
    }

    private static double SmallestSoilAngle(IReadOnlyList<Substrate> substrates)
    {
        var smallest = VerticalDeg;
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
