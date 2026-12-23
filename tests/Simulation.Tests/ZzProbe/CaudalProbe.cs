using System.IO;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.ZzProbe;

// Throwaway probe (r710-caudal): never committed.
public sealed class CaudalProbe
{
    private const string Out = @"C:\GameDev\The Grass\.claude\worktrees\r710-caudal\tests\Simulation.Tests\ZzProbe\out.txt";

    [Trait("Category", "Probe")]
    [Fact]
    public void Measure()
    {
        if (System.Environment.GetEnvironmentVariable("R710_PROBE") != "1")
        {
            return;
        }

        var content = global::TheGrass.Simulation.Tests.Content.DataFolderTests.LoadBaseGame();
        var request = global::TheGrass.Content.BaseGameContent.NewGame(content, "development");
        SessionRequest? mountedWith = null;
        var created = SessionCreation.Create(request, r =>
        {
            mountedWith = r;
            return GameSession.Build(r);
        });
        var session = created.Session!;
        var water = mountedWith!.Terrain.StaticWater;
        var kind = new byte[session.WaterSimulation.Export().State.Shape.CellCount];
        Mark(kind, water.Wadis, 4);
        Mark(kind, water.Meanders, 3);
        Mark(kind, water.Pond, 2);
        Mark(kind, water.Channel, 1);
        File.WriteAllText(
            Out,
            $"channel {water.Channel.Count} pond {water.Pond.Count} meanders {water.Meanders.Count} wadis {water.Wadis.Count}\n");
        Sample(session, kind, "settled");
        var runner = new global::TheGrass.Simulation.Loop.InlineSimulationRunner(session.World);
        for (var step = 1; step <= 7 * 1_440; step++)
        {
            runner.Authorize(session.World.StepCount + 1);
            runner.TryTakeResult(out _);
            if (step % 360 == 0)
            {
                Sample(session, kind, $"step {step} (h {step / 60})");
            }
        }
    }

    private static void Mark(byte[] kind, System.Collections.Generic.IReadOnlyList<CellIndex> cells, byte value)
    {
        foreach (var cell in cells)
        {
            kind[cell.Value] = value;
        }
    }

    private static void Sample(GameSession session, byte[] kind, string label)
    {
        var state = session.WaterSimulation.Export().State;
        var perMetre = (double)CpuWaterSolver.UnitsPerElevationUnit * 10_000;
        var visible = CellWaterStates.VisibleUnits(0.05);
        var count = new int[5];
        var wet = new int[5];
        var max = new double[5];
        var sum = new double[5];
        double volume = 0;
        for (var cell = 0; cell < kind.Length; cell++)
        {
            var units = state.WaterAt(new CellIndex(cell));
            var depth = units / perMetre;
            volume += depth * 4.0;
            wet[kind[cell]] += units > 0 ? 1 : 0;
            if (units >= visible)
            {
                count[kind[cell]]++;
                sum[kind[cell]] += depth;
                max[kind[cell]] = System.Math.Max(max[kind[cell]], depth);
            }
        }

        string Part(int k, string name) =>
            $"{name} vis {count[k]} wet {wet[k]} max {max[k]:F3} mean {(count[k] > 0 ? sum[k] / count[k] : 0):F3}";
        File.AppendAllText(
            Out,
            $"{label}: V {volume:F0} m3 | {Part(1, "channel")} | {Part(0, "other")} | {Part(2, "pond")} | {Part(3, "meander")} | {Part(4, "wadi")}\n");
    }
}
