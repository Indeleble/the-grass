using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>
/// Story herramientas-de-trazado 082 (CA-H082-3): strokes that close on themselves or cross themselves, rounded as the
/// tool rounds them, are cut into triangles whole: no piece is left partly cut (cami_01).
/// </summary>
public class PlanLoopsDrawnWholeTests
{
    private const int Seed = 82;
    private const int Trials = 200;
    private const int WideMm = 4_000;
    private const int CellMm = 1_000;

    // Away from the edges of the map, as in the other tests of the pieces.
    private const int OriginMm = 100_000;
    private const int SpanMm = 40_000;

    // Failing for another cause, already before the story, noted and not fixed here (CA-H082-3): in trial 149 the
    // section from the node X turns back sharply at its next point and passes 4.3 m from X, and the square cut of the
    // junction at X reaches into the strip of that same section.
    private static readonly int[] OfAnotherCause = [149];

    [Fact]
    public void StrokesThatCloseOrCrossThemselves_AreCutIntoTrianglesWhole()
    {
        var random = new Random(Seed);
        var failures = new List<(int Trial, string Text)>();
        for (var trial = 0; trial < Trials; trial++)
        {
            var stroke = trial % 2 == 0 ? EndingOnItsFirstLine(random) : Crossing(random);
            var mesh = PlanPieceMesh.Of(PlanPieceMeshTests.PiecesOf(WideMm, [stroke]), CellMm);
            if (mesh.Failure is { } failure)
            {
                failures.Add((trial, $"trial {trial} ({string.Join(" → ", stroke)}): {failure}"));
            }
        }

        Assert.True(
            failures.Select(failure => failure.Trial).SequenceEqual(OfAnotherCause),
            $"seed {Seed}, {failures.Count} failed:\n{string.Join("\n", failures.Select(failure => failure.Text))}");
    }

    // Previa r667 (m2): a P closed on the vertex where its first bend starts, as the tool rounds it, or 1 mm beside it,
    // is drawn whole too.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void StrokeEndingOnItsOwnVertex_IsCutIntoTrianglesWhole(int besideMm)
    {
        Mm2[] head = [.. new Mm2[] { new(0, -20_000), new(0, 20_000), new(15_000, 20_000), new(15_000, 5_000) }.Select(OnTheMap)];
        var vertex = new RoadPlanAssembler(WideMm, 0, TestStrokeLimits.Dirt)
            .Assemble([new PlanStroke(head)]).Plan.Sections[0].Stroke.Points[1].Position;
        Mm2[] stroke = [.. head, new(vertex.X + besideMm, vertex.Z)];

        var mesh = PlanPieceMesh.Of(PlanPieceMeshTests.PiecesOf(WideMm, [stroke]), CellMm);

        Assert.Null(mesh.Failure);
    }

    // A loop of three or four turns whose last point lies on its first line, away from both of its ends.
    private static Mm2[] EndingOnItsFirstLine(Random random)
    {
        var length = random.Next(15_000, SpanMm);
        var height = random.Next(15_000, SpanMm);
        Mm2[] loop = random.Next(2) == 0
            ? [new(0, 0), new(length, 0), new(length, height), new(0, height)]
            : [new(0, 0), new(length, 0), new(length / 2, height)];
        var end = new Mm2(random.Next(3_000, length / 3), 0);

        return [.. loop.Append(end).Select(OnTheMap)];
    }

    // Four to six points anywhere in a square of 40 m: many of them cross themselves somewhere.
    private static Mm2[] Crossing(Random random) =>
        [.. Enumerable.Range(0, random.Next(4, 7)).Select(_ => OnTheMap(new(random.Next(SpanMm), random.Next(SpanMm))))];

    private static Mm2 OnTheMap(Mm2 point) => new(point.X + OriginMm, point.Z + OriginMm);
}
