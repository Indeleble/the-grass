using System.Collections.Generic;
using System.Numerics;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Roads;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>The roads tool in Edit over a network drawn by hand. A point of the screen is that metre of the ground.</summary>
internal sealed class RoadEditScene
{
    private const int SpacingMm = 2_000;
    private const double RadiusPx = 8;

    public RoadEditScene()
    {
        Edit = new(Plan, Inbox, RoadEditNetwork.Footbridge);
        Sight = new(Edit);
        Selector = new(new RoadToolSlot(Plan, Sight, Edit), new ToolPlan(SpacingMm), RoadToolInputTests.Profiles());
        Input = new(Selector, Sight, Edit, new RoadEditPicking(
            point => NoGround ? null : new Vector3(point.X, 0, point.Y),
            _ => MetresPerPixel,
            RadiusPx,
            SpacingMm,
            RoadEditNetwork.Footbridge));
        Input.Refused += Refusals.Add;
        Selector.Select(ToolKind.Roads);
        Selector.SelectSubTool(2);
    }

    public RoadEditNetwork World { get; } = new();

    public ToolPlan Plan { get; } = new(SpacingMm);

    public RoadEditControllerTests.FakeInbox Inbox { get; } = new();

    public RoadEditController Edit { get; }

    public RoadEditSight Sight { get; }

    public ToolSelector Selector { get; }

    public RoadEditInput Input { get; }

    public List<TextKey> Refusals { get; } = [];

    public double MetresPerPixel { get; set; } = 0.5;

    public bool NoGround { get; set; }

    /// <summary>A built section 20 m long, along z = 50, with the middle at x = 40.</summary>
    public RoadSectionId Road()
    {
        var section = World.Built(World.Node(30, 50), World.Node(50, 50));
        Publish();
        return section;
    }

    /// <summary>The tee of <see cref="RoadEditNetwork.Tee"/> at (50, 50), published.</summary>
    public (RoadNodeId Centre, RoadSectionId West, RoadSectionId East, RoadSectionId South) Tee()
    {
        var tee = World.Tee();
        Publish();
        return tee;
    }

    public void Publish() => World.Publish((publication, network) =>
    {
        Edit.PublicationApplied(publication, network);
        Sight.Take(network);
    });
}
