using System;
using System.Collections.Generic;
using System.Numerics;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// What the player drew under an adjusted part, as dashes (rule 3 of the tools). From far away the dashes and the gaps
/// are longer, so they keep a size on the screen (story 149b).
/// </summary>
public sealed class PlanSilhouette(float dashM, float gapM, float stepM)
{
    // Technical value: a shorter piece of a dash is rounding, not something to draw.
    private const double MinPieceM = 1e-4;

    // The adjusted marks of the last dashes given.
    private readonly List<PlanMark> _drawn = [];
    private double _scale = 1;

    /// <summary>
    /// The dashes of the marks, only when their adjusted ones or the scale are not those of the last call: the list is
    /// another one each time the ghost moves, so it is the marks that are compared, one by one. With no adjusted mark
    /// there is nothing to widen.
    /// </summary>
    /// <param name="scale">The one of the patterns on the screen: dash and gap are multiplied by it.</param>
    public bool TryRenew(IReadOnlyList<PlanMark> marks, double scale, out IReadOnlyList<(Vector2 From, Vector2 To)> dashes)
    {
        var rescaled = scale != _scale;
        _scale = scale;
        if (AreTheDrawnOnes(marks) && (!rescaled || _drawn.Count == 0))
        {
            dashes = [];
            return false;
        }

        _drawn.Clear();
        for (var index = 0; index < marks.Count; index++)
        {
            if (marks[index].Class == PlanMarkClass.Adjusted)
            {
                _drawn.Add(marks[index]);
            }
        }

        dashes = Of(_drawn, (float)(dashM * scale), (float)(gapM * scale), stepM);
        return true;
    }

    /// <summary>
    /// The pieces of the dashes of each adjusted mark, in metres of the map, none longer than the step, so each one
    /// can rest on the relief by its ends. The rhythm starts with each stroke and carries on round its corners, so a
    /// kink is drawn as drawn and not as two strokes.
    /// </summary>
    public static IReadOnlyList<(Vector2 From, Vector2 To)> Of(
        IReadOnlyList<PlanMark> marks, float dashM, float gapM, float stepM)
    {
        var dashes = new List<(Vector2, Vector2)>();
        foreach (var mark in marks)
        {
            if (mark.Class == PlanMarkClass.Adjusted)
            {
                AddDashes(dashes, mark.Metres, (dashM, (double)dashM + gapM), stepM);
            }
        }

        return dashes;
    }

    // No allocation: it runs on every frame the ghost moves.
    private bool AreTheDrawnOnes(IReadOnlyList<PlanMark> marks)
    {
        var next = 0;
        for (var index = 0; index < marks.Count; index++)
        {
            if (marks[index].Class == PlanMarkClass.Adjusted
                && (next >= _drawn.Count || !ReferenceEquals(marks[index], _drawn[next++])))
            {
                return false;
            }
        }

        return next == _drawn.Count;
    }

    private static void AddDashes(
        List<(Vector2, Vector2)> dashes, IReadOnlyList<Vector2> points, (double Dash, double Period) rhythm, float stepM)
    {
        var (dashM, periodM) = rhythm;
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
                    AddPieces(
                        dashes,
                        Vector2.Lerp(from, to, (float)((first - startM) / lengthM)),
                        Vector2.Lerp(from, to, (float)((last - startM) / lengthM)),
                        stepM);
                }
            }

            startM = endM;
        }
    }

    private static void AddPieces(List<(Vector2, Vector2)> dashes, Vector2 from, Vector2 to, float stepM)
    {
        var pieces = (int)Math.Ceiling((Vector2.Distance(from, to) - MinPieceM) / stepM);
        for (var piece = 0; piece < pieces; piece++)
        {
            dashes.Add((
                Vector2.Lerp(from, to, (float)piece / pieces),
                Vector2.Lerp(from, to, (float)(piece + 1) / pieces)));
        }
    }
}
