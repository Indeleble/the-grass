using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// Cuts the plan into the pieces of the simulation (038) over the strokes rounded as the tool rounds them (039)
/// and the published network (046), in the worker of the preview (062): it reads only its arguments and the
/// rules, and writes nothing the view reads.
/// </summary>
internal sealed class PieceCutter(IRoadRulesReader rules)
{
    // No heights: the pieces have none, and the ground they would ask is of the view (story 110).
    private readonly RoadPlanAssembler _assembler = PlanCut.AssemblerOf(rules, setsHeights: false);

    // A failure is a state of the drawing (no pieces, the marks still drawn), told once per version, never a crash
    // of the worker nor an error every frame. A cancellation is no failure: the lane gives nothing for it.
    public PlanCut CutOf(
        int version, IReadOnlyList<PlanStroke> strokes, PublishedRoadNetwork? network, CancellationToken cancel)
    {
        ImmutableArray<SectionSource> sections = default;
        try
        {
            var assembled = _assembler.Assemble(strokes);
            sections = SectionSource.Of(assembled);
            cancel.ThrowIfCancellationRequested();
            var pieces = RoadPlanPieces.Of(assembled.Plan, PlanCut.ReaderOf(network), rules);
            cancel.ThrowIfCancellationRequested();
            return PlanCut.Of(version, pieces) with { Sections = sections };
        }
#pragma warning disable CA1031 // Any failure of the cut is a state of the drawing, as a failure of an evaluator is one of the preview.
        catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
        {
            return PlanCut.Empty with
            {
                Version = version,
                Failure = PlanCut.FailureOf(exception),
                Sections = sections,
            };
        }
    }
}
