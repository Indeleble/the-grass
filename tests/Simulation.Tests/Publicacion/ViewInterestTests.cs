using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Simulation.Tests.Publicacion;

public sealed class ViewInterestTests
{
    // Steps of a day with the world time of PublicationFakes.Step.
    private const int StepsPerDay = 1_440;

    private static readonly LayerId Soil = new(7);
    private static readonly ViewInterest SoilActive = new([Soil], false);

    private readonly PublisherRegistry _registry = new();
    private readonly FakeLayer _layer = new(Soil);

    public ViewInterestTests() => _registry.Register(_layer);

    [Fact]
    public void AnInactiveDailyLayerBuildsNothingWhenTheDayCloses()
    {
        PublicationFakes.Step(_registry, StepsPerDay - 1).Run();

        var publication = PublicationFakes.Take(_registry.View);

        Assert.Equal(0, _layer.Built);
        Assert.True(publication.Shared<LayerSnapshot>().IsEmpty);
    }

    [Fact]
    public void AnActiveDailyLayerBuildsOnePictureAtTheCloseAndLaterPublicationsReferenceIt()
    {
        var step = PublicationFakes.Step(_registry, StepsPerDay - 1);
        _registry.View.SetInterest(SoilActive);

        step.Run();
        step.Run();
        step.Run();

        var first = PictureOf(PublicationFakes.Take(_registry.View));
        var second = PictureOf(PublicationFakes.Take(_registry.View));
        var third = PictureOf(PublicationFakes.Take(_registry.View));
        Assert.Equal(1, _layer.Built);
        Assert.Same(first, second);
        Assert.Same(first, third);
        Assert.Equal(StepsPerDay, first.OriginStep);
        Assert.Equal(Soil, first.Layer);
    }

    [Fact]
    public void ALayerActivatedMidDayArrivesWithTheNextStepAndTheStepItWasBuiltIn()
    {
        var step = PublicationFakes.Step(_registry, 10);
        step.Run();
        _registry.View.SetInterest(SoilActive);

        step.Run();
        step.Run();

        Assert.True(PublicationFakes.Take(_registry.View).Shared<LayerSnapshot>().IsEmpty);
        Assert.Equal(12, PictureOf(PublicationFakes.Take(_registry.View)).OriginStep);
        Assert.Equal(12, PictureOf(PublicationFakes.Take(_registry.View)).OriginStep);
        Assert.Equal(1, _layer.Built);
    }

    [Fact]
    public void TheCloseReplacesThePictureAndTheViewKeepsTheOneItHolds()
    {
        var step = PublicationFakes.Step(_registry, StepsPerDay - 2);
        _registry.View.SetInterest(SoilActive);

        step.Run();
        step.Run();

        var before = (FakePicture)PictureOf(PublicationFakes.Take(_registry.View));
        var closing = PublicationFakes.Take(_registry.View);
        Assert.Equal(StepsPerDay, PictureOf(closing).OriginStep);
        Assert.Equal(2, _layer.Built);
        Assert.False(before.StorageReturned);
    }

    [Fact]
    public void TheCloseForgetsThePictureOfALayerThatIsNoLongerActive()
    {
        var step = PublicationFakes.Step(_registry, StepsPerDay - 2);
        _registry.View.SetInterest(SoilActive);
        step.Run();
        _registry.View.SetInterest(ViewInterest.None);
        _registry.View.Release(PublicationFakes.Take(_registry.View));

        step.Run();
        _registry.View.SetInterest(SoilActive);
        step.Run();

        Assert.True(_layer.Pictures[0].StorageReturned);
        PublicationFakes.Take(_registry.View);
        Assert.Equal(StepsPerDay + 1, PictureOf(PublicationFakes.Take(_registry.View)).OriginStep);
    }

    [Fact]
    public void APausedGameBuildsThePictureBetweenStepsWithoutAdvancing()
    {
        var step = PublicationFakes.Step(_registry, 10);
        step.Run();
        _registry.View.Release(PublicationFakes.Take(_registry.View));
        _registry.View.SetInterest(SoilActive);

        Assert.True(_registry.PublishBetweenSteps());

        var publication = PublicationFakes.Take(_registry.View);
        Assert.Equal(11, publication.Step);
        Assert.Equal(11, publication.FirstStep);
        Assert.Equal(11, PictureOf(publication).OriginStep);
        Assert.Equal(11, step.StepCount);
    }

    [Fact]
    public void PublishingBetweenStepsRepeatsTheStateButNoEventsNorChunks()
    {
        _registry.Register(new FakePublisher("fake.owner", (in PublishContext _, PublicationWriter writer) =>
        {
            writer.Add(1);
            writer.AddEvent(2L);
            writer.AddChunk<int>(Soil, 0, 1, new int[ChunkDeltaSet.ValuesPerChunk]);
        }));
        PublicationFakes.Step(_registry, 0).Run();
        _registry.View.Release(PublicationFakes.Take(_registry.View));
        _registry.View.SetInterest(SoilActive);

        _registry.PublishBetweenSteps();

        var publication = PublicationFakes.Take(_registry.View);
        Assert.Equal([1], publication.Rows<int>().ToArray());
        Assert.True(publication.Events<long>().IsEmpty);
        Assert.True(publication.Chunks.Headers.IsEmpty);
    }

    [Fact]
    public void NothingIsPublishedBetweenStepsWithoutANewInterestOrAStep()
    {
        _registry.View.SetInterest(SoilActive);
        Assert.False(_registry.PublishBetweenSteps());

        PublicationFakes.Step(_registry, 0).Run();

        Assert.False(_registry.PublishBetweenSteps());
    }

    [Fact]
    public void PhaseSevenUsesTheLastInterestWrittenAndKeepsItWhole()
    {
        var meddle = true;
        _registry.Register(new FakePublisher("fake.meddler", (in PublishContext _, PublicationWriter _) =>
        {
            if (meddle)
            {
                meddle = false;
                _registry.View.SetInterest(ViewInterest.None);
            }
        }));
        _registry.View.SetInterest(ViewInterest.None);
        _registry.View.SetInterest(SoilActive);
        var step = PublicationFakes.Step(_registry, 0);

        step.Run();
        step.Run();

        Assert.False(PublicationFakes.Take(_registry.View).Shared<LayerSnapshot>().IsEmpty);
        Assert.True(PublicationFakes.Take(_registry.View).Shared<LayerSnapshot>().IsEmpty);
    }

    [Fact]
    public void TheInitialInterestAsksForNothing()
    {
        Assert.Empty(ViewInterest.None.ActiveLayers);
        Assert.False(ViewInterest.None.NeedsFullSnapshot);
        Assert.Empty(ViewInterest.None.ToolRegionChunks);

        PublicationFakes.Step(_registry, 0).Run();

        Assert.True(PublicationFakes.Take(_registry.View).Shared<LayerSnapshot>().IsEmpty);
        Assert.Equal(0, _layer.Built);
    }

    [Fact]
    public void TheInterestChangesWhatIsCopiedAndNeverWhatIsComputed()
    {
        var without = new List<StepContext>();
        var with = new List<StepContext>();
        var quiet = PublicationFakes.Step(new PublisherRegistry(), StepsPerDay - 2, new RecordingProcess(without));
        var watched = PublicationFakes.Step(_registry, StepsPerDay - 2, new RecordingProcess(with));
        _registry.View.SetInterest(SoilActive);

        for (var i = 0; i < 3; i++)
        {
            quiet.Run();
            watched.Run();
        }

        Assert.Equal(without.Select(c => (c.Step, c.Date)), with.Select(c => (c.Step, c.Date)));
    }

    [Fact]
    public void ALayerHasOneOwner() =>
        Assert.Throws<InvalidOperationException>(() => _registry.Register(new FakeLayer(Soil)));

    private static LayerSnapshot PictureOf(StepPublication publication) =>
        Assert.Single(publication.Shared<LayerSnapshot>().ToArray());

    private sealed class FakePicture(LayerId layer, long originStep) : LayerSnapshot(layer, originStep)
    {
        public bool StorageReturned { get; private set; }

        protected override void ReturnStorage() => StorageReturned = true;
    }

    private sealed class FakeLayer(LayerId layer) : IDailyLayerSource
    {
        public List<FakePicture> Pictures { get; } = [];

        public int Built => Pictures.Count;

        public LayerId Layer => layer;

        public LayerSnapshot Build(long originStep)
        {
            var picture = new FakePicture(layer, originStep);
            Pictures.Add(picture);
            return picture;
        }
    }
}
