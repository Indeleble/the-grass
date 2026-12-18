using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>What <see cref="CaptureBuilder.Build"/> gave: a capture, or why there is none yet.</summary>
public sealed record CaptureOutcome(WorldCapture? Capture, string? Error);

/// <summary>Mounts the capture a plan is evaluated against from the replica, and declares the region it needs
/// (ADR-0016 D7).</summary>
public sealed class CaptureBuilder
{
    public CaptureBuilder(GridShape shape, int marginChunks, int fillDepths) => throw new NotImplementedException();

    public ImmutableArray<int> Region => throw new NotImplementedException();

    public void Apply(StepPublication publication) => throw new NotImplementedException();

    public ViewInterest Declare(IEnumerable<int> planChunks, ViewInterest current) => throw new NotImplementedException();

    public ViewInterest Close(ViewInterest current) => throw new NotImplementedException();

    public CaptureOutcome Build(IEnumerable<int> planChunks) => throw new NotImplementedException();
}
