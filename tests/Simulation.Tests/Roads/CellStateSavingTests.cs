using System;
using System.IO;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// The saved bytes of the mud and the wear, taken from main before the two shared their store, and a load that fails
// (calidad-de-codigo 047, CA-H047-2 and CA-H047-3).
public class CellStateSavingTests
{
    // Count 3; (cell 4, 1 day), (cell 7, 2 days), (cell 9, 2 days).
    private const string MudBytes = "03000000" + "0400000001000000" + "0700000002000000" + "0900000002000000";

    // Count 3; (cell, use, traversals, has path): (2, 0, 1, false), (3, 119_000, 2, true), (8, 39_000, 0, false).
    private const string WearBytes = "03000000"
        + "02000000" + "0000000000000000" + "01000000" + "00"
        + "03000000" + "D8D0010000000000" + "02000000" + "01"
        + "08000000" + "5898000000000000" + "00000000" + "00";

    [Fact]
    public void TheMud_IsWrittenAsBefore() => Assert.Equal(MudBytes, Written(Mud()));

    [Fact]
    public void TheWear_IsWrittenAsBefore() => Assert.Equal(WearBytes, Written(Wear()));

    // The second site is out of order: the first one had already been read.
    [Fact]
    public void Mud_ThatFailsToLoad_IsLeftAsItWas()
    {
        var mud = Mud();

        Assert.Throws<InvalidDataException>(() => Load(
            mud, "02000000" + "0500000001000000" + "0100000001000000"));

        Assert.Equal(MudBytes, Written(mud));
        Assert.True(mud.IsMuddy(new(4)));
        Assert.False(mud.IsMuddy(new(5)));
    }

    [Fact]
    public void Wear_ThatFailsToLoad_IsLeftAsItWas()
    {
        var wear = Wear();

        Assert.Throws<InvalidDataException>(() => Load(
            wear,
            "02000000" + "0500000001000000000000000000000000" + "0100000001000000000000000000000000"));

        Assert.Equal(WearBytes, Written(wear));
        Assert.True(wear.HasPath(new(3)));
        Assert.Equal(0, wear.UseThousandths(new(5)));
    }

    // Cells arrive out of order, so that the written order is the one of the cells.
    private static MudState Mud()
    {
        var excess = new Excess();
        var mud = new MudState(MudRule.From(excessMm: 2, dryingDays: 2), new Dirt(), excess);
        excess.Cells = [Wet(4)];
        mud.CloseDay();
        excess.Cells = [Wet(9), Wet(7)];
        mud.CloseDay();

        return mud;
    }

    private static WearLayer Wear()
    {
        var wear = new WearLayer(PathWearRule.From(new Ratio(1, 20), 100, 40, 50), new Dry());
        wear.Restore(new(8), useThousandths: 39_000, hasPath: false);
        wear.Restore(new(5), useThousandths: 1, hasPath: false);
        wear.Restore(new(3), useThousandths: 120_000, hasPath: true);

        // Cell 5 is forgotten and leaves from the middle; 8 and 3 lose a twentieth, then gain it back.
        wear.CloseDay();
        wear.Restore(new(8), useThousandths: 39_000, hasPath: false);
        wear.Restore(new(3), useThousandths: 119_000, hasPath: true);
        wear.AddTraversal(new(3));
        wear.AddTraversal(new(2));
        wear.AddTraversal(new(3));

        return wear;
    }

    private static CellExcess Wet(int cell) => new(new CellIndex(cell), 3_000);

    private static string Written(ISavableState state)
    {
        var writer = new CanonicalWriter();
        state.WriteState(writer);

        return Convert.ToHexString(writer.WrittenBytes);
    }

    // Neither store asks anything of the load context.
    private static void Load(ISavableState state, string hex) =>
        state.ImportState(new CanonicalReader(Convert.FromHexString(hex)), state.StateVersion, context: null!);

    private sealed class Dirt : IMudGround
    {
        public MudGround At(CellIndex cell) =>
            new(IsDirtRoad: true, IsMudSubstrate: false, IsFootbridge: false);
    }

    private sealed class Excess : IDayExcess
    {
        public CellExcess[] Cells { get; set; } = [];

        public ReadOnlySpan<CellExcess> OfClosingDay() => Cells;
    }

    private sealed class Dry : IWearWater
    {
        public int DepthMm(CellIndex cell) => 0;
    }
}
