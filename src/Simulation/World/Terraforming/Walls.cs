using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>A retaining wall as an order asks for it.</summary>
/// <param name="Facing">The way the face of each cell of the line looks, in either sense.</param>
/// <param name="Material">The position of the material in the wall materials of the parameters.</param>
/// <param name="HeightUnits">The height asked for, over the base of each cell: a free wall (rule 9a). Without it
/// the wall reaches the higher of its sides.</param>
/// <param name="FlatCrown">The level a free wall with a flat top is crowned at, instead of a height; a cell whose
/// base reaches it has no section (rule 9a).</param>
public readonly record struct WallLine(
    ImmutableArray<CellIndex> Cells,
    StepDirection Facing,
    byte Material,
    int? HeightUnits = null,
    Elevation? FlatCrown = null);

public readonly record struct WallId(long Value) : IEntityId<WallId>
{
    public static WallId FromValue(long value) => new(EntityIdValue.Checked(value));

    public int CompareTo(WallId other) => Value.CompareTo(other.Value);

    public static bool operator <(WallId left, WallId right) => left.CompareTo(right) < 0;

    public static bool operator >(WallId left, WallId right) => left.CompareTo(right) > 0;

    public static bool operator <=(WallId left, WallId right) => left.CompareTo(right) <= 0;

    public static bool operator >=(WallId left, WallId right) => left.CompareTo(right) >= 0;
}

/// <summary>The part of a wall in one cell, with the levels it goes from and to.</summary>
public readonly record struct PlannedSection(CellIndex Cell, Elevation Base, Elevation Crown);

/// <summary>A wall as it would be built.</summary>
/// <param name="Cells">The cells of its line.</param>
/// <param name="Sections">In the order of the line: in every cell of a free wall that follows the ground, else
/// only where there is a drop to hold or the base is under the flat crown.</param>
public sealed record PlannedWall(
    StepDirection Facing,
    byte Material,
    ImmutableArray<CellIndex> Cells,
    ImmutableArray<PlannedSection> Sections)
{
    /// <summary>The level of its flat top; none if it does not have one.</summary>
    public Elevation? FlatCrown { get; init; }
}

public readonly record struct WallSection(CellIndex Cell, Elevation Base, Elevation Crown, SegmentId Segment);

public readonly record struct Wall(
    WallId Id,
    WorkOrderId Order,
    StepDirection Facing,
    byte Material,
    ImmutableArray<CellIndex> Cells,
    ImmutableArray<WallSection> Sections,
    Elevation? FlatCrown);

/// <summary>The walls of every work order; only <see cref="WorkOrders"/> writes them.</summary>
public sealed class Walls
{
    // A column does not take a nullable type.
    private readonly record struct Top(Elevation? FlatCrown);

    private readonly EntityTable<WallId> _table = new();
    private readonly OwnerIndex<WallId, WorkOrderId> _orders;
    private readonly Column<StepDirection> _facings;
    private readonly Column<byte> _materials;
    private readonly Column<ImmutableArray<CellIndex>> _cells;
    private readonly Column<ImmutableArray<WallSection>> _sections;
    private readonly Column<Top> _tops;

    internal Walls(string ownerSystemId)
    {
        _orders = _table.AddOwnerIndex<WorkOrderId>(ownerSystemId);
        _facings = _table.AddColumn<StepDirection>(ownerSystemId);
        _materials = _table.AddColumn<byte>(ownerSystemId);
        _cells = _table.AddColumn<ImmutableArray<CellIndex>>(ownerSystemId);
        _sections = _table.AddColumn<ImmutableArray<WallSection>>(ownerSystemId);
        _tops = _table.AddColumn<Top>(ownerSystemId);
    }

    /// <summary>The walls of an order by ascending id; only valid until a wall is added.</summary>
    public ReadOnlySpan<WallId> Of(WorkOrderId order) => _orders.OwnedBy(order);

    public bool TryGet(WallId id, out Wall wall)
    {
        var found = _table.TryGetRow(id, out var row);
        wall = found
            ? new Wall(
                id,
                _orders.Owners[row],
                _facings[row],
                _materials[row],
                _cells[row],
                _sections[row],
                _tops[row].FlatCrown)
            : default;
        return found;
    }

    internal void Add(WorkOrderId order, PlannedWall planned, ImmutableArray<WallSection> sections)
    {
        _table.Add();
        var row = _table.Count - 1;
        _orders.SetOwner(row, order);
        _facings[row] = planned.Facing;
        _materials[row] = planned.Material;
        _cells[row] = planned.Cells;
        _sections[row] = sections;
        _tops[row] = new Top(planned.FlatCrown);
    }

    /// <summary>The sections, of any wall, in a cell with a crown.</summary>
    internal List<(WallId Wall, WallSection Section)> SectionsAt(CellIndex cell, Elevation crown)
    {
        var found = new List<(WallId, WallSection)>();
        foreach (var row in _table.LiveRows)
        {
            foreach (var section in _sections[row])
            {
                if (section.Cell == cell && section.Crown == crown)
                {
                    found.Add((_table.IdAt(row), section));
                }
            }
        }

        return found;
    }

    /// <summary>Takes a section out of its wall, and the wall away with its last one.</summary>
    internal void Remove(WallId id, SegmentId section)
    {
        if (!_table.TryGetRow(id, out var row))
        {
            return;
        }

        _sections[row] = _sections[row].RemoveAll(one => one.Segment == section);
        if (_sections[row].IsEmpty)
        {
            _table.MarkRemoved(row);
            _table.Compact();
        }
    }

    internal void WriteState(ICanonicalWriter writer)
    {
        TableExport.WriteOwnedRows(writer, _table);
        foreach (var order in _orders.Owners.Rows)
        {
            writer.Write(order.Value);
        }

        writer.WriteBlock<StepDirection>(_facings.Rows);
        writer.WriteBlock<byte>(_materials.Rows);
        foreach (var cells in _cells.Rows)
        {
            writer.WriteCount(cells.Length);
            writer.WriteBlock<CellIndex>(cells.AsSpan());
        }

        foreach (var sections in _sections.Rows)
        {
            writer.WriteCount(sections.Length);
            foreach (var (cell, bottom, crown, segment) in sections)
            {
                writer.Write(cell.Value);
                writer.Write(bottom.Units);
                writer.Write(crown.Units);
                writer.Write(segment.Value);
            }
        }

        foreach (var top in _tops.Rows)
        {
            writer.Write((byte)(top.FlatCrown is null ? 0 : 1));
            writer.Write(top.FlatCrown?.Units ?? 0);
        }
    }
}

/// <summary>Works out the walls of an order before it exists (terraforming, rule 9 and F5).</summary>
/// <remarks>A wall stands on the level the order leaves in its cell and reaches the higher of its two sides;
/// the batters are not looked at.</remarks>
internal static class WallPlan
{
    public static bool ReachesOffTheMap(GridShape shape, ImmutableArray<WallLine> walls) => walls.Any(
        wall => wall.Cells.Any(cell => cell.Value >= shape.CellCount || !HasBothSides(shape, cell, wall.Facing)));

    public static PlannedWall[] Of(
        ITerrainReader terrain,
        TerraformingParameters parameters,
        ReadOnlySpan<TargetCell> area,
        ImmutableArray<WallLine> walls)
    {
        var levelOf = LevelsAfter(terrain, area);
        var planned = new PlannedWall[walls.Length];
        for (var at = 0; at < planned.Length; at++)
        {
            var (cells, sent, material, asked, flatCrown) = walls[at];
            var facing = WithoutSense(sent);
            var (dx, dz) = StepGeometry.Offset(facing);
            var sections = ImmutableArray.CreateBuilder<PlannedSection>();
            foreach (var cell in cells)
            {
                TryStep(terrain.Shape, cell, (dx, dz), out var one);
                TryStep(terrain.Shape, cell, (-dx, -dz), out var other);
                var bottom = levelOf(cell);
                var drop = Math.Max(levelOf(one).Units, levelOf(other).Units) - bottom.Units;
                var height = asked ?? WallMaterial.HeightUnits(parameters.WallMaterials[material], drop);
                var crown = flatCrown ?? new Elevation(bottom.Units + height);
                if (crown.Units > bottom.Units)
                {
                    sections.Add(new PlannedSection(cell, bottom, crown));
                }
            }

            planned[at] = new PlannedWall(facing, material, cells, sections.ToImmutable()) { FlatCrown = flatCrown };
        }

        return planned;
    }

    /// <summary>The level of each cell once the area of the order is done.</summary>
    public static Func<CellIndex, Elevation> LevelsAfter(ITerrainReader terrain, ReadOnlySpan<TargetCell> area)
    {
        var targets = new Dictionary<CellIndex, Elevation>(area.Length);
        foreach (var (cell, target) in area)
        {
            targets.Add(cell, target);
        }

        return cell => targets.TryGetValue(cell, out var target) ? target : terrain.Surface(cell);
    }

    // Both senses of a face are the same wall, and have to weigh the same in the state. Opposite directions
    // mirror each other in the order of the enum, so the first of the two stands for both.
    private static StepDirection WithoutSense(StepDirection facing) =>
        (StepDirection)Math.Min((int)facing, (int)StepDirection.SouthEast - (int)facing);

    private static bool HasBothSides(GridShape shape, CellIndex cell, StepDirection facing)
    {
        var (dx, dz) = StepGeometry.Offset(facing);
        return TryStep(shape, cell, (dx, dz), out _) && TryStep(shape, cell, (-dx, -dz), out _);
    }

    /// <summary>One wall segment for each section, wall by wall.</summary>
    public static IEnumerable<SegmentDefinition> Segments(
        TerraformingParameters parameters, IReadOnlyList<PlannedWall> walls) => walls.SelectMany(
            wall => wall.Sections.Select(section => Segment(parameters, wall, section)));

    private static SegmentDefinition Segment(
        TerraformingParameters parameters, PlannedWall wall, PlannedSection section)
    {
        // A line that holds ground on a diagonal runs along the other diagonal of its cells.
        var area = WallMaterial.FaceAreaCm2(
            StepGeometry.LengthMm(wall.Facing), section.Crown.Units - section.Base.Units);
        var face = new WallFace(parameters.WallMaterials[wall.Material].ResourceId, area);
        var work = SegmentWork.Of(parameters, new SegmentQuantities { WallsBuilt = [face] }, plantRemovalWork: default);

        return new SegmentDefinition(SegmentTask.Wall, work, [new TargetCell(section.Cell, section.Crown)]);
    }

    internal static bool TryStep(GridShape shape, CellIndex from, (int Dx, int Dz) offset, out CellIndex to)
    {
        var position = shape.CellAt(from);
        var (x, z) = (position.X + offset.Dx, position.Z + offset.Dz);
        var isOnTheMap = x >= 0 && x < shape.WidthCells && z >= 0 && z < shape.HeightCells;
        to = isOnTheMap ? shape.IndexOf(new GridCell(x, z)) : default;
        return isOnTheMap;
    }
}
