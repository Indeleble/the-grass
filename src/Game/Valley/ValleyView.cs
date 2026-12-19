using Godot;
using TheGrass.Content;
using TheGrass.Game.Terrain;
using TheGrass.Game.Text;
using TheGrass.Game.Tools;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Valley;

/// <summary>
/// The valley on screen (story 019a): once the game exists, builds the generated terrain and hands the camera its ground. The
/// window answers before that. No rules here: <see cref="ValleyTerrainFeed"/> does the work once per frame.
/// </summary>
public partial class ValleyView : Node3D
{
    // Technical value: the side of a drawn region (ADR-0017 D1; the measured one, 2 × 2 regions for the real map).
    private const int RegionSizeCells = 1024;

    // Technical value: the unit of the widths of the roads data.
    private const float MillimetresPerMetre = 1000f;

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

    public override void _Ready()
    {
        _terrain = GetNode<Terrain3DView>("Terrain");
        _camera = GetNode<CameraNode>("Camera");
        _host = GetNode<SessionHost>("/root/SessionHost");
        _texts = GetNode<GameTexts>("/root/Texts");
        _clockLabel = new ClockLabel();
        AddChild(_clockLabel);

        // The selector sits at the bottom edge, centred: the corner at the top left is the clock's.
        _roadTool = new RoadToolNode();
        AddChild(_roadTool);
        _toolBar = GD.Load<PackedScene>(ToolBarScene).Instantiate<ToolSelectorBar>();
        var ui = new CanvasLayer();
        ui.AddChild(_toolBar);
        AddChild(ui);

        // Only the command line creates the probe of the frame budget (story 019c); without it there is none.
        if (ValleyFrameProbe.IsRequested())
        {
            _probe = new ValleyFrameProbe(() => _camera.GlobalPosition.Y, _camera.ProbeKey);
        }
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
        if (_probe is not null && _feed.Built && _probe.Frame(uploaded))
        {
            GetTree().Quit();
        }
    }

    public override void _ExitTree()
    {
        _uploader?.Dispose();
        _probe?.Dispose();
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

        var source = new TerrainBuildSource(layout, relief, RegionSizeCells) { Colours = colours };

        _uploader = new TerrainUploader(_terrain, mirror, source, limits);
        var water = new WaterCeilingMirror(layout);
        _feed = new ValleyTerrainFeed(game.Session.View, mirror, new UploaderDraw(_uploader), water);

        var side = layout.WidthCells * layout.CellSideMetres;
        _focus = new UploadFocus(new WorldPoint(side / 2, side / 2), new WorldPoint(0, 0), new WorldPoint(side, side));
        _camera.Attach(new TerrainHeightSampler(relief, layout), water, layout, game);
        _clockLabel.Attach(game.Clock, _texts.Catalogue);
        var roadsPlan = new ToolPlan(game.Session.RoadPlanning.Rules.MinNodeSpacingMm);
        var selector = ToolSelectorOf(game, roadsPlan);
        _toolBar.Attach(selector, _texts.Catalogue);
        _roadTool.Attach(RoadToolSetupOf(game, new TerrainHeightSampler(relief, layout), layout, selector, roadsPlan));
        _probe?.Attach(ProbeSetupOf(view, limits, source, colours));
    }

    // Each tool keeps its own plan; the profiles are those of the controls of data/ (story 010).
    private static ToolSelector ToolSelectorOf(HostedGame game, ToolPlan roadsPlan)
    {
        var spacingMm = game.Session.RoadPlanning.Rules.MinNodeSpacingMm;
        var profiles = ControlsDataConversion.Convert(BaseGameContent.Controls(game.Content)).Catalogue.Profiles;
        return new ToolSelector(roadsPlan, new ToolPlan(spacingMm), profiles);
    }

    // The strip has the width of the first type of road, as the controller of the plan does (until the tools offer types).
    private RoadToolSetup RoadToolSetupOf(
        HostedGame game, TerrainHeightSampler ground, TerrainHeightLayout layout, ToolSelector selector, ToolPlan plan)
    {
        var camera = CameraDataConversion.SettingsOf(BaseGameContent.Camera(game.Content));
        var widthMm = game.Session.RoadPlanning.Rules.Types[0].MinWidthMm;
        var picker = new TerrainPicker(ground, layout, camera.MinGrazingAngleDeg);
        return new RoadToolSetup(
            _camera, picker, camera.ViewDistanceM, selector, plan, ground,
            widthMm / MillimetresPerMetre, (float)layout.CellSideMetres);
    }

    // The scenario of the upload measurement needs a pump of its own over the same replica, to be dirtied by the probe;
    // it carries the colours too, so that each chunk measured goes up with its heights and its colours (CA-H028b-6).
    private ValleyProbeSetup ProbeSetupOf(
        TerrainView view, UploadLimits limits, TerrainBuildSource source, TerrainColourFeed colours)
    {
        var (layout, relief) = (source.Layout, source.Relief);
        var chunkSide = layout.ChunkSideCells;
        var uploadLayout = new UploadLayout(
            layout.WidthCells / chunkSide,
            layout.HeightCells / chunkSide,
            RegionSizeCells / chunkSide,
            chunkSide * layout.CellSideMetres);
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
            GetViewport().GetVisibleRect().Size);
    }

    private sealed class UploaderDraw(TerrainUploader uploader) : ITerrainDraw
    {
        public void UploadSnapshot() => uploader.UploadSnapshot();

        public int UploadFrame(in UploadFocus focus) => uploader.UploadFrame(in focus);
    }
}
