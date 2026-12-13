using System;
using System.Collections.Immutable;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>A section the player draws: its canonical stroke, from node to node, and its width.</summary>
public readonly record struct RoadPlanSection(Stroke Stroke, int WidthMm);

/// <summary>What a roads plan carries before it is evaluated (ADR-0016 D3): its sections, in drawing order.</summary>
public sealed record RoadPlan(ImmutableArray<RoadPlanSection> Sections);

/// <summary>The parameters of data/ the roads evaluator reads, already in integer millimetres.</summary>
public interface IRoadRulesReader
{
    /// <summary>`separacion_nodos_min_m` of the roads specification: two nodes may be exactly this far apart.</summary>
    int MinNodeSpacingMm { get; }

    /// <summary>The widest road any type allows, which bounds how far away a road can still touch another.</summary>
    int MaxRoadWidthMm { get; }
}

/// <summary>The rules as loaded from data/.</summary>
public sealed class RoadPlanRules : IRoadRulesReader
{
    /// <exception cref="ArgumentOutOfRangeException">A distance that is not positive.</exception>
    public RoadPlanRules(int minNodeSpacingMm, int maxRoadWidthMm)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minNodeSpacingMm);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxRoadWidthMm);
        MinNodeSpacingMm = minNodeSpacingMm;
        MaxRoadWidthMm = maxRoadWidthMm;
    }

    public int MinNodeSpacingMm { get; }

    public int MaxRoadWidthMm { get; }
}
