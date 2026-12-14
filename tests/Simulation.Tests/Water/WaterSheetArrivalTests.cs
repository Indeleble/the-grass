using TheGrass.Simulation.Tests.Guardado;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Simulation.Tests.Water.WaterProcessesTests;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// Historia 029f (D70): the sheet asked for at step p enters the state when it is published at p + R, never when it
/// arrives; the hash carries only the step asked for until then.
/// </summary>
public sealed class WaterSheetArrivalTests
{
    private const long Asked = 2;

    // CA-HID029f-1.
    [Fact]
    public void Hash_DoesNotDependOnWhenTheSheetArrives()
    {
        using var onTime = Asking();
        using var late = Asking();
        late.Solver.HoldSheets = true;

        for (var step = 1; step < Asked + Delay; step++)
        {
            onTime.Run(1);
            late.Run(1);
            Assert.Equal(onTime.Hash(), late.Hash());
        }
    }

    // CA-HID029f-2.
    [Fact]
    public void LateSheet_IsWaitedForAtPPlusR_AndIsTheSameSheet()
    {
        using var onTime = Asking();
        using var late = Asking();
        late.Solver.HoldSheets = true;

        onTime.Run((int)(Asked + Delay));
        late.Run((int)(Asked + Delay));

        var sheet = Assert.IsType<WaterSheet>(late.Water.Publication.Sheet);
        Assert.Equal(Asked, sheet.Step);
        Assert.Equal(onTime.Water.Publication.Sheet!.Water.ToArray(), sheet.Water.ToArray());
        Assert.Equal(1, late.Solver.SheetWaits);
        Assert.Equal(onTime.Hash(), late.Hash());
    }

    // CA-HID029f-3: saved between p and p + R with the sheet still in the solver.
    [Fact]
    public void SavedWithTheSheetPending_WaitsForIt_AndTheLoadedGamePublishesIt()
    {
        using var uncut = Asking();
        using var saved = Asking();
        saved.Solver.HoldSheets = true;
        const int cut = (int)Asked + 1;
        uncut.Run(cut);
        saved.Run(cut);

        using var loaded = Asking();
        loaded.Load(SavableStateRoundTrip.Exported(saved.Water.State), saved.CompletedSteps);

        Assert.Equal(1, saved.Solver.SheetWaits);
        Assert.Equal(uncut.Hash(), loaded.Hash());
        for (var step = cut + 1; step <= Asked + Delay + 1; step++)
        {
            uncut.Run(1);
            loaded.Run(1);
            Assert.Equal(uncut.Hash(), loaded.Hash());
        }

        Assert.Equal(uncut.Water.Publication.Sheet!.Water.ToArray(), loaded.Water.Publication.Sheet!.Water.ToArray());
    }

    // A deposit and a sheet asked for at step p.
    private static TestWorld Asking()
    {
        var world = new TestWorld();
        world.OnCommands = step =>
        {
            if (step == Asked)
            {
                world.Water.Requests.Deposit(new WaterDeposit(new CellIndex(At(4, 4)), 900));
                world.Water.Publication.RequestSheet();
            }
        };

        return world;
    }
}
