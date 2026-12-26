using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// The pieces of a plan in rows joined by nodes of curves: each row is one stroke split by StrokeNodes (story 078),
/// whatever the order of its sections in the plan and the way each was drawn (story 079c). Between two pieces of a row
/// only their axis comes back on itself, as in one piece, and their bands touch where it turns.
/// </summary>
internal sealed class CurveNodeRows
{
    private readonly RoadPlanGraph _graph;
    private readonly PlanJunctionSet _set;
    private readonly Func<(int Section, int Stop), JunctionEdge?> _edgeOf;

    private readonly List<List<RowPiece>> _rows = [];

    // Looked up, never iterated.
    private readonly Dictionary<(int Section, int Stop), (int Row, int At)> _places = [];
    private readonly Dictionary<RoadStop, List<PieceEnd>> _endsAt = [];
    private readonly Dictionary<(int Row, int Width), RowScan> _scans = [];

    /// <param name="edgeOf">The road of a piece among those of the junctions; null if it has none.</param>
    public CurveNodeRows(RoadPlanGraph graph, PlanJunctionSet set, Func<(int Section, int Stop), JunctionEdge?> edgeOf)
    {
        (_graph, _set, _edgeOf) = (graph, set, edgeOf);

        // A piece without length joins nothing: the ones on both sides of it share its node.
        var pieces = graph.Pieces.Where(piece => graph.Piece(piece.Section, piece.Stop).Length >= 2).ToList();
        foreach (var piece in pieces)
        {
            NoteEnd(new(piece, IsItsEnd: false));
            NoteEnd(new(piece, IsItsEnd: true));
        }

        foreach (var piece in pieces.Where(piece => !_places.ContainsKey(piece)))
        {
            AddRowOf(piece);
        }
    }

    /// <summary>How many times the axis of a row was scanned for coming back on itself.</summary>
    public int Scans { get; private set; }

    /// <summary>
    /// Whether the axis from one piece to the other comes back on itself past the platforms of the junctions at its two
    /// ends, or null when they are not in one row.
    /// </summary>
    public bool? Overlap((int Section, int Stop) piece, (int Section, int Stop) other, int widthMm)
    {
        var (first, second) = (_places[piece], _places[other]);
        if (first.Row != second.Row)
        {
            return null;
        }

        var (from, to) = (Math.Min(first.At, second.At), Math.Max(first.At, second.At));

        return ScanOf(first.Row, widthMm).Overlaps(from, to) && ComesBackPastItsCuts(_rows[first.Row][from..(to + 1)], widthMm);
    }

    private bool ComesBackPastItsCuts(List<RowPiece> run, int widthMm)
    {
        var edges = run.Select(EdgeOf).ToList();

        return edges.Contains(null) || _set.Curves.ComesBackOnItself([.. edges.Select(edge => edge!.Value)], widthMm);
    }

    private JunctionEdge? EdgeOf(RowPiece piece)
    {
        var edge = _edgeOf(piece.Piece);

        return edge is { } drawn && piece.IsReversed ? Reversed(drawn) : edge;
    }

    private static JunctionEdge Reversed(JunctionEdge edge) =>
        edge with { From = edge.To, To = edge.From, Axis = Reversed(edge.Axis) };

    private static ReadOnlyMemory<Mm2> Reversed(ReadOnlyMemory<Mm2> axis)
    {
        var reversed = axis.ToArray();
        Array.Reverse(reversed);

        return reversed;
    }

    // The axis of a row is scanned once for each width it is asked with, not once per pair of its pieces (previa
    // r612, M1): a stroke of ten clicks split at its turns has some 20 pieces and 300 vertices.
    private RowScan ScanOf(int row, int widthMm)
    {
        if (!_scans.TryGetValue((row, widthMm), out var scan))
        {
            scan = RowScan.Of([.. _rows[row].Select(AxisOf)], widthMm);
            _scans.Add((row, widthMm), scan);
            Scans++;
        }

        return scan;
    }

    private ReadOnlyMemory<Mm2> AxisOf(RowPiece piece)
    {
        var axis = _graph.Piece(piece.Piece.Section, piece.Piece.Stop);

        return piece.IsReversed ? Reversed(axis) : axis;
    }

    private void NoteEnd(PieceEnd end)
    {
        var node = NodeOf(end);
        if (_set.IsCurveNode(node))
        {
            _endsAt.TryAdd(node, []);
            _endsAt[node].Add(end);
        }
    }

    private RoadStop NodeOf(PieceEnd end) =>
        RoadPlanJunctions.Normal(_graph.StopOf(end.Piece with { Stop = end.Piece.Stop + (end.IsItsEnd ? 1 : 0) }));

    // The first piece of the row in the plan goes the way it was drawn; a closed row starts at it.
    private void AddRowOf((int Section, int Stop) piece)
    {
        var first = new RowPiece(piece, IsReversed: false);
        for (var before = Before(first); before is { } earlier; before = Before(first))
        {
            first = earlier;
            if (first.Piece == piece)
            {
                break;
            }
        }

        var row = new List<RowPiece>();
        for (RowPiece? next = first; next is { } added && !_places.ContainsKey(added.Piece); next = After(added))
        {
            _places.Add(added.Piece, (_rows.Count, row.Count));
            row.Add(added);
        }

        _rows.Add(row);
    }

    private RowPiece? After(RowPiece piece) =>
        AcrossTheNodeOf(new(piece.Piece, !piece.IsReversed)) is { } end ? new(end.Piece, IsReversed: end.IsItsEnd) : null;

    private RowPiece? Before(RowPiece piece) =>
        AcrossTheNodeOf(new(piece.Piece, piece.IsReversed)) is { } end ? new(end.Piece, IsReversed: !end.IsItsEnd) : null;

    // The end of the other piece at the node of a curve; none where a piece meets itself or a road of the network.
    private PieceEnd? AcrossTheNodeOf(PieceEnd end) =>
        _endsAt.TryGetValue(NodeOf(end), out var ends) && ends.Count == 2 && ends[0].Piece != ends[1].Piece
            ? ends.Find(other => other.Piece != end.Piece)
            : null;

    private readonly record struct PieceEnd((int Section, int Stop) Piece, bool IsItsEnd);

    // A piece of a row, reversed when the row goes through it against the way it was drawn.
    private readonly record struct RowPiece((int Section, int Stop) Piece, bool IsReversed);
}
