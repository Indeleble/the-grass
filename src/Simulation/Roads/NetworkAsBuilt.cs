using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>What a build adds to the network, in the order it adds it.</summary>
/// <param name="Nodes">Those the network does not have yet.</param>
/// <param name="Parts">Those of each section it cuts.</param>
/// <param name="Road">The sections of the new road.</param>
internal sealed record BuiltSections(
    IReadOnlyList<RoadNode> Nodes,
    IReadOnlyDictionary<RoadSectionId, IReadOnlyList<RoadSectionDraft>> Parts,
    IReadOnlyList<RoadSectionDraft> Road);

/// <summary>
/// The network as a build will leave it, before it changes: the roads beside the new one are planned again over it, so that
/// a build is checked with the very orders it asks for.
/// </summary>
internal sealed class NetworkAsBuilt : IRoadNetworkReader
{
    private readonly RoadNetwork _network;
    private readonly BuiltSections _built;
    private readonly long _firstAdded;
    private readonly List<(RoadSection Section, Mm2[] Axis)> _added = [];
    private readonly Dictionary<RoadSectionId, List<RoadSection>> _parts = [];

    public NetworkAsBuilt(RoadNetwork network, BuiltSections built)
    {
        (_network, _built) = (network, built);

        // The identifiers they will take.
        _firstAdded = network.SectionIds.Select(id => id.Value).DefaultIfEmpty().Max() + 1;
        foreach (var (cut, parts) in built.Parts.OrderBy(cut => cut.Key))
        {
            _parts[cut] = [.. parts.Select(part => Add(part, network.Section(cut).Condition))];
        }

        foreach (var section in built.Road)
        {
            Add(section, new(RoadSectionState.ConfirmedNotStarted, false, false));
        }
    }

    public IReadOnlyList<RoadSection> PartsOf(RoadSectionId cut) => _parts[cut];

    /// <summary>Whether the network does not have the section yet.</summary>
    public bool IsAdded(RoadSectionId id) => id.Value >= _firstAdded;

    public RoadNode Node(RoadNodeId id)
    {
        foreach (var node in _built.Nodes)
        {
            if (node.Id == id)
            {
                return node;
            }
        }

        return _network.Node(id);
    }

    public RoadSection Section(RoadSectionId id) => IsAdded(id) ? At(id).Section : _network.Section(id);

    public ReadOnlyMemory<Mm2> Axis(RoadSectionId id) => IsAdded(id) ? At(id).Axis : _network.Axis(id);

    // Those of the sections it adds are not worked out: only pieces and orders are planned over this network, and
    // neither reads them.
    public ReadOnlySpan<FootbridgePier> PiersOf(RoadSectionId id) => IsAdded(id) ? default : _network.PiersOf(id);

    // More than those in the box is allowed, and a build adds few.
    public IReadOnlyList<RoadSectionId> SectionsNear(Mm2 min, Mm2 max) =>
    [
        .. _network.SectionsNear(min, max).Where(id => !_parts.ContainsKey(id)),
        .. _added.Select(added => added.Section.Id),
    ];

    private (RoadSection Section, Mm2[] Axis) At(RoadSectionId id) => _added[(int)(id.Value - _firstAdded)];

    private RoadSection Add(RoadSectionDraft draft, RoadSectionCondition condition)
    {
        var section = new RoadSection(
            new(_firstAdded + _added.Count), draft.Road, draft.Start, draft.End, draft.TypeId, draft.WidthMm, draft.PlanMode,
            draft.ProfileMode, draft.Stroke, condition);
        _added.Add((section, [.. RoadPlanTopology.SampleAxis(draft.Stroke)]));
        return section;
    }
}
