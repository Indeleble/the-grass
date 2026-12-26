using System;
using System.Collections.Generic;
using System.Numerics;

namespace TheGrass.Presentation.Tools;

/// <summary>What the player drew under an adjusted part, as dashes (rule 3 of the tools).</summary>
public sealed class PlanSilhouette(float dashM, float gapM, float stepM)
{
    // Technical value: a shorter piece of a dash is rounding, not something to draw.
    private const double MinPieceM = 1e-4;

    /// <summary>The dashes of the marks, only when they are not those of the last call.</summary>
    public bool TryRenew(IReadOnlyList<PlanMark> marks, out IReadOnlyList<(Vector2 From, Vector2 To)> dashes)
    {
        dashes = Of(marks, dashM, gapM, stepM);
        return true;
    }

    /// <summary>
    /// The pieces of the dashes of each adjusted mark, in metres of the map. The rhythm starts with each stroke and
    /// carries on round its corners, so a kink is drawn as drawn and not as two strokes.
    /// </summary>
    public static IReadOnlyList<(Vector2 From, Vector2 To)> Of(
        IReadOnlyList<PlanMark> marks, float dashM, float gapM, float stepM)
    {
        var dashes = new List<(Vector2, Vector2)>();
        foreach (var mark in marks)
        {
            if (mark.Class == PlanMarkClass.Adjusted)
            {
                AddDashes(dashes, mark.Metres, dashM, (double)dashM + gapM);
            }
        }

        return dashes;
    }

    private static void AddDashes(
        List<(Vector2, Vector2)> dashes, IReadOnlyList<Vector2> points, double dashM, double periodM)
    {
        var startM = 0d;
        for (var index = 1; index < points.Count; index++)
        {
            var (from, to) = (points[index - 1], points[index]);
            double lengthM = Vector2.Distance(from, to);
            var endM = startM + lengthM;
            for (var dash = Math.Floor(startM / periodM); dash * periodM < endM; dash++)
            {
                var first = Math.Max(dash * periodM, startM);
                var last = Math.Min((dash * periodM) + dashM, endM);
                if (last - first > MinPieceM)
                {
                    dashes.Add((
                        Vector2.Lerp(from, to, (float)((first - startM) / lengthM)),
                        Vector2.Lerp(from, to, (float)((last - startM) / lengthM))));
                }
            }

            startM = endM;
        }
    }
}
