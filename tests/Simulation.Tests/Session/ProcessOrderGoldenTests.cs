using System;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Session;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The golden list of the order of the real root (ADR-0002 D4, ADR-0029 criterion 3).</summary>
public sealed class ProcessOrderGoldenTests
{
    [Fact]
    public void Order_OfTheProcessesOfTheRoot_IsThisOne()
    {
        var session = GameSession.Build(SessionFixture.Request());

        var schedule = ProcessSchedule.Build(session.Processes.Select(process => process.Descriptor));
        var order = Enum.GetValues<StepPhase>()
            .SelectMany(phase => schedule.InPhase(phase).Select(process => $"{phase}: {process.Id}"));

        Assert.Equal(
            [
                "Commands: resources.audit",
                "Commands: terraforming.validation_executor",
                "Commands: terrain.changes",
                "PerStep: roads.work",
                "PerStep: vegetation.terrain_changes",
                "PerStep: water.inputs",
                "PerStep: water.step",
                "PerStep: water.publish",
                "PerStep: terraforming.sheet_requests",
                "PerStep: terraforming.underwater",
                "PerStep: work.assign",
                "PerStep: needs.step",
                "Daily: attributes.daily",
                "Daily: lifecycle.daily",
                "Daily: needs.shelter",
                "Daily: vegetation.daily",
                "Daily: water.cell_states",
                "Subscribers: mods.host",
            ],
            order);
    }
}
