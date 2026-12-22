using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using TheGrass.Simulation.Geometry;
using Xunit;
using static TheGrass.Simulation.Tests.Geometry.StrokeNodesTests;

namespace TheGrass.Simulation.Tests.Geometry;

// CA-H077-9 (ADR-0016 criterion 3): golden vectors of the nodes of a stroke with curves, in millimetres, with the road
// rules of data/ (radius 3 m, tolerance 1 mm, spacing 2 m). Each stroke is "x,z ~sagitta x,z ..." and the sections
// are joined by " | ". Generated once on 2026-12-22 from the builders of StrokeNodesTests (Round of the clicks, or the
// Path of lines and tangent arcs), checked by hand against the examples of the story and never regenerated without
// saying so in the story.
public sealed class StrokeNodesGoldenVectors
{
    private static readonly Dictionary<string, (string Stroke, string Sections)> Vectors = new()
    {
        // 90° and 45°: chords of 4.24 m and 2.30 m, a node at each end of the arc.
        ["turn_90"] = (
            "80000,100000 ~0 96999,100000 ~879 100000,103001 ~0 100000,120000",
            "80000,100000 ~0 96999,100000 | 96999,100000 ~879 100000,103001 | 100000,103001 ~0 100000,120000"),
        ["turn_45"] = (
            "80000,100000 ~0 98754,100000 ~229 100881,100881 ~0 114142,114142",
            "80000,100000 ~0 98754,100000 | 98754,100000 ~229 100881,100881 | 100881,100881 ~0 114142,114142"),

        // 30° and 20°: chords of 1.56 m and 1.04 m, one node at the middle of the arc, a quarter of its sagitta each.
        ["turn_30"] = (
            "80000,100000 ~0 99194,100000 ~102 100698,100403 ~0 117321,110000",
            "80000,100000 ~0 99194,100000 ~25 99972,100103 | 99972,100103 ~25 100698,100403 ~0 117321,110000"),
        ["turn_20"] = (
            "80000,100000 ~0 99468,100000 ~46 100500,100182 ~0 118794,106840",
            "80000,100000 ~0 99468,100000 ~11 99992,100046 | 99992,100046 ~11 100500,100182 ~0 118794,106840"),

        // 3c: the start of the arc at 1999 mm from the end of the stroke is no node; at 2000 mm it is.
        ["arc_start_under_the_spacing_from_the_end"] = (
            "95000,100000 ~0 96999,100000 ~879 100000,103001 ~0 100000,120000",
            "95000,100000 ~0 96999,100000 ~879 100000,103001 | 100000,103001 ~0 100000,120000"),
        ["arc_start_at_the_spacing_from_the_end"] = (
            "94999,100000 ~0 96999,100000 ~879 100000,103001 ~0 100000,120000",
            "94999,100000 ~0 96999,100000 | 96999,100000 ~879 100000,103001 | 100000,103001 ~0 100000,120000"),

        // 3a and 3b, two long arcs: a line of 2000 mm keeps both ends; of 1999 mm, 1 mm and none, only the lower.
        ["long_arcs_line_of_the_spacing"] = (
            "80000,100000 ~0 96999,100000 ~879 100000,103001 ~0 100000,105001 ~-879 103001,108002 ~0 120000,108002",
            "80000,100000 ~0 96999,100000 | 96999,100000 ~879 100000,103001 | 100000,103001 ~0 100000,105001"
            + " | 100000,105001 ~-879 103001,108002 | 103001,108002 ~0 120000,108002"),
        ["long_arcs_line_under_the_spacing"] = (
            "80000,100000 ~0 96999,100000 ~879 100000,103001 ~0 100000,105000 ~-879 103001,108001 ~0 120000,108001",
            "80000,100000 ~0 96999,100000 | 96999,100000 ~879 100000,103001"
            + " | 100000,103001 ~0 100000,105000 ~-879 103001,108001 | 103001,108001 ~0 120000,108001"),
        ["long_arcs_line_of_1_mm"] = (
            "80000,100000 ~0 96999,100000 ~879 100000,103001 ~0 100000,103002 ~-879 103001,106003 ~0 120000,106003",
            "80000,100000 ~0 96999,100000 | 96999,100000 ~879 100000,103001"
            + " | 100000,103001 ~0 100000,103002 ~-879 103001,106003 | 103001,106003 ~0 120000,106003"),
        ["long_arcs_touching"] = (
            "80000,100000 ~0 96999,100000 ~879 100000,103001 ~-879 103001,106002 ~0 120000,106002",
            "80000,100000 ~0 96999,100000 | 96999,100000 ~879 100000,103001"
            + " | 100000,103001 ~-879 103001,106002 | 103001,106002 ~0 120000,106002"),

        // 3b with short curves: one frontier and no middle; with a line of the spacing, the two middles.
        ["short_and_long_arc_line_under_the_spacing"] = (
            "60000,100000 ~0 80000,100000 ~878 83000,103000 ~0 83000,104999 ~45 82819,106025 ~0 75979,124819",
            "60000,100000 ~0 80000,100000 | 80000,100000 ~878 83000,103000"
            + " | 83000,103000 ~0 83000,104999 ~45 82819,106025 ~0 75979,124819"),
        ["short_arcs_line_under_the_spacing"] = (
            "60000,100000 ~0 78794,93160 ~45 79820,92979 ~0 81819,92979 ~45 82845,93160 ~0 101639,100000",
            "60000,100000 ~0 78794,93160 ~45 79820,92979 | 79820,92979 ~0 81819,92979 ~45 82845,93160 ~0 101639,100000"),
        ["short_arcs_line_of_the_spacing"] = (
            "60000,100000 ~0 78794,93160 ~45 79820,92979 ~0 81820,92979 ~45 82846,93160 ~0 101640,100000",
            "60000,100000 ~0 78794,93160 ~11 79299,93025 | 79299,93025 ~11 79820,92979 ~0 81820,92979 ~11 82341,93025"
            + " | 82341,93025 ~11 82846,93160 ~0 101640,100000"),

        // P6a: the click at 79035 is closer than the spacing to the end of the first curve, so the frontier is the
        // start of the second, also reversed; a click near each end leaves no frontier; at 79034 both ends stay and
        // the frontier is the lower.
        ["frontier_click_under_the_spacing"] = (
            "60000,100000 ~0 79035,100000 ~0 80000,100000 ~45 81026,100181 ~0 81496,100352 ~-45 82522,100533 ~0 102522,100533",
            "60000,100000 ~0 79035,100000 | 79035,100000 ~0 80000,100000 ~45 81026,100181 ~0 81496,100352"
            + " | 81496,100352 ~-45 82522,100533 ~0 102522,100533"),
        ["frontier_click_under_the_spacing_reversed"] = (
            "102522,100533 ~0 82522,100533 ~45 81496,100352 ~0 81026,100181 ~-45 80000,100000 ~0 79035,100000 ~0 60000,100000",
            "102522,100533 ~0 82522,100533 ~45 81496,100352 | 81496,100352 ~0 81026,100181 ~-45 80000,100000 ~0 79035,100000"
            + " | 79035,100000 ~0 60000,100000"),
        ["frontier_clicks_near_both_ends"] = (
            "60000,100000 ~0 79035,100000 ~0 80000,100000 ~45 81026,100181 ~0 81496,100352 ~-45 82522,100533 ~0 83487,100533"
            + " ~0 102522,100533",
            "60000,100000 ~0 79035,100000 | 79035,100000 ~0 80000,100000 ~45 81026,100181 ~0 81496,100352 ~-45 82522,100533"
            + " ~0 83487,100533 | 83487,100533 ~0 102522,100533"),
        ["frontier_click_at_the_spacing"] = (
            "60000,100000 ~0 79034,100000 ~0 80000,100000 ~45 81026,100181 ~0 81496,100352 ~-45 82522,100533 ~0 102522,100533",
            "60000,100000 ~0 79034,100000 | 79034,100000 ~0 80000,100000 ~45 81026,100181"
            + " | 81026,100181 ~0 81496,100352 ~-45 82522,100533 ~0 102522,100533"),

        // P6b, 3d: three turns of 20° keep the frontier e1; five keep e1 and e3.
        ["chain_of_three_turns"] = (
            "80000,100000 ~0 99468,100000 ~46 100500,100182 ~0 101379,100502 ~46 102287,101026 ~0 103003,101628 ~46"
            + " 103677,102431 ~0 113411,119290",
            "80000,100000 ~0 99468,100000 ~46 100500,100182 | 100500,100182 ~0 101379,100502 ~46 102287,101026 ~0"
            + " 103003,101628 ~46 103677,102431 ~0 113411,119290"),
        ["chain_of_five_turns"] = (
            "80000,100000 ~0 99468,100000 ~46 100500,100182 ~0 101379,100502 ~46 102287,101026 ~0 103003,101628 ~46"
            + " 103677,102431 ~0 104145,103241 ~46 104504,104226 ~0 104666,105147 ~46 104667,106195 ~0 101286,125367",
            "80000,100000 ~0 99468,100000 ~46 100500,100182 | 100500,100182 ~0 101379,100502 ~46 102287,101026 ~0"
            + " 103003,101628 ~46 103677,102431 | 103677,102431 ~0 104145,103241 ~46 104504,104226 ~0 104666,105147 ~46"
            + " 104667,106195 ~0 101286,125367"),
    };

    public static TheoryData<string> Names => new(Vectors.Keys.Order(StringComparer.Ordinal));

    [Theory]
    [MemberData(nameof(Names))]
    public void Sections_AreTheGoldenOnes(string name)
    {
        var (stroke, sections) = Vectors[name];

        Assert.Equal(sections, Format(StrokeNodes.Split(Parse(stroke), Limits)));
    }

    // CA-H077-2b: at every node between two sections, the way each leaves it (the tangent at the node of the line or
    // arc there, as HeadingOf reads it) against the other, as millimetres aside at one chord of the sampled arc.
    [Theory]
    [MemberData(nameof(Names))]
    public void TangentsAtTheNodes_DifferOnlyByTheGrid(string name)
    {
        var sections = StrokeNodes.Split(Parse(Vectors[name].Stroke), Limits);

        for (var k = 1; k < sections.Count; k++)
        {
            var (arriving, leaving) = (Last(sections[k - 1]), First(sections[k]));
            var aside = AsideAtOneChord(arriving, leaving);
            Assert.True(aside <= MaxAsideMm, $"{name}, node {k}: {aside:F2} mm aside");
        }
    }

    // Measured on 2026-12-22: the ends of arcs and the frontiers stay within 1 mm; the middles of short arcs do not,
    // 2.29 mm at 30°, 1.79 mm at 20° and 1.30 mm with two short arcs, because the sagitta of each half is a whole
    // millimetre rounded towards the line (an arc of the minimum radius leaves no room to round it away). The bound
    // that story 078 reads (CA-H078-2) is this one, not the 1 mm the story guessed.
    private const double MaxAsideMm = 2.5;

    private static (Mm2 Start, Mm2 End, int Sagitta) Last(Stroke section) =>
        (section.Points[^2].Position, section.Points[^1].Position, section.Primitives[^1].SagittaMm);

    private static (Mm2 Start, Mm2 End, int Sagitta) First(Stroke section) =>
        (section.Points[0].Position, section.Points[1].Position, section.Primitives[0].SagittaMm);

    private static double AsideAtOneChord((Mm2 Start, Mm2 End, int Sagitta) arriving, (Mm2 Start, Mm2 End, int Sagitta) leaving)
    {
        var turn = Heading(leaving, atEnd: false) - Heading(arriving, atEnd: true);
        var chords = new[] { arriving, leaving }.Where(part => part.Sagitta != 0)
            .Select(part => Length(part.Start, part.End) / ArcSampling.ChordCount(part.Start, part.End, part.Sagitta)).ToArray();
        var chord = chords.Length > 0 ? chords.Min() : Math.Min(Length(arriving.Start, arriving.End), Length(leaving.Start, leaving.End));

        return chord * Math.Abs(Math.Sin(turn));
    }

    // The tangent of a line or arc at its start or end, as an angle from +X towards +Z. A positive sagitta bulges to
    // the left, so the arc starts to the left of its chord by half its angle and ends to the right of it.
    private static double Heading((Mm2 Start, Mm2 End, int Sagitta) part, bool atEnd)
    {
        var (x, z) = ((double)part.End.X - part.Start.X, (double)part.End.Z - part.Start.Z);
        var halfAngle = 2 * Math.Atan(2 * part.Sagitta / Math.Sqrt((x * x) + (z * z)));

        return Math.Atan2(z, x) + (atEnd ? halfAngle : -halfAngle);
    }

    private static double Length(Mm2 a, Mm2 b) => Math.Sqrt(DistanceSquared(a, b));

    private static Stroke Parse(string text)
    {
        var tokens = text.Split(' ');
        var points = new List<Mm2> { PointOf(tokens[0]) };
        var sagittas = new List<int>();
        for (var i = 1; i < tokens.Length; i += 2)
        {
            sagittas.Add(int.Parse(tokens[i][1..], CultureInfo.InvariantCulture));
            points.Add(PointOf(tokens[i + 1]));
        }

        return Of([.. points], [.. sagittas]);
    }

    private static Mm2 PointOf(string token)
    {
        var parts = token.Split(',');

        return new(int.Parse(parts[0], CultureInfo.InvariantCulture), int.Parse(parts[1], CultureInfo.InvariantCulture));
    }

    private static string Format(IReadOnlyList<Stroke> sections) => string.Join(" | ", sections.Select(section =>
    {
        var text = new StringBuilder(string.Create(CultureInfo.InvariantCulture, $"{section.Points[0].Position.X},{section.Points[0].Position.Z}"));
        for (var i = 0; i < section.Primitives.Length; i++)
        {
            text.Append(CultureInfo.InvariantCulture, $" ~{section.Primitives[i].SagittaMm} {section.Points[i + 1].Position.X},{section.Points[i + 1].Position.Z}");
        }

        return text.ToString();
    }));
}
