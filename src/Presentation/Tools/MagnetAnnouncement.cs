using System;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Tools;

/// <summary>What the click on the point the magnet resolved will join (rule 11, "announcement before the click").</summary>
public enum MagnetJoin
{
    TJunction,
    Crossing,
    NodeJoin,
    Extend,
    CloseRing,
    CannotJoin,
    ZoomInToJoin,
}

/// <summary>The limits of a junction and the width of the road being drawn, as the evaluator takes them.</summary>
public sealed record MagnetJoinRules(JunctionLimits Limits, int WidthMm);

/// <summary>
/// The announcement next to the point the magnet stuck to (story 044): the join the click makes, the key of its text and,
/// when it cannot join, the key of why. The kind is also the icon: the view gives each kind its own (story 045).
/// </summary>
/// <param name="BranchesBefore">The branches of the node before the click; zero when the join is not at a node.</param>
/// <param name="BranchesAfter">The branches of the node after the click; zero when the join is not at a node.</param>
public sealed record MagnetAnnouncement(MagnetJoin Join, TextKey Text, TextKey? Reason, int BranchesBefore, int BranchesAfter)
{
    /// <summary>The values of <see cref="Text"/>: the branches before and after for a join to a node.</summary>
    public TextArguments Arguments => throw new NotImplementedException();

    /// <summary>The announcement for the resolved point and the stroke in progress; null when it joins nothing.</summary>
    /// <param name="network">The network of the last publication the view took; null before the first.</param>
    public static MagnetAnnouncement? Of(
        MagnetResult result, ToolPlan plan, PublishedRoadNetwork? network, MagnetJoinRules rules) =>
        throw new NotImplementedException();
}
