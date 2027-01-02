using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>How much of a resource walls are built with.</summary>
public readonly record struct WallMaterialVolume(string ResourceId, Volume Volume);

/// <summary>What an order would be if confirmed now.</summary>
/// <param name="Reason"><see cref="ReasonCode.None"/> if it can be built.</param>
/// <param name="Footprint">The area, the batters and the lines of the walls, in ascending order of cell.
/// </param>
/// <param name="Segments">None if it cannot be built. Those of the walls go first, so that they are served
/// before any that touches them (terraforming, rule 3).</param>
/// <param name="Walls">None if it cannot be built.</param>
public sealed record WorkOrderEvaluation(
    ReasonCode Reason,
    IReadOnlyList<CellIndex> Footprint,
    IReadOnlyList<SegmentDefinition> Segments,
    IReadOnlyList<PlannedWall> Walls)
{
    /// <summary>The cells where a wall with a flat crown would pass what its material holds, for the plan to
    /// mark them.</summary>
    public IReadOnlyList<CellIndex> TooHigh { get; init; } = [];

    /// <summary>What <see cref="Walls"/> are built with, one entry per material, in the order of the parameters.
    /// </summary>
    public IReadOnlyList<WallMaterialVolume> WallMaterials { get; init; } = [];

    /// <summary>The part of <see cref="Work"/> that prepares the automatic stockpiles forecast. It depends on the
    /// room in the stockpiles, so what was seen is compared without it (trace tools, rule 4).</summary>
    public Duration StockpilePreparation { get; init; }

    /// <summary>The part of <see cref="Work"/> in the cells where the order lies beside those of another one, which may do
    /// it first (<see cref="RoadNodeCells.IsOnlyBeside"/>), without that preparation: also left out of what is compared.
    /// </summary>
    public Duration WorkBeside { get; init; }

    public bool IsBuildable => Reason == ReasonCode.None;

    public Duration Work => new(Segments.Sum(segment => segment.Work.Milliseconds));
}

/// <summary>Whether an order can be built. It reads the ground, what stands on it and the other orders; never
/// the water of the moment (terraforming, rule 14).</summary>
public sealed class WorkOrderValidation
{
    private readonly ITerrainReader _terrain;
    private readonly IReadOnlyList<Substrate> _substrates;
    private readonly TerraformingParameters _parameters;
    private readonly IWorkOrderSites _sites;
    private readonly ISurplusForecast _forecast;
    private readonly IStoreSites? _stores;

    // Internal because the orders are read through a port that speaks of roads, which is internal. The state
    // passes its orders and its stores; a capture passes what it has published.
    internal WorkOrderValidation(
        ITerrainReader terrain,
        IReadOnlyList<Substrate> substrates,
        TerraformingParameters parameters,
        IWorkOrderSites sites,
        ISurplusForecast forecast,
        IStoreSites? stores = null)
    {
        _terrain = terrain;
        _substrates = substrates;
        _parameters = parameters;
        _sites = sites;
        _forecast = forecast;
        _stores = stores;
    }

    private const int CellSideCm = GridResolve.CellSizeMm / 10;
    private const int CmPerMetre = 100;

    // Area of a cell in cm² times the height of a unit of elevation in cm: units of measure, not balance.
    internal const int Cm3PerElevationUnit = CellSideCm * CellSideCm * CmPerMetre / Elevation.UnitsPerMetre;

    internal GridShape Shape => _terrain.Shape;

    // Shared with WallDemolition, whose orders are checked and cut like any other.
    internal ITerrainReader Terrain => _terrain;

    internal IReadOnlyList<Substrate> Substrates => _substrates;

    internal TerraformingParameters Parameters => _parameters;

    // The demolition of a wall edits the orders of the state, which no capture has: a capture does not demolish
    // walls, and its validation never asks for this.
    internal WorkOrders Orders => _sites as WorkOrders
        ?? throw new InvalidOperationException("This validation does not read the orders of the state.");

    public WorkOrderEvaluation Evaluate(
        ReadOnlySpan<TargetCell> area, ImmutableArray<WallLine> walls = default) =>
        Evaluate(area, walls, default, []);

    /// <summary>The highest base of the line of a wall once the area is done: what the height of a flat top is
    /// counted over (rule 9a). The line has to be on the map.</summary>
    public Elevation HighestBase(ReadOnlySpan<TargetCell> area, in WallLine wall)
    {
        var levelOf = WallPlan.LevelsAfter(_terrain, area);
        return new Elevation(wall.Cells.Max(cell => levelOf(cell).Units));
    }

    /// <summary>The cells of an area and of its batters, against the walls already built. The area has to be on the map.
    /// </summary>
    internal IReadOnlyList<CellIndex> CellsWithBanks(ReadOnlySpan<TargetCell> area) => TargetSurface.Of(
        _terrain, _substrates, _parameters.MaxBatterWidthM, area, new StandingWalls(_terrain.Shape, _sites.FinishedWalls()))
        .Footprint.Cells;

    /// <summary>The evaluation of the order of a road, without walls of its own.</summary>
    /// <param name="road">Its other orders, and in their node those of who shares it, do not overlap it.
    /// </param>
    internal WorkOrderEvaluation Evaluate(ReadOnlySpan<TargetCell> area, in RoadSite road) =>
        Evaluate(area, default, road, []);

    /// <summary>The evaluation of an order of a batch, with the walls the other parts plan counted as standing:
    /// they hold the ground and may not lose their support (terraforming, rule 10).</summary>
    internal WorkOrderEvaluation Evaluate(
        ReadOnlySpan<TargetCell> area, ImmutableArray<WallLine> walls, IReadOnlyList<StandingWall> ofOthers) =>
        Evaluate(area, walls, default, ofOthers);

    /// <summary>The walls an order plans, whether or not it can be built: a batch counts them before it knows
    /// which of its parts stand only thanks to another. None if the lines cannot be planned at all.</summary>
    internal StandingWall[] PlannedSectionsOf(ReadOnlySpan<TargetCell> area, ImmutableArray<WallLine> walls) =>
        (ConfirmWorkOrder.FaultOf(area, walls)?.Reason ?? WhyNotPlanned(area, walls)) == ReasonCode.None
            ? [.. Sections(WallPlan.Of(_terrain, _parameters, area, walls))]
            : [];

    private WorkOrderEvaluation Evaluate(
        ReadOnlySpan<TargetCell> area,
        ImmutableArray<WallLine> walls,
        in RoadSite road,
        IReadOnlyList<StandingWall> ofOthers)
    {
        walls = walls.IsDefault ? [] : walls;
        // The order of a road is not sent with this command, and it may move no ground.
        var fault = road.Group == default
            ? ConfirmWorkOrder.FaultOf(area, walls)
            : ConfirmWorkOrder.FaultOfDrawn(area, walls);
        var unfit = fault?.Reason ?? WhyNotPlanned(area, walls);
        if (unfit != ReasonCode.None)
        {
            return new WorkOrderEvaluation(unfit, [], [], []);
        }

        var planned = WallPlan.Of(_terrain, _parameters, area, walls);
        if (RejectionOfTooHigh(planned, area, walls) is { } tooHigh)
        {
            return tooHigh;
        }

        StandingWall[] built = [.. _sites.FinishedWalls()];
        var standing = new StandingWalls(_terrain.Shape, built.Concat(Sections(planned)).Concat(ofOthers));
        var surface = WithLines(
            TargetSurface.Of(_terrain, _substrates, _parameters.MaxBatterWidthM, area, standing), walls);

        // The walls of the order itself lose no support: it is built against them (rule 9).
        var reason = IsAnyWalled(walls, built)
            ? WorkOrderRejections.CellAlreadyWalled
            : WhyNot(surface, new StandingWalls(_terrain.Shape, built.Concat(ofOthers)), road, area);
        if (reason != ReasonCode.None)
        {
            return new WorkOrderEvaluation(reason, surface.Footprint.Cells, [], []);
        }

        var earthworks = SegmentsOf(OwnCells(surface, area, WorksBeside.SharingWorks(road)), surface.Footprint, out var preparation);
        return new WorkOrderEvaluation(
            reason,
            surface.Footprint.Cells,
            [
                .. EmptyingsOf(surface.Footprint),
                .. WallPlan.Segments(_parameters, planned),
                .. earthworks,
            ],
            planned)
        {
            StockpilePreparation = preparation,
            WallMaterials = MaterialsOf(planned),
        };
    }

    // Section by section, as the material is reserved for each (CommittedEarth.WallNeeds).
    private WallMaterialVolume[] MaterialsOf(PlannedWall[] walls) =>
    [
        .. walls.GroupBy(wall => wall.Material).OrderBy(group => group.Key).Select(group =>
        {
            var material = _parameters.WallMaterials[group.Key];
            var cubicCentimetres = group.SelectMany(wall => wall.Sections).Sum(section => WallMaterial.MaterialFor(
                material,
                WallMaterial.FaceAreaCm2(section.LengthMm, section.Crown.Units - section.Base.Units)).CubicCentimetres);
            return new WallMaterialVolume(material.ResourceId, new Volume(cubicCentimetres));
        }),
    ];

    // One per stockpile or storage the footprint treads on, before every other segment (rule 5). The ground
    // does not change in its cells; the work of carrying is not in data yet, so it takes no time.
    private IEnumerable<SegmentDefinition> EmptyingsOf(Footprint footprint) =>
        (_stores?.StoresOn(footprint.Cells) ?? []).Select(store => new SegmentDefinition(
            SegmentTask.Emptying,
            default,
            [.. store.Cells.Select(cell => new TargetCell(cell, _terrain.Surface(cell)))]));

    // The faces of rock are held up like the built walls, by whoever digs, in every check of the ground (rule 9).
    private bool LosesRockSupport(TargetSurface surface, ReadOnlySpan<TargetCell> drawn)
    {
        var levels = new Dictionary<CellIndex, int>();
        foreach (var (cell, target) in drawn)
        {
            levels[cell] = target.Units;
        }

        // A face whose rock the drawn area takes whole leaves nothing to hold up. A batter that reaches under it
        // is not that: it is what undermines it.
        bool IsLeftStanding(StandingWall face) =>
            !levels.TryGetValue(face.Cell, out var level) || level > face.Base.Units;

        var faces = RockFaces.Standing(
            _terrain, _substrates, surface.Cells.Where(cell => cell.Target != cell.Current).Select(cell => cell.Cell));

        return new StandingWalls(_terrain.Shape, faces).LosesSupport(surface.Cells, IsLeftStanding);
    }

    // Where the segments of a road meet, or two roads in their node, the batters give way to the earlier one,
    // and a level it already plans is dug or filled once. The drawn area is otherwise its own, or the road
    // would miss its grade.
    private PlannedCell[] OwnCells(TargetSurface surface, ReadOnlySpan<TargetCell> area, RoadSite road)
    {
        if (road.Group == default)
        {
            return [.. surface.Cells];
        }

        var drawn = area.ToArray().Select(cell => cell.Cell).ToHashSet();
        return
        [
            .. surface.Cells.Where(cell => drawn.Contains(cell.Cell)
                ? !_sites.IsPlannedByRoad(road, new TargetCell(cell.Cell, cell.Target))
                : !_sites.IsOfEarlierSegment(cell.Cell, road)),
        ];
    }

    internal static IEnumerable<StandingWall> Sections(IEnumerable<PlannedWall> walls) => walls.SelectMany(
        wall => wall.Sections.Select(
            section => new StandingWall(section.Cell, section.Base, section.Crown, wall.Facing)));

    private ReasonCode WhatDoesNotExist(ReadOnlySpan<TargetCell> area, ImmutableArray<WallLine> walls)
    {
        foreach (var (cell, _) in area)
        {
            if (cell.Value >= _terrain.Shape.CellCount)
            {
                return WorkOrderRejections.NotOnMap;
            }
        }

        if (WallPlan.ReachesOffTheMap(_terrain.Shape, walls))
        {
            return WorkOrderRejections.NotOnMap;
        }

        return walls.Any(wall => wall.Material >= _parameters.WallMaterials.Count)
            ? WorkOrderRejections.UnknownWallMaterial
            : ReasonCode.None;
    }

    // Asked before the walls are planned: a height no material holds is no level of the map either.
    private ReasonCode WhyNotPlanned(ReadOnlySpan<TargetCell> area, ImmutableArray<WallLine> walls)
    {
        var unfit = WhatDoesNotExist(area, walls);
        if (unfit != ReasonCode.None)
        {
            return unfit;
        }

        return WhatNoMaterialHolds(walls);
    }

    private ReasonCode WhatNoMaterialHolds(ImmutableArray<WallLine> walls) => walls.Any(
        wall => wall.HeightUnits is { } height && !Holds(wall.Material, height))
        ? WorkOrderRejections.WallTooHigh
        : ReasonCode.None;

    private bool Holds(byte material, long heightUnits) =>
        heightUnits <= WallMaterial.HeightUnits(_parameters.WallMaterials[material], int.MaxValue);

    // Only a flat crown can ask for more here: the other heights are checked or cut to the maximum. It is told
    // before the ground is worked out, for the same reason as a height no material holds.
    private WorkOrderEvaluation? RejectionOfTooHigh(
        IEnumerable<PlannedWall> planned, ReadOnlySpan<TargetCell> area, ImmutableArray<WallLine> walls)
    {
        // A level far from the ground does not fit in the difference of two elevations.
        CellIndex[] tooHigh =
        [
            .. planned.SelectMany(wall => wall.Sections
                    .Where(section => !Holds(wall.Material, (long)section.Crown.Units - section.Base.Units))
                    .Select(section => section.Cell))
                .OrderBy(cell => cell.Value),
        ];
        if (tooHigh.Length == 0)
        {
            return null;
        }

        CellIndex[] drawn =
        [
            .. area.ToArray().Select(cell => cell.Cell)
                .Concat(walls.SelectMany(wall => wall.Cells))
                .Distinct()
                .OrderBy(cell => cell.Value),
        ];

        return new WorkOrderEvaluation(WorkOrderRejections.WallTooHigh, drawn, [], []) { TooHigh = tooHigh };
    }

    // One wall only in a cell (rule 9b); the unfinished ones are told by the overlap of their orders.
    private static bool IsAnyWalled(ImmutableArray<WallLine> walls, StandingWall[] built)
    {
        var walled = built.Select(wall => wall.Cell).ToHashSet();
        return walls.Any(wall => wall.Cells.Any(walled.Contains));
    }

    // The cells of a wall are part of the footprint, whether or not the ground changes in them (rule 9).
    private static TargetSurface WithLines(TargetSurface surface, ImmutableArray<WallLine> walls)
    {
        CellIndex[] cells =
        [
            .. surface.Footprint.Cells.Concat(walls.SelectMany(wall => wall.Cells))
                .Distinct()
                .OrderBy(cell => cell.Value),
        ];

        return surface with { Footprint = surface.Footprint with { Cells = cells } };
    }

    // What is in the way comes before what the shape of the order lacks. Stockpiles are not in the way: the work
    // empties them (rule 5).
    /// <param name="drawn">The area of the order; none where the whole surface is batters.</param>
    internal ReasonCode WhyNot(
        TargetSurface surface, StandingWalls built, RoadSite road, ReadOnlySpan<TargetCell> drawn = default)
    {
        var footprint = surface.Footprint;
        if (footprint.Cells.Any(cell => _sites.IsOverlapped(cell, road)))
        {
            return WorkOrderRejections.OverlapsWorkOrder;
        }

        if (footprint.Cells.Any(cell => _terrain.Occupancy(cell).HasFlag(CellOccupancy.NoBuilding)))
        {
            return WorkOrderRejections.BuildingInFootprint;
        }

        if (surface.Cells.Any(cell => cell.Target != cell.Current && _terrain.IsColumnLocked(cell.Cell)))
        {
            return WorkOrderRejections.HydraulicWork;
        }

        if (built.LosesSupport(surface.Cells, wall => !_sites.GoesWith(wall.Order, wall.Cell, road))
            || LosesRockSupport(surface, drawn))
        {
            return WorkOrderRejections.WallWithoutSupport;
        }

        if (footprint.Unlanded.Count > 0)
        {
            return WorkOrderRejections.BatterDoesNotLand;
        }

        return footprint.TooSteep.Count > 0 ? WorkOrderRejections.SlopeTooSteep : ReasonCode.None;
    }

    // Each cut also carries the preparation of the automatic stockpiles it is _forecast to make (CA-69a).
    internal SegmentDefinition[] SegmentsOf(PlannedCell[] changed, Footprint footprint) =>
        SegmentsOf(changed, footprint, out _);

    private SegmentDefinition[] SegmentsOf(PlannedCell[] changed, Footprint footprint, out Duration preparation)
    {
        var segments = SegmentPlan.Of(_terrain.Shape, _parameters, changed).Segments;
        long[] cuts =
        [
            .. segments.Where(segment => segment.Kind == SegmentKind.Cut)
                .Select(segment => VolumeOf(segment).CubicCentimetres),
        ];
        var forecast = _forecast.AutomaticsFor(cuts, footprint.Cells);
        preparation = new Duration(forecast.Sum(made => made * _parameters.StockpilePreparation.Milliseconds));
        var automatics = new Queue<int>(forecast);

        return
        [
            .. segments.Select(segment =>
                Definition(segment, segment.Kind == SegmentKind.Cut ? automatics.Dequeue() : 0)),
        ];
    }

    private static Volume VolumeOf(PlannedSegment segment) =>
        new(segment.Cells.Sum(cell => Math.Abs((long)cell.Target.Units - cell.Current.Units)) * Cm3PerElevationUnit);

    // Every cut counts as earth: the rock under it needs the depth references of the generation (story 013).
    internal SegmentDefinition Definition(PlannedSegment segment, int stockpilesToPrepare)
    {
        var volume = VolumeOf(segment);
        var (task, quantities) = segment.Kind == SegmentKind.Cut
            ? (SegmentTask.Cut, new SegmentQuantities { SoilCut = volume })
            : (SegmentTask.Fill, new SegmentQuantities { Fill = volume });

        // No plants: there is no vegetation to remove yet (story 024).
        var work = SegmentWork.Of(_parameters, quantities, plantRemovalWork: default).Milliseconds
            + (stockpilesToPrepare * _parameters.StockpilePreparation.Milliseconds);

        return new SegmentDefinition(
            task,
            new Duration(work),
            [.. segment.Cells.Select(cell => new TargetCell(cell.Cell, cell.Target))]);
    }
}
