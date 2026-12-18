using System;
using Godot;
using TheGrass.Content;
using TheGrass.Game.Terrain;
using TheGrass.Presentation.View;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Game.Valley;

/// <summary>
/// The valley on screen (story 019a): once the game exists, builds the generated terrain and frames it with a fixed
/// camera. The window answers before that. No rules here: <see cref="ValleyTerrainFeed"/> does the work once per frame.
/// </summary>
public partial class ValleyView : Node3D
{
    // Technical values: the side of a drawn region (ADR-0017 D1; the measured one, 2 × 2 regions for the real map)
    // and the near plane, far from the nearest the fixed camera can get.
    private const int RegionSizeCells = 1024;
    private const float NearPlaneM = 5f;

    private const float DegreesToRadians = MathF.PI / 180f;

    private Terrain3DView _terrain = null!;
    private Camera3D _camera = null!;
    private SessionHost _host = null!;
    private TerrainHeightSampler? _ground;
    private TerrainUploader? _uploader;
    private ValleyTerrainFeed? _feed;
    private HostedGame? _game;
    private UploadFocus _focus;

    public override void _Ready()
    {
        _terrain = GetNode<Terrain3DView>("Terrain");
        _camera = GetNode<Camera3D>("Camera");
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

        var wasBuilt = _feed.Built;
        _feed.Frame(in _focus);
        if (_feed.Built && !wasBuilt)
        {
            FrameTheValley();
        }
    }

    public override void _ExitTree() => _uploader?.Dispose();

    private void Start(HostedGame game)
    {
        var layout = game.TerrainLayout;
        var chunks = (layout.WidthCells / layout.ChunkSideCells) * (layout.HeightCells / layout.ChunkSideCells);
        var relief = new MirrorLayer<int>(TerrainViewLayers.Relief, chunks);
        var mirror = new ViewMirror(relief, new MirrorLayer<byte>(TerrainViewLayers.Substrate, chunks));
        var view = BaseGameContent.TerrainView(game.Content);
        var limits = new UploadLimits(view.RegionsPerFrameMax, view.UploadsPerFrameMax);

        _uploader = new TerrainUploader(_terrain, mirror, new TerrainBuildSource(layout, relief, RegionSizeCells), limits);
        _feed = new ValleyTerrainFeed(game.Session.View, mirror, new UploaderDraw(_uploader));
        (_ground, _game) = (new TerrainHeightSampler(relief, layout), game);

        var side = layout.WidthCells * layout.CellSideMetres;
        _focus = new UploadFocus(new WorldPoint(side / 2, side / 2), new WorldPoint(0, 0), new WorldPoint(side, side));
        PlaceCameraSettings(game);
    }

    private void PlaceCameraSettings(HostedGame game)
    {
        var camera = BaseGameContent.Camera(game.Content);
        _camera.Fov = (float)camera.FieldOfViewDeg;
        _camera.Near = NearPlaneM;
        _camera.Far = (float)camera.ViewDistanceM;
    }

    // The distance is that of the full view: the half side of the map, with the margin of the data, fits the field of view.
    private void FrameTheValley()
    {
        var game = _game!;
        var camera = BaseGameContent.Camera(game.Content);
        var layout = game.TerrainLayout;
        var side = layout.WidthCells * layout.CellSideMetres;
        var centre = new WorldPoint(side / 2, side / 2);
        var ground = _ground!.HeightAt(centre);

        var distance = side / 2f * (float)camera.FullViewMargin / MathF.Sin((float)camera.FieldOfViewDeg * DegreesToRadians / 2f);
        var pitch = (float)camera.InitialPitchDeg * DegreesToRadians;
        var yaw = (float)camera.InitialYawDeg * DegreesToRadians;
        var target = new Vector3(centre.X, ground, centre.Z);
        var offset = new Vector3(MathF.Sin(yaw) * MathF.Cos(pitch), MathF.Sin(pitch), MathF.Cos(yaw) * MathF.Cos(pitch));

        _camera.Position = target + (offset * distance);
        _camera.LookAt(target);
    }

    private sealed class UploaderDraw(TerrainUploader uploader) : ITerrainDraw
    {
        public void UploadSnapshot() => uploader.UploadSnapshot();

        public int UploadFrame(in UploadFocus focus) => uploader.UploadFrame(in focus);
    }
}
