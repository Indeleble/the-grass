using System.Collections.Generic;
using System.Numerics;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>A warning written over the trench, at a point of the map in metres.</summary>
public sealed record TrenchWarning(Vector2 Metres, string Text);

/// <summary>What is drawn of the trench plan: its marks, the pieces of what is dug and its warnings.</summary>
public sealed record TrenchDrawing(
    IReadOnlyList<PlanMark> Marks, PlanPieceSet Pieces, IReadOnlyList<TrenchWarning> Warnings);

/// <summary>What the terrain tool shows of a trench while it excavates (story 088c).</summary>
public sealed class TrenchSight(GridShape shape, TerrainTool tool, ITextCatalogue catalogue, QuantityFormatter quantities)
{
    private readonly (GridShape Shape, TerrainTool Tool, ITextCatalogue Catalogue, QuantityFormatter Quantities) _world =
        (shape, tool, catalogue, quantities);

    public string SizeText => _world.Tool is null ? "?" : string.Empty;

    public void ShowResult(PreviewResult? result) => _ = (_world, result);

    public void Refresh() => _ = _world;

    public TrenchDrawing? TakeDrawing() => _world.Tool is null ? new TrenchDrawing([], PlanPieceSet.Empty, []) : null;

    public PlanPieceSet? TakeGhost(Vector3? ground) => _world.Tool is null && ground is null ? PlanPieceSet.Empty : null;
}
