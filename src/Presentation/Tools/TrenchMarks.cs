using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>What is drawn of a trench plan: one mark per stroke and the pieces of what is dug.</summary>
public sealed record TrenchMarkSet(IReadOnlyList<PlanMark> Marks, PlanPieceSet Pieces);

/// <summary>What the drawing of a trench shows (story 088b3): the cells the command digs, as pieces, with the class of their stroke.</summary>
public sealed class TrenchMarks(GridShape shape)
{
    public TrenchMarkSet Of(TerraformingPlan plan, PreviewResult? result) =>
        throw new NotImplementedException();

    public PlanPieceSet Ghost(TerraformingPlan plan, Mm2 cursor) =>
        throw new NotImplementedException($"{shape.CellCount} cells");
}
