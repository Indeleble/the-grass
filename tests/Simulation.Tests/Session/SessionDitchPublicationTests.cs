using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Publicacion;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The ditches published from the root (obras-hidraulicas 013).</summary>
public sealed class SessionDitchPublicationTests
{
    private const int DefaultWidthMm = 500;
    private const int Wide = 1;
    private const int WideWidthMm = 1_000;

    [Fact]
    public void Build_InAGame_IsInThePublicationOfTheStepWithItsTypeWidthAndTrace()
    {
        var session = GameSession.Build(SessionFixture.Request());

        Build(session, Line(new(11_000, 25_000), new(41_000, 25_000)));

        var ditch = Assert.Single(LastDitches(session).Ditches);
        var id = Assert.Single(SessionDitchesTests.DitchesOf(session).Ids.ToArray());
        Assert.Equal((id.Value, 0, DefaultWidthMm), (ditch.Id, ditch.TypeId, ditch.WidthMm));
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

        Assert.Equal(chain.Select(face => (int)face.LengthMm), faces.Select(face => face.LengthMm));
        Assert.All(faces.Zip(chain, (published, resolved) => (published, resolved.Face)), pair =>
        {
            var (face, index) = pair;
            Assert.True(session.Terrain.TryGetChannel(index, out var canal));
            var cell = index.Value / 2;
            var neighbour = cell + (index.Value % 2 == 0 ? 1 : session.Terrain.Shape.WidthCells);
            var ground = Math.Min(
                session.Terrain.Surface(new(cell)).Units, session.Terrain.Surface(new(neighbour)).Units);
            Assert.Equal(ground - canal.BedUnits, face.BedElevationUnits);
        });
        Assert.True(faces.Select(face => face.BedElevationUnits).Distinct().Count() > 1);
    }

    // What 017g asks: the cells whose water each point of the ribbon mixes, from the start of the trace.
    [Theory]
    // From east to west.
    [InlineData("17000,25000 11000,25000", "8,12 7,12 6,12 5,12")]
    // One face alone, both ways and from north to south.
    [InlineData("11000,25000 13000,25000", "5,12 6,12")]
    [InlineData("13000,25000 11000,25000", "6,12 5,12")]
    [InlineData("11000,27000 11000,25000", "5,13 5,12")]
    // One face alone, from a point on its own line: the way the trace leaves it decides.
    [InlineData("12000,25000 11000,25200 13000,25600 12000,25800", "5,12 6,12")]
    [InlineData("12000,24500 12000,25000 11000,25200", "6,12 5,12")]
    // Through corners, by the cell of lower index.
    [InlineData("11000,11000 15000,15000", "5,5 6,5 6,6 7,6 7,7")]
    [InlineData("15000,15000 11000,11000", "7,7 7,6 6,6 6,5 5,5")]
    public void TheCells_ArePublishedInTheOrderOfTheChain(string trace, string cells)
    {
        var session = GameSession.Build(SessionFixture.Request());
        var points = PairsOf(trace).Select(point => new StrokePoint(new(point.X, point.Z))).ToArray();

        Build(session, new Stroke([.. points], [.. new Primitive[points.Length - 1]]));

        var ditch = Assert.Single(LastDitches(session).Ditches);
        Assert.Equal(
            PairsOf(cells).Select(cell => new GridCell(cell.X, cell.Z)),
            ditch.Cells.Select(session.Terrain.Shape.CellAt));
        Assert.Equal(ditch.Faces.Count + 1, ditch.Cells.Count);
    }

    [Fact]
    public void AWideDitch_IsPublishedWithItsWidth()
    {
        var session = GameSession.Build(SessionFixture.Request() with { Content = WithAWideType() });
        var command = SessionDitchesTests.Command(session, Line(new(11_000, 25_000), new(41_000, 25_000)));

        var profile = command.Profile with { WidthCm = WideWidthMm / 10 };
        SessionDitchesTests.Send(session, command with { TypeId = Wide, Profile = profile });

        var ditch = Assert.Single(LastDitches(session).Ditches);
        Assert.Equal((Wide, WideWidthMm), (ditch.TypeId, ditch.WidthMm));
    }

    // The data of today may differ from those of the save (ADR-0012 D12): what is dug keeps its width.
    [Fact]
    public void ADitchDugWiderThanItsType_IsPublishedAsItWasDug()
    {
        var session = GameSession.Build(SessionFixture.Request());
        Build(session, Line(new(11_000, 25_000), new(41_000, 25_000)));
        var ditches = SessionDitchesTests.DitchesOf(session);
        var dug = ditches.FacesOf(Assert.Single(ditches.Ids.ToArray())).Select(face =>
        {
            Assert.True(session.Terrain.TryGetChannel(face.Face, out var canal));

            return canal with { WidthCm = 60 };
        });
        new TerrainEditor(session.Terrain).Apply(TerrainEdit.ChannelPlacement(dug.ToArray()));
        var registry = new PublisherRegistry();
        registry.Register(new DitchPublisher(ditches, session.Terrain));

        registry.Publish(PublicationFakes.ContextOf(1));

        Assert.True(registry.View.TryTakeNext(out var publication));
        Assert.Equal(600, Assert.Single(publication.Shared<PublishedDitches>()[0].Ditches).WidthMm);
        registry.View.Release(publication);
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
        Assert.Equal(saved.SelectMany(ditch => ditch.Cells), delivered.SelectMany(ditch => ditch.Cells));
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

    // A second type, as a data mod would add.
    private static ContentSet WithAWideType()
    {
        var earth = SessionBase.TableOf<DitchType>(SessionFixture.Content).Get(0);
        var types = new ContentTable<DitchType>(
        [
            new ContentEntry<DitchType>("earth", earth, "base"),
            new ContentEntry<DitchType>("mod_wide", earth with { WidthCm = WideWidthMm / 10 }, "mod_a"),
        ]);

        return ContentSet.Create(new Dictionary<string, object>(SessionFixture.Content.Tables)
        {
            [DitchTypeBinding.Name] = types,
        });
    }

    private static int Publish(PublisherRegistry registry, long step)
    {
        registry.Publish(PublicationFakes.ContextOf(step));
        Assert.True(registry.View.TryTakeNext(out var publication));
        var count = publication.Shared<PublishedDitches>().Length;
        registry.View.Release(publication);

        return count;
    }

    // "x,z x,z": in millimetres or in cells.
    private static IEnumerable<(int X, int Z)> PairsOf(string pairs) => pairs.Split(' ')
        .Select(pair => pair.Split(','))
        .Select(pair => (int.Parse(pair[0], CultureInfo.InvariantCulture), int.Parse(pair[1], CultureInfo.InvariantCulture)));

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
