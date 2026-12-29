#if TOOLS
using System;
using System.Threading.Tasks;
using Godot;
using TheGrass.Content;
using TheGrass.Game.Text;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;

namespace TheGrass.Game.Terrain.Trial;

/// <summary>
/// A trial scene to see the carved trench (story suavizado 006) before anything in the game has one: made-up ground and
/// drawn shapes, with no simulation behind them. With <c>-- --dug-shots=&lt;folder&gt;</c> it saves one capture per
/// framing and quits; <c>--dug-none</c> leaves out what has been dug and <c>--dug-low-sun</c> lowers the sun. A block of
/// cells is left filled so that the shapes across it stop there. <c>--dug-gaps</c> paints the sky magenta and leaves the wall
/// out, to count the pixels nothing draws. <c>--dug-gpu</c> measures the GPU time of the ground (story obras-hidraulicas 017a). Editor and Debug builds only; its sizes are those of
/// the trial, not of the game.
/// </summary>
public sealed partial class DugTrial : Node3D
{
    private const string ShotsArgument = "--dug-shots=";
    private const string NoneArgument = "--dug-none";
    private const string LowSunArgument = "--dug-low-sun";
    private const string GapsArgument = "--dug-gaps";
    private const float SunPitch = -0.5f;
    private const float LowSunPitch = -0.18f;
    private const int MapCells = 256;
    private const int ChunkCells = 16;
    // The one the game draws with: the engine of the ground is measured with it.
    private const int RegionCells = 1024;
    private const float CellMetres = 2f;
    private const int GroundUnits = 10_000;
    private const int RaisedUnits = 30_000;
    // Deeper than the margin of the field lets a bank climb.
    private const int HighUnits = 70_000;
    private const float WaveUnits = 1_500;
    private const int WaveCells = 9;
    private const int SettleFrames = 30;

    private static readonly TerrainHeightLayout Layout = new(MapCells, MapCells, ChunkCells, CellMetres);

    private static readonly (string Name, Vector3 Eye, Vector3 Target)[] Framings =
    [
        ("normal", new Vector3(110, 90, 190), new Vector3(110, 0, 100)),
        ("near", new Vector3(62, 14, 84), new Vector3(74, 0, 64)),
        ("low", new Vector3(20, 6, 62), new Vector3(90, 0, 62)),
        ("top", new Vector3(100, 170, 101), new Vector3(100, 0, 100)),
        ("far", new Vector3(110, 420, 420), new Vector3(110, 0, 100)),
        ("filled", new Vector3(150, 9, 189), new Vector3(120, 0, 174)),
        ("deep", new Vector3(208, 22, 250), new Vector3(225, 0, 228)),
        ("plug", new Vector3(72, 12, 231), new Vector3(101, 2, 230)),
        ("plug-shallow", new Vector3(202, 7, 175), new Vector3(223, 1, 174)),
        ("bottoms", new Vector3(223, 12, 128), new Vector3(223, 0, 111)),
        ("bottoms-reversed", new Vector3(21, 12, 124), new Vector3(21, 0, 107)),
    ];

    private readonly Terrain3DView _view = new();
    private readonly Camera3D _camera = new() { Current = true, Far = 4_000 };

    public override void _Ready()
    {
        AddChild(_view);
        AddChild(_camera);
        AddLight();
        Frame(0);
        _ = Run();
    }

    // The engine of the ground is not ready inside _Ready: the game builds it frames later, and so does the trial.
    private async Task Run()
    {
        await Frames(SettleFrames);
        BuildGround();
        if (Argument(ShotsArgument) is { } folder)
        {
            await SaveShots(folder);
        }
        else if (HasArgument(GpuArgument))
        {
            await MeasureGpu();
        }
    }

    private async Task Frames(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private static string? Argument(string prefix)
    {
        foreach (var argument in OS.GetCmdlineUserArgs())
        {
            if (argument.StartsWith(prefix, StringComparison.Ordinal))
            {
                return argument[prefix.Length..];
            }
        }

        return null;
    }

    private void Frame(int framing)
    {
        _camera.Position = Framings[framing].Eye;
        _camera.LookAt(Framings[framing].Target);
    }

    private async Task SaveShots(string folder)
    {
        for (var framing = 0; framing < Framings.Length; framing++)
        {
            Frame(framing);
            await Frames(SettleFrames);

            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            var error = image.SavePng($"{folder}/{Framings[framing].Name}.png");
            GD.Print($"dug trial: {Framings[framing].Name} {error}");
        }

        GetTree().Quit();
    }

    private void AddLight()
    {
        var pitch = Argument(LowSunArgument) is null ? SunPitch : LowSunPitch;
        AddChild(new DirectionalLight3D { Rotation = new Vector3(pitch, 0.8f, 0), ShadowEnabled = true });
        var environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = Argument(GapsArgument) is null ? new Color(0.55f, 0.68f, 0.82f) : new Color(1, 0, 1),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.7f, 0.75f, 0.85f),
            AmbientLightEnergy = 0.35f,
        };
        AddChild(new WorldEnvironment { Environment = environment });
    }

    private void BuildGround()
    {
        var terrain = BaseGameContent.TerrainView(BaseGameContent.LoadWithPresentation(GameTexts.DataFolder()));
        // Only to build the ground: the undug one is uploaded on top, and the shapes bring their own relief.
        var relief = new MirrorLayer<int>(new LayerId(1), MapCells / ChunkCells * (MapCells / ChunkCells));
        var dug = TerrainDugSource.From(terrain.Dug);
        var isDug = Argument(NoneArgument) is null;
        _view.Build(new TerrainBuildSource(Layout, relief, RegionCells) { Dug = isDug ? dug : null });
        UploadUndugGround(relief.ChunkCount);
        if (isDug)
        {
            UploadTrenches(relief.ChunkCount, dug.Field, terrain.Dug.TilesPerFrameMax);
            if (Argument(GapsArgument) is null)
            {
                AddWallInTrench();
            }
        }
    }

    private void UploadUndugGround(int chunkCount)
    {
        var heights = new int[ChunkCells * ChunkCells];
        var colours = new PaintColour[heights.Length];
        var (grass, earth) = (new PaintColour(0x6f, 0x8a, 0x45), new PaintColour(0x9c, 0x96, 0x8a));
        for (var chunk = 0; chunk < chunkCount; chunk++)
        {
            var (chunkX, chunkZ) = (chunk % (MapCells / ChunkCells), chunk / (MapCells / ChunkCells));
            for (var cell = 0; cell < heights.Length; cell++)
            {
                var (column, row) = ((chunkX * ChunkCells) + (cell % ChunkCells), (chunkZ * ChunkCells) + (cell / ChunkCells));
                heights[cell] = HeightOf(column, row);
                colours[cell] = row < MapCells / 3 ? grass : earth;
            }

            _view.UploadChunk(chunk, heights);
            _view.UploadColours(chunk, colours);
        }

        _view.CommitUploads();
        _view.RefreshColourMipmaps(chunkCount);
    }

    // Gentle waves, and two shelves to the south for trenches of 3 and 7 m.
    private static int HeightOf(int column, int row)
    {
        var wave = WaveUnits * MathF.Sin(column / (float)WaveCells) * MathF.Sin(row / (float)WaveCells);
        var raise = Math.Clamp((row - 65) / 8f, 0f, 1f);
        var high = Math.Clamp((row - 100) / 8f, 0f, 1f);
        return (int)(GroundUnits + ((RaisedUnits - GroundUnits) * raise) + ((HighUnits - RaisedUnits) * high) + wave);
    }

    private void UploadTrenches(int chunkCount, DugFieldSettings settings, int tilesPerFrameMax)
    {
        var field = DugTrialShapes.Field(settings, Layout);
        var pump = new DugFieldUploadPump(chunkCount, tilesPerFrameMax);
        pump.Mark(field.Update());
        // All at once: the trial has no frame to protect.
        while (pump.UploadFrame(field, _view) > 0)
        {
        }
    }

    // A wall inside the widest trench: it must show, and the near bank must hide its foot (the depth of the pixel).
    private void AddWallInTrench()
    {
        var wall = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(9, 1.4f, 0.5f) },
            Position = new Vector3(130.3f, 0.7f, 60.7f),
            Rotation = new Vector3(0, MathF.PI / 4, 0),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.55f, 0.27f, 0.12f) },
        };
        AddChild(wall);
    }
}
#endif
