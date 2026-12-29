using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Publicacion;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The ditches published from the root (obras-hidraulicas 013).</summary>
public sealed class SessionDitchPublicationTests
{
    private const int NarrowWidthMm = 500;

    [Fact]
    public void Build_InAGame_IsInThePublicationOfTheStepWithItsTypeWidthAndTrace()
    {
        var session = GameSession.Build(SessionFixture.Request());

        Build(session, Line(new(11_000, 25_000), new(41_000, 25_000)));

        var ditch = Assert.Single(LastDitches(session).Ditches);
        var id = Assert.Single(SessionDitchesTests.DitchesOf(session).Ids.ToArray());
        Assert.Equal((id.Value, 0, NarrowWidthMm), (ditch.Id, ditch.TypeId, ditch.WidthMm));
        Assert.Equal([new Mm2(11_000, 25_000), new Mm2(41_000, 25_000)], ditch.Trace);
    }

    // CA-41, the part of the data: what the view gets follows the curve.
    [Fact]
    public void ACurvedDitch_IsPublishedAsThePolylineItsFacesWereResolvedFrom()
    {
        var session = GameSession.Build(SessionFixture.Request());
        var curve = new Stroke([new(new(11_000, 21_000)), new(new(41_000, 21_000))], [new Primitive(6_000)]);

        Build(session, curve);

        var trace = Assert.Single(LastDitches(session).Ditches).Trace;
        var vertices = new Mm2[ArcSampling.ChordCount(new(11_000, 21_000), new(41_000, 21_000), 6_000) + 1];
        ArcSampling.WriteVertices(new(11_000, 21_000), new(41_000, 21_000), 6_000, vertices);
        Assert.True(vertices.Length > 2);
        Assert.Equal(vertices, trace);
    }

    // What 017c asks: the chain in order, with the elevation of each bed.
    [Fact]
    public void TheFaces_ArePublishedInTheOrderOfTheChainWithTheElevationOfTheirBeds()
    {
        var session = GameSession.Build(SessionFixture.RequestOverRelief((x, _) => (64_000 - x) / 500));

        // Drawn from east to west, so that the order of the chain is not that of the face indices.
        Build(session, Line(new(41_000, 25_000), new(11_000, 25_000)));
        var ditches = SessionDitchesTests.DitchesOf(session);
        var chain = ditches.FacesOf(Assert.Single(ditches.Ids.ToArray()));

        var faces = Assert.Single(LastDitches(session).Ditches).Faces;

        Assert.Equal(
            chain.Select(face => (face.Face, (int)face.LengthMm)), faces.Select(face => (face.Face, face.LengthMm)));
        Assert.All(faces, face =>
        {
            Assert.True(session.Terrain.TryGetChannel(face.Face, out var canal));
            var cell = face.Face.Value / 2;
            var neighbour = cell + (face.Face.Value % 2 == 0 ? 1 : session.Terrain.Shape.WidthCells);
            var ground = Math.Min(
                session.Terrain.Surface(new(cell)).Units, session.Terrain.Surface(new(neighbour)).Units);
            Assert.Equal(ground - canal.BedUnits, face.BedElevationUnits);
        });
        Assert.True(faces.Select(face => face.BedElevationUnits).Distinct().Count() > 1);
    }

    [Fact]
    public void AStepThatDoesNotTouchTheDitches_PublishesTheSameReference()
    {
        var session = GameSession.Build(SessionFixture.Request());
        Build(session, Line(new(11_000, 25_000), new(41_000, 25_000)));
        var before = LastDitches(session);

        SessionFixture.Run(session, 1);

        Assert.Same(before, LastDitches(session));
    }

    [Fact]
    public void ASecondDitch_IsPublishedAfterTheFirst()
    {
        var session = GameSession.Build(SessionFixture.Request());
        Build(session, Line(new(11_000, 25_000), new(41_000, 25_000)));
        LastDitches(session);

        Build(session, Line(new(11_000, 45_000), new(41_000, 45_000)));

        Assert.Equal(
            SessionDitchesTests.DitchesOf(session).Ids.ToArray().Select(id => id.Value),
            LastDitches(session).Ditches.Select(ditch => ditch.Id));
    }

    [Fact]
    public void ALoadedGame_IsDeliveredWithEveryDitch()
    {
        var played = GameSession.Build(SessionFixture.Request());
        Build(played, Line(new(11_000, 25_000), new(41_000, 25_000)));
        Build(played, Line(new(11_000, 45_000), new(41_000, 45_000)));

        var loaded = SessionDitchesTests.Load(played);
        Assert.True(loaded.Result.Status == LoadStatus.Loaded, $"{loaded.Result}");

        var saved = LastDitches(played).Ditches;
        var delivered = LastDitches(loaded.Session!).Ditches;
        Assert.Equal(2, delivered.Count);
        Assert.Equal(saved.SelectMany(ditch => ditch.Faces), delivered.SelectMany(ditch => ditch.Faces));
        Assert.Equal(saved.SelectMany(ditch => ditch.Trace), delivered.SelectMany(ditch => ditch.Trace));
    }

    [Fact]
    public void PublishingWithoutChanges_AllocatesNothing()
    {
        const int Warmup = 20;
        var session = GameSession.Build(SessionFixture.Request());
        Build(session, Line(new(11_000, 25_000), new(41_000, 25_000)));
        var registry = new PublisherRegistry();
        registry.Register(new DitchPublisher(SessionDitchesTests.DitchesOf(session), session.Terrain));
        var shared = 0;
        for (var step = 1; step <= Warmup; step++)
        {
            shared += Publish(registry, step);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var step = Warmup + 1; step <= Warmup * 2; step++)
        {
            registry.Publish(PublicationFakes.ContextOf(step));
            Assert.True(registry.View.TryTakeNext(out var publication));
            registry.View.Release(publication);
        }

        PublicationFakes.AssertAllocatesNoArrays(GC.GetAllocatedBytesForCurrentThread() - before, releases: Warmup);
        Assert.Equal(Warmup, shared);
    }

    private static int Publish(PublisherRegistry registry, long step)
    {
        registry.Publish(PublicationFakes.ContextOf(step));
        Assert.True(registry.View.TryTakeNext(out var publication));
        var count = publication.Shared<PublishedDitches>().Length;
        registry.View.Release(publication);

        return count;
    }

    private static Stroke Line(Mm2 start, Mm2 end) => SessionDitchesTests.Line(start, end);

    private static void Build(GameSession session, Stroke stroke) =>
        SessionDitchesTests.Send(session, SessionDitchesTests.Command(session, stroke));

    // The newest publication waiting in the view, as the view would take it.
    private static PublishedDitches LastDitches(GameSession session)
    {
        PublishedDitches? last = null;
        while (session.View.TryTakeNext(out var publication))
        {
            var shared = publication.Shared<PublishedDitches>().ToArray();
            last = shared.Length > 0 ? shared[0] : last;
            session.View.Release(publication);
        }

        Assert.True(last is not null, "No publication brings the ditches.");
        return last;
    }
}
