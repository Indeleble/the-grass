using System;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Resources;

/// <summary>The account of conservation as a part of every game (montaje 016).</summary>
public class ConservationAuditTests
{
    private const int Steps = 2_000;

    // CA-MON016-1
    [Fact]
    public void Sites_WithoutAnAudit_CannotBeBuilt()
    {
        Assert.Throws<ArgumentNullException>(() => new ResourceSites(null!));
    }

    // CA-MON016-2
    [Fact]
    public void Check_AtTheEndOfEveryStepOfRandomMovements_RecordsNothing()
    {
        var game = new RandomResourceGame();

        var check = RunChecked(game, Steps);

        Assert.Empty(check.Violations);
        Assert.Equal(RandomResourceGame.Kinds, game.Applied.Count);
    }

    // CA-MON016-3
    [Fact]
    public void Check_AUnitThatIsLost_IsRecordedOnceWithItsStepResourceAndVariant()
    {
        LosingAudit? losing = null;
        var game = new RandomResourceGame(catalogue => losing = new LosingAudit(catalogue));
        var sound = new RandomResourceGame();

        var lostAt = 0;

        var check = RunChecked(game, 200, step => lostAt = lostAt == 0 && losing!.Lost is not null ? step : lostAt);
        sound.RunSteps(200);

        var recorded = Assert.Single(check.Violations);
        var variant = Assert.NotNull(losing!.Lost);
        Assert.Equal(lostAt, recorded.Step);
        Assert.Equal(ConservationViolationKind.Balance, recorded.Violation.Kind);
        Assert.Equal(variant, recorded.Violation.Variant);
        Assert.False(string.IsNullOrEmpty(recorded.Violation.Resource));
        // Nothing is corrected to make it balance.
        Assert.Equal(sound.Bytes(), game.Bytes());
    }

    // CA-MON016-4
    [Fact]
    public void Load_OfAGameWithAmounts_OpensTheAccountWithWhatTheSitesHold()
    {
        var game = new RandomResourceGame();
        game.RunSteps(200);
        Assert.NotEmpty(game.Sites.Ids.SelectMany(game.Sites.LotsOf));

        game.SaveAndLoad();

        Assert.Empty(game.Audit.Check(game.Sites));
        Assert.Empty(RunChecked(game, 200).Violations);
    }

    // CA-MON016-5
    [Fact]
    public void State_WithViolationsRecorded_IsTheSameAsWithout()
    {
        var broken = new RandomResourceGame(catalogue => new LosingAudit(catalogue));
        var sound = new RandomResourceGame();

        var recorded = RunChecked(broken, 500);
        var clean = RunChecked(sound, 500);

        Assert.NotEmpty(recorded.Violations);
        Assert.Empty(clean.Violations);
        Assert.Equal(sound.Bytes(), broken.Bytes());
    }

    // Runs the game step by step, with the check of each one as the loop would run it. The check of step n is told n.
    private static ConservationCheck RunChecked(
        RandomResourceGame game, int steps, Action<int>? afterStep = null)
    {
        var check = new ConservationCheck(game.Sites);
        var calendar = new Calendar(60, 30, 0);
        for (var step = 1; step <= steps; step++)
        {
            game.RunSteps(1);
            var date = calendar.DateAt(step);
            check.Run(new StepContext(step, 60, date, date, step, default, ClosesDay: false));
            afterStep?.Invoke(step);
        }

        return check;
    }
}
