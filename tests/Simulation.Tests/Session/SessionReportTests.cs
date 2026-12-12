using System.Linq;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Water;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>What the root tells a host about a game (story montaje 010b).</summary>
public sealed class SessionReportTests
{
    // CA-MON010b-7
    [Fact]
    public void ConservationViolations_OfANewGame_AreNone()
    {
        var session = GameSession.Build(SessionFixture.Request());

        SessionFixture.Run(session, 1);

        Assert.Empty(session.ConservationViolations);
    }

    // CA-MON010b-7: an entry that reaches no site breaks the account.
    [Fact]
    public void ConservationViolations_WithABrokenAccount_HoldItAndTheStepItWasSeen()
    {
        var session = GameSession.Build(SessionFixture.Request());
        var resources = session.World.SavableStates().OfType<ResourceState>().Single();
        resources.Sites.Audit.Entered(new LotVariant(0, [], []), 1);

        SessionFixture.Run(session, 1);

        var recorded = Assert.Single(session.ConservationViolations);
        Assert.Equal(ConservationViolationKind.Balance, recorded.Violation.Kind);
        Assert.Equal(1, recorded.Step);
    }

    // Asked for by hydrology 012: the game declares the purposes of hydrology.
    [Fact]
    public void Purposes_IncludeThoseOfHydrology()
    {
        var purposes = GameSession.ValidatePurposes();

        Assert.All(HydrologyRollPurposes.TextIds, id => purposes.Get(id));
    }
}
