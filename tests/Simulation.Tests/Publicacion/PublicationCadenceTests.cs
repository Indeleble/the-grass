using System;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Simulation.Tests.Publicacion;

public sealed class PublicationCadenceTests
{
    [Theory]
    [InlineData("daily", PublicationCadence.Daily)]
    [InlineData("per_step", PublicationCadence.PerStep)]
    public void TheTwoTextsOfTheDataGiveTheTwoCadences(string text, PublicationCadence expected) =>
        Assert.Equal(expected, PublicationCadences.Parse(text));

    [Theory]
    [InlineData("Daily")]
    [InlineData("PER_STEP")]
    [InlineData(" per_step ")]
    [InlineData("weekly")]
    [InlineData("diaria")]
    [InlineData("1")]
    [InlineData("")]
    public void AnyOtherTextIsRejectedByName(string text)
    {
        var error = Assert.Throws<FormatException>(() => PublicationCadences.Parse(text));

        Assert.Contains($"'{text}'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void NoTextAtAllIsRejected() =>
        Assert.Throws<ArgumentNullException>(() => PublicationCadences.Parse(null!));

    [Fact]
    public void AnUndeclaredCadencePublishesNothing()
    {
        Assert.Equal(PublicationCadence.None, default(PublicationCadence));

        Assert.Throws<InvalidOperationException>(() => PublishWith(default, new FakeDatum(7)));
    }

    [Fact]
    public void ADailyDatumGoesByReferenceAndOneOfEveryStepByCopy()
    {
        var daily = new FakeDatum(1);
        var perStep = new FakeDatum(2);

        var publication = PublishWith(
            writer =>
            {
                writer.Publish(PublicationCadence.Daily, daily);
                writer.Publish(PublicationCadence.PerStep, perStep);
            });

        Assert.Same(daily.DailySnapshot, Assert.Single(publication.Shared<FakeSnapshot>().ToArray()));
        Assert.Equal([2], publication.Rows<int>().ToArray());
        Assert.Equal(0, daily.Copies);
    }

    private static void PublishWith(PublicationCadence cadence, FakeDatum datum) =>
        PublishWith(writer => writer.Publish(cadence, datum));

    private static StepPublication PublishWith(Action<PublicationWriter> publish)
    {
        var registry = new PublisherRegistry();
        registry.Register(new FakePublisher(
            "fake.owner",
            (in PublishContext _, PublicationWriter writer) => publish(writer)));
        registry.Publish(PublicationFakes.ContextOf(1));
        return PublicationFakes.Take(registry.View);
    }

    private sealed class FakeSnapshot : SharedSnapshot
    {
    }

    private sealed class FakeDatum(int value) : ICadencedDatum<FakeSnapshot>
    {
        public int Copies { get; private set; }

        public FakeSnapshot DailySnapshot { get; } = new();

        public void CopyTo(PublicationWriter writer)
        {
            Copies++;
            writer.Add(value);
        }
    }
}
