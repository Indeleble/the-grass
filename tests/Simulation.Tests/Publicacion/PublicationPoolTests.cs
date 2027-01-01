using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Tests.Support;
using Xunit;
using static TheGrass.Simulation.Tests.Publicacion.PublicationFakes;

namespace TheGrass.Simulation.Tests.Publicacion;

public class PublicationPoolTests
{
    // Eight buffers, one of them always the simulation's own.
    private const int QueueCapacity = 7;

    [Fact]
    public void A_view_that_returns_each_publication_receives_every_step_in_order()
    {
        var registry = Recording();
        var received = new List<(long First, long Step, long State)>();

        for (var step = 1; step <= 50; step++)
        {
            registry.Publish(ContextOf(step));
            var publication = Take(registry.View);
            received.Add((publication.FirstStep, publication.Step, publication.Rows<long>()[0]));
            registry.View.Release(publication);
        }

        Assert.Equal(Range(1, 50).ConvertAll(step => (step, step, step)), received);
        Assert.False(registry.View.TryTakeNext(out _));
    }

    [Fact]
    public void Publications_taken_late_come_out_in_step_order()
    {
        var registry = Recording();
        for (var step = 1; step <= 3; step++)
        {
            registry.Publish(ContextOf(step));
        }

        var steps = new[] { Take(registry.View).Step, Take(registry.View).Step, Take(registry.View).Step };

        Assert.Equal([1L, 2L, 3L], steps);
    }

    [Fact]
    public void Without_a_reader_the_first_steps_queue_up_and_the_rest_merge_in_the_simulation_buffer()
    {
        var registry = Recording();
        for (var step = 1; step <= 100; step++)
        {
            registry.Publish(ContextOf(step));
        }

        var queued = TakeAll(registry.View);
        Assert.Equal(Range(1, QueueCapacity), queued.ConvertAll(publication => publication.Step));
        Assert.Equal(Range(1, QueueCapacity), queued.ConvertAll(publication => publication.FirstStep));

        // CA-H022-1: the merged buffer leaves with the first one the view gives back, with no other step.
        queued.ForEach(registry.View.Release);

        var merged = Take(registry.View);
        Assert.Equal(QueueCapacity + 1, merged.FirstStep);
        Assert.Equal(100, merged.Step);
        Assert.False(registry.View.TryTakeNext(out _));
    }

    [Fact]
    public void Merged_steps_concatenate_their_events_and_keep_the_state_of_the_newest()
    {
        var registry = Recording();
        for (var step = 1; step <= 12; step++)
        {
            registry.Publish(ContextOf(step));
        }

        var queued = TakeAll(registry.View);
        Assert.All(queued, publication => Assert.Equal([publication.Step], publication.Events<long>().ToArray()));
        queued.ForEach(registry.View.Release);

        var merged = Take(registry.View);
        Assert.Equal(Range(QueueCapacity + 1, 12), merged.Events<long>().ToArray());
        Assert.Equal([12L], merged.Rows<long>().ToArray());
    }

    // CA-H022-2
    [Fact]
    public void The_step_after_the_merged_ones_left_carries_only_its_own_events()
    {
        var registry = Recording();
        for (var step = 1; step <= 12; step++)
        {
            registry.Publish(ContextOf(step));
        }

        TakeAll(registry.View).ForEach(registry.View.Release);
        registry.Publish(ContextOf(13));

        var events = TakeAll(registry.View).ConvertAll(publication => publication.Events<long>().ToArray());
        Assert.Equal([Range(QueueCapacity + 1, 12).ToArray(), [13L]], events);
    }

    // CA-H022-3
    [Fact]
    public void A_step_being_written_does_not_leave_when_the_view_gives_a_buffer_back()
    {
        var registry = new PublisherRegistry();
        var releases = false;
        registry.Register(new FakePublisher("a.owner", (in PublishContext context, PublicationWriter writer) =>
        {
            writer.AddEvent(context.StepContext.Step);
            if (releases)
            {
                TakeAll(registry.View).ForEach(registry.View.Release);
                Assert.False(registry.View.TryTakeNext(out _));
            }
        }));
        for (var step = 1; step <= 12; step++)
        {
            registry.Publish(ContextOf(step));
        }

        releases = true;
        registry.Publish(ContextOf(13));

        Assert.Equal(Range(QueueCapacity + 1, 13), Take(registry.View).Events<long>().ToArray());
    }

    [Fact]
    public void A_reused_buffer_carries_nothing_from_before()
    {
        var registry = Recording();
        for (var step = 1; step <= 40; step++)
        {
            registry.Publish(ContextOf(step));
            var publication = Take(registry.View);

            Assert.Equal([step], publication.Events<long>().ToArray());
            Assert.Equal([step], publication.Rows<long>().ToArray());
            registry.View.Release(publication);
        }
    }

    [Fact]
    public void Reading_a_released_publication_throws()
    {
        var registry = Recording();
        registry.Publish(ContextOf(1));
        var publication = Take(registry.View);

        registry.View.Release(publication);

        Assert.Throws<InvalidOperationException>(() => publication.Step);
        Assert.Throws<InvalidOperationException>(() => publication.FirstStep);
        Assert.Throws<InvalidOperationException>(() => publication.Rows<long>().Length);
        Assert.Throws<InvalidOperationException>(() => publication.Events<long>().Length);
    }

    [Fact]
    public void A_released_publication_is_still_unreadable_while_the_simulation_writes_it_again()
    {
        var registry = Recording();
        registry.Publish(ContextOf(1));
        var stale = Take(registry.View);
        registry.View.Release(stale);

        for (var step = 2; step <= 20; step++)
        {
            registry.Publish(ContextOf(step));
        }

        Assert.Throws<InvalidOperationException>(() => stale.Step);
    }

    // CA-H021-1 and CA-H021-2
    [Fact]
    public void A_released_publication_is_still_unreadable_when_its_buffer_is_read_again()
    {
        RequireDebug();
        var registry = Recording();
        registry.Publish(ContextOf(1));
        var stale = Take(registry.View);
        var staleChunks = stale.Chunks;
        registry.View.Release(stale);
        var held = new List<StepPublication>();

        // One per buffer, so that the released one is among them.
        for (var step = 2; step <= QueueCapacity + 1; step++)
        {
            registry.Publish(ContextOf(step));
            held.Add(Take(registry.View));
        }

        Assert.Equal(Range(2, QueueCapacity + 1), held.ConvertAll(publication => publication.Step));
        Assert.Throws<InvalidOperationException>(() => stale.Step);
        Assert.Throws<InvalidOperationException>(() => staleChunks.Headers.Length);
    }

    // CA-H021-1
    [Fact]
    public void A_released_publication_cannot_be_released_again_when_its_buffer_is_read_again()
    {
        RequireDebug();
        var registry = Recording();
        registry.Publish(ContextOf(1));
        var stale = Take(registry.View);
        registry.View.Release(stale);
        for (var step = 2; step <= QueueCapacity + 1; step++)
        {
            registry.Publish(ContextOf(step));
            Take(registry.View);
        }

        Assert.Throws<InvalidOperationException>(() => registry.View.Release(stale));
    }

    [Fact]
    public void Releasing_twice_throws()
    {
        var registry = Recording();
        registry.Publish(ContextOf(1));
        var publication = Take(registry.View);
        registry.View.Release(publication);

        Assert.Throws<InvalidOperationException>(() => registry.View.Release(publication));
    }

    [Fact]
    public void Releasing_a_publication_the_view_does_not_hold_throws()
    {
        var registry = Recording();
        var other = Recording();
        other.Publish(ContextOf(1));
        var foreign = Take(other.View);

        Assert.Throws<InvalidOperationException>(() => registry.View.Release(foreign));
    }

    [Fact]
    public void What_the_view_takes_does_not_change_what_the_simulation_computes()
    {
        var never = Observe(_ => { });
        var every = Observe(view => TakeAll(view).ForEach(view.Release));
        var holding = Observe(view => view.TryTakeNext(out _));

        Assert.Equal(never, every);
        Assert.Equal(never, holding);
    }

    [Trait("Category", "Slow")]
    [Fact]
    public async Task A_view_on_another_thread_receives_every_event_once_and_in_order()
    {
        const int Steps = 5_000;
        var registry = Recording();
        var events = new List<long>();

        var simulation = Task.Run(
            () =>
            {
                for (var step = 1; step <= Steps; step++)
                {
                    registry.Publish(ContextOf(step));
                }
            },
            TestContext.Current.CancellationToken);

        // Waits for the task and not for a signal from it, so that a failing publication does not hang the test.
        while (!simulation.IsCompleted)
        {
            Drain(registry.View, events);
        }

        await simulation;

        // Giving the last ones back brings whatever was still merging in the simulation buffer.
        Drain(registry.View, events);

        Assert.Equal(Range(1, Steps), events);
    }

    [Fact]
    public void Taking_and_returning_allocates_nothing_once_the_buffers_have_grown()
    {
        var registry = Recording();
        var view = registry.View;

        var bytes = AllocationProbe.SteadyStateBytes(100, pass =>
        {
            registry.Publish(ContextOf(pass + 1));
            view.TryTakeNext(out var publication);
            view.Release(publication!);
        });

        AssertAllocatesNoArrays(bytes, releases: 100);
    }

    private static void RequireDebug()
    {
#if !DEBUG
        Assert.Skip("Only Debug tells a publication from the one that takes its buffer (ADR-0010).");
#endif
    }

    // Writes the step number both as state and as an event, so that each publication tells what went into it.
    private static PublisherRegistry Recording()
    {
        var registry = new PublisherRegistry();
        registry.Register(new FakePublisher("a.owner", (in PublishContext context, PublicationWriter writer) =>
        {
            writer.Add(context.StepContext.Step);
            writer.AddEvent(context.StepContext.Step);
        }));
        return registry;
    }

    private static List<long> Range(long first, long last)
    {
        var steps = new List<long>();
        for (var step = first; step <= last; step++)
        {
            steps.Add(step);
        }

        return steps;
    }

    private static List<StepPublication> TakeAll(ISimulationView view)
    {
        var taken = new List<StepPublication>();
        while (view.TryTakeNext(out var publication))
        {
            taken.Add(publication);
        }

        return taken;
    }

    private static void Drain(ISimulationView view, List<long> events)
    {
        while (view.TryTakeNext(out var publication))
        {
            foreach (var step in publication.Events<long>())
            {
                events.Add(step);
            }

            view.Release(publication);
        }
    }

    private static List<StepContext> Observe(Action<ISimulationView> read)
    {
        var seen = new List<StepContext>();
        var registry = Recording();
        var step = Step(registry, completedSteps: 0, new RecordingProcess(seen));
        for (var i = 0; i < 20; i++)
        {
            step.Run();
            read(registry.View);
        }

        return seen;
    }
}
