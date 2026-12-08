using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Geometry;

/// <summary>
/// The one list of vertices that all the pieces of a junction refer to by index (ADR-0016 D4): a position is
/// listed once, in the order it was first asked for.
/// </summary>
internal sealed class SharedVertexList
{
    private readonly List<Mm2> _vertices = [];

    // Only looked up, never walked: the order of the list is the order of the calls.
    private readonly Dictionary<Mm2, int> _indices = [];

    /// <summary>
    /// Registers a closed ring of positions and writes it as a contour: no vertex twice in a row, starting
    /// at the lowest one by (z, x).
    /// </summary>
    public int[] Contour(IReadOnlyList<Mm2> ring)
    {
        var contour = new List<int>(ring.Count);
        foreach (var position in ring)
        {
            var index = IndexOf(position);
            if (contour.Count == 0 || contour[^1] != index)
            {
                contour.Add(index);
            }
        }

        if (contour.Count > 1 && contour[^1] == contour[0])
        {
            contour.RemoveAt(contour.Count - 1);
        }

        return FromLowest(contour);
    }

    /// <summary>The contour of the edges that only one of the given contours has.</summary>
    public int[] Border(IReadOnlyList<int[]> contours)
    {
        var edges = new List<(int From, int To)>();
        foreach (var contour in contours)
        {
            for (var i = 0; i < contour.Length; i++)
            {
                edges.Add((contour[i], contour[(i + 1) % contour.Length]));
            }
        }

        var present = new HashSet<(int, int)>(edges);
        var next = new Dictionary<int, int>();
        var border = new List<int>();
        foreach (var (from, to) in edges)
        {
            if (!present.Contains((to, from)))
            {
                next.Add(from, to);
                border.Add(from);
            }
        }

        var walked = new List<int>(border.Count) { FromLowest(border)[0] };
        while (walked.Count < border.Count)
        {
            walked.Add(next[walked[^1]]);
        }

        return [.. walked];
    }

    public Mm2[] ToArray() => [.. _vertices];

    private int IndexOf(Mm2 position)
    {
        if (!_indices.TryGetValue(position, out var index))
        {
            index = _vertices.Count;
            _vertices.Add(position);
            _indices.Add(position, index);
        }

        return index;
    }

    private int[] FromLowest(List<int> contour)
    {
        var lowest = 0;
        for (var i = 1; i < contour.Count; i++)
        {
            var (position, best) = (_vertices[contour[i]], _vertices[contour[lowest]]);
            if ((position.Z, position.X).CompareTo((best.Z, best.X)) < 0)
            {
                lowest = i;
            }
        }

        return [.. contour[lowest..], .. contour[..lowest]];
    }
}
