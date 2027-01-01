using System.Collections.Generic;
using System.Numerics;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>The roads tool in Edit over a network drawn by hand. A point of the screen is that metre of the ground.</summary>
internal sealed class RoadEditScene
{
    private const int SpacingMm = 2_000;
    private const double RadiusPx = 8;

    /// <param name="reachM">How far from the camera a wall is pointed at.</param>
    public RoadEditScene(double reachM = double.PositiveInfinity)
    {
        Edit = new(Plan, Inbox);
        Sight = new(Edit, RoadEditNetwork.Footbridge);
        Walls = new(Inbox, new GridShape(64, 64, 16));
        Selector = new(
            new RoadToolSlot(Plan, Sight, Edit, Walls), new ToolPlan(SpacingMm), RoadToolInputTests.Profiles());
        Input = new(Selector, Sight, Edit, new RoadEditPicking(
            point => NoGround || Grazed is not null ? null : new Vector3(point.X, 0, point.Y),
            _ => MetresPerPixel,
            RadiusPx,
            SpacingMm,
            RoadEditNetwork.Footbridge))
        {
            Walls = new(Walls, Plan) { RayUnder = RayFromTheEye, GroundOn = FirstGround, ReachM = reachM },
        };
        Input.Refused += Refusals.Add;
        Selector.Select(ToolKind.Roads);
        Selector.SelectSubTool(2);
    }

    public RoadEditNetwork World { get; } = new();

    public ToolPlan Plan { get; } = new(SpacingMm);

    public RoadEditControllerTests.FakeInbox Inbox { get; } = new();

    public RoadEditController Edit { get; }

    public RoadEditSight Sight { get; }

    public WallDemolitionController Walls { get; }

    public ToolSelector Selector { get; }

    public RoadEditInput Input { get; }

    public List<string> Refusals { get; } = [];

    public double MetresPerPixel { get; set; } = 0.5;

    public bool NoGround { get; set; }

    /// <summary>A point of the ground the ray only grazes: it is not clicked on, but hides what is beyond.</summary>
    public Vector3? Grazed { get; set; }

    /// <summary>Where a tilted camera stands, in metres with the height on Y; with none there is no ray.</summary>
    public Vector3? Eye { get; set; }

    // From the eye through the metre of the ground that the point of the screen is.
    private CameraRay? RayFromTheEye(ScreenPoint point) => Eye is { } eye
        ? new CameraRay(eye, Vector3.Normalize(new Vector3(point.X, 0, point.Y) - eye))
        : null;

    private Vector3? FirstGround(CameraRay ray) =>
        Grazed ?? (NoGround ? null : ray.Origin - (ray.Direction * (ray.Origin.Y / ray.Direction.Y)));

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
