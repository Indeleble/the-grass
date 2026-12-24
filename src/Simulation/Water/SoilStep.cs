using System;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>Water that left the sheet and the soil, in units f.</summary>
/// <param name="Evaporated">From the sheet and from the soil.</param>
/// <param name="Percolated">Towards the aquifer.</param>
internal readonly record struct SoilLosses(long Evaporated, long Percolated);

/// <summary>
/// The soil water of the twin (ADR-0013 D1, D2): the additions of a step and its moisture substep, in the order of
/// hydrology F0, over every cell of the map, whatever chunks the surface computes.
/// </summary>
internal sealed class SoilStep(GridShape shape, IPartitionRunner partitions)
{
    private const int Q16 = 16;

    // No vegetation nor roads reach the solver yet: a cover and a demand of 0 make every fraction of theirs moot.
    private const int NoPlants = 0;

    // Immutable, and the same in every game.
    private static readonly BucketTables Tables = new();

    // One entry per row, the partition of the bucket. Scratch of one substep, not state.
    private readonly SoilLosses[] _lossesOfRow = new SoilLosses[shape.HeightCells];

    private SoilWater? _water;
    private Calculations? _calculations;

    /// <summary>What the substeps have taken off the map since the last load.</summary>
    public SoilLosses Losses { get; private set; }

    /// <summary>
    /// What reaches the cells in a step, for the checks and the activation of the surface: an addition to the soil
    /// counts as a deposit, since its whole amount may end in the sheet.
    /// </summary>
    /// <exception cref="ArgumentException">A cell whose deposit and addition do not fit together.</exception>
    public static WaterStepInput Reaching(WaterStepInput input) => input.SoilAdditions.Count == 0
        ? input
        : input with
        {
            Deposits = input.Deposits.Concat(input.SoilAdditions)
                .GroupBy(entry => entry.Cell.Value, entry => (long)entry.Units)
                .OrderBy(ofCell => ofCell.Key)
                .Select(ofCell => new WaterDeposit(new CellIndex(ofCell.Key), Fitting(ofCell.Sum(), ofCell.Key)))
                .ToArray(),
        };

    /// <summary>Replaces the soil water; the ground comes again with the next soil work.</summary>
    /// <exception cref="ArgumentException">Soil water of another grid.</exception>
    public void Load(SoilWater? water)
    {
        if (water is not null && water.Water.Length != shape.CellCount)
        {
            throw new ArgumentException("The soil water is of another grid.", nameof(water));
        }

        _water = Copy(water);
        _calculations = null;
        Losses = default;
    }

    public SoilWater? Export() => Copy(_water);

    /// <exception cref="ArgumentException">Soil work before any ground: dropping it would lose its water.</exception>
    public void ThrowIfWithoutGround(WaterStepInput input)
    {
        if (_calculations is null && input.SoilGround is null
            && (input.SoilSubstep is not null || input.SoilAdditions.Count > 0))
        {
            throw new ArgumentException("The step has soil work and no ground has been given.", nameof(input));
        }
    }

    /// <summary>The ground and the additions of a step, before its first water substep.</summary>
    public void Begin(WaterStepInput input, WaterState sheet)
    {
        if (input.SoilGround is { } ground)
        {
            _water ??= new SoilWater(shape);
            _calculations = new Calculations(ground, _water);
        }

        foreach (var addition in input.SoilAdditions)
        {
            Add(addition, sheet);
        }
    }

    /// <summary>One moisture substep on the sheet the water of the step has left.</summary>
    public void Run(SoilSubstepInput substep, WaterState sheet)
    {
        var calculations = _calculations!;
        var days = substep.NaturalDaysQ16;
        calculations.Infiltration.RunSheet(days, sheet, new InfiltrationConditions(NoPlants));

        // Before the free evaporation, which may dry a cell: the two of them have to see the same sheet, so that no
        // cell evaporates twice in a substep (CA-45). They take from different stores, so the order changes no more.
        partitions.Run(shape.HeightCells, row => _lossesOfRow[row] = RunBucket(row, substep, sheet));
        var evaporated = calculations.OpenWater.Run(
            days, sheet, new EvaporationConditions(substep.Et0PerDay, NoPlants));
        calculations.Lateral.Run(days, sheet, calculations.Closed, partitions);

        Losses = new SoilLosses(
            Losses.Evaporated + evaporated + _lossesOfRow.Sum(row => row.Evaporated),
            Losses.Percolated + _lossesOfRow.Sum(row => row.Percolated));
    }

    private static int Fitting(long units, int cell) => units <= int.MaxValue
        ? (int)units
        : throw new ArgumentException($"What reaches cell {cell} would overflow its water.");

    private void Add(WaterDeposit addition, WaterState sheet)
    {
        var cell = addition.Cell;

        // Whole units only: the fraction of the gap under one of them stays open.
        var gapUnits = ((long)_calculations!.Layers.At(cell).MaxWater - _water!.Water[cell.Value]) >> Q16;
        var split = WaterLedger.SplitSoilReturn(0, gapUnits, addition.Units);
        _water.Water[cell.Value] += (uint)(split.ToSoilUnits << Q16);
        sheet.SetWater(cell, checked(sheet.WaterAt(cell) + (int)split.ToSheetUnits));
    }

    private SoilLosses RunBucket(int row, SoilSubstepInput substep, WaterState sheet)
    {
        var bucket = _calculations!.Bucket;
        var losses = default(SoilLosses);
        var first = row * shape.WidthCells;
        for (var index = first; index < first + shape.WidthCells; index++)
        {
            var cell = new CellIndex(index);
            var input = new BucketCell(substep.Et0PerDay, NoPlants) { HasSheet = sheet.WaterAt(cell) > 0 };
            var flows = bucket.Step(cell, substep.NaturalDaysQ16, input);
            losses = new SoilLosses(losses.Evaporated + flows.Evaporation, losses.Percolated + flows.Percolation);
        }

        return losses;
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

    // The calculations of hidrología 018, 020 and 021 on one ground and one soil water.
    private sealed class Calculations(SoilGround ground, SoilWater water)
    {
        public SoilLayers Layers { get; } = ground.Layers;

        public ClosedFaces Closed { get; } = ground.Closed;

        public Infiltration Infiltration { get; } = new(ground.Layers, water);

        public SoilBucket Bucket { get; } = new(ground.Layers, water, Tables, NoPlants);

        public OpenWaterEvaporation OpenWater { get; } = new(water);

        public LateralMoisture Lateral { get; } = new(ground.Layers, water, ground.DryMoistureQ16);
    }
}
