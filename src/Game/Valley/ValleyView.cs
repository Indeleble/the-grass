using Godot;
using TheGrass.Content;
using TheGrass.Game.Terrain;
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

    private Terrain3DView _terrain = null!;
    private CameraNode _camera = null!;
    private SessionHost _host = null!;
    private TerrainUploader? _uploader;
    private ValleyTerrainFeed? _feed;
    private UploadFocus _focus;

    public override void _Ready()
    {
        _terrain = GetNode<Terrain3DView>("Terrain");
        _camera = GetNode<CameraNode>("Camera");
        _host = GetNode<SessionHost>("/root/SessionHost");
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

        _feed.Frame(in _focus);
    }

    public override void _ExitTree() => _uploader?.Dispose();

    private void Start(HostedGame game)
    {
        var layout = game.TerrainLayout;
        var mirror = ValleyTerrainFeed.NewMirror(layout, out var relief);
        var view = BaseGameContent.TerrainView(game.Content);
        var limits = new UploadLimits(view.RegionsPerFrameMax, view.UploadsPerFrameMax);

        _uploader = new TerrainUploader(_terrain, mirror, new TerrainBuildSource(layout, relief, RegionSizeCells), limits);
        _feed = new ValleyTerrainFeed(game.Session.View, mirror, new UploaderDraw(_uploader));

        var side = layout.WidthCells * layout.CellSideMetres;
        _focus = new UploadFocus(new WorldPoint(side / 2, side / 2), new WorldPoint(0, 0), new WorldPoint(side, side));
        _camera.Attach(new TerrainHeightSampler(relief, layout), layout, game);
    }

    private sealed class UploaderDraw(TerrainUploader uploader) : ITerrainDraw
    {
        public void UploadSnapshot() => uploader.UploadSnapshot();

        public int UploadFrame(in UploadFocus focus) => uploader.UploadFrame(in focus);
    }
}
