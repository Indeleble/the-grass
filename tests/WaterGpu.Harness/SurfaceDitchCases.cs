using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// The surface of the water over a ditch (obras hidráulicas 012b): the level of the ditch and the depth over the
/// ground of the cell, negative while the water is inside it, in the same whole units as <see cref="DitchLevel"/>.
/// </summary>
internal static class SurfaceDitchCases
{
    private const int ChannelsPerTexel = 2;
    private const int Substeps = 8;

    // A flat ground at 10 m with a chain of ditches to the east, 0.3 m deep and narrow enough to truncate.
    private const int Side = 32;
    private const int Row = 10;
    private const int Head = 4;
    private const int Faces = 10;
    private const double Ground = 10;
    private const double DitchBed = 9.7;
    private const int WidthCm = 30;

    // From a dry ditch to one that overflows: it holds 1800 units at the ends and in the middle.
    private const int UnitsBetweenCells = 517;

    // The mouth of obras hidráulicas 038 with 0.5 m of water over 9.00 and the ditch bed at 9.70.
    private const int HoleLevelUnits = (int)(9.5 * CoreValley.UnitsPerMetre);
    private const int HoleDepthUnits = CoreValley.UnitsPerMetre / 2;
    private const int HoleX = 19;

    public static IReadOnlyDictionary<string, Func<string?>> All { get; } = new Dictionary<string, Func<string?>>
    {
        ["surface-ditch"] = Ditch,
        ["surface-mouth"] = Mouth,
        ["surface-grow"] = Grow,
        ["surface-after-load"] = AfterLoad,
    };

    // The water set by hand, painted before any substep moves it, and again at the end of the step.
    private static string? Ditch()
    {
        var (valley, channels) = Chain();
        using var gpu = valley.NewGpu();
        gpu.Load(valley.Start);
        var surface = gpu.Surface!;
        gpu.BeginStep(1, new WaterStepInput { ChannelEdits = channels }, Substeps);
        var still = Painted(surface, valley, channels, gpu.ReadWater(), "a ditch half full");
        gpu.Advance(int.MaxValue);

        return still ?? Painted(surface, valley, channels, gpu.ReadWater(), "after a step");
    }

    private static string? Mouth()
    {
        var map = ChannelWaterMaps.MouthDry(1);
        using var gpu = map.Valley.NewGpu();
        gpu.Load(map.Valley.Start);
        var surface = gpu.Surface!;
        gpu.BeginStep(1, map.StepInput(1), map.Substeps);
        gpu.Advance(int.MaxValue);
        var all = Painted(surface, map.Valley, map.Channels, gpu.ReadWater(), "a mouth");

        var hole = map.Valley.Cell(HoleX, ChannelWaterMaps.PitRow).Value * ChannelsPerTexel;
        var texels = Texels(surface);
        var (level, depth) = (Units(texels[hole]), Units(texels[hole + 1]));

        return all ?? (level == HoleLevelUnits && depth == HoleDepthUnits
            ? null
            : $"the cell of the hole: level {level} and depth {depth} units, expected {HoleLevelUnits} and "
                + $"{HoleDepthUnits}");
    }

    // Painted, then a step whose new ditches make the buffers grow, then painted again.
    private static string? Grow()
    {
        var (valley, channels) = Chain();
        using var gpu = valley.NewGpu();
        gpu.Load(valley.Start);
        var surface = gpu.Surface!;
        gpu.BeginStep(1, new WaterStepInput { ChannelEdits = channels }, Substeps);
        gpu.Advance(int.MaxValue);
        var before = Painted(surface, valley, channels, gpu.ReadWater(), "before the growth");

        var allocated = gpu.ChannelBytesAllocated;
        var more = ChannelWaterMaps.Sorted(Enumerable.Range(20, 4).SelectMany(z => Enumerable.Range(0, Side - 1)
            .Select(x => Edit(valley, x, z))));
        gpu.BeginStep(2, new WaterStepInput { ChannelEdits = more }, Substeps);
        gpu.Advance(int.MaxValue);
        if (gpu.ChannelBytesAllocated <= allocated)
        {
            return "the buffers did not grow: the case proves nothing";
        }

        return before ?? Painted(surface, valley, [.. channels, .. more], gpu.ReadWater(), "after the growth");
    }

    // A load empties the headers: until the first step there is no ditch, whatever the game before had.
    private static string? AfterLoad()
    {
        var (valley, channels) = Chain();
        using var gpu = valley.NewGpu();
        gpu.Load(valley.Start);
        var surface = gpu.Surface!;
        gpu.BeginStep(1, new WaterStepInput { ChannelEdits = channels }, Substeps);
        gpu.Advance(int.MaxValue);
        var dug = Painted(surface, valley, channels, gpu.ReadWater(), "with ditches");
        gpu.Load(valley.Start);

        return dug ?? Painted(surface, valley, [], gpu.ReadWater(), "after a Load, before its first step");
    }

    private static (CoreValley Valley, ChannelEdit[] Channels) Chain()
    {
        var valley = ChannelWaterMaps.Valley(
            new GridShape(Side, Side, 16), (_, _) => Ground,
            (x, z) => z == Row && x >= Head && x <= Head + Faces
                ? (x - Head) * UnitsBetweenCells / (double)CoreValley.UnitsPerMetre
                : 0,
            CoreValley.TwinParameters);

        return (valley, [.. Enumerable.Range(Head, Faces).Select(x => Edit(valley, x, Row))]);
    }

    private static ChannelEdit Edit(CoreValley valley, int x, int z) =>
        ChannelWaterMaps.Channel(valley, ChannelWaterMaps.East(valley, x, z), DitchBed, widthCm: WidthCm);

    // Every cell against the twin, in whole water units: the level is some metres, which a float holds to the unit.
    private static string? Painted(
        GpuWaterSurface surface, CoreValley valley, ChannelEdit[] channels, int[] water, string when)
    {
        var bed = CoreValley.BedUnits(valley.Bed);
        var table = channels.ToDictionary(edit => edit.Face.Value, edit => edit.Channel!.Value);
        var ditches = new DitchCells(valley.Shape, bed, table);
        foreach (var edit in channels)
        {
            ditches.UpdateFace(edit.Face);
        }

        var texels = Texels(surface);
        for (var cell = 0; cell < water.Length; cell++)
        {
            var level = ditches.TryGet(new CellIndex(cell), out var ditch)
                ? DitchLevel.Surface(bed[cell], water[cell], ditch)
                : DitchLevel.Surface(bed[cell], water[cell]);
            var painted = (
                Level: Units(texels[cell * ChannelsPerTexel]), Depth: Units(texels[(cell * ChannelsPerTexel) + 1]));
            if (painted.Level != level || painted.Depth != level - bed[cell])
            {
                return $"{when}: cell {cell} painted level {painted.Level} and depth {painted.Depth} units, expected "
                    + $"{level} and {level - bed[cell]}";
            }
        }

        return null;
    }

    private static long Units(float metres) => (long)Math.Round((double)metres * CoreValley.UnitsPerMetre);

    private static float[] Texels(GpuWaterSurface surface)
    {
        surface.Refresh();
        var bytes = RenderingServer.GetRenderingDevice().TextureGetData(surface.Texture.Texture, 0);
        var texels = new float[bytes.Length / sizeof(float)];
        Buffer.BlockCopy(bytes, 0, texels, 0, bytes.Length);

        return texels;
    }
}
