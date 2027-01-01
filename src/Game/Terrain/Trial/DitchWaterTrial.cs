#if TOOLS
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Godot;
using TheGrass.Content;
using TheGrass.Game.Text;
using TheGrass.Game.Water;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;

namespace TheGrass.Game.Terrain.Trial;

/// <summary>
/// A trial scene for the water of the irrigation ditches (story obras-hidraulicas 017h): made-up ground, ditches, a
/// trench of 2 m and a river, with the water of each cell set by hand and no simulation behind. After <c>--</c>:
/// <c>--water-shots=&lt;folder&gt;</c> saves each framing dry, half full and full; <c>--water-v3</c> counts, from
/// straight above and at the same three levels, the pixels of ribbon and those outside every mouth;
/// <c>--water-sheet=&lt;folder&gt;</c> saves the sheet alone, and
/// <c>--water-compare=&lt;folder&gt;,&lt;folder&gt;</c> counts the pixels that differ between two such runs. It quits
/// when done. Editor and Debug builds only; its sizes are those of the trial, not of the game.
/// </summary>
public sealed partial class DitchWaterTrial : Node3D
{
    private const string ShotsArgument = "--water-shots=";
    private const string SheetArgument = "--water-sheet=";
    private const string CompareArgument = "--water-compare=";
    private const string OutsideArgument = "--water-v3";

    private const int MapCells = 256;
    private const int ChunkCells = 16;
    private const int RegionCells = 1024;
    private const float CellMetres = 2f;
    private const int CellMm = 2_000;
    private const float UnitsPerMetre = 10_000f;
    private const int GroundUnits = 10_000;
    private const int RiverUnits = 0;
    private const float RiverLevelM = 0.85f;
    private const float TrenchLevelM = 0.4f;
    // A hillside of 20 % between these rows.
    private const int SlopeRow = 60;
    private const int SlopeRows = 20;
    private const int SlopeUnitsPerRow = 4_000;
    // The depth the faces of the ditches are dug to.
    private const float DitchDepthM = 0.3f;
    // That of the type by default, whose mouth is wider than the ditch.
    private const float DeepDitchM = 0.5f;
    private const float BankSlope = 2f;
    private const long FirstDeepId = 110;
    // How much of the depth a full ditch holds, and the steps of 1 to 3 cm between one cell and the next.
    private const float FullFill = 0.9f;
    private const float LeastInsideM = 0.001f;
    private const int SettleFrames = 30;

    private static readonly float[] StepsM = [0f, 0.03f, 0.01f];

    private static readonly (string Name, float Fill)[] Fills = [("dry", 0f), ("half", 0.5f), ("full", FullFill)];

    private static readonly TerrainHeightLayout Layout = new(MapCells, MapCells, ChunkCells, CellMetres);

    private static readonly (string Name, Vector3 Eye, Vector3 Target)[] Framings =
    [
        ("straights-10", new Vector3(294, 10, 54), new Vector3(294, 1, 42)),
        ("straights-40", new Vector3(300, 34, 78), new Vector3(295, 1, 46)),
        ("diagonals-10", new Vector3(299, 10, 84), new Vector3(292, 1, 68)),
        ("arcs-10", new Vector3(339, 12, 44), new Vector3(339, 1, 29)),
        ("junctions-40", new Vector3(372, 33, 108), new Vector3(372, 1, 76)),
        ("cross-10", new Vector3(390, 9, 80), new Vector3(386, 1, 70)),
        ("slope", new Vector3(300, 24, 108), new Vector3(324, 4, 143)),
        ("trench-mouth-10", new Vector3(58, 9, 122), new Vector3(56, 0, 106)),
        ("river-mouth-10", new Vector3(440, 9, 46), new Vector3(447, 0, 30)),
        ("outfall-10", new Vector3(394, 8, 58), new Vector3(400, 0, 44)),
        ("narrow-10", new Vector3(432, 6, 68), new Vector3(432, 1, 60)),
        ("deep-10", new Vector3(428, 6, 82), new Vector3(430, 1, 74)),
        ("beside-river-10", new Vector3(442, 6, 60), new Vector3(449, 0, 52)),
    ];

    // Seen from straight above: the centre on the map and the metres from top to bottom of the screen.
    private static readonly (string Name, float X, float Z, float HeightM)[] Plans =
    [
        ("plan-straights", 295, 54, 52),
        ("plan-arcs", 335, 42, 46),
        ("plan-junctions", 373, 80, 46),
        ("plan-slope", 323, 141, 52),
        ("plan-mouths", 444, 40, 36),
        ("plan-deep", 432, 73, 16),
    ];

    private readonly Terrain3DView _view = new();
    private readonly WaterSurfaceView _sheet = new();
    private readonly DitchWaterView _ribbons = new();
    private readonly Camera3D _camera = new() { Current = true, Far = 4_000 };
    private IReadOnlyList<PublishedDitch> _ditches = [];
    private ShaderMaterial? _sheetMaterial;
    private ShaderMaterial? _ribbonMaterial;

    public override void _Ready()
    {
        AddChild(_view);
        AddChild(_sheet);
        AddChild(_camera);
        AddLight();
        Frame(Framings[0]);
        _ = Run();
    }

    private async Task Run()
    {
        // The engine of the ground is not ready inside _Ready.
        await Frames(SettleFrames);
        if (Argument(CompareArgument) is { } folders)
        {
            Compare(folders.Split(','));
        }
        else
        {
            Build();
            if (Argument(SheetArgument) is { } sheetFolder)
            {
                await SaveSheet(sheetFolder);
            }
            else if (Argument(ShotsArgument) is { } folder)
            {
                await SaveShots(folder);
            }
            else if (OS.GetCmdlineUserArgs().Contains(OutsideArgument))
            {
                await CountOutside();
            }
            else
            {
                SetWater(Fills[1].Fill);
                return;
            }
        }

        GetTree().Quit();
    }

    private static string? Argument(string prefix) =>
        OS.GetCmdlineUserArgs()
            .FirstOrDefault(argument => argument.StartsWith(prefix, StringComparison.Ordinal))?[prefix.Length..];

    private async Task Frames(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private void Frame((string Name, Vector3 Eye, Vector3 Target) framing)
    {
        _camera.Position = framing.Eye;
        _camera.LookAt(framing.Target);
    }

    private async Task<Image> Shot()
    {
        await Frames(SettleFrames);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        return GetViewport().GetTexture().GetImage();
    }

    // Framings of the river and of the trenches, where the sheet is.
    private async Task SaveSheet(string folder)
    {
        _ribbons.Visible = false;
        SetWater(Fills[1].Fill);
        foreach (var framing in Framings.Where(f => f.Name.Contains("mouth", StringComparison.Ordinal)))
        {
            Frame(framing);
            using var image = await Shot();
            GD.Print($"ditch water trial: {framing.Name} {image.SavePng($"{folder}/{framing.Name}.png")}");
        }
    }

    private async Task SaveShots(string folder)
    {
        foreach (var framing in Framings)
        {
            Frame(framing);
            foreach (var (name, fill) in Fills)
            {
                SetWater(fill);
                using var image = await Shot();
                var file = $"{framing.Name}-{name}.jpg";
                GD.Print($"ditch water trial: {file} {image.SaveJpg($"{folder}/{file}", 0.9f)}");
            }
        }
    }

    private async Task CountOutside()
    {
        _sheet.RemoveChild(_ribbons);
        AddChild(_ribbons);
        _sheet.Visible = false;
        _camera.Projection = Camera3D.ProjectionType.Orthogonal;
        // Last, a full ditch beside a dry one: water in the dry one counts as outside.
        var fills = Fills.Select(fill => (fill.Name, fill.Fill, WithDryOnes: false))
            .Append((Name: "mixed", Fill: FullFill, WithDryOnes: true));
        foreach (var (plan, fill) in Plans.SelectMany(plan => fills.Select(fill => (plan, fill))))
        {
            SetWater(fill.Fill, fill.WithDryOnes);
            var wet = _ditches.Where(ditch => !fill.WithDryOnes || !StaysDry(ditch)).ToArray();
            _camera.Position = new Vector3(plan.X, 200, plan.Z);
            _camera.Rotation = new Vector3(-MathF.PI / 2, 0, 0);
            _camera.Size = plan.HeightM;
            _ribbons.Visible = false;
            using var without = await Shot();
            _ribbons.Visible = true;
            using var with = await Shot();
            var pixelM = plan.HeightM / with.GetHeight();
            var (water, outside, north, south) = (0, 0, float.PositiveInfinity, float.NegativeInfinity);
            foreach (var (column, row) in Differences(without, with))
            {
                var x = plan.X + ((column + 0.5f - (with.GetWidth() / 2f)) * pixelM);
                var z = plan.Z + ((row + 0.5f - (with.GetHeight() / 2f)) * pixelM);
                water++;
                if (!IsInsideAMouth(wet, x * 1_000, z * 1_000, pixelM * 1_000))
                {
                    (outside, north, south) = (outside + 1, Math.Min(north, z), Math.Max(south, z));
                }
            }

            GD.Print(string.Create(
                CultureInfo.InvariantCulture,
                $"ditch water trial: {plan.Name}-{fill.Name}: {water} water pixels, {outside} outside the mouths "
                + $"({pixelM * 100:F1} cm a pixel), between z {north:F2} and {south:F2}"));
        }
    }

    private static float DepthOf(PublishedDitch ditch) => ditch.Id >= FirstDeepId ? DeepDitchM : DitchDepthM;

    // The bank goes on up past the width of the ditch where it is deeper than 0.3 m.
    private static float HalfMouthMm(PublishedDitch ditch) =>
        (ditch.WidthMm / 2f) + ((DepthOf(ditch) - DitchDepthM) / BankSlope * 1_000);

    // Every other one, so that each of a pair side by side is of a kind.
    private static bool StaysDry(PublishedDitch ditch) => ditch.Id % 2 == 0;

    // Within half the width of some trace, and a pixel more.
    private static bool IsInsideAMouth(PublishedDitch[] wet, float x, float z, float slackMm) => wet.Any(ditch =>
        ditch.Trace.Zip(ditch.Trace.Skip(1)).Any(chord =>
        {
            var from = new Vector2(chord.First.X, chord.First.Z);
            var to = new Vector2(chord.Second.X, chord.Second.Z);
            var near = Geometry2D.GetClosestPointToSegment(new Vector2(x, z), from, to);
            return near.DistanceTo(new Vector2(x, z)) <= HalfMouthMm(ditch) + slackMm;
        }));

    private static IEnumerable<(int Column, int Row)> Differences(Image first, Image second)
    {
        var (width, pixels) = (first.GetWidth(), first.GetWidth() * first.GetHeight());
        var (one, other) = (first.GetData(), second.GetData());
        var bytes = one.Length / pixels;
        for (var pixel = 0; pixel < pixels; pixel++)
        {
            if (!one.AsSpan(pixel * bytes, bytes).SequenceEqual(other.AsSpan(pixel * bytes, bytes)))
            {
                yield return (pixel % width, pixel / width);
            }
        }
    }

    private static void Compare(string[] folders)
    {
        foreach (var framing in Framings.Where(f => f.Name.Contains("mouth", StringComparison.Ordinal)))
        {
            using var first = Image.LoadFromFile($"{folders[0]}/{framing.Name}.png");
            using var second = Image.LoadFromFile($"{folders[1]}/{framing.Name}.png");
            GD.Print($"ditch water trial: {framing.Name}: {Differences(first, second).Count()} pixels differ");
        }
    }

    private void AddLight()
    {
        AddChild(new DirectionalLight3D { ShadowEnabled = true, Rotation = new Vector3(-0.5f, 0.8f, 0) });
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

    private void Build()
    {
        var content = BaseGameContent.LoadWithPresentation(GameTexts.DataFolder());
        var terrain = BaseGameContent.TerrainView(content);
        var relief = Relief();
        var ground = new TerrainHeightSampler(relief, Layout);
        var dug = TerrainDugSource.From(terrain.Dug);
        var ditches = TerrainDitchSource.From(terrain.Ditch);
        _view.Build(new TerrainBuildSource(Layout, relief, RegionCells) { Dug = dug, Ditches = ditches });
        PaintGround(relief.ChunkCount);
        _ditches = TrialDitches();
        Upload(relief.ChunkCount, dug, terrain.Dug.TilesPerFrameMax, ditches, terrain.Ditch.TilesPerFrameMax);

        _sheetMaterial = _sheet.Attach(Layout, ground, BaseGameContent.WaterView(content));
        _sheet.Visible = true;
        _view.ShareDug(_sheetMaterial);
        if (Argument(SheetArgument) is null)
        {
            // The sheet alone is that of a game without ditches.
            _view.ShareDitches(_sheetMaterial);
        }

        _ribbonMaterial = _ribbons.Attach(_sheet, Layout, ground);
        _view.ShareDitches(_ribbonMaterial);
        _view.ShareDug(_ribbonMaterial);
        var valley = new ValleyDitches(ditches.Field, ground);
        foreach (var chunk in valley.Update(_ditches))
        {
            _ribbons.Draw(chunk, valley.RibbonOf(chunk));
        }
    }

    private void Upload(
        int chunkCount, TerrainDugSource dug, int dugPerFrame, TerrainDitchSource ditches, int ditchesPerFrame)
    {
        var trenches = DugTrialShapes.Field(dug.Field, Layout);
        var pump = new DugFieldUploadPump(chunkCount, dugPerFrame);
        pump.Mark(trenches.Update());
        while (pump.UploadFrame(trenches, _view) > 0)
        {
        }

        var field = new DitchField(ditches.Field, ChunkCells * CellMm, MapCells / ChunkCells, MapCells / ChunkCells);
        var ditchPump = new DugFieldUploadPump(chunkCount, ditchesPerFrame);
        ditchPump.Mark(field.Update(_ditches));
        while (ditchPump.UploadFrame(field, _view.Ditches) > 0)
        {
        }
    }

    // Flat, with a hillside to the south, a river to the east and a pit beside the end of one ditch.
    private static int HeightOf(int column, int row)
    {
        var isRiver = column is >= 225 and <= 232 && row < SlopeRow;
        var isPit = column is >= 200 and <= 204 && row is >= 20 and <= 24;
        return isRiver || isPit
            ? RiverUnits
            : GroundUnits + (Math.Clamp(row - SlopeRow, 0, SlopeRows) * SlopeUnitsPerRow);
    }

    // No publication feeds this relief and filling a layer is not public: the trial writes through the span it reads.
    private static MirrorLayer<int> Relief()
    {
        var relief = new MirrorLayer<int>(new LayerId(1), MapCells / ChunkCells * (MapCells / ChunkCells));
        for (var chunk = 0; chunk < relief.ChunkCount; chunk++)
        {
            var values = relief.Chunk(chunk);
            for (var cell = 0; cell < values.Length; cell++)
            {
                var (column, row) = CellOf(chunk, cell);
                Unsafe.AsRef(in values[cell]) = HeightOf(column, row);
            }
        }

        return relief;
    }

    private static (int Column, int Row) CellOf(int chunk, int cell) => (
        (chunk % (MapCells / ChunkCells) * ChunkCells) + (cell % ChunkCells),
        (chunk / (MapCells / ChunkCells) * ChunkCells) + (cell / ChunkCells));

    private void PaintGround(int chunkCount)
    {
        var colours = new PaintColour[ChunkCells * ChunkCells];
        Array.Fill(colours, new PaintColour(0x6f, 0x8a, 0x45));
        for (var chunk = 0; chunk < chunkCount; chunk++)
        {
            _view.UploadColours(chunk, colours);
        }

        _view.CommitUploads();
        _view.RefreshColourMipmaps(chunkCount);
    }

    // Those of the carved trench trial, and one out of the river, one of 0.2 m, one that ends beside the pit, one along
    // the bank of the river, two whose mouths lie 0.2 m apart and two as deep as the type.
    private static IReadOnlyList<PublishedDitch> TrialDitches()
    {
        var shapes = DugTrialShapes.Ditches(HeightOf);
        PublishedDitch[] own =
        [
            Straight(101, 500, 451_000, 30_000, 431_000, 30_000),
            Straight(102, 200, 422_000, 60_000, 444_000, 60_000),
            Straight(103, 500, 381_000, 45_000, 399_000, 45_000),
            Straight(104, 500, 449_200, 47_000, 449_200, 57_000),
            Straight(105, 500, 424_000, 77_600, 440_000, 77_600),
            Straight(106, 500, 424_000, 78_300, 440_000, 78_300),
            Straight(110, 500, 424_000, 70_000, 440_000, 70_000),
            Straight(111, 1_000, 424_000, 74_000, 440_000, 74_000),
        ];

        return [.. shapes.Concat(own).Select(WithCells)];
    }

    private static PublishedDitch Straight(long id, int widthMm, int fromX, int fromZ, int toX, int toZ)
    {
        // Along one of the axes of the map.
        var length = Math.Abs(toX - fromX) + Math.Abs(toZ - fromZ);
        var faces = Math.Max(1, length / CellMm);
        var ditch = new PublishedDitch(id, 0, widthMm, [new(fromX, fromZ), new(toX, toZ)], [], []);
        var bed = (int)(GroundUnits - (DepthOf(ditch) * UnitsPerMetre));
        return ditch with { Faces = [.. Enumerable.Repeat(new PublishedDitchFace(length / faces, bed), faces)] };
    }

    // The chain: cell k lies k · T/n along the trace.
    private static PublishedDitch WithCells(PublishedDitch ditch)
    {
        var lengths = ditch.Trace
            .Zip(ditch.Trace.Skip(1), (a, b) => new Vector2(a.X, a.Z).DistanceTo(new Vector2(b.X, b.Z)))
            .ToArray();
        // The type of a cell belongs to the working state of the simulation, which Game does not name.
        var cells = ditch.Cells.ToList();
        for (var k = 0; k <= ditch.Faces.Count; k++)
        {
            var along = lengths.Sum() * k / ditch.Faces.Count;
            var chord = 0;
            while (chord < lengths.Length - 1 && along > lengths[chord])
            {
                along -= lengths[chord++];
            }

            var (from, to) = (ditch.Trace[chord], ditch.Trace[chord + 1]);
            var point = new Vector2(from.X, from.Z).Lerp(new Vector2(to.X, to.Z), along / lengths[chord]);
            cells.Add(new(((int)point.Y / CellMm * MapCells) + ((int)point.X / CellMm)));
        }

        return ditch with { Cells = cells };
    }

    // Level and level less ground of every cell, as the solver paints them (obras-hidraulicas 012b).
    private void SetWater(float fill, bool withDryOnes = false)
    {
        var values = new float[MapCells * MapCells * 2];
        for (var cell = 0; cell < MapCells * MapCells; cell++)
        {
            var (column, row) = (cell % MapCells, cell / MapCells);
            var ground = HeightOf(column, row) / UnitsPerMetre;
            var isRiver = column is >= 225 and <= 232 && row < SlopeRow;
            var centre = Centre(column, row);
            var isTrench = Geometry2D.GetClosestPointToSegment(centre, new(40.3f, 100.7f), new(80.3f, 120.7f))
                .DistanceTo(centre) <= CellMetres / 2;
            var level = isRiver ? RiverLevelM : isTrench ? TrenchLevelM : ground;
            (values[cell * 2], values[(cell * 2) + 1]) = (level, isRiver ? level : isTrench ? TrenchLevelM : 0);
        }

        foreach (var ditch in _ditches)
        {
            FillDitch(ditch, withDryOnes && StaysDry(ditch) ? 0 : fill, values);
        }

        var bytes = new byte[values.Length * sizeof(float)];
        Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length);
        using var image = Image.CreateFromData(MapCells, MapCells, false, Image.Format.Rgf, bytes);
        var texture = ImageTexture.CreateFromImage(image);
        _sheetMaterial!.SetShaderParameter("surface", texture);
        _ribbonMaterial!.SetShaderParameter("surface", texture);
    }

    private static Vector2 Centre(int column, int row) => new((column + 0.5f) * CellMetres, (row + 0.5f) * CellMetres);

    private static void FillDitch(PublishedDitch ditch, float fill, float[] values)
    {
        var faces = ditch.Faces;
        for (var k = 0; k < ditch.Cells.Count; k++)
        {
            var cell = ditch.Cells[k].Value;
            // As the simulation has it, the floor of the ditch in a cell is the lowest bed of its faces.
            var (before, after) = (faces[Math.Max(0, k - 1)], faces[Math.Min(k, faces.Count - 1)]);
            var bed = Math.Min(before.BedElevationUnits, after.BedElevationUnits) / UnitsPerMetre;
            var ground = HeightOf(cell % MapCells, cell / MapCells) / UnitsPerMetre;
            // The hole of a mouth holds no water of the ditch.
            if (ground < bed - DepthOf(ditch))
            {
                continue;
            }

            var level = bed + (fill > 0 ? (fill * DepthOf(ditch)) + StepsM[k % StepsM.Length] : 0);
            (values[cell * 2], values[(cell * 2) + 1]) = (level, Math.Min(level - ground, -LeastInsideM));
        }
    }
}
#endif
