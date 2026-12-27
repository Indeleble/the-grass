using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>The pieces the network is drawn with (ADR-0016 D3 and D4): derived, neither hashed nor saved.</summary>
public sealed partial class RoadNetwork
{
    // Bound by Create, which is the only one that knows the rules.
    private RoadNetworkPieces? _pieces;

    /// <summary>Whether the network keeps the pieces of its roads: only one made by Create, which has the rules.</summary>
    public bool HasPieces => _pieces is not null;

    /// <summary>How many pieces have been made again so far, for the tests.</summary>
    internal long PiecesRemade => KeptPieces.Remade;

    /// <summary>How many times pieces have been worked out so far, kept or not, for the tests.</summary>
    internal long PieceCalculations => KeptPieces.Calculations;

    private RoadNetworkPieces KeptPieces => _pieces
        ?? throw new InvalidOperationException("A network without rules has no pieces: use Create.");

    /// <summary>The pieces of every section that is not in a final state and of the junctions at their ends.</summary>
    /// <exception cref="InvalidOperationException">The network was made without rules.</exception>
    public RoadPieces Pieces() => KeptPieces.All();

    /// <summary>The whole pieces that touch a chunk, borders included, with their edges on the border of the network.</summary>
    /// <exception cref="InvalidOperationException">The network was made without rules.</exception>
    public RoadPieces PiecesInChunk(int chunk)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(chunk);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(chunk, _chunksX * _chunksZ);

        return KeptPieces.InChunk(chunk);
    }
}

/// <summary>
/// Keeps the pieces of a network up to date with its edits. An edit only notes what it touches; the pieces are made
/// again when they are next read, once for all the edits of a command.
/// </summary>
internal sealed class RoadNetworkPieces(RoadNetwork network, IRoadRulesReader rules)
{
    private readonly SortedDictionary<PieceKey, DrawnPiece> _pieces = [];

    // The next four are only looked up, never walked.
    private readonly Dictionary<PieceOwner, DrawnPiece[]> _byOwner = [];
    private readonly Dictionary<int, SortedSet<PieceKey>> _byChunk = [];
    private readonly Dictionary<(Mm2 From, Mm2 To), int> _edges = [];

    // The nodes of each junction of several, by each of them, lowest first.
    private readonly Dictionary<RoadNodeId, RoadNodeId[]> _fused = [];

    private readonly SortedSet<RoadNodeId> _editedNodes = [];
    private readonly SortedSet<RoadSectionId> _editedSections = [];

    public long Remade { get; private set; }

    public long Calculations { get; private set; }

    /// <summary>Notes that a section is added, taken out or in a state that is drawn otherwise.</summary>
    public void Edit(RoadSectionId section, RoadNodeId start, RoadNodeId end)
    {
        _editedSections.Add(section);
        _editedNodes.Add(start);
        _editedNodes.Add(end);
    }

    /// <summary>Forgets every piece: the whole network is another one.</summary>
    public void Restart()
    {
        _pieces.Clear();
        _byOwner.Clear();
        _byChunk.Clear();
        _edges.Clear();
        _fused.Clear();
        _editedNodes.Clear();
        _editedSections.Clear();
        foreach (var id in network.SectionIds.Where(network.HasLiveSection))
        {
            var section = network.Section(id);
            Edit(id, section.Start, section.End);
        }
    }

    public RoadPieces All()
    {
        Refresh();

        return PartitionOf(_pieces.Values);
    }

    public RoadPieces InChunk(int chunk)
    {
        Refresh();

        return _byChunk.TryGetValue(chunk, out var keys) ? PartitionOf(keys.Select(key => _pieces[key])) : RoadPieces.Empty;
    }

    // The junctions of the edited nodes, as they were and as they are, and the strips of their roads are made again.
    // The far ends of those roads are looked at from the start: they always have to be, and working the pieces out is
    // what costs.
    // Where a junction cuts a road may change what is at its other end, or further on through the nodes of curves: what
    // is there is looked at too, step by step while something changes, and made again only if it is not the same.
    private void Refresh()
    {
        if (_editedNodes.Count == 0)
        {
            return;
        }

        var edited = WithTheirJunctions(_editedNodes);
        var isEdited = EditedOwners(edited);
        var looked = WithTheirJunctions(edited.Union(isEdited.SelectMany(NodesOf)));
        while (true)
        {
            var near = ReachedFrom(looked);
            var fresh = PiecesAround(near);
            var changed = OwnersAt(near).Union(isEdited)
                .Where(owner => isEdited.Contains(owner) || !IsTheSame(owner, fresh))
                .ToList();
            var further = changed.SelectMany(NodesOf).Where(node => !looked.Contains(node)).ToList();
            if (further.Count == 0)
            {
                changed.ForEach(owner => Replace(owner, fresh.GetValueOrDefault(owner) ?? []));
                break;
            }

            looked = WithTheirJunctions(looked.Union(further));
        }

        _editedNodes.Clear();
        _editedSections.Clear();
    }

    // Only looked up and walked in the order it was filled in.
    private HashSet<PieceOwner> EditedOwners(SortedSet<RoadNodeId> nodes) =>
        [.. _editedSections.Select(PieceOwner.Of), .. OwnersAt(nodes)];

    // What may have pieces at some nodes: their junctions, by any of their nodes, and their roads.
    private IEnumerable<PieceOwner> OwnersAt(SortedSet<RoadNodeId> nodes) => nodes.Select(PieceOwner.Of)
        .Concat(nodes.Where(_fused.ContainsKey).Select(node => PieceOwner.Of(_fused[node][0])))
        .Concat(RoadsAt(nodes).Select(PieceOwner.Of))
        .Distinct();

    private IEnumerable<RoadNodeId> NodesOf(PieceOwner owner)
    {
        if (owner.IsNode)
        {
            return [new(owner.Id)];
        }

        var id = new RoadSectionId(owner.Id);

        return network.HasLiveSection(id) ? [network.Section(id).Start, network.Section(id).End] : [];
    }

    // One step further than what is read of them, so that the junctions at the far ends of their roads are whole.
    private Dictionary<PieceOwner, DrawnPiece[]> PiecesAround(SortedSet<RoadNodeId> nodes)
    {
        Calculations++;
        var drawn = RoadPlanPieces.OfNetwork(network, [.. RoadsAt(ReachedFrom(nodes))], rules);

        return drawn.Pieces
            .Select(piece => new DrawnPiece(piece, [.. piece.Contour.Select(index => drawn.Vertices[index])]))
            .GroupBy(piece => PieceOwner.Of(piece.Piece))
            .ToDictionary(pieces => pieces.Key, pieces => pieces.ToArray());
    }

    private SortedSet<RoadSectionId> RoadsAt(IEnumerable<RoadNodeId> nodes) =>
        [.. nodes.SelectMany(node => RoadTerraformingRequest.SectionsEndingAt(network, node)).Select(road => road.Id)];

    // The nodes with all those they are or were fused with, whose new junctions are kept in mind.
    private SortedSet<RoadNodeId> WithTheirJunctions(IEnumerable<RoadNodeId> nodes)
    {
        SortedSet<RoadNodeId> together = [.. nodes.SelectMany(node => _fused.GetValueOrDefault(node) ?? [node])];
        var stops = together.Select(node => new RoadStop(RoadStopKind.ExistingNode, default, node.Value, null, false));
        var junctions = new PlanJunctionSet(network, rules, [.. stops], []).Junctions
            .Select(junction => junction.NodeIds.ToArray().Select(id => new RoadNodeId(id)).ToArray())
            .Where(members => members.Length > 1 && members.Any(together.Contains))
            .ToList();
        foreach (var node in together)
        {
            _fused.Remove(node);
        }

        foreach (var members in junctions)
        {
            together.UnionWith(members);
            Array.ForEach(members, node => _fused[node] = members);
        }

        return together;
    }

    // The nodes at the other end of the roads of some nodes, on through those of two branches, which may be nodes of
    // curves: a branch goes on through them.
    private SortedSet<RoadNodeId> ReachedFrom(SortedSet<RoadNodeId> nodes)
    {
        var reached = new SortedSet<RoadNodeId>(nodes);
        var open = new Queue<RoadNodeId>(nodes);
        while (open.TryDequeue(out var node))
        {
            foreach (var road in RoadTerraformingRequest.SectionsEndingAt(network, node))
            {
                var far = road.Start == node ? road.End : road.Start;
                if (reached.Add(far)
                    && RoadTerraformingRequest.BranchesAt(network, far).Count < CompoundJunction.FewestBranchesOfAJunction)
                {
                    open.Enqueue(far);
                }
            }
        }

        return reached;
    }

    private bool IsTheSame(PieceOwner owner, Dictionary<PieceOwner, DrawnPiece[]> fresh)
    {
        var (kept, now) = (_byOwner.GetValueOrDefault(owner) ?? [], fresh.GetValueOrDefault(owner) ?? []);

        return kept.Length == now.Length
            && kept.Zip(now).All(pair => pair.First.Key == pair.Second.Key && pair.First.Contour.SequenceEqual(pair.Second.Contour));
    }

    private void Replace(PieceOwner owner, DrawnPiece[] pieces)
    {
        if (_byOwner.Remove(owner, out var old))
        {
            Array.ForEach(old, Remove);
        }

        if (pieces.Length > 0)
        {
            _byOwner[owner] = pieces;
            Array.ForEach(pieces, Add);
            Remade += pieces.Length;
        }
    }

    private void Add(DrawnPiece piece)
    {
        _pieces.Add(piece.Key, piece);
        foreach (var edge in piece.Edges)
        {
            _edges[edge] = _edges.GetValueOrDefault(edge) + 1;
        }

        foreach (var chunk in ChunksOf(piece))
        {
            if (!_byChunk.TryGetValue(chunk, out var keys))
            {
                _byChunk[chunk] = keys = [];
            }

            keys.Add(piece.Key);
        }
    }

    private void Remove(DrawnPiece piece)
    {
        _pieces.Remove(piece.Key);
        foreach (var edge in piece.Edges)
        {
            if (--_edges[edge] == 0)
            {
                _edges.Remove(edge);
            }
        }

        foreach (var chunk in ChunksOf(piece))
        {
            _byChunk[chunk].Remove(piece.Key);
        }
    }

    // [PREGUNTA: aplicada la recomendada] Those its bounding box touches. A chunk includes its borders, so a box that
    // starts on one is in the chunk before it too, as in the index of the axes.
    private IEnumerable<int> ChunksOf(DrawnPiece piece)
    {
        var (minX, maxX) = (piece.Contour.Min(vertex => vertex.X), piece.Contour.Max(vertex => vertex.X));
        var (minZ, maxZ) = (piece.Contour.Min(vertex => vertex.Z), piece.Contour.Max(vertex => vertex.Z));
        var (west, east) = RoadNetwork.ChunkRange(minX - 1, maxX, network.ChunksX, network.ChunkSideMm);
        var (north, south) = RoadNetwork.ChunkRange(minZ - 1, maxZ, network.ChunksZ, network.ChunkSideMm);

        return Enumerable.Range(north, south - north + 1)
            .SelectMany(z => Enumerable.Range((z * network.ChunksX) + west, east - west + 1));
    }

    // Some of the pieces over their own list of vertices. An edge is on the border if no piece of the network, given or
    // not, has it the other way round.
    private RoadPieces PartitionOf(IEnumerable<DrawnPiece> pieces)
    {
        var vertices = new SharedVertexList();
        var listed = new List<RoadPiece>();
        var border = new List<RoadPieceEdge>();
        foreach (var piece in pieces)
        {
            var contour = vertices.Contour(piece.Contour);
            listed.Add(piece.Piece with { Contour = [.. contour] });
            border.AddRange(piece.Edges
                .Select((edge, i) => (edge, Indices: new RoadPieceEdge(contour[i], contour[(i + 1) % contour.Length])))
                .Where(pair => !_edges.ContainsKey((pair.edge.To, pair.edge.From)))
                .Select(pair => pair.Indices));
        }

        return new([.. vertices.ToArray()], [.. listed], [.. border]);
    }

    private readonly record struct PieceKey(RoadPieceKind Kind, long Id, int Index) : IComparable<PieceKey>
    {
        public int CompareTo(PieceKey other) => (Kind, Id, Index).CompareTo((other.Kind, other.Id, other.Index));
    }

    /// <summary>The node or the section whose pieces are made and taken away together.</summary>
    private readonly record struct PieceOwner(bool IsNode, long Id)
    {
        public static PieceOwner Of(RoadNodeId node) => new(true, node.Value);

        public static PieceOwner Of(RoadSectionId section) => new(false, section.Value);

        // The bends of a stroke are numbered from one; that of a node is zero.
        public static PieceOwner Of(RoadPiece piece) =>
            new(piece.Kind == RoadPieceKind.Junction || (piece.Kind == RoadPieceKind.Bend && piece.Index == 0), piece.Id);
    }

    /// <summary>A piece with its contour as positions, which no other piece renumbers.</summary>
    private sealed record DrawnPiece(RoadPiece Piece, Mm2[] Contour)
    {
        public PieceKey Key => new(Piece.Kind, Piece.Id, Piece.Index);

        public IEnumerable<(Mm2 From, Mm2 To)> Edges =>
            Contour.Select((from, i) => (from, Contour[(i + 1) % Contour.Length]));
    }
}
