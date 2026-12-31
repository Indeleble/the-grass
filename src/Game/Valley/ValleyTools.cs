using System;
using System.Collections.Generic;
using TheGrass.Content;
using TheGrass.Game.Input;
using TheGrass.Game.Text;
using TheGrass.Game.Tools;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;

namespace TheGrass.Game.Valley;

/// <summary>The tools once mounted: the session of each frame of the roads, the marks of its plan, the feed of the
/// terrain, what is shown of its plan, the trench's and the wall's, the ground a wall is drawn against
/// and what marks built walls.</summary>
internal sealed record MountedTools(
    RoadToolSession Session, PlanMarkModel Marks, TerrainToolFeed Terrain, TrenchSight Sight, WallSight Walls,
    WallGround WallGround, WallDemolitionController Demolition);

/// <summary>
/// Mounts the drawing tools of the valley (story 097): their plans, feeds and selector on construction, then what their
/// nodes read once the camera knows the ground. Composition only (ADR-0029): no rules and nothing per frame.
/// </summary>
internal sealed class ValleyTools
{
    // Universal unit conversion.
    private const float MillimetresPerMetre = 1000f;

    private readonly HostedGame _game;
    private readonly CameraNode _camera;
    private readonly GameTexts _texts;
    private readonly ToolSelectorBar _toolBar;
    private readonly PreviewWorker _worker;
    private readonly RoadMagnetNetworkTap _networkTap;
    private readonly ConvertedControls _controls;
    private readonly RoadEditController _edit;
    private readonly RoadEditSight _editSight;
    private readonly WallDemolitionController _walls;
    private readonly int? _footbridgeTypeId;
    private readonly TerrainTool _terrain;
    private readonly TerrainToolFeed _terrainFeed;
    private readonly ToolPlan _ditchPlan;
    private readonly DitchToolFeed _ditchFeed;
    // Set on mounting, before any click can ask the height of the ground.
    private TerrainHeightSampler? _ground;

    /// <param name="worker">Runs the queries of both plans; whoever owns it disposes of it.</param>
    public ValleyTools(HostedGame game, CameraNode camera, GameTexts texts, ToolSelectorBar toolBar, PreviewWorker worker)
    {
        _game = game;
        _camera = camera;
        _texts = texts;
        _toolBar = toolBar;
        _worker = worker;
        RoadsPlan = new ToolPlan(game.Session.RoadPlanning.Rules.MinNodeSpacingMm);

        // The valley takes the publications through the tool, built first so that its replica gets the full snapshot;
        // the magnet reads the network of each one on the way (story 045).
        _networkTap = new RoadMagnetNetworkTap(
            new BetweenStepsView(game.Session.View, game.Runner, game.Session.World, () => game.Clock.Readout.IsPaused));
        _controls = ControlsDataConversion.Convert(BaseGameContent.Controls(game.Content));
        var terrainPlan = new ToolPlan(BaseGameContent.DrawingTool(game.Content).MinTerrainPointSpacingMm);
        _footbridgeTypeId = game.Session.RoadPlanning.Rules.Footbridge?.TypeId;

        // The slot of the selector, the feed and what is drawn share one controller of the marks (stories 140 and 145).
        _edit = new RoadEditController(RoadsPlan, game.Session.PlayerInbox);
        _editSight = new RoadEditSight(_edit, _footbridgeTypeId);
        // Demolishing walls is of Edit too (story 157-2).
        _walls = new WallDemolitionController(game.Session.PlayerInbox, game.RoadWorld.Shape);
        // The spacing of the terrain strokes: the ditches have no value of their own in data/ and are drawn at the same
        // scale. A point closer than that to the one before is not placed.
        _ditchPlan = new ToolPlan(BaseGameContent.DrawingTool(game.Content).MinTerrainPointSpacingMm);
        Selector = ToolSelectorOf(new RoadToolSlot(RoadsPlan, _editSight, _edit, _walls), terrainPlan);
        var trench = TrenchOptionsOf(terrainPlan);
        var capture = CaptureBuilderOf();

        // The terrain feed goes under the roads one, which applies each publication to the capture both share.
        var options = Selector.Options(ToolKind.Terrain);
        _terrain = new TerrainTool(terrainPlan, trench, options)
        {
            Fill = FillOptionsOf(terrainPlan, options),
            Wall = WallOptionsOf(terrainPlan, options),
        };
        // The ditch feed goes under the terrain one, as that one does under the roads one.
        _ditchFeed = DitchToolFeedOf(capture);
        _terrainFeed = TerrainToolFeedOf(capture);
        RoadsFeed = RoadToolFeedOf(capture);
        LayFootbridges();
    }

    public ToolSelector Selector { get; }

    public ToolPlan RoadsPlan { get; }

    /// <summary>The one view of the game the valley takes its publications from.</summary>
    public RoadToolFeed RoadsFeed { get; }

    // Never unsubscribed: the adapter is a child of the valley and leaves the tree with it.
    public void OpenByKey(GodotInputAdapter input, DialogInputGuard dialogGuard)
    {
        var keys = KeyResolver();
        input.KeyPressed += press =>
            Selector.OpenByKey(keys, press, keyboardTaken: input.TextFieldHasFocus || dialogGuard.Blocks);
    }

    /// <summary>
    /// Attaches the three nodes of the tools and adds that of the ditches next to the terrain one. The caller closes
    /// the marks it gets back.
    /// </summary>
    public MountedTools Mount(
        TerrainHeightSampler ground, DialogInputGuard dialogGuard,
        RoadToolNode roadNode, RoadEditNode editNode, TerrainToolNode terrainNode)
    {
        var magnet = RoadMagnetSetupOf();
        // The ghost bends with the same curves as the click (story tools 051c): the node has them already.
        var road = RoadToolSetupOf(ground, magnet, roadNode.Curves);
        roadNode.Attach(road);
        roadNode.DialogGuard = dialogGuard;
        editNode.Attach(RoadEditSetupOf(road));
        editNode.DialogGuard = dialogGuard;
        var session = new RoadToolSession(RoadsFeed, Selector, roadNode, editNode, _toolBar.Panel);
        _ground = ground;
        // The sampler answers both: asked at the centre of a cell it gives the ground of the cell.
        var wallGround = new WallGround(ground.HeightAt, ground.HeightAt);
        var terrain = TerrainToolSetupOf(ground, wallGround);
        terrainNode.Attach(terrain);
        terrainNode.DialogGuard = dialogGuard;
        var ditchNode = new DitchToolNode { Name = "DitchTool" };
        terrainNode.AddSibling(ditchNode);
        ditchNode.Attach(DitchToolSetupOf(ground));
        ditchNode.DialogGuard = dialogGuard;
        return new MountedTools(
            session, road.Marks, _terrainFeed, terrain.Sight, terrain.Walls, wallGround, _walls);
    }

    private ActionResolver KeyResolver() => new(_controls.Catalogue, _controls.Bindings, _controls.MovementKeys);

    private CaptureBuilder CaptureBuilderOf()
    {
        var region = BaseGameContent.ToolRegion(_game.Content);
        return new CaptureBuilder(_game.RoadWorld.Shape, region.MarginChunks, region.ColumnFillDepths)
        {
            Water = () => _game.Session.WaterGround(),
        };
    }

    // The replica of the tool's region is as deep and as wide as the publisher of the terrain makes it (data/). The
    // queries of the plan run in the worker of the valley. In a pause, a region the tool declares is published between
    // steps, without waiting for a step (story 018): that is the view the tap wraps. The roads feed reads through the
    // terrain one, not from the tap: without that link the terrain tool never gets a publication.
    private RoadToolFeed RoadToolFeedOf(CaptureBuilder capture)
    {
        var world = _game.RoadWorld with { NewExecutor = () => new ThreadPreviewExecutor(_worker) };
        var controller = new RoadPlanController(RoadsPlan, capture, new OrderTracker(_game.Session.PlayerInbox), world);
        return new RoadToolFeed(_terrainFeed, capture, controller, _edit, () => Selector.ActiveSubTool)
        {
            Walls = _walls,
        };
    }

    // Each tool keeps its own plan; the profiles are those of the controls of data/ (story 010).
    private ToolSelector ToolSelectorOf(RoadToolSlot roads, ToolPlan terrainPlan) =>
        new(roads, terrainPlan, _controls.Catalogue.Profiles, _ditchPlan);

    // The ends start as the drawing tools data say, over the relief as it is drawn (story 110b).
    private void LayFootbridges() => RoadsPlan.LayFootbridges(FootbridgeDrawing.Over(
        () => Selector.ActiveSubTool == SubTool.Footbridge,
        BaseGameContent.DrawingTool(_game.Content).DefaultFootbridgeEndHeightM,
        point => _ground!.HeightAt(new WorldPoint(point.X / MillimetresPerMetre, point.Z / MillimetresPerMetre))));

    // The limits and first values of the trench are those of the drawing tools data (story 088a).
    private TrenchOptions TrenchOptionsOf(ToolPlan plan)
    {
        var drawing = BaseGameContent.DrawingTool(_game.Content);
        return new TrenchOptions(plan, new TrenchLimits(
            drawing.MinStrokeWidthM, drawing.MaxStrokeWidthM, drawing.StrokeWidthStepM, drawing.DefaultTrenchWidthM,
            drawing.HeightStepM, drawing.DefaultTrenchDepthM, drawing.MaxTrenchDepthM));
    }

    // The step of the level, the least area and the least width of a stroke are those of the drawing tools data.
    private FillOptions FillOptionsOf(ToolPlan plan, ToolOptions options)
    {
        var drawing = BaseGameContent.DrawingTool(_game.Content);
        var limits = new FillLimits(drawing.HeightStepM, drawing.MinAreaM2, drawing.MinStrokeWidthM);

        // The point is a type of the simulation, which Game does not name: it is only read, as the delegate gives it.
        return new FillOptions(
            plan,
            limits,
            point => _ground!.HeightAt(new WorldPoint(point.X / MillimetresPerMetre, point.Z / MillimetresPerMetre)),
            () => options.SubTool);
    }

    // The wall is raised by the step of the drawing tools data, built of their material (story 088d2).
    private WallOptions WallOptionsOf(ToolPlan plan, ToolOptions options)
    {
        var wall = BaseGameContent.ToolWall(_game.Content);
        var limits = new WallLimits(
            BaseGameContent.DrawingTool(_game.Content).HeightStepM, wall.Material, wall.MaxHeightM);
        return new WallOptions(plan, limits, () => options.SubTool);
    }

    private TerrainToolFeed TerrainToolFeedOf(CaptureBuilder capture)
    {
        var planning = _game.Session.RoadPlanning;
        var world = new TerrainToolWorld(
            planning.Terraforming, planning.ReadersOf, planning.Shape, planning.MaxBatterWidthM)
        {
            NewExecutor = () => new ThreadPreviewExecutor(_worker),
        };
        var orders = new OrderTracker(_game.Session.PlayerInbox);
        return new TerrainToolFeed(_ditchFeed, new TerrainPlanController(_terrain, capture, orders, world));
    }

    // The limits of a ditch are those of its type, and the steps of its options those of the drawing tools data.
    private DitchToolFeed DitchToolFeedOf(CaptureBuilder capture)
    {
        var ditch = BaseGameContent.ToolDitch(_game.Content);
        var drawing = BaseGameContent.DrawingTool(_game.Content);
        var options = new DitchOptions(
            _ditchPlan,
            DitchPlanController.LimitsOf(ditch.Types.Get(ditch.TypeId)),
            new DitchSteps(
                drawing.DitchWidthStepM, drawing.DitchDepthStepM, drawing.DitchIntakeStepM,
                drawing.DitchSlopeStepMPerM, drawing.MaxDitchSlopeMPerM));
        var shape = _game.RoadWorld.Shape;
        var world = new DitchToolWorld(ditch.EvaluatorWith(_game.Session.RoadPlanning.Rules), shape)
        {
            NewExecutor = () => new ThreadPreviewExecutor(_worker),
        };
        var controller = new DitchPlanController(
            new DitchTool(_ditchPlan, options, ditch.TypeId), capture,
            new OrderTracker(_game.Session.PlayerInbox), world);
        return new DitchToolFeed(_networkTap, controller, shape);
    }

    private DitchToolSetup DitchToolSetupOf(TerrainHeightSampler ground)
    {
        var layout = _game.TerrainLayout;
        var camera = CameraDataConversion.SettingsOf(BaseGameContent.Camera(_game.Content));
        return new DitchToolSetup(
            _camera, new TerrainPicker(ground, layout, camera.MinGrazingAngleDeg), camera.ViewDistanceM, Selector,
            _ditchPlan, _ditchFeed, _toolBar.Panel, ground, (float)layout.CellSideMetres, _worker, PlanViewOf());
    }

    private TerrainToolSetup TerrainToolSetupOf(TerrainHeightSampler ground, WallGround wallGround)
    {
        var layout = _game.TerrainLayout;
        var camera = CameraDataConversion.SettingsOf(BaseGameContent.Camera(_game.Content));
        var quantities = new QuantityFormatter(
            _texts.Catalogue, _texts.Startup.Metadata, new HashSet<string>(StringComparer.Ordinal) { "m" });
        var sight = new TrenchSight(Selector, _game.RoadWorld.Shape, _terrain, _texts.Catalogue, quantities);
        var walls = new WallSight(Selector, _terrain, wallGround);
        return new TerrainToolSetup(
            _camera, new TerrainPicker(ground, layout, camera.MinGrazingAngleDeg), camera.ViewDistanceM, Selector,
            _terrain.Plan, new TerrainToolKeys(Selector, _terrain), sight, walls, ground, (float)layout.CellSideMetres,
            _worker,
            KeyResolver(), _toolBar.Panel, _terrainFeed,
            _toolBar.Panel, PlanViewOf(), BaseGameContent.DrawingTool(_game.Content).TrenchView);
    }

    private PlanViewParameters PlanViewOf() => BaseGameContent.DrawingTool(_game.Content).PlanView;

    // The values of the drawing tools data are copied into the parameters of Presentation, which does not reference the
    // content (story 042); the announcement uses the width of the dirt road the plan is drawn with (story 040).
    private RoadMagnetSetup RoadMagnetSetupOf()
    {
        var drawing = BaseGameContent.DrawingTool(_game.Content);
        var rules = _game.Session.RoadPlanning.Rules;
        var parameters = new RoadMagnetParameters(
            drawing.SnapDistancePx, drawing.MaxSnapDistanceM, drawing.MaxLayoutMPerPx, rules.MinNodeSpacingMm);
        return new RoadMagnetSetup(
            parameters,
            () => _networkTap.Network,
            new MagnetJoinRules(rules.JunctionLimits, rules.Types[0].MinWidthMm),
            KeyResolver());
    }

    // The plan is drawn with the pieces the rules of the roads cut it into (story 040), split at the side of a cell.
    private RoadToolSetup RoadToolSetupOf(TerrainHeightSampler ground, RoadMagnetSetup magnet, RoadCurves? curves)
    {
        var layout = _game.TerrainLayout;
        var camera = CameraDataConversion.SettingsOf(BaseGameContent.Camera(_game.Content));
        var picker = new TerrainPicker(ground, layout, camera.MinGrazingAngleDeg);
        var marks = new PlanMarkModel(RoadsPlan, _game.Session.RoadPlanning.Rules, _worker, Selector)
        {
            Curves = curves,
        };
        return new RoadToolSetup(
            _camera, picker, camera.ViewDistanceM, Selector, RoadsPlan, ground, marks, (float)layout.CellSideMetres,
            _worker, magnet, PlanViewOf(), BaseGameContent.DrawingTool(_game.Content).MagnetView,
            BaseGameContent.DrawingTool(_game.Content).TrenchView,
            () => _edit.Marked.Count > 0 || _walls.Marked.Count > 0);
    }

    // Edit points with the camera, the ground and the network of the roads tool, and its keys with the same resolver.
    private RoadEditSetup RoadEditSetupOf(RoadToolSetup tool)
    {
        var picking = new RoadEditPicking(
            point => CursorGround.Under(tool.Camera, tool.Picker, tool.ReachM, point),
            world => RoadToolNode.MetresPerPixelAt(tool.Camera, world),
            BaseGameContent.DrawingTool(_game.Content).MinSelectionRadiusPx,
            _game.Session.RoadPlanning.Rules.MinNodeSpacingMm,
            _footbridgeTypeId);
        var input = new RoadEditInput(tool.Selector, _editSight, _edit, picking)
        {
            Walls = new(_walls, RoadsPlan),
        };
        return new RoadEditSetup(
            input, _editSight, new RoadEditReason(tool.Selector, tool.Plan, _edit, input), tool.Selector,
            tool.Magnet.Network, tool.Magnet.Resolver, tool.Ground, new RoadShapePieces(_game.RoadWorld.Shape),
            tool.SampleStepM, tool.Look, tool.TextLook);
    }
}
