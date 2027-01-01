using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// The water along the ditches on the GPU against the twin (obras hidráulicas 012; ADR-0020 D9). The dynamics may
/// differ within a tolerance; the balance of the GPU is exact to the unit.
/// </summary>
internal static class ChannelWaterCases
{
    private const int StepsBetweenChecks = 50;
    private const int Film = 80;

    public static IReadOnlyDictionary<string, Func<string?>> All { get; } = new Dictionary<string, Func<string?>>
    {
        ["channel-water-tank"] = () => Parity(ChannelWaterMaps.Pit(), "tank"),
        ["channel-water-dry-tank"] = () => Parity(ChannelWaterMaps.Pit(100, depth: 0), "empty tank", reaches: false),
        ["channel-water-straight0"] = () => Parity(ChannelWaterMaps.Stroke("straight0", 600), "straight 0°"),
        ["channel-water-straight45"] = () => Parity(ChannelWaterMaps.Stroke("straight45", 600), "straight 45°"),
        ["channel-water-narrow"] = () => Parity(ChannelWaterMaps.Narrow(1_800), "0.2 × 0.2"),
        ["channel-water-wide"] = () => Parity(ChannelWaterMaps.Wide(600), "1 × 1"),
        ["channel-water-flooded"] = () => Parity(ChannelWaterMaps.Flooded(200), "flooded"),
        ["channel-water-arcs5"] = () => Parity(ChannelWaterMaps.Stroke("arcs5", 600), "arcs of 5 m"),
        ["channel-water-river"] = () => Parity(ChannelWaterMaps.River(400), "river"),
        ["channel-water-mouth-out"] = () => Parity(ChannelWaterMaps.MouthOut(600), "out of a hole"),
        ["channel-water-mouth-dry"] = MouthDry,
        ["channel-water-mouth-deep"] = MouthDeep,
        ["channel-water-mouth-in"] = MouthIn,
        ["channel-water-trench-out"] = () => Parity(ChannelWaterMaps.TrenchOut(600), "out of a fed trench"),
        ["channel-water-trench-in"] = () => Parity(ChannelWaterMaps.TrenchIn(600), "falling into a trench"),
        ["channel-water-union3"] = () => Parity(ChannelWaterMaps.Union3(600), "a ditch that splits"),
        ["channel-water-union4"] = () => Parity(ChannelWaterMaps.Union4(600), "a crossing"),
        ["channel-water-shares"] = () => SharesOfTheDonor(isShut: false),
        ["channel-water-shares-shut"] = () => SharesOfTheDonor(isShut: true),
        ["channel-water-shut"] = ShutHalfWay,
        ["channel-water-open-end"] = () => Parity(ChannelWaterMaps.OpenEnd(600), "open end"),
        // Its 100 steps end before a cell of the sheet sits on the wet threshold.
        ["channel-water-open-end-slope"] =
            () => Parity(ChannelWaterMaps.OpenEnd(100, wide: true), "open end over a slope"),
        ["channel-water-open-end-shut"] =
            () => Parity(ChannelWaterMaps.OpenEnd(600, shutsOnTheWay: true), "open end shut and opened"),
        ["channel-water-film-below"] = () => ThinSheet(-1),
        ["channel-water-film-above"] = () => ThinSheet(1),
        ["channel-water-wakes"] = WakesAStillChunk,
        ["channel-water-grow"] = BuffersThatGrow,
        ["channel-water-moved"] = RecordsThatMove,
        ["channel-water-repeat"] = Repeat,
        ["channel-core-cost"] = CoreCost,
        ["channel-core-cost-dense"] = CoreCostDense,
    };

    // A bed above the water of the hole takes nothing, in either solver (CA-49).
    private static string? MouthDry() => Parity(
        ChannelWaterMaps.MouthDry(600), "out of a hole, bed above its water", reaches: false,
        also: (map, state) => map.Ditch.Sum(cell => (long)state.WaterAt(cell)) is var units && units != 0
            ? $"{units} units in the ditch"
            : null);

    // A ditch deeper than the hollow it takes from: water comes in and none goes over the land.
    private static string? MouthDeep() => Parity(
        ChannelWaterMaps.MouthDeep(600), "deeper than the hollow",
        also: (map, state) => ChannelWaterMaps.OutOfTheDitch(map, state) is var units && units != 0
            ? $"{units} units out of the ditch"
            : null);

    // Falls into the hole, which then rises over the bed and backs the water up (CA-51).
    private static string? MouthIn() => Parity(
        ChannelWaterMaps.MouthIn(600), "into a hole that rises",
        also: (map, state) => state.WaterAt(map.Hole) <= ChannelWaterMaps.UnitsAtTheBedOfTheMouth
            ? $"{state.WaterAt(map.Hole)} units in the hole: it never backs the water up"
            : null);

    private static string? Parity(
        DitchMap map, string label, bool reaches = true, Func<DitchMap, WaterState, string?>? also = null)
    {
        using var pair = new ChannelPair(map.Valley) { WetUnits = map.WetUnits };
        for (var step = 1; step <= map.Steps; step++)
        {
            pair.Step(map.StepInput(step), map.Substeps);
            if (step % StepsBetweenChecks != 0 && step != 1)
            {
                continue;
            }

            if ((pair.Compare($"{label}, step {step}") ?? pair.OneStep(map, step, $"{label}, after step {step}")) is
                { } failure)
            {
                return failure;
            }
        }

        pair.Report(label);

        return Broken(map, pair, also) is { } broken ? $"{label}: {broken}"
            : reaches ? Reached(map, pair, label)
            : pair.Compare(label);
    }

    // What a case asks beyond parity, of both solvers.
    private static string? Broken(DitchMap map, ChannelPair pair, Func<DitchMap, WaterState, string?>? also) =>
        also is null ? null : also(map, pair.Twin) ?? also(map, pair.Gpu.ExportState());

    private static string? Reached(DitchMap map, ChannelPair pair, string label)
    {
        var water = pair.Gpu.ExportState();

        return water.WaterAt(map.Far) == 0 ? $"{label}: no water at the far end of the ditch"
            : !CoreValley.Water(water).Any(units => units > map.WetUnits) ? $"{label}: no cell counts for the extent"
            : pair.Compare(label);
    }

    // Any net of ditches from old flows far above what its cells hold (obras hidráulicas 054): each channel takes its
    // share of the water under the ground, and no cell goes below zero. With all the gates shut, that water stays.
    private static string? SharesOfTheDonor(bool isShut)
    {
        for (var seed = 1; seed <= 20; seed++)
        {
            var (valley, channels) = ChannelWaterMaps.AnyNet(seed, isShut);
            using var pair = new ChannelPair(valley) { IsShort = true, WetUnits = ChannelWaterMaps.StrokeWetUnits };
            pair.Step(new WaterStepInput { ChannelEdits = channels }, substeps: 1);
            if (pair.Compare($"shares of the donor, seed {seed}") is { } failure)
            {
                return failure;
            }
        }

        return null;
    }

    // A gate shut in the middle of a chain with water in it: nothing more goes along that face.
    private static string? ShutHalfWay()
    {
        var map = ChannelWaterMaps.Pit(60);
        using var pair = new ChannelPair(map.Valley) { IsShort = true };
        var shut = map.Channels[map.Channels.Length / 2];
        for (var step = 1; step <= map.Steps; step++)
        {
            var input = step == 40
                ? new WaterStepInput
                {
                    ChannelEdits = [new ChannelEdit(shut.Face, shut.Channel!.Value with { OpeningPermille = 0 })],
                }
                : map.StepInput(step);
            pair.Step(input, map.Substeps);
            if (step % 10 == 0 && pair.Compare($"shut gate, step {step}") is { } failure)
            {
                return failure;
            }
        }

        return null;
    }

    // The film of a ditched cell is that of its ditch: the same sheet over the whole cell would not move.
    private static string? ThinSheet(int fromTheFilm)
    {
        var parameters = CoreValley.TwinParameters with
        {
            ActivationPeriodSubsteps = 4,
            MinFlowDepthMetres = new(2, 1_000),
        };
        var water = (Film / 4) + fromTheFilm;
        var valley = ChannelWaterMaps.Valley(
            new GridShape(8, 8, 4), (_, _) => 10.1,
            (x, z) => x == 2 && z == 2 ? water / (double)CoreValley.UnitsPerMetre : 0, parameters);
        using var pair = new ChannelPair(valley) { IsShort = true };
        var edit = ChannelWaterMaps.Channel(valley, ChannelWaterMaps.East(valley, 2, 2), 9.7);
        for (var step = 1; step <= 20; step++)
        {
            pair.Step(step == 1 ? new WaterStepInput { ChannelEdits = [edit] } : new WaterStepInput(), 8);
        }

        var moved = pair.Gpu.ExportState().WaterAt(valley.Cell(3, 2)) > 0;

        return moved != fromTheFilm > 0
            ? $"{water} units in a ditch: water {(moved ? "moved" : "did not move")}"
            : pair.Compare("thin sheet");
    }

    // A chunk that has gone still is not looked at again on its own: the new channel has to wake it.
    private static string? WakesAStillChunk()
    {
        const int water = 60;
        var parameters = CoreValley.TwinParameters with
        {
            ActivationPeriodSubsteps = 4,
            MinFlowDepthMetres = new(2, 1_000),
        };
        var valley = ChannelWaterMaps.Valley(
            new GridShape(16, 16, 4), (_, _) => 10.1,
            (x, z) => x == 2 && z == 2 ? water / (double)CoreValley.UnitsPerMetre : 0, parameters);
        using var pair = new ChannelPair(valley) { IsShort = true };
        for (var step = 1; step <= 3; step++)
        {
            pair.Step(new WaterStepInput(), 8);
        }

        var edit = ChannelWaterMaps.Channel(valley, ChannelWaterMaps.East(valley, 2, 2), 9.7);
        pair.Step(new WaterStepInput { ChannelEdits = [edit] }, 8);
        if (pair.Gpu.ExportState().WaterAt(valley.Cell(3, 2)) == 0)
        {
            return "a channel dug in a still chunk lets nothing out";
        }

        return pair.Compare("woken chunk");
    }

    // New ditches, enough for the buffers to grow, while water runs along the first one.
    private static string? BuffersThatGrow()
    {
        var map = ChannelWaterMaps.Pit();
        using var pair = new ChannelPair(map.Valley) { IsShort = true };
        for (var step = 1; step <= 20; step++)
        {
            pair.Step(map.StepInput(step), map.Substeps);
        }

        var before = pair.Gpu.ChannelBytesAllocated;
        var more = Enumerable.Range(21, 10)
            .SelectMany(z => Enumerable.Range(0, 30)
                .Select(x => ChannelWaterMaps.Channel(map.Valley, ChannelWaterMaps.East(map.Valley, x, z), 9.8)));
        pair.Step(new WaterStepInput { ChannelEdits = ChannelWaterMaps.Sorted(more) }, map.Substeps);
        if (pair.Gpu.ChannelBytesAllocated <= before)
        {
            return "the buffers did not grow: the case proves nothing";
        }

        var failure = pair.Compare("the step with the new ditches");
        for (var step = 22; step <= 30; step++)
        {
            pair.Step(new WaterStepInput(), map.Substeps);
        }

        return failure ?? pair.Compare("after the buffers grew");
    }

    // More ditches in the chunks of the first one, and then without them: its records move to another block each time,
    // and what they leave behind must not move water again. One gate of the chain shuts on the way.
    private static string? RecordsThatMove()
    {
        var map = ChannelWaterMaps.Pit();
        using var pair = new ChannelPair(map.Valley) { IsShort = true };
        var more = Enumerable.Range(12, 3)
            .SelectMany(z => Enumerable.Range(20, 11).Select(x => ChannelWaterMaps.East(map.Valley, x, z)))
            .ToArray();
        var shut = map.Channels[^2];
        for (var step = 1; step <= 40; step++)
        {
            pair.Step(step switch
            {
                10 => new WaterStepInput
                {
                    ChannelEdits = ChannelWaterMaps.Sorted(
                        more.Select(face => ChannelWaterMaps.Channel(map.Valley, face, 9.8))
                            .Append(new ChannelEdit(shut.Face, shut.Channel!.Value with { OpeningPermille = 0 }))),
                },
                20 => new WaterStepInput
                {
                    ChannelEdits = ChannelWaterMaps.Sorted(more.Select(ChannelEdit.Removal)),
                },
                _ => map.StepInput(step),
            }, map.Substeps);
            if (step % 10 is 0 or 1 && pair.Compare($"moved records, step {step}") is { } failure)
            {
                return failure;
            }
        }

        return null;
    }

    // Two runs of the same case on the GPU, one of them with every step in pieces (ADR-0020, criterion 8).
    private static string? Repeat()
    {
        var map = ChannelWaterMaps.River(200);
        var whole = Run(map, map.Substeps);
        var again = Run(map, map.Substeps);
        var pieces = Run(map, 3);

        return SameState(whole, again, "a second run") ?? SameState(whole, pieces, "the steps in pieces");
    }

    private static WaterState Run(DitchMap map, int piece)
    {
        using var gpu = map.Valley.NewGpu();
        gpu.Load(map.Valley.Start);
        for (var step = 1; step <= map.Steps; step++)
        {
            gpu.BeginStep(step, map.StepInput(step), map.Substeps);
            while (gpu.Advance(piece) > 0)
            {
            }
        }

        return gpu.ExportState();
    }

    private static string? SameState(WaterState expected, WaterState actual, string what)
    {
        var (left, right) = (ChannelPair.ChannelsOf(expected), ChannelPair.ChannelsOf(actual));

        return left.SequenceEqual(right)
            ? HarnessCases.Difference(expected, actual, what)
            : $"{what}: other channel flows";
    }

    // ADR-0020, criterion 1, and CA-46: the loads of spike S-7d. A datum, never a condition: it is compared with
    // another build at the same place of the series, and the first run only warms the GPU up.
    private static string? CoreCost()
    {
        foreach (var load in (string[])["none", "none", "200", "200-grouped", "2000", "none", "200", "200-grouped", "2000"])
        {
            Measure($"S-7d {load}", ChannelWaterMaps.SpikeLoad(load switch
            {
                "none" => 0,
                "2000" => 2_000,
                _ => 200,
            }, load == "200-grouped"));
        }

        return null;
    }

    // A comb of ditches. On even ground the map without ditches costs little more than half: the core waits for the
    // memory, and what repeats along the map seems to travel compressed; so only uneven ground compares like with
    // like (measured 2026-12-29).
    private static string? CoreCostDense()
    {
        foreach (var uneven in (bool[])[true, false])
        {
            foreach (var ditches in (int[])[0, 0, 2_000, 0, 2_000])
            {
                Measure(
                    $"dense {(uneven ? "uneven" : "even")} {ditches}", ChannelWaterMaps.DenseLoad(ditches, uneven));
            }
        }

        return null;
    }

    private static void Measure(string label, (CoreValley Valley, ChannelEdit[] Channels) load)
    {
        const int substeps = 20;
        const int warmUp = 3;
        const int measured = 30;
        using var gpu = load.Valley.NewGpu();
        gpu.Load(load.Valley.Start);
        var times = new List<double>();
        for (var step = 1; step <= warmUp + measured; step++)
        {
            gpu.BeginStep(
                step, step == 1 ? new WaterStepInput { ChannelEdits = load.Channels } : new WaterStepInput(), substeps);
            gpu.ReadOutflow();
            var watch = Stopwatch.StartNew();
            gpu.Advance(substeps);
            gpu.ReadOutflow();
            if (step > warmUp)
            {
                times.Add(watch.Elapsed.TotalMilliseconds / substeps);
            }
        }

        times.Sort();
        GD.Print($"channel-core-cost: {label}, {times[times.Count / 2]:F3} ms per substep (median of {measured} steps "
            + $"of {substeps}; least {times[0]:F3}); {ChannelWaterMaps.MarkedChunks(load.Valley, load.Channels)} of "
            + $"{load.Valley.Shape.ChunkCount} chunks marked");

        // Waits for the GPU: a read still in flight when the engine quits crashes it (TD-514).
        gpu.ExportState();
    }
}
