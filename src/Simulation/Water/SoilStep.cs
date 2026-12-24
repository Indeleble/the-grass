using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>Water that left the sheet and the soil, in units f.</summary>
/// <param name="Evaporated">From the sheet and from the soil.</param>
/// <param name="Percolated">Towards the aquifer.</param>
internal readonly record struct SoilLosses(long Evaporated, long Percolated);

/// <summary>
/// The soil water of the twin (ADR-0013 D1, D2): the additions of a step, its storm and its moisture substep, in
/// that order and in the one of hydrology F0, over every cell of the map, whatever chunks the surface computes.
/// </summary>
internal sealed class SoilStep(GridShape shape, IPartitionRunner partitions)
{
    private const int Q16 = 16;
    private const int Whole = 1 << Q16;

    // The percolation moves in sixteenths of 0.1 L, so that the sum of a chunk fits in 32 bits (ADR-0013 D3).
    private const int PercolationGrainBits = 12;

    // No vegetation nor roads reach the solver yet: a cover and a demand of 0 make every fraction of theirs moot.
    private const int NoPlants = 0;

    // Immutable, and the same in every game.
    private static readonly BucketTables Tables = new();

    // One entry per chunk, the partition of the bucket. Scratch of one substep, not state.
    private readonly SoilLosses[] _lossesOfChunk = new SoilLosses[shape.ChunkCount];

    // What each chunk has percolated since the sums were taken, in units of 4,096 f. State (ADR-0013 D10).
    private readonly uint[] _percolation = new uint[shape.ChunkCount];

    private SoilWater? _water;
    private Calculations? _calculations;

    /// <summary>What the substeps have taken off the map since the last load.</summary>
    public SoilLosses Losses { get; private set; }

    /// <summary>
    /// What reaches the cells in a step, for the checks and the activation of the surface: an addition to the soil
    /// counts as a deposit, since its whole amount may end in the sheet, and each step of a storm as the rain of the
    /// whole of it.
    /// </summary>
    /// <exception cref="ArgumentException">Water that does not fit in a cell on its own.</exception>
    public static WaterStepInput Reaching(WaterStepInput input) => input.SoilAdditions.Count == 0 && input.Storm is null
        ? input
        : input with
        {
            Rain = input.Storm is { } storm
                ? [new RegionalRain(StormRain.ValleyRegion, Fitting(storm.TotalDepth, "The storm"))]
                : input.Rain,
            Deposits = input.Deposits.Concat(input.SoilAdditions)
                .GroupBy(entry => entry.Cell.Value, entry => (long)entry.Units)
                .OrderBy(ofCell => ofCell.Key)
                .Select(ofCell => new WaterDeposit(new CellIndex(ofCell.Key), Fitting(ofCell.Sum(), $"What reaches cell {ofCell.Key}")))
                .ToArray(),
        };

    /// <summary>Replaces the soil water; the whole ground comes again with the next soil work.</summary>
    /// <exception cref="ArgumentException">Soil water or percolation sums of another grid.</exception>
    public void Load(WaterState state)
    {
        var sums = state.PercolationByChunk;
        if ((state.Soil is { } soil && soil.Water.Length != shape.CellCount)
            || (sums.Length != 0 && sums.Length != shape.ChunkCount))
        {
            throw new ArgumentException("The soil water is of another grid.", nameof(state));
        }

        _water = Copy(state.Soil);
        Array.Clear(_percolation);
        sums.CopyTo(_percolation, 0);
        _calculations = null;
        Losses = default;
    }

    /// <summary>A state with the soil water and its sums, and a dry sheet.</summary>
    public WaterState Export() => new(shape)
    {
        Soil = Copy(_water),
        PercolationByChunk = _water is null ? [] : [.. _percolation],
    };

    /// <summary>The percolation sums, which start again.</summary>
    public uint[] TakePercolation()
    {
        uint[] taken = [.. _percolation];
        Array.Clear(_percolation);

        return taken;
    }

    /// <exception cref="ArgumentException">
    /// Soil work before any ground, whose water would be lost; a ground of another grid or whose dry moisture is not
    /// a fraction; a storm that would also rain on its own; or percolation factors that are not one per reach of the
    /// ground.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">A dirty chunk beyond the map.</exception>
    public void ThrowIfNotFitting(WaterStepInput input)
    {
        if (HasWork(input) && _calculations is null && input.SoilGround is null)
        {
            throw new ArgumentException("The step has soil work and no ground has been given.", nameof(input));
        }

        if (input.Storm is not null && input.Rain.Count > 0)
        {
            throw new ArgumentException("The rain of a step comes from its storm or from its regions.", nameof(input));
        }

        if (input.SoilGround is { } ground)
        {
            ThrowIfNotOfThisMap(ground);
        }

        ThrowIfFactorsNotOnePerReach(input);
    }

    /// <summary>The ground, the additions and the storm of a step, before its first water substep.</summary>
    public void Begin(WaterStepInput input, WaterState sheet)
    {
        if (input.SoilGround is { } ground)
        {
            _water ??= new SoilWater(shape);
            _calculations ??= new Calculations(ground, _water);
            _calculations.Take(ground);
        }

        foreach (var addition in input.SoilAdditions)
        {
            Add(addition, sheet);
        }

        // The rain of the storm goes in with the sources of the step, not after its water (ADR-0013 D4).
        if (input.Storm is { } storm)
        {
            _calculations!.Infiltration.RunStorm(storm, sheet, new InfiltrationConditions(NoPlants));
        }
    }

    /// <summary>One moisture substep on the sheet the water of the step has left.</summary>
    /// <param name="substep">Its time and its demand.</param>
    /// <param name="factorsQ16">How much of the percolation of each reach goes through; empty is all of it.</param>
    /// <param name="sheet">The water of the surface.</param>
    public void Run(SoilSubstepInput substep, IReadOnlyList<int> factorsQ16, WaterState sheet)
    {
        var calculations = _calculations!;
        var days = substep.NaturalDaysQ16;
        calculations.Infiltration.RunSheet(days, sheet, new InfiltrationConditions(NoPlants), partitions);

        // Before the free evaporation, which may dry a cell: the two of them have to see the same sheet, so that no
        // cell evaporates twice in a substep (CA-45). They take from different stores, so the order changes no more.
        partitions.Run(shape.ChunkCount, chunk => _lossesOfChunk[chunk] = RunBucket(chunk, substep, factorsQ16, sheet));
        var evaporated = calculations.OpenWater.Run(
            days, sheet, new EvaporationConditions(substep.Et0PerDay, NoPlants), partitions);
        calculations.Lateral.Run(days, sheet, calculations.Closed, partitions);

        Losses = new SoilLosses(
            Losses.Evaporated + evaporated + _lossesOfChunk.Sum(chunk => chunk.Evaporated),
            Losses.Percolated + _lossesOfChunk.Sum(chunk => chunk.Percolated));
        for (var chunk = 0; chunk < _percolation.Length; chunk++)
        {
            _percolation[chunk] = checked(
                _percolation[chunk] + (uint)(_lossesOfChunk[chunk].Percolated >> PercolationGrainBits));
        }
    }

    private static bool HasWork(WaterStepInput input) =>
        input.SoilSubstep is not null || input.SoilAdditions.Count > 0 || input.Storm is not null;

    private void ThrowIfNotOfThisMap(SoilGround ground)
    {
        // The reaches only know their cells: those of the whole map.
        var isOfAnotherGrid = ground.Layers.Shape != shape || ground.Closed.Shape != shape
            || (ground.Reaches is { } reaches
                && Enumerable.Range(0, reaches.Count).Sum(reaches.CellCountOf) != shape.CellCount);
        if (isOfAnotherGrid)
        {
            throw new ArgumentException("The ground of the soil is of another grid.", nameof(ground));
        }

        // Under none, a cell would give its neighbours more than it holds.
        if (ground.DryMoistureQ16 is < 0 or > Whole)
        {
            throw new ArgumentException("The dry moisture of the ground is not a fraction.", nameof(ground));
        }

        foreach (var chunk in ground.DirtyChunks)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(chunk.Value, shape.ChunkCount, nameof(ground));
        }
    }

    private void ThrowIfFactorsNotOnePerReach(WaterStepInput input)
    {
        var reaches = input.SoilGround is { } ground ? ground.Reaches : _calculations?.Reaches;
        if (input.PercolationFactorsQ16.Count > 0 && input.PercolationFactorsQ16.Count != reaches?.Count)
        {
            throw new ArgumentException("The percolation factors are not one per reach.", nameof(input));
        }
    }

    private static int Fitting(long units, string what) => units <= int.MaxValue
        ? (int)units
        : throw new ArgumentException($"{what} would overflow the water of a cell.");

    private void Add(WaterDeposit addition, WaterState sheet)
    {
        var cell = addition.Cell;

        // Whole units only: the fraction of the gap under one of them stays open.
        var gapUnits = ((long)_calculations!.Layers.At(cell).MaxWater - _water!.Water[cell.Value]) >> Q16;
        var split = WaterLedger.SplitSoilReturn(0, gapUnits, addition.Units);
        _water.Water[cell.Value] += (uint)(split.ToSoilUnits << Q16);
        sheet.SetWater(cell, checked(sheet.WaterAt(cell) + (int)split.ToSheetUnits));
    }

    private SoilLosses RunBucket(
        int chunk, SoilSubstepInput substep, IReadOnlyList<int> factorsQ16, WaterState sheet)
    {
        long evaporated = 0, percolated = 0;
        var first = shape.FirstCellOf(chunk);
        for (var row = 0; row < shape.ChunkSideCells; row++)
        {
            var start = first + (row * shape.WidthCells);
            for (var index = start; index < start + shape.ChunkSideCells; index++)
            {
                // No room of the aquifer: a cell cannot know what the others of its reach percolate. The factor of
                // the reach limits it, and the close of the day discharges what still does not fit (ADR-0013 D6).
                var cell = new CellIndex(index);
                var input = new BucketCell(substep.Et0PerDay, NoPlants) { HasSheet = sheet.WaterAt(cell) > 0 };
                var flows = _calculations!.Bucket.Step(cell, substep.NaturalDaysQ16, input);
                var through = Through(cell, flows.Percolation, factorsQ16);
                _water!.Water[index] += (uint)(flows.Percolation - through);
                evaporated += flows.Evaporation;
                percolated += through;
            }
        }

        return new SoilLosses(evaporated, percolated);
    }

    // What the reach lets through, in whole grains; the rest stays in the soil.
    private long Through(CellIndex cell, long percolation, IReadOnlyList<int> factorsQ16)
    {
        var factor = factorsQ16.Count == 0 ? Whole : factorsQ16[_calculations!.Reaches!.ReachOf(cell)];

        return ((percolation * factor) >> (Q16 + PercolationGrainBits)) << PercolationGrainBits;
    }

    private SoilWater? Copy(SoilWater? source)
    {
        if (source is null)
        {
            return null;
        }

        var copy = new SoilWater(shape);
        source.Water.CopyTo(copy.Water, 0);
        source.Remainders.CopyTo(copy.Remainders, 0);
        source.StormExcess.CopyTo(copy.StormExcess, 0);
        source.PendingRain.CopyTo(copy.PendingRain, 0);

        return copy;
    }

    // The calculations of hidrología 018, 020 and 021 on one soil water and the layers received so far. They keep
    // buffers of the size of the map, so an edit changes them in place.
    private sealed class Calculations
    {
        public Calculations(SoilGround ground, SoilWater water)
        {
            Layers = ground.Layers.Copy();
            Closed = ground.Closed;
            Infiltration = new Infiltration(Layers, water);
            Bucket = new SoilBucket(Layers, water, Tables, NoPlants);
            OpenWater = new OpenWaterEvaporation(water);
            Lateral = new LateralMoisture(Layers, water, ground.DryMoistureQ16);
        }

        public SoilLayers Layers { get; }

        public ClosedFaces Closed { get; private set; }

        public AquiferReaches? Reaches { get; private set; }

        public Infiltration Infiltration { get; }

        public SoilBucket Bucket { get; }

        public OpenWaterEvaporation OpenWater { get; }

        public LateralMoisture Lateral { get; }

        public void Take(SoilGround ground)
        {
            Closed = ground.Closed;
            Reaches = ground.Reaches;
            foreach (var chunk in ground.DirtyChunks)
            {
                Layers.Take(chunk, ground.Layers);
            }
        }
    }
}
