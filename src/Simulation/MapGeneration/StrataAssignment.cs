using System;
using System.Linq;
using System.Threading;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// Lays the column of strata of every cell by its form of the valley (rule 6). The table of the rule is part of
/// the behaviour: the substrates it names are looked up once, when this is made, and never in the loop.
/// </summary>
internal sealed class StrataAssignment
{
    private const double CellM = GridResolve.CellSizeMm / 1000.0;
    private const double ChunkM = ChunkRelief.ChunkSideCells * CellM;

    // One unit of height is 0.1 mm (ADR-0008 D2).
    private const double UnitsPerMetre = 10_000;

    private readonly StrataParameters _parameters;
    private readonly Pair _bed;
    private readonly Pair _sandStrip;
    private readonly Pair _flat;
    private readonly Pair _oldRiver;
    private readonly Pair _hillside;
    private readonly Pair _rock;

    public StrataAssignment(StrataParameters parameters)
    {
        _parameters = parameters;
        var (rock, gravel) = (Of("rock"), Of("gravel"));
        var (sand, silt, clay) = (Of("sand"), Of("silt"), Of("clay"));
        _bed = new Pair(gravel, gravel);
        _sandStrip = new Pair(sand, gravel);
        _flat = new Pair(silt, gravel);
        _oldRiver = new Pair(clay, silt);
        _hillside = new Pair(gravel, rock);
        _rock = new Pair(rock, rock);
    }

    public ColumnBase Assign(
        MapGenerationData data, MapSkeleton skeleton, MapRelief relief, CancellationToken cancellation)
    {
        var count = relief.Heights.Length;
        var column = new ColumnBase(
            _parameters.SubstrateIds, new byte[count], new byte[count], new int[count], (int[])relief.Heights.Clone());

        // The rock of an outcrop stands on the surface of reference; it is not part of the base.
        foreach (var (cell, baseHeight) in skeleton.Outcrops.SelectMany(outcrop => outcrop.Cells))
        {
            column.Reference[cell] = baseHeight;
        }

        var marked = new bool[count];
        foreach (var row in relief.Corrections.Where(row => row.Kind == CorrectionKind.RockMark))
        {
            marked[row.Cell] = true;
        }

        Lay(data, skeleton, relief, marked, column, cancellation);
        return column;
    }

    private void Lay(
        MapGenerationData data,
        MapSkeleton skeleton,
        MapRelief relief,
        bool[] marked,
        ColumnBase column,
        CancellationToken cancellation)
    {
        var side = relief.SideCells;
        var chunksPerSide = side / ChunkRelief.ChunkSideCells;
        var halfDiagonal = DetMath.Sqrt(2) * ChunkM / 2;
        var axis = new ValleyProjection(skeleton.Axis.Line);
        var strip = (data.Valley.DryBedWidthM / 2) + data.Valley.SandStripWidthM;
        var layer = (int)DetMath.ToInt64Checked(Math.Floor((_parameters.TopLayerThicknessM * UnitsPerMetre) + 0.5));

        for (var chunk = 0; chunk < chunksPerSide * chunksPerSide; chunk++)
        {
            cancellation.ThrowIfCancellationRequested();
            var centre = new MapPoint(
                ((chunk % chunksPerSide) + 0.5) * ChunkM, ((chunk / chunksPerSide) + 0.5) * ChunkM);
            var onAxis = axis.Over(centre, halfDiagonal);
            for (var i = 0; i < ChunkRelief.ChunkSideCells * ChunkRelief.ChunkSideCells; i++)
            {
                var cell = ChunkRelief.CellOf(chunk, i, side);
                var pair = marked[cell] ? _rock : relief.Forms[cell] switch
                {
                    ValleyForm.Floodplain => onAxis.Of(CentreOf(cell, side)).Distance <= strip ? _sandStrip : _flat,
                    var form => Of(form),
                };

                column.TopLayer[cell] = pair.Top;
                column.Bottom[cell] = pair.Bottom;
                column.BottomTop[cell] = column.Reference[cell] - (pair == _rock ? 0 : layer);
            }
        }
    }

    // Every form but the floodplain, whose layer depends on how far the dry bed is.
    private Pair Of(ValleyForm form) => form switch
    {
        ValleyForm.Channel or ValleyForm.PondConnection or ValleyForm.DryBed or ValleyForm.Wadi => _bed,
        ValleyForm.Terrace or ValleyForm.Scarp => _flat,
        ValleyForm.AbandonedMeander or ValleyForm.Pond => _oldRiver,
        ValleyForm.Hillside => _hillside,
        _ => _rock,
    };

    private byte Of(string substrateId)
    {
        var index = _parameters.SubstrateIds.TakeWhile(id => !string.Equals(id, substrateId, StringComparison.Ordinal))
            .Count();
        return index < _parameters.SubstrateIds.Count && index <= byte.MaxValue
            ? (byte)index
            : throw new ArgumentException(
                $"The catalogue has no substrate '{substrateId}' that fits a byte.", nameof(substrateId));
    }

    private static MapPoint CentreOf(int cell, int side) =>
        new(((cell % side) + 0.5) * CellM, ((cell / side) + 0.5) * CellM);

    private readonly record struct Pair(byte Top, byte Bottom);
}

internal sealed class StrataStep(StrataParameters parameters) : IMapGenerationStep
{
    public MapGenerationPhase Phase => MapGenerationPhase.StrataAndVegetation;

    public void Run(MapDraft draft, CancellationToken cancellation) =>
        draft.Column = new StrataAssignment(parameters)
            .Assign(draft.Request.Data, draft.Skeleton!, draft.Relief!, cancellation);
}
