using TheGrass.Simulation.Resources;
using Xunit;

namespace TheGrass.Simulation.Tests.Resources;

/// <summary>The account of conservation (F4) over random commands (recursos-y-materiales 010).</summary>
public class ConservationRandomTests
{
    private const int Commands = 10_000;

    // CA-12
    [Fact]
    public void RandomCommands_KeepTheAccountOfEveryResourceAndVariantAtTheEndOfEachPhase()
    {
        var game = new RandomResourceGame(audited: true);

        game.Run(Commands, step => Assert.Empty(game.Audit!.Check(game.Sites)));

        // Every kind of command has to have gone through at least once, or the account proves little.
        Assert.Equal(RandomResourceGame.Kinds, game.Applied.Count);
    }

    // CA-REC010-2
    [Fact]
    public void Check_AnAmountThatDidNotEnter_IsNamedByResourceVariantAndKind()
    {
        var game = new RandomResourceGame(audited: true);
        game.Run(200, _ => { });
        var lot = game.StoneLot(1);

        game.Sites.Deposit(game.Sites.Create(SiteKind.Storage), lot);

        Assert.Equal(
            new ConservationViolation(ConservationViolationKind.Balance, "stone", lot.Variant),
            Assert.Single(game.Audit!.Check(game.Sites)));
    }

    // CA-12, CA-REC010-2
    [Fact]
    public void Check_MoreSetAsideThanThereIs_IsNamedForTheStorageAndForTheTotals()
    {
        var game = new RandomResourceGame(audited: true);
        var lot = game.StoneLot(1);
        var storage = game.Sites.Ids[0];
        game.Sites.Deposit(storage, lot);
        game.Audit!.Entered(lot.Variant, 1);

        game.Sites.Reset(storage, Hold.None(lot.Variant).WithReserved(5));

        Assert.Equal(
            [
                new ConservationViolation(ConservationViolationKind.OverSetAside, "stone", lot.Variant),
                new ConservationViolation(ConservationViolationKind.StockRange, "stone", lot.Variant),
            ],
            game.Audit.Check(game.Sites));
    }

    // CA-REC010-3
    [Fact]
    public void Run_WithoutTheInstrumentation_GivesTheSameState()
    {
        var audited = new RandomResourceGame(audited: true);
        var plain = new RandomResourceGame(audited: false);

        audited.Run(2_000, _ => { });
        plain.Run(2_000, _ => { });

        Assert.Null(plain.Sites.Audit);
        Assert.Equal(audited.Bytes(), plain.Bytes());
    }
}
