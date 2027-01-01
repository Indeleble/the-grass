using System;
using Godot;
using TheGrass.Content;
using TheGrass.Game.Input;
using TheGrass.Game.Terrain;
using TheGrass.Game.Text;
using TheGrass.Game.Tools;
using TheGrass.Game.Water;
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
    private BuiltWallsNode _builtWalls = null!;
    private Terrain.FootbridgeView _footbridges = null!;
    private Action? _showFootbridges;
    private Action? _showProblems;
    private PreviewWorker? _previewWorker;
    private PlanMarkModel? _planMarks;
    private WaterSurfaceView _water = null!;
    private Action? _attachWater;
    private Func<MapSkirt>? _skirtSource;
    private MapSkirt? _skirt;
    private SkirtStaleness? _skirtStaleness;
    private ViewMirror? _mirror;
    private Action<LayerId, int>? _layOnNewGround;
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
        _builtWalls = new BuiltWallsNode();
        AddChild(_builtWalls);
        _footbridges = new Terrain.FootbridgeView();
        AddChild(_footbridges);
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
        ShowWhatStands();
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
        _showProblems?.Invoke();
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
            _mirror.ChunkApplied -= _layOnNewGround;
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
        var mirror = ValleyTerrainFeed.NewMirror(layout, out var relief, out var substrate, out var greenery);
        var view = BaseGameContent.TerrainView(game.Content);
        var limits = new UploadLimits(
            view.RegionsPerFrameMax,
            view.UploadsPerFrameMax,
            view.ColourMipmapIntervalFrames,
            view.ColourMipmapRegionsPerFrameMax);
        var colours = new TerrainColourFeed(
            substrate, SubstratePaletteConversion.PaletteOf(view, game.Session.SubstrateIds), _terrain);

        var roads = TerrainRoadBinding.SourceFrom(view, layout);
        var dugSource = TerrainDugSource.From(view.Dug);
        var ditchSource = TerrainDitchSource.From(view.Ditch);
        var source = new TerrainBuildSource(layout, relief, RegionSizeCells)
        {
            Colours = colours,
            Roads = roads,
            Greenery = greenery,
            Dug = dugSource,
            Ditches = ditchSource,
        };
        var dug = new ValleyDug(
            new ValleyDugSettings(
                dugSource.Field, view.Dug.FillRadiusCells, view.Dug.FillChunksPerFrameMax, view.Dug.TilesPerFrameMax),
            layout,
            new UndugSources(relief, substrate, colours.Palette, greenery),
            _terrain);
        _terrain.SetGreeneryLook(GreeneryLookConversion.LookOf(view.Grass));
        DrawSunShadow(GetNode<DirectionalLight3D>("Sun"), view.SunShadow);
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

        _uploader = new TerrainUploader(_terrain, mirror, source, limits, dug);
        _mirror = mirror;
        _skirtStaleness = new SkirtStaleness(layout);
        mirror.ChunkApplied += _skirtStaleness.Mark;
        var water = new WaterCeilingMirror(layout);
        _previewWorker = new PreviewWorker();
        var tools = new ValleyTools(game, _camera, _texts, _toolBar, _previewWorker);
        var selector = tools.Selector;
        var footbridgeTypeId = game.Session.RoadPlanning.Rules.Footbridge?.TypeId;
        var roadField = new ValleyRoadField(
            roads.Field, layout, view.RoadTilesPerFrameMax, _terrain, footbridgeTypeId);
        var draw = new UploaderDraw(_uploader, () => _probe?.OwnsTheTerrainUploads ?? false);
        // The grass has a quota of its own, apart from that of relief and colour (ADR-0017 D3).
        var grassLimits = limits with
        {
            RegionsPerFrameMax = view.Grass.RegionsPerFrameMax,
            UploadsPerFrameMax = view.Grass.UploadsPerFrameMax,
        };
        var grass = new GreeneryFeed(greenery, grassLimits, _uploader.Layout, _terrain) { Drawn = dug };
        var builtWalls = new BuiltWalls(layout);
        var ground = new TerrainHeightSampler(relief, layout);
        var ditches = new ValleyDitches(ditchSource.Field, ground, _terrain.Ditches, view.Ditch.TilesPerFrameMax);
        var consumers = new ValleyConsumers
        {
            Water = water,
            Roads = roadField,
            Walls = builtWalls,
            Greenery = grass,
            Dug = dug,
            Ditches = ditches,
        };
        _feed = new ValleyTerrainFeed(tools.RoadsFeed, mirror, draw, consumers);

        var side = layout.WidthCells * layout.CellSideMetres;
        _focus = new UploadFocus(new WorldPoint(side / 2, side / 2), new WorldPoint(0, 0), new WorldPoint(side, side));
        _camera.Attach(new TerrainHeightSampler(relief, layout), water, layout, game);
        _clockLabel.Attach(game.Clock, _texts.Catalogue);
        _toolBar.Attach(selector, _texts.Catalogue);
        _camera.ActiveProfile = () => selector.ActiveProfile;
        // With the dialog of discarding open only its own input acts: "back" closes it, Enter accepts it and no
        // key reaches the camera, the clock or the magnet (rule 15).
        // Without a dialog, "back" drops the gesture of a curve before it goes back (story tools 048).
        var dialogGuard = new DialogInputGuard(_toolBar.Panel, trigger => _roadTool.Back(trigger, selector.Back));
        _camera.BackRequested += dialogGuard.Back;
        _camera.DialogGuard = dialogGuard;
        tools.OpenByKey(GetNode<GodotInputAdapter>("Input"), dialogGuard);
        var palette = SubstratePaletteConversion.PaletteOf(view, game.Session.SubstrateIds);
        var viewDistance = (float)CameraDataConversion.SettingsOf(BaseGameContent.Camera(game.Content)).ViewDistanceM;
        var drawn = new MapSkirt.DrawnCells(
            RegionsToCover(layout.WidthCells) * RegionSizeCells, RegionsToCover(layout.HeightCells) * RegionSizeCells);
        _skirtSource = () => MapSkirt.Create(ground, substrate, palette, layout, drawn, viewDistance);
        // The sheet is cut by what is dug and by the ditches: else the river would show inside a dry one beside it.
        _attachWater = () =>
        {
            var sheet = _water.Attach(layout, ground, BaseGameContent.WaterView(game.Content));
            _terrain.ShareDug(sheet);
            _terrain.ShareDitches(sheet);
        };
        _roadTool.Curves = RoadCurves.Of(game.Session.RoadPlanning.Rules, layout);
        var mounted = tools.Mount(ground, dialogGuard, _roadTool, _roadEdit, _terrainTool);
        // The terrain plan and the elevation of a wall stand on the ground: they are laid on it again when a work moves
        // it (story 088d3b2), and so are the built walls, which only mind the chunks around them (story 088d4b).
        var (sight, walls) = (mounted.Sight, mounted.Walls);
        var built = new BuiltWallSight(builtWalls, layout, mounted.WallGround) { Demolition = mounted.Demolition };
        _builtWalls.Attach(built, BaseGameContent.DrawingTool(game.Content).PlanView);
        var footbridges = FootbridgesOf(view.Footbridge, footbridgeTypeId, ground);
        _showFootbridges = () => ShowTheFootbridges(footbridges, roadField);
        _layOnNewGround = (layer, chunk) =>
        {
            built.OnChunkApplied(layer, chunk);
            footbridges.OnChunkApplied(layer, chunk);
            if (layer == relief.Id)
            {
                sight.GroundChanged();
                walls.Refresh();
            }
        };
        mirror.ChunkApplied += _layOnNewGround;
        _planMarks = mounted.Marks;
        _roadSession = mounted.Session;
        _showProblems = ProblemsOf(tools.RoadsFeed, mounted.Terrain);
        _probe?.Attach(ProbeSetupOf(view, limits, source, colours));
#if TOOLS
        var feed = _feed;
        _scenarios?.Attach(new RoadScenarioSetup(
            game, _camera, ground, selector, tools.RoadsPlan, tools.RoadsFeed, mounted.Marks, () => feed.Built));
#endif
    }

    private static void DrawSunShadow(DirectionalLight3D sun, SunShadowView look)
    {
        sun.DirectionalShadowMode = look.Cascades switch
        {
            1 => DirectionalLight3D.ShadowMode.Orthogonal,
            2 => DirectionalLight3D.ShadowMode.Parallel2Splits,
            4 => DirectionalLight3D.ShadowMode.Parallel4Splits,
            _ => throw new ArgumentOutOfRangeException(nameof(look), look.Cascades, "The sun has 1, 2 or 4 shadow maps."),
        };

        // The atlas is one for the whole game, not of the light; its depth stays as the project has it.
        var is16Bits = ProjectSettings.GetSetting("rendering/lights_and_shadows/directional_shadow/16_bits").AsBool();
        RenderingServer.DirectionalShadowAtlasSetSize(look.AtlasSidePx, is16Bits);
    }

    // A confirmation of either tool that found problems takes the camera to the first one (story tools 085).
    private Action ProblemsOf(RoadToolFeed roads, TerrainToolFeed terrain)
    {
        var ofRoads = new ProblemView(_camera.FlyTo);
        var ofTerrain = new ProblemView(_camera.FlyTo);
        return () =>
        {
            ofRoads.Frame(roads.Outcome);
            ofTerrain.Frame(terrain.Outcome);
        };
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

    // The walls and the footbridges stand on the ground, so they wait for it; asked after the publications, which bring
    // the ground and what stands on it.
    private void ShowWhatStands()
    {
        if (_feed!.Built)
        {
            _builtWalls.Frame();
            _showFootbridges?.Invoke();
        }
    }

    private FootbridgeSight FootbridgesOf(
        Content.FootbridgeView look, int? footbridgeTypeId, TerrainHeightSampler ground)
    {
        _footbridges.Attach(Color.Color8(look.Colour.Red, look.Colour.Green, look.Colour.Blue));
        var shape = new FootbridgeShape(look.DeckThicknessMm, look.PierSideMm);

        return new FootbridgeSight(footbridgeTypeId, shape, ground.HeightAt);
    }

    private void ShowTheFootbridges(FootbridgeSight sight, ValleyRoadField roads)
    {
        if (sight.TakeDrawing(roads.Network) is { } meshes)
        {
            _footbridges.Show(meshes);
        }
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

        public void Redraw(int chunk) => uploader.Redraw(chunk);
    }
}
