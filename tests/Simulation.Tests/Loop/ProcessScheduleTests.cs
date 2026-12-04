using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using TheGrass.Simulation.Loop;
using Xunit;

// Mirrors the namespace under test (see src/Simulation/Loop/GlobalSuppressions.cs).
[assembly: SuppressMessage(
    "Naming",
    "CA1716:Identifiers should not match keywords",
    Justification = "Mirrors the namespace fixed by ADR-0002.",
    Scope = "namespace",
    Target = "~N:TheGrass.Simulation.Tests.Loop")]

namespace TheGrass.Simulation.Tests.Loop;

public class ProcessScheduleTests
{
    // CA-B005-1 (CA-23g a): the rescue id sorts before the other two, so only its anchor can put it last.
    [Fact]
    public void Build_WaterRiverAndAnchoredRescueRegisteredInReverse_RunsInDeclaredOrder()
    {
        var water = PerStep("hidrologia.agua");
        var river = PerStep("hidrologia.rio", after: ["hidrologia.agua"]);
        var rescue = PerStep("caminos.rescate", anchor: Anchor.Last);

        var order = IdsIn(StepPhase.PerStep, [rescue, river, water]);

        Assert.Equal(["hidrologia.agua", "hidrologia.rio", "caminos.rescate"], order);
    }

    [Fact]
    public void Build_FirstAnchor_RunsBeforeProcessesThatSortEarlier()
    {
        var order = IdsIn(
            StepPhase.PerStep,
            [PerStep("agua.paso"), PerStep("zonas.inicio", anchor: Anchor.First), PerStep("obras.paso")]);

        Assert.Equal(["zonas.inicio", "agua.paso", "obras.paso"], order);
    }

    [Fact]
    public void Build_AfterAndBeforeEdges_OverrideTheOrdinalOrder()
    {
        var order = IdsIn(
            StepPhase.PerStep,
            [
                PerStep("prueba.a", after: ["prueba.b"]),
                PerStep("prueba.b"),
                PerStep("prueba.c", before: ["prueba.b"]),
            ]);

        Assert.Equal(["prueba.c", "prueba.b", "prueba.a"], order);
    }

    [Fact]
    public void Build_SameEdgeDeclaredFromBothEnds_IsNotACycle()
    {
        var order = IdsIn(
            StepPhase.PerStep,
            [PerStep("prueba.b", after: ["prueba.a"]), PerStep("prueba.a", before: ["prueba.b"])]);

        Assert.Equal(["prueba.a", "prueba.b"], order);
    }

    // CA-B005-2: ordinal puts '1' before '_'; a culture comparison does the opposite.
    [Fact]
    public void Build_ProcessesWithoutEdges_AreOrderedByOrdinalComparisonInAnyRegistrationOrder()
    {
        ProcessDescriptor[] processes =
            [PerStep("prueba.x_"), PerStep("prueba.x1"), PerStep("prueba.a"), PerStep("agua.z")];

        foreach (var registration in Registrations(processes))
        {
            Assert.Equal(
                ["agua.z", "prueba.a", "prueba.x1", "prueba.x_"],
                IdsIn(StepPhase.PerStep, registration));
        }
    }

    // CA-B005-2: fake descriptors with the starting edges of ADR-0002 D4, against a golden list.
    [Fact]
    public void Build_FakeProcessesWithTheEdgesOfTheDesign_MatchTheGoldenListInAnyRegistrationOrder()
    {
        string[] perStep =
        [
            "agua.entradas",
            "agua.paso",
            "agua.publicacion",
            "caminos.bajo_agua",
            "edificios.anegado",
            "edificios.publicar",
            "logistica.puestos",
            "obras.puestos",
            "zonas.reparto",
            "trabajo.asignar",
            "necesidades.paso",
            "colonos_transporte.paso",
            "logistica.viajes",
            "ocio.paso",
            "caminos.rescate",
        ];
        string[] daily =
        [
            "deterioro.diario",
            "hidrologia.diario",
            "avisos.inundaciones",
            "avisos.reinicio_estacion",
            "caminos.diario",
            "caminos.reinicio_estacion",
            "maduracion.diario",
            "paseo.rejilla",
            "pozos.diario",
            "suelo.diario",
            "trabajo.diario",
            "atributos.diario",
            "ciclo_de_vida.diario",
            "necesidades.diario",
            "vegetacion.diario",
            "cultivos.diario",
        ];

        foreach (var registration in Registrations(DesignProcesses()))
        {
            var schedule = ProcessSchedule.Build(registration);

            Assert.Equal(perStep, Ids(schedule.InPhase(StepPhase.PerStep)));
            Assert.Equal(daily, Ids(schedule.InPhase(StepPhase.Daily)));
            Assert.Equal(["avisos.resolver"], Ids(schedule.InPhase(StepPhase.Alerts)));
        }
    }

    [Fact]
    public void InPhase_PhaseWithoutProcesses_IsEmpty()
    {
        var schedule = ProcessSchedule.Build([PerStep("agua.paso")]);

        Assert.Empty(schedule.InPhase(StepPhase.Daily));
    }

    // CA-B005-3: the process that only hangs from the cycle is not part of it and is not named.
    [Fact]
    public void Build_Cycle_ThrowsNamingTheProcessesOfTheCycle()
    {
        var message = BuildError(
            PerStep("prueba.uno", after: ["prueba.tres"]),
            PerStep("prueba.dos", after: ["prueba.uno"]),
            PerStep("prueba.tres", after: ["prueba.dos"]),
            PerStep("agua.colgado", after: ["prueba.tres"]));

        Assert.Contains("prueba.uno", message);
        Assert.Contains("prueba.dos", message);
        Assert.Contains("prueba.tres", message);
        Assert.DoesNotContain("agua.colgado", message);
    }

    [Fact]
    public void Build_ProcessAfterItself_ThrowsNamingIt()
    {
        var message = BuildError(PerStep("prueba.uno", after: ["prueba.uno"]));

        Assert.Contains("prueba.uno", message);
    }

    [Fact]
    public void Build_EdgeThatContradictsAnAnchor_ThrowsACycle()
    {
        var message = BuildError(
            PerStep("prueba.final", before: ["prueba.otro"], anchor: Anchor.Last),
            PerStep("prueba.otro"));

        Assert.Contains("prueba.final", message);
        Assert.Contains("prueba.otro", message);
    }

    [Fact]
    public void Build_AfterAnUnknownId_ThrowsNamingBoth()
    {
        var message = BuildError(PerStep("prueba.uno", after: ["prueba.nadie"]));

        Assert.Contains("prueba.uno", message);
        Assert.Contains("prueba.nadie", message);
    }

    [Fact]
    public void Build_BeforeAnUnknownId_ThrowsNamingBoth()
    {
        var message = BuildError(PerStep("prueba.uno", before: ["prueba.nadie"]));

        Assert.Contains("prueba.uno", message);
        Assert.Contains("prueba.nadie", message);
    }

    [Theory]
    [InlineData(Anchor.First)]
    [InlineData(Anchor.Last)]
    public void Build_TwoEqualAnchorsInAPhase_ThrowsNamingBoth(Anchor anchor)
    {
        var message = BuildError(
            PerStep("prueba.uno", anchor: anchor),
            PerStep("prueba.dos", anchor: anchor));

        Assert.Contains("prueba.uno", message);
        Assert.Contains("prueba.dos", message);
    }

    [Fact]
    public void Build_SameAnchorInDifferentPhases_IsAllowed()
    {
        var schedule = ProcessSchedule.Build(
            [
                PerStep("prueba.uno", anchor: Anchor.Last),
                Daily("prueba.dos", anchor: Anchor.Last),
            ]);

        Assert.Equal(["prueba.uno"], Ids(schedule.InPhase(StepPhase.PerStep)));
        Assert.Equal(["prueba.dos"], Ids(schedule.InPhase(StepPhase.Daily)));
    }

    [Fact]
    public void Build_RepeatedId_ThrowsNamingIt()
    {
        var message = BuildError(PerStep("prueba.repetido"), Daily("prueba.repetido"));

        Assert.Contains("prueba.repetido", message);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Build_EdgeBetweenPhases_ThrowsNamingBoth(bool declaredAsAfter)
    {
        string[] edge = ["prueba.diario"];
        var perStep = declaredAsAfter
            ? PerStep("prueba.paso", after: edge)
            : PerStep("prueba.paso", before: edge);

        var message = BuildError(perStep, Daily("prueba.diario"));

        Assert.Contains("prueba.paso", message);
        Assert.Contains("prueba.diario", message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("agua")]
    [InlineData(".paso")]
    [InlineData("agua.")]
    [InlineData("agua.paso.extra")]
    [InlineData("agua paso")]
    [InlineData("agua.paso\n")]
    [InlineData("agua.paso@2")]
    [InlineData("1agua.paso")]
    [InlineData("Agua.paso")]
    [InlineData("prueba.Z")]
    public void Descriptor_IdNotOfTheForm_ThrowsArgumentException(string id)
    {
        Assert.Throws<ArgumentException>(() => PerStep(id));
    }

    [Theory]
    [InlineData((StepPhase)0)]
    [InlineData((StepPhase)7)]
    public void Descriptor_ValueThatIsNotAPhase_ThrowsArgumentException(StepPhase phase)
    {
        Assert.Throws<ArgumentException>(() => Process("agua.paso", phase));
    }

    [Theory]
    [InlineData(StepPhase.Commands)]
    [InlineData(StepPhase.Alerts)]
    public void Descriptor_FirstAndLastPhase_AreAccepted(StepPhase phase)
    {
        Assert.Equal(phase, Process("agua.paso", phase).Phase);
    }

    private static ProcessDescriptor Process(
        string id,
        StepPhase phase,
        string[]? after = null,
        string[]? before = null,
        Anchor anchor = Anchor.None)
    {
        var cadence = phase == StepPhase.Daily ? Cadence.DayClose : Cadence.EveryStep;
        return new ProcessDescriptor(id, phase, cadence, after ?? [], before ?? [], anchor);
    }

    private static ProcessDescriptor PerStep(
        string id, string[]? after = null, string[]? before = null, Anchor anchor = Anchor.None) =>
        Process(id, StepPhase.PerStep, after, before, anchor);

    private static ProcessDescriptor Daily(
        string id, string[]? after = null, string[]? before = null, Anchor anchor = Anchor.None) =>
        Process(id, StepPhase.Daily, after, before, anchor);

    private static ProcessDescriptor[] DesignProcesses() =>
    [
        PerStep("agua.entradas"),
        PerStep("agua.paso", after: ["agua.entradas"]),
        PerStep("agua.publicacion", after: ["agua.paso"]),
        PerStep("edificios.anegado", after: ["agua.publicacion"]),
        PerStep("edificios.publicar", after: ["edificios.anegado"], before: ["necesidades.paso"]),
        PerStep("caminos.bajo_agua", after: ["agua.publicacion"]),
        PerStep("obras.puestos", after: ["agua.publicacion", "caminos.bajo_agua"], before: ["trabajo.asignar"]),
        PerStep("logistica.puestos", before: ["trabajo.asignar"]),
        PerStep("zonas.reparto", before: ["trabajo.asignar"]),
        PerStep("trabajo.asignar"),
        PerStep("necesidades.paso", after: ["trabajo.asignar"]),
        PerStep("colonos_transporte.paso", after: ["necesidades.paso"]),
        PerStep("logistica.viajes", after: ["colonos_transporte.paso"]),
        PerStep("ocio.paso", after: ["necesidades.paso", "trabajo.asignar"]),
        PerStep("caminos.rescate", anchor: Anchor.Last),
        Daily("hidrologia.diario"),
        Daily("suelo.diario", after: ["hidrologia.diario"]),
        Daily("vegetacion.diario", after: ["suelo.diario"]),
        Daily("cultivos.diario", after: ["vegetacion.diario"]),
        Daily("caminos.diario", after: ["hidrologia.diario"]),
        Daily("avisos.inundaciones", after: ["hidrologia.diario"]),
        Daily("avisos.reinicio_estacion", after: ["avisos.inundaciones"]),
        Daily("caminos.reinicio_estacion", after: ["avisos.inundaciones"]),
        Daily("trabajo.diario"),
        Daily("atributos.diario", after: ["trabajo.diario"]),
        Daily("ciclo_de_vida.diario", after: ["atributos.diario"]),
        Daily("necesidades.diario", after: ["ciclo_de_vida.diario"]),
        Daily("pozos.diario"),
        Daily("paseo.rejilla"),
        Daily("maduracion.diario"),
        Daily("deterioro.diario"),
        Process("avisos.resolver", StepPhase.Alerts),
    ];

    // Fixed permutations: the declared one, its reverse and every rotation.
    private static IEnumerable<ProcessDescriptor[]> Registrations(ProcessDescriptor[] processes)
    {
        yield return processes.Reverse().ToArray();
        for (var shift = 0; shift < processes.Length; shift++)
        {
            yield return processes.Skip(shift).Concat(processes.Take(shift)).ToArray();
        }
    }

    private static string[] Ids(IEnumerable<ProcessDescriptor> processes) =>
        processes.Select(process => process.Id).ToArray();

    private static string[] IdsIn(StepPhase phase, ProcessDescriptor[] processes) =>
        Ids(ProcessSchedule.Build(processes).InPhase(phase));

    private static string BuildError(params ProcessDescriptor[] processes) =>
        Assert.Throws<InvalidOperationException>(() => ProcessSchedule.Build(processes)).Message;
}
