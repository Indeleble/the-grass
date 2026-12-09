using System;
using System.Globalization;
using System.Linq;
using TheGrass.Simulation.Commands;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

public class CommandKeyTests
{
    private const int ShuffleSeed = 20261207;
    private const int ShuffleRounds = 50;

    private static readonly CommandKey Middle = Key(
        step: 5, ApplyStage.General, instantMs: 100, CommandOrigin.System, emitter: 3, sequence: 10);

    // Each key goes before the next one because of the field named beside it, even though every field of lower
    // precedence points the other way.
    private static readonly CommandKey[] InOrder =
    [
        Key(1, ApplyStage.General, 900, CommandOrigin.Mod, 9, 90),
        Key(2, ApplyStage.Terrain, 900, CommandOrigin.Mod, 9, 90), // step
        Key(2, ApplyStage.General, 0, CommandOrigin.Mod, 9, 90), // stage
        Key(2, ApplyStage.General, 10, CommandOrigin.Player, 9, 90), // instant
        Key(2, ApplyStage.General, 10, CommandOrigin.System, 1, 90), // origin
        Key(2, ApplyStage.General, 10, CommandOrigin.System, 2, 5), // emitter
        Key(2, ApplyStage.General, 10, CommandOrigin.System, 2, 6), // sequence
        Key(2, ApplyStage.General, 10, CommandOrigin.Mod, 0, 0), // origin
        Key(2, ApplyStage.Births, 0, CommandOrigin.Player, 0, 0), // stage
    ];

    public static TheoryData<string, CommandKey> LaterInOneField => new()
    {
        { "step", Middle with { Step = 6 } },
        { "stage", Middle with { Stage = ApplyStage.Births } },
        { "instant", Middle with { InstantMs = 101 } },
        { "origin", Middle with { Origin = CommandOrigin.Mod } },
        { "emitter", Middle with { Emitter = new EmitterId(4) } },
        { "sequence", Middle with { Sequence = 11 } },
    };

    [Theory]
    [MemberData(nameof(LaterInOneField))]
    public void CompareTo_KeysDifferingInOneField_OrdersByThatField(string field, CommandKey later)
    {
        Assert.True(Middle.CompareTo(later) < 0, $"The smaller {field} must go first.");
        Assert.True(later.CompareTo(Middle) > 0, $"The larger {field} must go last.");
    }

    [Fact]
    public void Operators_AgreeWithCompareTo()
    {
        var same = Middle with { };
        var later = Middle with { Sequence = 11 };

        Assert.True(Middle < later);
        Assert.True(later > Middle);
        Assert.True(Middle <= same);
        Assert.True(Middle >= same);
        Assert.False(later <= Middle);
        Assert.False(Middle >= later);
    }

    [Fact]
    public void CompareTo_SameFields_IsZero()
    {
        Assert.Equal(0, Middle.CompareTo(Middle with { }));
    }

    [Fact]
    public void CompareTo_TerrainStage_GoesBeforeGeneral()
    {
        var terrain = Middle with { Stage = ApplyStage.Terrain };

        Assert.True(terrain.CompareTo(Middle) < 0);
    }

    [Fact]
    public void CompareTo_Origins_GoPlayerThenSystemThenMod()
    {
        var player = Middle with { Origin = CommandOrigin.Player };
        var mod = Middle with { Origin = CommandOrigin.Mod };

        Assert.True(player.CompareTo(Middle) < 0);
        Assert.True(Middle.CompareTo(mod) < 0);
    }

    [Fact]
    public void CompareTo_EarlierField_WinsOverEveryLaterOne()
    {
        for (var next = 1; next < InOrder.Length; next++)
        {
            Assert.True(InOrder[next - 1].CompareTo(InOrder[next]) < 0, $"Position {next} is out of order.");
        }
    }

    [Fact]
    public void Sort_ShuffledKeys_AlwaysGivesTheSameSequence()
    {
        var shuffler = new Random(ShuffleSeed);
        var keys = InOrder.ToArray();

        for (var round = 0; round < ShuffleRounds; round++)
        {
            shuffler.Shuffle(keys);
            Array.Sort(keys);

            Assert.Equal(InOrder, keys);
        }
    }

    [Theory]
    [InlineData("es-ES")]
    [InlineData("tr-TR")]
    public void Sort_UnderAnyCulture_GivesTheSameSequence(string culture)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);
            var keys = InOrder.Reverse().ToArray();

            Array.Sort(keys);

            Assert.Equal(InOrder, keys);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Default_IsTheFirstKeyPossible()
    {
        var first = default(CommandKey);

        Assert.Equal(Key(0, ApplyStage.Terrain, 0, CommandOrigin.Player, 0, 0), first);
        Assert.True(first.CompareTo(first with { Sequence = 1 }) < 0);
    }

    [Fact]
    public void CompareTo_ValuesOutOfAnyRange_OrdersThemWithoutThrowing()
    {
        var lowest = Key(long.MinValue, ApplyStage.Terrain, int.MinValue, CommandOrigin.Player, int.MinValue, long.MinValue);
        var highest = Key(
            long.MaxValue, (ApplyStage)byte.MaxValue, int.MaxValue, (CommandOrigin)byte.MaxValue, int.MaxValue,
            long.MaxValue);

        Assert.True(lowest.CompareTo(highest) < 0);
        Assert.True(highest.CompareTo(lowest) > 0);
    }

    private static CommandKey Key(
        long step, ApplyStage stage, int instantMs, CommandOrigin origin, int emitter, long sequence) =>
        new(step, stage, instantMs, origin, new EmitterId(emitter), sequence);
}
