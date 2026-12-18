using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;

namespace TheGrass.Presentation.Tools;

/// <summary>A roads plan as the owner reads it, with where each of its sections begins on the map.</summary>
/// <param name="PlanModes">How each section was drawn, in the order of the sections (the command carries them).</param>
/// <param name="SectionStarts">The first point of each section: where the view goes to show a part.</param>
public sealed record AssembledRoadPlan(
    RoadPlan Plan, ImmutableArray<RoadPlanMode> PlanModes, ImmutableArray<Mm2> SectionStarts);

/// <summary>Turns the strokes of the plan of the tool into a roads plan of the simulation (ADR-0016 D2 and D3).</summary>
/// <param name="widthMm">The width of a dirt road, from the data of the roads.</param>
/// <param name="typeId">The id of the dirt road type, from the data of the roads.</param>
public sealed class RoadPlanAssembler(int widthMm, int typeId)
{
    public int WidthMm { get; } = widthMm;

    public int TypeId { get; } = typeId;

    public AssembledRoadPlan Assemble(IReadOnlyList<PlanStroke> strokes) => throw new NotImplementedException();
}
