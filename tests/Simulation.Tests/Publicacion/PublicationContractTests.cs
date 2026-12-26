using System;
using System.Collections.Generic;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Tests.Support;
using Xunit;
using static TheGrass.Simulation.Tests.Publicacion.PublicationFakes;

namespace TheGrass.Simulation.Tests.Publicacion;

public class PublicationContractTests
{
    [Fact]
    public void Publishers_are_called_in_ordinal_order_of_their_id_whatever_the_registration_order()
    {
        var calls = new List<string>();
        var registry = new PublisherRegistry();
        foreach (var id in new[] { "zones.summary", "alerts.table", "Zeta.layer" })
        {
            registry.Register(new FakePublisher(id, (in PublishContext _, PublicationWriter _) => calls.Add(id)));
        }

        Step(registry, completedSteps: 0).Run();

        Assert.Equal(["Zeta.layer", "alerts.table", "zones.summary"], calls);
    }

    [Fact]
    public void The_publication_of_a_step_carries_its_number_and_what_each_publisher_wrote_in_order()
    {
        var steps = new List<long>();
        var registry = new PublisherRegistry();
        registry.Register(new FakePublisher(
            "b.second", (in PublishContext _, PublicationWriter writer) => writer.AddEvent(2)));
        registry.Register(new FakePublisher("a.first", (in PublishContext context, PublicationWriter writer) =>
        {
            steps.Add(context.StepContext.Step);
            writer.AddEvent(1);
        }));

        Step(registry, completedSteps: 41).Run();

        var publication = Take(registry.View);
        Assert.Equal([42L], steps);
        Assert.Equal(42, publication.Step);
        Assert.Equal(42, publication.FirstStep);
        Assert.Equal([1, 2], publication.Events<int>().ToArray());
    }

    [Fact]
    public void Registering_a_second_publisher_with_the_same_id_fails_naming_it()
    {
        var registry = new PublisherRegistry();
        registry.Register(Writing("zones.summary", 1));

        var failure = Assert.Throws<InvalidOperationException>(
            () => registry.Register(Writing("zones.summary", 2)));

        Assert.Contains("zones.summary", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_written_publication_does_not_change_when_the_source_state_changes()
    {
        var source = new[] { 5, 6 };
        var registry = new PublisherRegistry();
        registry.Register(new FakePublisher("a.owner", (in PublishContext _, PublicationWriter writer) =>
        {
            foreach (var value in source)
            {
                writer.Add(value);
            }
        }));
        registry.Publish(ContextOf(1));

        source[0] = 99;

        Assert.Equal([5, 6], Take(registry.View).Rows<int>().ToArray());
    }

    [Fact]
    public void Writing_into_a_sealed_publication_throws()
    {
        PublicationWriter? kept = null;
        var registry = new PublisherRegistry();
        registry.Register(new FakePublisher("a.owner", (in PublishContext _, PublicationWriter writer) => kept = writer));
        registry.Publish(ContextOf(1));

        Assert.Throws<InvalidOperationException>(() => kept!.Add(1));
        Assert.Throws<InvalidOperationException>(() => kept!.AddEvent(1));
        Assert.True(Take(registry.View).Rows<int>().IsEmpty);
    }

    [Fact]
    public void A_publication_holds_only_the_rows_of_its_own_step()
    {
        var registry = new PublisherRegistry();
        registry.Register(new FakePublisher("a.owner", (in PublishContext context, PublicationWriter writer) =>
        {
            if (context.StepContext.Step == 1)
            {
                writer.Add(7);
            }
            else
            {
                writer.Add(2.5);
            }
        }));
        registry.Publish(ContextOf(1));
        registry.View.Release(Take(registry.View));

        registry.Publish(ContextOf(2));

        var publication = Take(registry.View);
        Assert.True(publication.Rows<int>().IsEmpty);
        Assert.Equal([2.5], publication.Rows<double>().ToArray());
    }

    [Fact]
    public void Before_the_first_step_there_is_nothing_to_take()
    {
        var view = new PublisherRegistry().View;

        Assert.False(view.TryTakeNext(out _));
    }

    [Fact]
    public void Publishing_does_not_change_what_the_steps_see()
    {
        var registry = new PublisherRegistry();
        registry.Register(Writing("a.owner", 1));

        var published = Observe(registry);
        var unpublished = Observe(publisher: null);

        Assert.Equal(unpublished, published);
    }

    [Fact]
    public void Publishing_allocates_nothing_once_the_buffer_has_grown()
    {
        var registry = new PublisherRegistry();
        registry.Register(new FakePublisher("a.owner", (in PublishContext _, PublicationWriter writer) =>
        {
            for (var i = 0; i < 100; i++)
            {
                writer.Add(i);
                writer.Add((long)i);
            }
        }));

        var bytes = AllocationProbe.SteadyStateBytes(100, pass => registry.Publish(ContextOf(pass + 1)));

        Assert.Equal(0, bytes);
    }

    private static FakePublisher Writing(string id, int value) =>
        new(id, (in PublishContext _, PublicationWriter writer) => writer.Add(value));

    private static List<StepContext> Observe(IStepPublisher? publisher)
    {
        var seen = new List<StepContext>();
        var step = Step(publisher, completedSteps: 0, new RecordingProcess(seen));
        for (var i = 0; i < 3; i++)
        {
            step.Run();
        }

        return seen;
    }
}
