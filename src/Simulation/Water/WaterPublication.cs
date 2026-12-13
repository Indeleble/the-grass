using System;
using TheGrass.Simulation.Hashing;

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

    /// <summary>The last sheet that has become usable, with the step it was asked on; null until then.</summary>
    public WaterSheet? Sheet { get; private set; }

    /// <summary>
    /// Asks for the sheet of the next step whose subphase 2c runs, or of the first one after the sheet already asked
    /// for is published; it is usable R steps later.
    /// </summary>
    public void RequestSheet() => _sheetWanted = true;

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

    internal void WriteState(ICanonicalWriter writer)
    {
        writer.Write(_sheetWanted);
        writer.Write(_sheetStep.HasValue);
        writer.Write(_sheetStep ?? 0);
        writer.Write(_arrivedSheet is not null);
        if (_arrivedSheet is { } sheet)
        {
            writer.Write(sheet.Step);
            writer.WriteCount(sheet.Water.Length);
            foreach (var units in sheet.Water.Span)
            {
                writer.Write(units);
            }
        }
    }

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
            // The twin delivers it at once; waiting for the one of the GPU is the queue of historia 029.
            Sheet = _arrivedSheet
                ?? throw new InvalidOperationException($"The sheet of step {asked} has not arrived at step {step}.");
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
