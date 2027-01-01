using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Publicacion;

internal delegate void PublishAction(in PublishContext context, PublicationWriter writer);

internal sealed class FakePublisher(string id, PublishAction body) : IStatePublisher
{
    public string PublisherId { get; } = id;

    public void Publish(in PublishContext context, PublicationWriter writer) => body(context, writer);
}

internal sealed class RecordingProcess(List<StepContext> seen) : IStepProcess
{
    public ProcessDescriptor Descriptor { get; } =
        new("test.record", StepPhase.PerStep, Cadence.EveryStep, [], []);

    public void Run(in StepContext context) => seen.Add(context);
}

internal static class PublicationFakes
{
    private const int StepSeconds = 60;

#if DEBUG
    // More than a publication and its set of chunks take without their arrays, and less than the array of a chunk.
    private const int HandleBytes = 512;
#else
    private const int HandleBytes = 0;
#endif

    public static StepContext ContextOf(long step) =>
        new(step, StepSeconds, default, default, step - 1, default, ClosesDay: false);

    public static SimulationStep Step(
        IStepPublisher? publisher, long completedSteps, params IStepProcess[] processes)
    {
        var types = new CommandTypeRegistry();
        types.Close();
        var time = new WorldTimeParameters(StepSeconds, 2_400, 30, 0);

        return new SimulationStep(time, new CommandQueue(types, new EmitterTable([], [])), processes, publisher)
        {
            StepCount = completedSteps,
        };
    }

    /// <summary>
    /// A release allocates nothing, except in Debug, where the released publication is replaced by a new one without
    /// its arrays (publicacion 021).
    /// </summary>
    public static void AssertAllocatesNoArrays(long bytes, int releases) =>
        Assert.InRange(bytes, 0, (long)releases * HandleBytes);

    /// <summary>Gives back what comes before the first publication of several steps, and takes that one.</summary>
    public static StepPublication TakeMerged(ISimulationView view)
    {
        var publication = Take(view);
        while (publication.FirstStep == publication.Step)
        {
            view.Release(publication);
            publication = Take(view);
        }

        return publication;
    }

    public static StepPublication Take(ISimulationView view)
    {
        Assert.True(view.TryTakeNext(out var publication));
        return publication;
    }
}
