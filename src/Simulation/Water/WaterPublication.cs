using System;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// What the water gives the other systems, written in subphase 2c (ADR-0002 D3; ADR-0001 D13): the summary of step
/// k − R and, on request, the sheet of a step p from step p + R on, each with its step number. Values per chunk and
/// per cell only: never a body of water as an object (hydrology CA-18e).
/// </summary>
public sealed class WaterPublication
{
    private bool _sheetWanted;

    // The step a sheet was asked on and, once it has arrived, the sheet: both are state until it is published.
    private long? _sheetStep;
    private WaterSheet? _arrivedSheet;

    /// <summary>The summary of step k − R, published by step k; null before the first step.</summary>
    public WaterChunkSummary? Summary { get; private set; }

    /// <summary>
    /// The last sheet that has become usable, with the step it was asked on. Before that, the settled water of step 0;
    /// null in a game without it.
    /// </summary>
    public WaterSheet? Sheet { get; private set; }

    /// <summary>
    /// Asks for the sheet of the next step whose subphase 2c runs, or of the first one after the sheet already asked
    /// for is published; it is usable R steps later.
    /// </summary>
    public void RequestSheet() => _sheetWanted = true;

    /// <summary>Publishes the water a game starts with, so that nobody takes the river for dry on the first day.</summary>
    internal void PublishFirst(WaterSheet settled) => Sheet = settled;

    internal void Publish(long step, WaterSimulation water)
    {
        Summary = water.Published;
        PublishSheetIfDue(step, water);
        if (_sheetWanted && _sheetStep is null)
        {
            water.RequestSheet();
            _sheetStep = step;
            _sheetWanted = false;
            TakeArrivedSheet(water);
        }
    }

    // What is published is state too: until the next 2c, the other systems read it as the game left it. The sheet
    // asked for is not: until p + R only its step is, so that when it arrives changes nothing (D70, historia 029f).
    internal void WriteState(ICanonicalWriter writer)
    {
        writer.Write(_sheetWanted);
        writer.Write(_sheetStep.HasValue);
        writer.Write(_sheetStep ?? 0);
        WriteOptional(writer, Summary, WaterSectionFormat.WriteSummary);
        WriteOptional(writer, Sheet, WaterSectionFormat.WriteSheet);
    }

    internal void ReadState(ICanonicalReader reader, GridShape shape)
    {
        var wanted = reader.ReadBoolean();
        var hasStep = reader.ReadBoolean();
        var step = WaterSectionFormat.AtLeast(reader.ReadInt64(), 0, "step of the sheet asked for");
        var summary = ReadOptional(reader, () => WaterSectionFormat.ReadSummary(reader, shape));
        var sheet = ReadOptional(reader, () => WaterSectionFormat.ReadSheet(reader, shape));

        _sheetWanted = wanted;
        _sheetStep = hasStep ? step : null;
        _arrivedSheet = null;
        Summary = summary;
        Sheet = sheet;
    }

    /// <summary>
    /// What a save adds to the hash: the sheet asked for and not yet published, waited for if it has not arrived
    /// (D70). A loaded game has no solver that could still hand it over.
    /// </summary>
    internal void WritePendingSheet(ICanonicalWriter writer, WaterSimulation water)
    {
        if (_sheetStep is { } asked)
        {
            TakeArrivedSheet(water);
            _arrivedSheet ??= water.WaitSheet(asked);
        }

        WriteOptional(writer, _arrivedSheet, WaterSectionFormat.WriteSheet);
    }

    internal void ReadPendingSheet(ICanonicalReader reader, GridShape shape)
    {
        var arrived = ReadOptional(reader, () => WaterSectionFormat.ReadSheet(reader, shape));
        // A save always holds the sheet asked for, and only that one.
        if (arrived?.Step != _sheetStep)
        {
            throw WaterSectionFormat.Corrupt("step of the sheet asked for", arrived?.Step ?? -1);
        }

        _arrivedSheet = arrived;
    }

    private static void WriteOptional<T>(ICanonicalWriter writer, T? value, Action<ICanonicalWriter, T> write)
        where T : class
    {
        writer.Write(value is not null);
        if (value is not null)
        {
            write(writer, value);
        }
    }

    private static T? ReadOptional<T>(ICanonicalReader reader, Func<T> read)
        where T : class => reader.ReadBoolean() ? read() : null;

    // At p + R, never "when it arrives" (ADR-0002 D3).
    private void PublishSheetIfDue(long step, WaterSimulation water)
    {
        if (_sheetStep is not { } asked)
        {
            return;
        }

        TakeArrivedSheet(water);
        if (step == asked + water.ReadDelaySteps)
        {
            // Waiting instead of publishing later keeps determinism, as for the summary.
            Sheet = _arrivedSheet ?? water.WaitSheet(asked);
            _arrivedSheet = null;
            _sheetStep = null;
        }
    }

    private void TakeArrivedSheet(WaterSimulation water)
    {
        if (_arrivedSheet is null && water.TryTakeSheet(out var sheet))
        {
            _arrivedSheet = sheet;
        }
    }
}
