using System;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What the query says about an extraction.</summary>
/// <param name="Reason"><see cref="ReasonCode.None"/> if it would be accepted.</param>
/// <param name="LoweredUnits">How far the cell would go down; 0 if it is refused.</param>
public readonly record struct ExtractionAnswer(ReasonCode Reason, int LoweredUnits)
{
    public bool IsAccepted => Reason == ReasonCode.None;
}

/// <summary>
/// «Would <c>terraforming.extract_cell</c> take this cell, and how far would it go down?» (terraforming, rule 8).
/// Reads only: nothing changes and nothing is reserved, and the answer holds for the neighbourhood of now. The
/// extraction digs one cell and adds no batter, so a bank that does not land inside it is refused.
/// </summary>
public sealed class CellExtractionQuery(WorkOrderValidation validation, IStockpileWater water, double visibleMinDepthM)
{
    private const double MillimetresPerMetre = 1000;

    // The entry criterion of rule 14: the visible minimum plus the hysteresis.
    private readonly int _entersWaterAtMm =
        (int)Math.Round((visibleMinDepthM + validation.Parameters.UnderwaterHysteresisM) * MillimetresPerMetre);

    public ExtractionAnswer Ask(CellIndex cell, int depthUnits)
    {
        var reason = WhyNot(cell, depthUnits);
        return new ExtractionAnswer(reason, reason == ReasonCode.None ? depthUnits : 0);
    }

    private ReasonCode WhyNot(CellIndex cell, int depthUnits)
    {
        if (cell.Value >= validation.Shape.CellCount)
        {
            return WorkOrderRejections.NotOnMap;
        }

        if (depthUnits <= 0)
        {
            return ExtractionRejections.NoDepth;
        }

        return water.DepthMm(cell) >= _entersWaterAtMm
            ? ExtractionRejections.UnderWater
            : WhyNotStanding(cell, depthUnits);
    }

    private ReasonCode WhyNotStanding(CellIndex cell, int depthUnits)
    {
        var terrain = validation.Terrain;
        var built = new StandingWalls(terrain.Shape, StandingWalls.Finished(validation.Orders));
        var target = new Elevation(terrain.Surface(cell).Units - depthUnits);
        var surface = TargetSurface.Of(
            terrain,
            validation.Substrates,
            validation.Parameters.MaxBatterWidthM,
            [new TargetCell(cell, target)],
            built);

        return surface.Footprint.Cells.Any(other => other != cell) || surface.Footprint.Unlanded.Count > 0
            ? WorkOrderRejections.BatterDoesNotLand
            : validation.WhyNot(surface, built, default);
    }
}
