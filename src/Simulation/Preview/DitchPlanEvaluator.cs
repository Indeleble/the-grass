using System;
using System.Collections.Immutable;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>One trace of a ditch plan, as the player drew it and with what was chosen for it.</summary>
public sealed record DitchTrace(
    Stroke Stroke, int TypeId, DitchProfile Profile, Ratio Slope, ImmutableArray<PinnedBed> Pins);

/// <summary>The traces of a ditch plan, in drawing order.</summary>
public sealed record DitchPlan(ImmutableArray<DitchTrace> Traces);

/// <summary>The ground of one face of a trace and the bed it would get: today's data, never a warning.</summary>
public readonly record struct DitchBedLevel(FaceIndex Face, Elevation Ground, Elevation Bed);

/// <summary>What the preview says of one trace.</summary>
/// <param name="Stroke">The trace with its arcs opened to the minimum radius.</param>
/// <param name="Command">What confirming it sends; none if it cannot be built.</param>
/// <param name="Levels">From the start of the trace; empty if the beds cannot be told.</param>
public sealed record DitchTracePreview(
    PlanPartClass Class, ImmutableArray<DitchFinding> Findings, Stroke Stroke, BuildDitchCommand? Command,
    ImmutableArray<DitchBedLevel> Levels);

/// <summary>The preview of a ditch plan over a capture.</summary>
#pragma warning disable CS9113 // Signature only, until the next commit.
public sealed class DitchPlanEvaluator(IContentTable<DitchType> types, IRoadRulesReader roadRules)
{
    public ImmutableArray<DitchTracePreview> Evaluate(DitchPlan plan, WorldCapture capture) =>
        throw new NotImplementedException();
}
