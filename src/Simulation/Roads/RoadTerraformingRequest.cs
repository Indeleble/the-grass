using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>A future section of the network: what a plan builds between two of its nodes, and what it asks of
/// terraforming for it (roads rule 6).</summary>
internal readonly record struct PlannedPiece(
    RoadStop From,
    RoadStop To,
    ReadOnlyMemory<Mm2> Axis,
    int FromHeightTenthMm,
    int ToHeightTenthMm,
    RoadSectionSurface Surface,
    long AreaMm2);

internal static class RoadTerraformingRequest
{
    /// <summary>The cells whose centre is no farther from a node than the radius, in ascending order.</summary>
    public static RoadNodeCells NodeCells(GridShape shape, int radiusMm, long nodeId, Mm2 position)
    {
        var radiusSquared = (long)radiusMm * radiusMm;
        var cells = ImmutableArray.CreateBuilder<CellIndex>();
        var (west, east) = Range(position.X, radiusMm, shape.WidthCells);
        var (north, south) = Range(position.Z, radiusMm, shape.HeightCells);
        for (var row = north; row <= south; row++)
        {
            for (var column = west; column <= east; column++)
            {
                const int Half = GridResolve.CellSizeMm / 2;
                var centre = new Mm2((column * GridResolve.CellSizeMm) + Half, (row * GridResolve.CellSizeMm) + Half);
                if (RoadPlanTopology.SquaredDistance(centre, position) <= radiusSquared)
                {
                    cells.Add(shape.IndexOf(new(column, row)));
                }
            }
        }

        return new(nodeId, cells.ToImmutable());
    }

    private static (int First, int Last) Range(int at, int radiusMm, int cells) => (
        Math.Max(0, (at - radiusMm) / GridResolve.CellSizeMm),
        Math.Min(cells - 1, (at + radiusMm) / GridResolve.CellSizeMm));
}

/// <summary>The earthworks of a segment as asked with the cells of its nodes.</summary>
internal sealed class EarthworksAtNodes(IRoadEarthworksReader earthworks, ImmutableArray<RoadNodeCells> nodes)
    : IRoadEarthworksReader
{
    public WorkOrderEvaluation Evaluate(
        RoadGroupId group,
        ReadOnlySpan<TargetCell> surface,
        ImmutableArray<JunctionPlatform> platforms = default,
        ImmutableArray<RoadNodeCells> ignored = default) => earthworks.Evaluate(group, surface, platforms, nodes);
}

// What each section of a plan asks of terraforming, the same for its price and for its orders.
internal sealed partial class RoadPlanChecks
{
    // The cells whose surface the sections already priced; only an order of sections tells which comes first.
    private readonly HashSet<CellIndex> _priced = [];

    public IEnumerable<PlannedPiece> PiecesOf(int section)
    {
        var topology = _topology[section];
        var lengths = TerrainFollowingProfile.LengthsOf(topology.Axis.AsSpan());
        var heightAt = _elevation.HeightsAlong(section, _plan.Sections[section], topology);
        var levelAt = LevelAt(section);
        var platforms = _junctions.PlatformsOf(section);
        for (var stop = 0; stop + 1 < topology.Stops.Length; stop++)
        {
            var axis = Piece(section, stop);
            if (_reused[section][stop] is not null || axis.Length < 2)
            {
                continue;
            }

            var source = new StripSource(topology.Axis.AsMemory(), [axis], _plan.Sections[section].WidthMm);
            var strip = RoadPlanSurface.Strip(_shape, source, levelAt);
            var cells = strip.Select(cell => cell.Cell).ToHashSet();

            yield return new(
                topology.Stops[stop],
                topology.Stops[stop + 1],
                axis,
                heightAt(lengths[topology.StopVertices[stop]]),
                heightAt(lengths[topology.StopVertices[stop + 1]]),
                new(strip, [.. platforms.Where(platform => platform.Cells.Any(cells.Contains))]),
                source.BuiltLengthMm * source.WidthMm);
        }
    }

    /// <summary>The price of a section, or why terraforming cannot do one of its pieces. Asked in the order of
    /// the sections: the surface of a cell an earlier piece prices is not priced again (TD-493).</summary>
    public (ReasonCode Rejection, Duration Work) WorkOf(int section, IWorldReaders world)
    {
        var work = default(Duration);
        var perM2 = _rules.SurfaceWorkPerM2[_plan.Sections[section].TypeId];
        var cells = new HashSet<CellIndex>();
        foreach (var piece in PiecesOf(section).Where(piece => !piece.Surface.Strip.IsEmpty))
        {
            var (rejection, pieceWork) = RoadPlanSurface.WorkOf(
                piece.Surface,
                UnpricedAreaOf(piece, _plan.Sections[section].WidthMm, cells),
                perM2,
                new EarthworksAtNodes(world.Earthworks, ExistingNodesOf(piece)));
            // A section with no price leaves its cells to the next one.
            if (rejection != ReasonCode.None)
            {
                return (rejection, default);
            }

            work += pieceWork;
        }

        _priced.UnionWith(cells);
        return (ReasonCode.None, work);
    }

    // Its area less that of the cells under its width that the pieces before it noted as theirs.
    private long UnpricedAreaOf(PlannedPiece piece, int widthMm, HashSet<CellIndex> cells)
    {
        const long CellAreaMm2 = (long)GridResolve.CellSizeMm * GridResolve.CellSizeMm;
        var shared = RoadPlanSurface.CellsUnder(_shape, piece.Axis, widthMm)
            .Count(cell => _priced.Contains(cell) || !cells.Add(cell));

        return Math.Max(0, piece.AreaMm2 - (shared * CellAreaMm2));
    }

    // The nodes the plan adds have no order yet that could share them.
    private ImmutableArray<RoadNodeCells> ExistingNodesOf(PlannedPiece piece) =>
    [
        .. new[] { piece.From, piece.To }.Where(stop => stop.Kind == RoadStopKind.ExistingNode)
            .Select(stop => RoadTerraformingRequest.NodeCells(
                _shape, _rules.MaxRoadWidthMm / 2, stop.EntityId, PositionOf(stop))),
    ];
}
