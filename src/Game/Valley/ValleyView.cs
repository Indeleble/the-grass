using System;
using System.Collections.Generic;
using Godot;
using TheGrass.Content;
using TheGrass.Game.Input;
using TheGrass.Game.Terrain;
using TheGrass.Game.Text;
using TheGrass.Game.Tools;
using TheGrass.Game.Water;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;

namespace TheGrass.Game.Valley;

/// <summary>
/// The valley on screen (story 019a): once the game exists, builds the generated terrain and hands the camera its ground. The
/// window answers before that. No rules here: <see cref="ValleyTerrainFeed"/> does the work once per frame.
/// </summary>
public partial class ValleyView : Node3D
{
    // Technical value: the side of a drawn region (ADR-0017 D1; the measured one, 2 × 2 regions for the real map).
    private const int RegionSizeCells = 1024;

    // Technical value: where the scene of the selector lives in the project.
    private const string ToolBarScene = "res://Tools/ToolSelectorBar.tscn";

    private Terrain3DView _terrain = null!;
    private CameraNode _camera = null!;
    private SessionHost _host = null!;
    private TerrainUploader? _uploader;
    private ValleyTerrainFeed? _feed;
    private UploadFocus _focus;
    private ValleyFrameProbe? _probe;
    private GameTexts _texts = null!;
    private ClockLabel _clockLabel = null!;
    private ToolSelectorBar _toolBar = null!;
    private RoadToolNode _roadTool = null!;
    private RoadEditNode _roadEdit = null!;
    private RoadToolSession? _roadSession;
    private TerrainToolNode _terrainTool = null!;
    private PreviewWorker? _previewWorker;
    private PlanMarkModel? _planMarks;
    private WaterSurfaceView _water = null!;
    private Action? _attachWater;
    private Func<MapSkirt>? _skirtSource;
    private MapSkirt? _skirt;
    private SkirtStaleness? _skirtStaleness;
    private ViewMirror? _mirror;
#if TOOLS
    private RoadScenarioRunner? _scenarios;
    private Action? _writeRoadSample;
#endif

    public override void _Ready()
    {
        _terrain = GetNode<Terrain3DView>("Terrain");
        _camera = GetNode<CameraNode>("Camera");
        _water = GetNode<WaterSurfaceView>("Water");
        _host = GetNode<SessionHost>("/root/SessionHost");
        _texts = GetNode<GameTexts>("/root/Texts");
        _clockLabel = new ClockLabel();
        AddChild(_clockLabel);

        // The selector sits at the bottom edge, centred: the corner at the top left is the clock's.
        _roadTool = new RoadToolNode();
        AddChild(_roadTool);
        _roadEdit = new RoadEditNode();
        AddChild(_roadEdit);
        _terrainTool = new TerrainToolNode();
        AddChild(_terrainTool);
        _toolBar = GD.Load<PackedScene>(ToolBarScene).Instantiate<ToolSelectorBar>();
        var ui = new CanvasLayer();
        ui.AddChild(_toolBar);
        AddChild(ui);

        // Only the command line creates the probe of the frame budget (story 019c); without it there is none.
        if (ValleyFrameProbe.IsRequested())
        {
            _probe = new ValleyFrameProbe(() => _camera.GlobalPosition.Y, _camera.ProbeKey);
        }
#if TOOLS

        // Only the command line runs the visual check of the roads (story 064), and only in editor and Debug builds.
        if (RoadScenarioRunner.IsRequested())
        {
            _scenarios = new RoadScenarioRunner();
            AddChild(_scenarios);
        }
#endif
    }

    public override void _Process(double delta)
    {
        if (_feed is null)
        {
            // The window answers while the valley is generated off the main thread.
            if (_host.Game is { } game)
            {
                Start(game);
            }

            return;
        }

        // The order of the two _Process is not fixed: the focus may lag the camera by a frame, which is harmless
        // because it only orders the uploads.
        _focus = _camera.UploadFocus;
        var uploaded = _feed.Frame(in _focus);
        BuildSkirt();
        ShowTheWater();
#if TOOLS
        // The sample of the road field goes in once the terrain it is painted on is built (story 023b-2).
        if (_writeRoadSample is not null && _feed.Built)
        {
            _writeRoadSample();
            _writeRoadSample = null;
        }
#endif
        _roadSession?.Frame();
        _terrainTool.Frame();
        if (_probe is not null && _feed.Built && _probe.Frame(uploaded))
        {
            GetTree().Quit();
        }
    }

    public override void _ExitTree()
    {
        if (_mirror is not null)
        {
            _mirror.ChunkApplied -= _skirtStaleness!.Mark;
        }

        _uploader?.Dispose();
        _skirt?.Dispose();
        _probe?.Dispose();

        // The worker of the plan is the game's (story 063): its lanes are closed and its thread stops with it.
        _planMarks?.Close();
        _previewWorker?.Dispose();
    }

    private void Start(HostedGame game)
    {
        var layout = game.TerrainLayout;
        var mirror = ValleyTerrainFeed.NewMirror(layout, out var relief, out var substrate);
        var view = BaseGameContent.TerrainView(game.Content);
        var limits = new UploadLimits(
            view.RegionsPerFrameMax,
            view.UploadsPerFrameMax,
            view.ColourMipmapIntervalFrames,
            view.ColourMipmapRegionsPerFrameMax);
        var colours = new TerrainColourFeed(
            substrate, SubstratePaletteConversion.PaletteOf(view, game.Session.SubstrateIds), _terrain);

        var roads = TerrainRoadBinding.SourceFrom(view, layout);
        var source = new TerrainBuildSource(layout, relief, RegionSizeCells) { Colours = colours, Roads = roads };
#if TOOLS
        if (RoadFieldSampleTiles.IsRequested())
        {
            _writeRoadSample = () =>
            {
                var chunks = RoadFieldSampleTiles.Write(_terrain, roads, layout, colours, game.Session.SubstrateIds);
                if (RoadFieldSampleTiles.GpuMeter.IsRequested())
                {
                    var meter = new RoadFieldSampleTiles.GpuMeter();
                    meter.Attach(_terrain, chunks);
                    AddChild(meter);
                }
            };
        }
#endif

        _uploader = new TerrainUploader(_terrain, mirror, source, limits);
        _mirror = mirror;
        _skirtStaleness = new SkirtStaleness(layout);
        mirror.ChunkApplied += _skirtStaleness.Mark;
        var water = new WaterCeilingMirror(layout);
        var roadsPlan = new ToolPlan(game.Session.RoadPlanning.Rules.MinNodeSpacingMm);
        _previewWorker = new PreviewWorker();

        // The valley takes the publications through the tool, built first so that its replica gets the full snapshot;
        // the magnet reads the network of each one on the way (story 045).
        var networkTap = new RoadMagnetNetworkTap(
            new BetweenStepsView(game.Session.View, game.Runner, game.Session.World, () => game.Clock.Readout.IsPaused));
        var controls = ControlsDataConversion.Convert(BaseGameContent.Controls(game.Content));
        var terrainPlan = new ToolPlan(BaseGameContent.DrawingTool(game.Content).MinTerrainPointSpacingMm);
        var footbridge = game.Session.RoadPlanning.Rules.Footbridge?.TypeId;

        // The slot of the selector, the feed and what is drawn share one controller of the marks (stories 140 and 145).
        var edit = new RoadEditController(roadsPlan, game.Session.PlayerInbox, footbridge);
        var editSight = new RoadEditSight(edit);
        var selector = ToolSelectorOf(new RoadToolSlot(roadsPlan, editSight, edit), terrainPlan, controls);
        var trench = TrenchOptionsOf(game, terrainPlan);
        var capture = CaptureBuilderOf(game);

        // The terrain feed goes under the roads one, which applies each publication to the capture both share.
        var terrain = new TerrainTool(terrainPlan, trench, selector.Options(ToolKind.Terrain));
        var terrainFeed = TerrainToolFeedOf(game, terrain, _previewWorker, networkTap, capture);
        var roadsFeed = RoadToolFeedOf(game, roadsPlan, _previewWorker, terrainFeed, capture, edit, () => selector.ActiveSubTool);
        var roadField = new ValleyRoadField(roads.Field, layout, view.RoadTilesPerFrameMax, _terrain);
        var draw = new UploaderDraw(_uploader, () => _probe?.OwnsTheTerrainUploads ?? false);
        _feed = new ValleyTerrainFeed(roadsFeed, mirror, draw, water, roadField);

        var side = layout.WidthCells * layout.CellSideMetres;
        _focus = new UploadFocus(new WorldPoint(side / 2, side / 2), new WorldPoint(0, 0), new WorldPoint(side, side));
        _camera.Attach(new TerrainHeightSampler(relief, layout), water, layout, game);
        _clockLabel.Attach(game.Clock, _texts.Catalogue);
        _toolBar.Attach(selector, _texts.Catalogue);
        _camera.ActiveProfile = () => selector.ActiveProfile;
        // With the dialog of discarding open only its own input acts: "back" closes it, Enter accepts it and no
        // key reaches the camera, the clock or the magnet (rule 15).
        var dialogGuard = new DialogInputGuard(_toolBar.Panel, selector.Back);
        _camera.BackRequested += dialogGuard.Back;
        _camera.DialogGuard = dialogGuard;
        OpenToolsByKey(selector, controls, dialogGuard);
        var ground = new TerrainHeightSampler(relief, layout);
        var palette = SubstratePaletteConversion.PaletteOf(view, game.Session.SubstrateIds);
        var viewDistance = (float)CameraDataConversion.SettingsOf(BaseGameContent.Camera(game.Content)).ViewDistanceM;
        var drawn = new MapSkirt.DrawnCells(
            RegionsToCover(layout.WidthCells) * RegionSizeCells, RegionsToCover(layout.HeightCells) * RegionSizeCells);
        _skirtSource = () => MapSkirt.Create(ground, substrate, palette, layout, drawn, viewDistance);
        _attachWater = () => _water.Attach(layout, ground, BaseGameContent.WaterView(game.Content));
        var magnet = RoadMagnetSetupOf(game, controls, () => networkTap.Network);
        var roadTool = RoadToolSetupOf(game, ground, selector, roadsPlan, magnet, () => edit.Marked.Count > 0);
        _roadTool.Attach(roadTool);
        _roadTool.DialogGuard = dialogGuard;
        _roadEdit.Attach(RoadEditSetupOf(game, roadTool, editSight, edit, footbridge));
        _roadEdit.DialogGuard = dialogGuard;
        _roadSession = new RoadToolSession(roadsFeed, selector, _roadTool, _roadEdit, _toolBar.Panel);
        _terrainTool.Attach(TerrainToolSetupOf(game, ground, selector, terrain, terrainFeed, controls));
        _terrainTool.DialogGuard = dialogGuard;
        _probe?.Attach(ProbeSetupOf(view, limits, source, colours));
#if TOOLS
        var feed = _feed;
        _scenarios?.Attach(new RoadScenarioSetup(game, _camera, ground, selector, roadsPlan, roadsFeed, roadTool.Marks, () => feed.Built));
#endif
    }

    // Never unsubscribed: the adapter is a child of the valley and leaves the tree with it.
    private void OpenToolsByKey(ToolSelector selector, ConvertedControls controls, DialogInputGuard dialogGuard)
    {
        var input = GetNode<GodotInputAdapter>("Input");
        var keys = new ActionResolver(controls.Catalogue, controls.Bindings, controls.MovementKeys);
        input.KeyPressed += press =>
            selector.OpenByKey(keys, press, keyboardTaken: input.TextFieldHasFocus || dialogGuard.Blocks);
    }

    // The blocks of the water are bounded by the ground, so they wait for it; the texture is asked for every frame, so
    // the water is drawn without a step and follows another game or a load (CA-H026-9).
    private void ShowTheWater()
    {
        if (_attachWater is not null && _feed!.Built)
        {
            _attachWater();
            _attachWater = null;
        }

        _water.Show(_host.WaterSurface);
    }

    private static int RegionsToCover(int cells) => (cells + RegionSizeCells - 1) / RegionSizeCells;

    // The skirt copies the edge cells of the replica out to the view distance: once the terrain is built, and again when
    // those cells change. The first build takes the mark left by the full snapshot with it.
    private void BuildSkirt()
    {
        if (!_feed!.Built)
        {
            return;
        }

        var stale = _skirtStaleness!.TakeStale();
        if (_skirt is null)
        {
            _skirt = _skirtSource!();
            AddChild(_skirt.Node);
        }
        else if (stale)
        {
            _skirt.Rebuild();
        }
    }

    private static CaptureBuilder CaptureBuilderOf(HostedGame game)
    {
        var region = BaseGameContent.ToolRegion(game.Content);
        return new CaptureBuilder(game.RoadWorld.Shape, region.MarginChunks, region.ColumnFillDepths);
    }

    // The replica of the tool's region is as deep and as wide as the publisher of the terrain makes it (data/). The
    // queries of the plan run in the worker of the valley. In a pause, a region the tool declares is published between
    // steps, without waiting for a step (story 018): that is the view the tap wraps.
    private static RoadToolFeed RoadToolFeedOf(
        HostedGame game, ToolPlan plan, PreviewWorker worker, ISimulationView view, CaptureBuilder capture,
        RoadEditController edit, Func<SubTool?> activeSubTool)
    {
        var world = game.RoadWorld with { NewExecutor = () => new ThreadPreviewExecutor(worker) };
        var controller = new RoadPlanController(plan, capture, new OrderTracker(game.Session.PlayerInbox), world);
        return new RoadToolFeed(view, capture, controller, edit, activeSubTool);
    }

    // Each tool keeps its own plan; the profiles are those of the controls of data/ (story 010).
    private static ToolSelector ToolSelectorOf(RoadToolSlot roads, ToolPlan terrainPlan, ConvertedControls controls) =>
        new(roads, terrainPlan, controls.Catalogue.Profiles);

    // The limits and first values of the trench are those of the drawing tools data (story 088a).
    private static TrenchOptions TrenchOptionsOf(HostedGame game, ToolPlan plan)
    {
        var drawing = BaseGameContent.DrawingTool(game.Content);
        return new TrenchOptions(plan, new TrenchLimits(
            drawing.MinStrokeWidthM, drawing.MaxStrokeWidthM, drawing.StrokeWidthStepM, drawing.DefaultTrenchWidthM,
            drawing.HeightStepM, drawing.DefaultTrenchDepthM, drawing.MaxTrenchDepthM));
    }

    private static TerrainToolFeed TerrainToolFeedOf(
        HostedGame game, TerrainTool tool, PreviewWorker worker, ISimulationView view, CaptureBuilder capture)
    {
        var planning = game.Session.RoadPlanning;
        var world = new TerrainToolWorld(
            planning.Terraforming, planning.ReadersOf, planning.Shape, planning.MaxBatterWidthM)
        {
            NewExecutor = () => new ThreadPreviewExecutor(worker),
        };
        var orders = new OrderTracker(game.Session.PlayerInbox);
        return new TerrainToolFeed(view, new TerrainPlanController(tool, capture, orders, world));
    }

    private TerrainToolSetup TerrainToolSetupOf(
        HostedGame game, TerrainHeightSampler ground, ToolSelector selector, TerrainTool tool, TerrainToolFeed feed,
        ConvertedControls controls)
    {
        var layout = game.TerrainLayout;
        var camera = CameraDataConversion.SettingsOf(BaseGameContent.Camera(game.Content));
        var quantities = new QuantityFormatter(
            _texts.Catalogue, _texts.Startup.Metadata, new HashSet<string>(StringComparer.Ordinal) { "m" });
        var sight = new TrenchSight(selector, game.RoadWorld.Shape, tool, _texts.Catalogue, quantities);
        return new TerrainToolSetup(
            _camera, new TerrainPicker(ground, layout, camera.MinGrazingAngleDeg), camera.ViewDistanceM, selector,
            tool.Plan, tool.Trench, sight, ground, (float)layout.CellSideMetres, _previewWorker!,
            new ActionResolver(controls.Catalogue, controls.Bindings, controls.MovementKeys), _toolBar.Panel, feed,
            _toolBar.Panel, PlanViewOf(game), BaseGameContent.DrawingTool(game.Content).TrenchView);
    }

    private static PlanViewParameters PlanViewOf(HostedGame game) => BaseGameContent.DrawingTool(game.Content).PlanView;

    // The values of the drawing tools data are copied into the parameters of Presentation, which does not reference the
    // content (story 042); the announcement uses the width of the dirt road the plan is drawn with (story 040).
    private static RoadMagnetSetup RoadMagnetSetupOf(
        HostedGame game, ConvertedControls controls, Func<PublishedRoadNetwork?> network)
    {
        var drawing = BaseGameContent.DrawingTool(game.Content);
        var rules = game.Session.RoadPlanning.Rules;
        var parameters = new RoadMagnetParameters(
            drawing.SnapDistancePx, drawing.MaxSnapDistanceM, drawing.MaxLayoutMPerPx, rules.MinNodeSpacingMm);
        return new RoadMagnetSetup(
            parameters,
            network,
            new MagnetJoinRules(rules.JunctionLimits, rules.Types[0].MinWidthMm),
            new ActionResolver(controls.Catalogue, controls.Bindings, controls.MovementKeys));
    }

    // The plan is drawn with the pieces the rules of the roads cut it into (story 040), split at the side of a cell.
    private RoadToolSetup RoadToolSetupOf(
        HostedGame game, TerrainHeightSampler ground, ToolSelector selector, ToolPlan plan, RoadMagnetSetup magnet,
        Func<bool> erasuresPending)
    {
        var layout = game.TerrainLayout;
        var camera = CameraDataConversion.SettingsOf(BaseGameContent.Camera(game.Content));
        var picker = new TerrainPicker(ground, layout, camera.MinGrazingAngleDeg);
        var worker = _previewWorker!;
        _planMarks = new PlanMarkModel(plan, game.Session.RoadPlanning.Rules, worker, selector);
        return new RoadToolSetup(
            _camera, picker, camera.ViewDistanceM, selector, plan, ground, _planMarks, (float)layout.CellSideMetres, worker, magnet,
            PlanViewOf(game), BaseGameContent.DrawingTool(game.Content).MagnetView,
            BaseGameContent.DrawingTool(game.Content).TrenchView, erasuresPending);
    }

    // Edit points with the camera, the ground and the network of the roads tool, and its keys with the same resolver.
    private static RoadEditSetup RoadEditSetupOf(
        HostedGame game, RoadToolSetup tool, RoadEditSight sight, RoadEditController edit, int? footbridgeTypeId)
    {
        var picking = new RoadEditPicking(
            point => CursorGround.Under(tool.Camera, tool.Picker, tool.ReachM, point),
            world => RoadToolNode.MetresPerPixelAt(tool.Camera, world),
            BaseGameContent.DrawingTool(game.Content).MinSelectionRadiusPx,
            game.Session.RoadPlanning.Rules.MinNodeSpacingMm,
            footbridgeTypeId);
        var input = new RoadEditInput(tool.Selector, sight, edit, picking);
        return new RoadEditSetup(
            input, sight, new RoadEditReason(tool.Selector, tool.Plan, edit, input), tool.Selector,
            tool.Magnet.Network, tool.Magnet.Resolver, tool.Ground, new RoadShapePieces(game.RoadWorld.Shape),
            tool.SampleStepM, tool.Look, tool.TextLook);
    }

    // The scenario of the upload measurement needs a pump of its own over the same replica, to be dirtied by the probe;
    // it carries the colours too, so that each chunk measured goes up with its heights and its colours (CA-H028b-6).
    private ValleyProbeSetup ProbeSetupOf(
        TerrainView view, UploadLimits limits, TerrainBuildSource source, TerrainColourFeed colours)
    {
        var relief = source.Relief;
        var uploadLayout = _uploader!.Layout;
        var pump = ValleyFrameProbe.IsReliefOnly()
            ? new TerrainUploadPump(relief, limits, uploadLayout)
            : new TerrainUploadPump(relief, limits, uploadLayout, colours);
        return new ValleyProbeSetup(
            view.FrameRateMedianMinHz,
            view.FrameTimeP99MaxMs,
            pump,
            relief.Id,
            _terrain,
            uploadLayout,
            _focus,
            GetViewport().GetVisibleRect().Size,
            new RoadTileMeasurement(
                source.Roads!.Field, uploadLayout.ChunksX, uploadLayout.ChunksZ, view.RoadTilesPerFrameMax),
            _terrain);
    }

    // While the probe measures, the chunks of the terrain are its own: what arrives stays marked and goes up afterwards.
    private sealed class UploaderDraw(TerrainUploader uploader, Func<bool> isHeld) : ITerrainDraw
    {
        public void UploadSnapshot() => uploader.UploadSnapshot();

        public int UploadFrame(in UploadFocus focus) => isHeld() ? 0 : uploader.UploadFrame(in focus);
    }
}
