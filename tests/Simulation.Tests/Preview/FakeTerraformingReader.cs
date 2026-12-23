using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Tests.Preview;

/// <summary>A terraforming reader that gives a fixed evaluation and records what it was asked.</summary>
public sealed class FakeTerraformingReader(WorkOrderEvaluation evaluation) : ITerraformingReader
{
    private readonly List<(TargetCell[] Area, ImmutableArray<WallLine> Walls)> _calls = [];

    public IReadOnlyList<(TargetCell[] Area, ImmutableArray<WallLine> Walls)> Calls => _calls;

    public WorkOrderEvaluation Evaluate(ReadOnlySpan<TargetCell> area, ImmutableArray<WallLine> walls = default)
    {
        _calls.Add(([.. area], walls));
        return evaluation;
    }
}
