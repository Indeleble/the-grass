using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>The road on a cell, as the infiltration reads it.</summary>
/// <param name="InfiltrationFactor">`infiltration_factor` of its type.</param>
/// <param name="IsBuilt">False while it is only a plan or a work.</param>
public readonly record struct RoadOnSite(Ratio InfiltrationFactor, bool IsBuilt, bool IsFootbridge);

public interface IRoadCover
{
    RoadOnSite? At(CellIndex cell);
}

/// <summary>
/// `factor_infiltracion_camino` of a cell (roads rule 10), which hydrology reads: the built road, or else the
/// path, or else none. The two never multiply.
/// </summary>
/// <param name="pathFactor">`path_infiltration_factor`.</param>
public sealed class RoadInfiltration(Ratio pathFactor, WearLayer wear, IRoadCover cover)
{
    private static readonly Ratio Neutral = new(1, 1);

    public Ratio FactorAt(CellIndex cell)
    {
        if (cover.At(cell) is { IsBuilt: true, IsFootbridge: false } road)
        {
            return road.InfiltrationFactor;
        }

        return wear.HasPath(cell) ? pathFactor : Neutral;
    }
}
