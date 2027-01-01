using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// What the flow of a channel leaves in its record on the GPU (obras hidráulicas 012): at rest when its chunk goes
/// still or its block goes to other ditches, bit for bit when its block moves, and never a number that is not finite.
/// </summary>
internal static class ChannelRecordCases
{
    // More ditches in the chunks of the pit: dry ones, that change nothing of the water, and some under it.
    private const double DryBed = 9.8;
    private const double PondBed = 8.7;
    private const int StepsWithWater = 10;

    public static IReadOnlyDictionary<string, Func<string?>> All { get; } = new Dictionary<string, Func<string?>>
    {
        ["channel-water-still"] = StillChunkAtRest,
        ["channel-water-reused"] = ReusedBlockAtRest,
        ["channel-water-kept"] = KeptBitForBit,
        ["invalid-channel-nan"] = () => InvalidFlow(float.NaN),
        ["invalid-channel-infinity"] = () => InvalidFlow(float.PositiveInfinity),
    };

    // ChannelFlowTests.AChannelWhoseChunkGoesStill_IsLeftAtRest: in a ditch of 1 m², 21 units are just above a film of
    // 80 units of depth, and the substep that moves them, 10 at most through each of its two channels, leaves a film.
    private static string? StillChunkAtRest()
    {
        const int water = 21;
        var parameters = CoreValley.TwinParameters with { MinFlowDepthMetres = new Ratio(2, 1_000) };
        var valley = ChannelWaterMaps.Valley(
            new GridShape(16, 16, 4), (_, _) => 10.1,
            (x, z) => x == 2 && z == 2 ? water / (double)CoreValley.UnitsPerMetre : 0, parameters);
        using var pair = new ChannelPair(valley) { IsShort = true };
        var edits = Enumerable.Range(1, 2).Select(x => ChannelWaterMaps.Channel(valley, ChannelWaterMaps.East(valley, x, 2), 9.7));
        pair.Step(new WaterStepInput { ChannelEdits = [.. edits] }, 1);
        if (!Flows(pair.Gpu.ExportState()) || !Flows(pair.Twin))
        {
            return "nothing ran along the channel: the case proves nothing";
        }

        // Twice, so that both copies are seen.
        for (var step = 2; step <= 3; step++)
        {
            pair.Step(new WaterStepInput(), 1);
            var left = ChannelPair.ChannelsOf(pair.Gpu.ExportState());
            if (pair.Gpu.ActiveChunkList().Length > 0 || left.Any(channel => channel.Flow != 0 || channel.Remainder != 0))
            {
                return $"step {step}: a still channel keeps a flow or a remainder ({string.Join(' ', left)})";
            }

            if (pair.Compare($"still channel, step {step}") is { } failure)
            {
                return failure;
            }
        }

        return null;
    }

    // The ditches of a chunk go with water in them, and a step later as many others, new ones under the water of the
    // pit, take their block: they start with no flow.
    private static string? ReusedBlockAtRest()
    {
        var map = ChannelWaterMaps.Pit();
        var pond = Enumerable.Range(2, map.Channels.Length)
            .Select(x => ChannelWaterMaps.Channel(map.Valley, ChannelWaterMaps.East(map.Valley, x, 5), PondBed))
            .ToArray();
        ChannelEdit[] gone = [.. map.Channels.Select(edit => ChannelEdit.Removal(edit.Face))];
        if (!TakesTheBlockOf(map, gone, pond))
        {
            return "the new ditches take another block: the case proves nothing";
        }

        using var pair = new ChannelPair(map.Valley) { IsShort = true };
        for (var step = 1; step <= StepsWithWater; step++)
        {
            pair.Step(map.StepInput(step), map.Substeps);
        }

        if (!Flows(pair.Gpu.ExportState()))
        {
            return "nothing ran along the first ditches: the case proves nothing";
        }

        pair.Step(new WaterStepInput { ChannelEdits = gone }, map.Substeps);
        pair.Step(new WaterStepInput { ChannelEdits = pond }, map.Substeps);

        return pair.Compare("the step with the new ditches");
    }

    // Two runs on the GPU, one of them with dry ditches that move the block of the chain and make the buffers grow:
    // they change nothing of the water, so the chain keeps its flows and its remainders to the bit.
    private static string? KeptBitForBit()
    {
        var map = ChannelWaterMaps.Pit();
        using var alone = map.Valley.NewGpu();
        using var moved = map.Valley.NewGpu();
        alone.Load(map.Valley.Start);
        moved.Load(map.Valley.Start);
        long allocated = 0;
        for (var step = 1; step <= StepsWithWater + 3; step++)
        {
            var dry = step switch
            {
                StepsWithWater + 1 => DryDitches(map.Valley, 0, 3),
                StepsWithWater + 2 => DryDitches(map.Valley, 21, 10),
                _ => null,
            };
            allocated = step == StepsWithWater ? moved.ChannelBytesAllocated : allocated;
            Step(alone, step, map.StepInput(step), map.Substeps);
            Step(moved, step, dry is null ? map.StepInput(step) : new WaterStepInput { ChannelEdits = dry }, map.Substeps);
        }

        var (expected, actual) = (alone.ExportState(), moved.ExportState());
        var chain = ChannelPair.ChannelsOf(expected);
        if (moved.ChannelBytesAllocated <= allocated || chain.All(channel => channel.Remainder == 0))
        {
            return "the buffers did not grow or no remainder was kept: the case proves nothing";
        }

        return HarnessCases.Difference(expected, actual, "with more ditches")
            ?? (chain.SequenceEqual(ChannelPair.ChannelsOf(actual).IntersectBy(
                    chain.Select(channel => channel.Face), channel => channel.Face))
                ? null
                : "the chain has other flows or remainders after its block moved");
    }

    // CA-HID029c-6 for the channels: nothing caps a flow that is not finite there, so it would last and the export
    // would fail: `WaterState.LoadChannelsFrom` rejects it, so it never gets saved.
    private static string? InvalidFlow(float flow)
    {
        var map = ChannelWaterMaps.Pit();
        using var gpu = map.Valley.NewGpu();
        gpu.Load(map.Valley.Start);
        Step(gpu, 1, map.StepInput(1), map.Substeps);
        gpu.WaitSummary(1);
        gpu.SpoilChannelFlow(map.Channels[0].Face, flow);
        Step(gpu, 2, new WaterStepInput(), map.Substeps);

        return ReadbackCases.InvalidUntilLoad(gpu, map.Valley, 2, "channel flow not finite");
    }

    private static ChannelEdit[] DryDitches(CoreValley valley, int firstRow, int rows) =>
        ChannelWaterMaps.Sorted(Enumerable.Range(firstRow, rows)
            .SelectMany(z => Enumerable.Range(20, 11)
                .Select(x => ChannelWaterMaps.Channel(valley, ChannelWaterMaps.East(valley, x, z), DryBed))));

    // The table of the twin of the records, fed the same edits: the base of a block is the first word of its header.
    private static bool TakesTheBlockOf(DitchMap map, ChannelEdit[] gone, ChannelEdit[] pond)
    {
        var records = new GpuChannelRecords(map.Valley.Shape, map.Valley.Bed);
        uint BaseOf(ChannelEdit edit) =>
            records.HeaderOf(map.Valley.Shape.ChunkOf(new CellIndex(edit.Face.Value / 2)).Value)[0];

        records.Apply([], map.Channels);
        var before = BaseOf(map.Channels[0]);
        records.Apply([], gone);
        records.Apply([], pond);

        return BaseOf(pond[0]) == before;
    }

    private static bool Flows(WaterState state) =>
        ChannelPair.ChannelsOf(state).Any(channel => channel.Flow != 0);

    private static void Step(GpuWaterSolver gpu, long step, WaterStepInput input, int substeps)
    {
        gpu.BeginStep(step, input, substeps);
        gpu.Advance(substeps);
    }
}
