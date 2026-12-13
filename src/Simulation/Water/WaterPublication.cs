using System;

namespace TheGrass.Simulation.Water;

/// <summary>
/// What the water gives the other systems, written in subphase 2c (ADR-0002 D3; ADR-0001 D13): the summary of step
/// k − R and, on request, the sheet of a step p from step p + R on, each with its step number. Values per chunk and
/// per cell only: never a body of water as an object (hydrology CA-18e).
/// </summary>
public sealed class WaterPublication
{
    /// <summary>The summary of step k − R, published by step k; null before the first step.</summary>
    public WaterChunkSummary? Summary => throw new NotImplementedException();

    /// <summary>The last sheet that has become usable, with the step it was asked on; null until then.</summary>
    public WaterSheet? Sheet => throw new NotImplementedException();

    /// <summary>Asks for the sheet of the next step whose subphase 2c runs; it is usable R steps later.</summary>
    public void RequestSheet() => throw new NotImplementedException();
}
