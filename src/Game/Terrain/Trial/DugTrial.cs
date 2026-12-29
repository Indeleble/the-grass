#if TOOLS
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading.Tasks;
using Godot;
using TheGrass.Content;
using TheGrass.Game.Text;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Game.Terrain.Trial;

/// <summary>
/// A trial scene to see the carved trench (story suavizado 006) before anything in the game has one: made-up ground and
/// drawn shapes, with no simulation behind them. With <c>-- --dug-shots=&lt;folder&gt;</c> it saves one capture per
/// framing and quits; <c>--dug-none</c> leaves out what has been dug and <c>--dug-low-sun</c> lowers the sun. A block of
/// cells is left filled so that the shapes across it stop there. Editor and Debug builds only; its sizes are those of
/// the trial, not of the game.
/// </summary>
public sealed partial class DugTrial : Node3D
{
    private const string ShotsArgument = "--dug-shots=";
    private const string NoneArgument = "--dug-none";
    private const string LowSunArgument = "--dug-low-sun";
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
            BackgroundColor = new Color(0.55f, 0.68f, 0.82f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.7f, 0.75f, 0.85f),
            AmbientLightEnergy = 0.35f,
        };
        AddChild(new WorldEnvironment { Environment = environment });
    }

    private void BuildGround()
    {
        var terrain = BaseGameContent.TerrainView(BaseGameContent.LoadWithPresentation(GameTexts.DataFolder()));
        // A replica left at height zero: a shape whose bottom is zero holds wherever it goes, and the ground uploaded
        // on top is the undug one.
        var relief = new MirrorLayer<int>(new LayerId(1), MapCells / ChunkCells * (MapCells / ChunkCells));
        var dug = TerrainDugSource.From(terrain.Dug);
        var isDug = Argument(NoneArgument) is null;
        _view.Build(new TerrainBuildSource(Layout, relief, RegionCells) { Dug = isDug ? dug : null });
        UploadUndugGround(relief.ChunkCount);
        if (isDug)
        {
            UploadTrenches(relief, dug.Field, terrain.Dug.TilesPerFrameMax);
            AddWallInTrench();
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

    private void UploadTrenches(MirrorLayer<int> relief, DugFieldSettings settings, int tilesPerFrameMax)
    {
        var field = new DugField(settings, Layout, relief);
        field.Take(Trenches());
        var pump = new DugFieldUploadPump(relief.ChunkCount, tilesPerFrameMax);
        pump.Mark(field.Update());
        // All at once: the trial has no frame to protect.
        while (pump.UploadFrame(field, _view) > 0)
        {
        }
    }

    private static ImmutableArray<PublishedExcavation> Trenches()
    {
        (int Width, int SagittaMm, (int X, int Z)[] Axis)[] drawn =
        [
            (2_000, 0, [(40_300, 40_700), (80_300, 80_700)]),
            (4_000, 0, [(70_300, 40_700), (110_300, 80_700)]),
            (8_000, 0, [(110_300, 40_700), (150_300, 80_700)]),
            (2_000, 0, [(40_300, 100_700), (80_300, 120_700)]),
            (4_000, 0, [(90_300, 95_700), (130_300, 115_700)]),
            (4_000, 10_000, [(150_000, 100_000), (186_000, 100_000)]),
            (2_000, 0, [(150_000, 40_000), (170_000, 70_000), (210_000, 63_000)]),
            (4_000, 0, [(20_000, 62_000), (78_000, 62_000)]),
            (6_000, 0, [(40_000, 180_000), (180_000, 170_000)]),
            (10_000, 0, [(205_000, 228_000), (250_000, 228_000)]),
        ];

        var shape = new GridShape(MapCells, MapCells, ChunkCells);
        var entries = ImmutableArray.CreateBuilder<PublishedExcavation>(drawn.Length + 1);
        for (var order = 0; order < drawn.Length; order++)
        {
            var (width, sagitta, points) = drawn[order];
            ImmutableArray<Mm2> axis = [.. Array.ConvertAll(points, point => new Mm2(point.X, point.Z))];
            var excavation = new ExcavationShape(axis, width, new Elevation(0));
            Mm2[] sampled = [.. axis];
            if (sagitta != 0)
            {
                excavation = excavation with { Pieces = [new Primitive(sagitta)] };
                sampled = new Mm2[ArcSampling.ChordCount(axis[0], axis[1], sagitta) + 1];
                ArcSampling.WriteVertices(axis[0], axis[1], sagitta, sampled);
            }

            entries.Add(new PublishedExcavation(order + 1, [excavation], [.. StrokeBand.Cells(sampled, width, shape)]));
        }

        entries.Add(Filled(drawn.Length + 1));
        return entries.ToImmutable();
    }

    // A later order with no shape, over a block across the widest southern trench: the earlier shape stops holding
    // there, as where the ground is filled back.
    private static PublishedExcavation Filled(long order)
    {
        var cells = new List<CellIndex>();
        for (var row = 82; row < 94; row++)
        {
            for (var column = 55; column < 62; column++)
            {
                cells.Add(new CellIndex((row * MapCells) + column));
            }
        }

        return new PublishedExcavation(order, [], [.. cells]);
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
