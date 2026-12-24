using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Tests.Guardado;
using TheGrass.Simulation.Tests.Settlers.Lifecycle;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>What the mounted game does with the sheet of a settler who dies (story ciclo-de-vida 032).</summary>
public sealed class LifecycleDeathTests
{
    // Case 2 of ciclo-de-vida: the pregnancy is lost with the death, not at the next close of a day; a save taken in
    // between would hold a dead mother, which the load rejects.
    [Fact]
    public void ADeathInTheMiddleOfADay_EndsThePregnancyOfTheMother()
    {
        var saved = new LifecycleSaveTests.World(new SettlerNames(["Ada", "Eva"], ["Leo", "Max"], ["Ari", "Noa"]));
        var mother = saved.Founder(Sex.Female, -9_000);
        var father = saved.Founder(Sex.Male, -9_500);
        saved.Pregnancies.Start(mother, new Pregnancy(father, new Ratio(1_000, 1)));
        var session = GameSession.Build(SessionFixture.Request());
        var lifecycle = session.World.SavableStates().OfType<LifecycleSavableState>().Single();
        SavableStateRoundTrip.Load(
            lifecycle, SavableStateRoundTrip.Exported(saved.State), 1, new LifecycleSaveTests.CauseContext());
        session.Needs.Parts.Levels.Add(mother);
        session.Needs.Parts.Levels.Add(father);
        session.Commands.SinkForSystem(SessionFixture.Creation)
            .Emit(new DieCommand(mother, DeathCauses.CodeOf(DeathCauses.WaterDeprivation)));

        SessionFixture.Run(session, 1);

        var after = new LifecycleSaveTests.World(new SettlerNames(["Ada", "Eva"], ["Leo", "Max"], ["Ari", "Noa"]));
        SavableStateRoundTrip.Load(
            after.State, SavableStateRoundTrip.Exported(lifecycle), 1, new LifecycleSaveTests.CauseContext());
        Assert.Equal(LifecycleState.Deceased, after.Settlers.Get(mother).State);
        Assert.False(after.Pregnancies.IsPregnant(mother));
    }
}
