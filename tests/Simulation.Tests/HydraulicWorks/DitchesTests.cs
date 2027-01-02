using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Tests.Guardado;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.HydraulicWorks;

/// <summary>The ditch as an entity: registry, hash and save (CA-24, the part of the ditch, and CA-42).</summary>
public sealed class DitchesTests
{
    private const int Side = 32;
    private const string Earth = "earth";
    private const string ModDitch = "mod_ditch";

    private static readonly Ratio Slope = new(3, 1_000);
    private static readonly DitchProfile Profile = new(50, 3_000, false, false);
    private static readonly GridShape Shape = new(Side, Side, Side);

    private readonly TypeTable _types = new(Earth, ModDitch);
    private readonly TerrainGrid _terrain = GentleTerrain();

    [Fact]
    public void Add_OneDitch_CountsIt()
    {
        var ditches = Empty();

        Dig(ditches, Straight(), Earth);

        Assert.Equal(1, ditches.Count);
    }

    [Fact]
    public void Add_SeveralDitches_GivesAscendingIds()
    {
        var ditches = Empty();

        var first = Dig(ditches, Straight(), Earth);
        var second = Dig(ditches, Curved(), ModDitch);

        Assert.True(first < second);
        Assert.Equal([first, second], ditches.Ids.ToArray());
    }

    [Fact]
    public void DitchOf_AnAddedDitch_GivesWhatWasTracedAndOperational()
    {
        var ditches = Empty();
        var stroke = Curved();

        var id = Dig(ditches, stroke, ModDitch);
        var ditch = ditches.DitchOf(id);

        Assert.Equal(id, ditch.Id);
        Assert.Same(stroke, ditch.Stroke);
        Assert.Equal(_types.IdOf(ModDitch), ditch.TypeId);
        Assert.Equal(Slope, ditch.Slope);
        Assert.Empty(ditch.Pins);
        Assert.Equal(DitchState.Operational, ditch.State);
    }

    [Fact]
    public void DitchOf_AnUnknownDitch_Throws() =>
        Assert.Throws<InvalidOperationException>(() => Empty().DitchOf(new DitchId(1)));

    [Fact]
    public void Add_AChainWithAFault_ThrowsAndAddsNothing()
    {
        var ditches = Empty();
        var faulty = new ChannelChain([], 0, ChannelFault.OutsideMap);

        Assert.Throws<ArgumentException>(() => ditches.Add(Straight(), 0, Profile, Slope, [], faulty));
        Assert.Equal(0, ditches.Count);
    }

    [Fact]
    public void Add_AStrokeThatLeavesNoCell_ThrowsAndAddsNothing()
    {
        var ditches = Empty();
        var stroke = InsideOneCell();

        Assert.Throws<ArgumentException>(() => ditches.Add(stroke, 0, Profile, Slope, [], ChainOf(stroke)));
        Assert.Equal(0, ditches.Count);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(999)]
    [InlineData(2, 1)]
    [InlineData(1, 1)]
    public void Add_FixedBedsOutOfTheChainOrOfOrder_ThrowsAndAddsNothing(params int[] places)
    {
        var ditches = Empty();
        var chain = ChainOf(Straight());

        Assert.Throws<ArgumentException>(() => ditches.Add(Straight(), 0, Profile, Slope, PinsAt(places), chain));
        Assert.Equal(0, ditches.Count);
    }

    [Fact]
    public void Hash_ChangesWithADitch()
    {
        var ditches = Empty();
        var empty = SavableStateRoundTrip.Hashed(ditches);

        Dig(ditches, Straight(), Earth);

        Assert.NotEqual(empty, SavableStateRoundTrip.Hashed(ditches));
    }

    // The ids are given as the commands apply, and the queue applies them in the order of their keys.
    [Fact]
    public void Hash_SameDitchesSentInAnotherOrderWithinAStep_IsTheSame()
    {
        var first = HashAfterOneStep(("mod.first", Straight(), Earth), ("mod.second", Curved(), ModDitch));
        var second = HashAfterOneStep(("mod.second", Curved(), ModDitch), ("mod.first", Straight(), Earth));

        Assert.Equal(first, second);
    }

    // CA-24
    [Fact]
    public void RoundTrip_GivesTheSameHash()
    {
        var ditches = Empty();
        Dig(ditches, Straight(), Earth);
        Dig(ditches, Curved(), ModDitch);

        // Registered without digging: both share the grid, which has to stay that of the save.
        SavableStateRoundTrip.Check(
            ditches, Empty(), changed => changed.Add(Other(), _types.IdOf(Earth), Profile, Slope, [], ChainOf(Other())),
            Context());
    }

    [Fact]
    public void Load_ADitchWithAFixedBed_KeepsIt()
    {
        var ditches = Empty();
        var pin = new PinnedBed(2, new Elevation(90_000));
        var id = Dig(ditches, Straight(), Earth, pin);

        var loaded = Loaded(ditches, Context());

        Assert.Equal([pin], loaded.DitchOf(id).Pins);
    }

    [Fact]
    public void Load_RebuildsTheChainTheHandlerGave()
    {
        var ditches = Empty();
        var straight = Dig(ditches, Straight(), Earth);
        var curved = Dig(ditches, Curved(), ModDitch);

        var loaded = Loaded(ditches, Context());

        foreach (var id in new[] { straight, curved })
        {
            Assert.NotEmpty(ditches.FacesOf(id));
            Assert.Equal(ditches.FacesOf(id), loaded.FacesOf(id));
            Assert.Equal(ditches.DitchOf(id).TypeId, loaded.DitchOf(id).TypeId);
        }
    }

    [Fact]
    public void Load_AnotherOrderOfTheTypes_KeepsTheTypeByItsName()
    {
        var ditches = Empty();
        var id = Dig(ditches, Straight(), ModDitch);
        var reordered = new TypeTable(ModDitch, Earth);
        var loaded = new Ditches(reordered, _terrain);

        SavableStateRoundTrip.Load(loaded, SavableStateRoundTrip.Exported(ditches), 2, new Catalogue(reordered));

        Assert.Equal(reordered.IdOf(ModDitch), loaded.DitchOf(id).TypeId);
    }

    [Fact]
    public void Load_AFaceWithoutItsChannel_FailsNamingDitchAndFace()
    {
        var ditches = Empty();
        var id = Dig(ditches, Straight(), Earth);
        var face = ditches.FacesOf(id)[1].Face;
        Edit(TerrainEdit.ChannelRemoval(new[] { face }));

        AssertCorrupt(ditches, id, face);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(0, 1)]
    public void Load_AFaceWithAnotherWidthOrLength_FailsNamingDitchAndFace(int widerCm, int longerMm)
    {
        var ditches = Empty();
        var id = Dig(ditches, Straight(), Earth);
        var face = ditches.FacesOf(id)[1].Face;
        Assert.True(_terrain.TryGetChannel(face, out var row));
        Edit(TerrainEdit.ChannelPlacement(new[]
        {
            row with { WidthCm = (ushort)(row.WidthCm + widerCm), LengthMm = (ushort)(row.LengthMm + longerMm) },
        }));

        AssertCorrupt(ditches, id, face);
    }

    // Every canal of the grid has the same width, but not the one the ditch says.
    [Fact]
    public void Load_AWidthThatIsNotThatOfItsCanals_FailsNamingDitchAndFace()
    {
        var ditches = Empty();
        var chain = ChainOf(Straight());
        PlaceCanals(chain, Profile.WidthCm + 1);
        var id = ditches.Add(Straight(), _types.IdOf(Earth), Profile, Slope, [], chain);

        AssertCorrupt(ditches, id, chain.Faces[0].Face);
    }

    // The mouths are told twice, by the ditch and by the marks of its canals: both have to agree.
    [Theory]
    [InlineData(true, false, 0)]
    [InlineData(false, true, 9)]
    [InlineData(false, false, 0, 0)]
    [InlineData(false, false, 9, 9)]
    [InlineData(false, false, 4, 4)]
    [InlineData(true, false, 4, 0, 4)]
    [InlineData(true, true, 9, 0)]
    public void Load_MouthsThatAreNotTheMarkedCanals_FailsNamingDitchAndFace(
        bool opensAtStart, bool opensAtEnd, int wrong, params int[] marked)
    {
        var ditches = Empty();
        var profile = Profile with { OpensAtStart = opensAtStart, OpensAtEnd = opensAtEnd };
        var chain = ChainOf(Straight());
        Assert.Equal(10, chain.Faces.Count);
        PlaceCanals(chain, profile.WidthCm, marked);
        var id = ditches.Add(Straight(), _types.IdOf(Earth), profile, Slope, [], chain);

        AssertCorrupt(ditches, id, chain.Faces[wrong].Face);
    }

    // The data of today may differ from those of the save (ADR-0012 D12): what is dug keeps its width.
    [Fact]
    public void Load_ATypeWithAnotherWidthToday_KeepsTheDitch()
    {
        var ditches = Empty();
        var id = Dig(ditches, Straight(), Earth);
        var widened = new TypeTable(Earth, ModDitch) { EarthWidthCm = 60 };
        var loaded = new Ditches(widened, _terrain);

        SavableStateRoundTrip.Load(loaded, SavableStateRoundTrip.Exported(ditches), 2, new Catalogue(widened));

        Assert.Equal(ditches.FacesOf(id), loaded.FacesOf(id));
    }

    [Fact]
    public void Load_TwoDitchesOnTheSameFace_FailsNamingDitchAndFace()
    {
        var ditches = Empty();
        var first = Dig(ditches, Straight(), Earth);
        var second = ditches.Add(Straight(), _types.IdOf(Earth), Profile, Slope, [], ChainOf(Straight()));

        AssertCorrupt(ditches, second, ditches.FacesOf(first)[0].Face);
    }

    [Fact]
    public void Load_AStrokeThatLeavesNoCell_FailsNamingTheDitch() =>
        AssertUnreadable(new Mm2(5_100, 5_100), new Mm2(5_900, 5_900), 0, 3, 1_000, 0);

    [Theory]
    [InlineData(-1)]
    [InlineData(999)]
    [InlineData(2, 1)]
    [InlineData(1, 1)]
    public void Load_FixedBedsOutOfTheChainOrOfOrder_FailsNamingTheDitch(params int[] places)
    {
        Dig(Empty(), Straight(), Earth);

        AssertUnreadable(new Mm2(1_000, 5_000), new Mm2(21_000, 5_000), 0, 3, 1_000, 0, PinsAt(places));
    }

    // Far beyond the map, so that a vertex of the arc does not fit a position.
    [Fact]
    public void Load_AnArcBeyondEveryPosition_FailsNamingTheDitch() =>
        AssertUnreadable(new Mm2(int.MaxValue, 0), new Mm2(int.MaxValue, 2_000_000), 900_000, 3, 1_000, 0);

    [Theory]
    [InlineData(long.MinValue, -1, 0)]
    [InlineData(3, 0, 0)]
    [InlineData(-3, 1_000, 0)]
    [InlineData(3, 1_000, 200)]
    public void Load_AWrongSlopeOrState_FailsNamingTheDitch(long numerator, long denominator, byte state)
    {
        // With its canals in place, only the slope or the state is wrong.
        Dig(Empty(), Straight(), Earth);

        AssertUnreadable(new Mm2(1_000, 5_000), new Mm2(21_000, 5_000), 0, numerator, denominator, state);
    }

    [Theory]
    [InlineData(60, 3_000, false, false)]
    [InlineData(50, 3_001, false, false)]
    [InlineData(50, 3_000, true, false)]
    [InlineData(50, 3_000, false, true)]
    public void Hash_ADitchThatDiffersOnlyInItsProfile_Differs(
        int widthCm, int depthUnits, bool opensAtStart, bool opensAtEnd)
    {
        var other = new DitchProfile(widthCm, depthUnits, opensAtStart, opensAtEnd);

        Assert.NotEqual(HashWith(Profile), HashWith(other));
    }

    [Theory]
    [InlineData(20, 2_000, true, false)]
    [InlineData(100, 10_000, false, true)]
    public void Load_ADitch_KeepsItsProfilePinsAndHash(
        int widthCm, int depthUnits, bool opensAtStart, bool opensAtEnd)
    {
        var ditches = Empty();
        var profile = new DitchProfile(widthCm, depthUnits, opensAtStart, opensAtEnd);
        var pin = new PinnedBed(0, new Elevation(90_000));
        var chain = ChainOf(Straight());
        PlaceCanals(chain, widthCm, opensAtStart ? 0 : chain.Faces.Count - 1);
        var id = ditches.Add(Straight(), _types.IdOf(Earth), profile, Slope, [pin], chain);

        var loaded = Loaded(ditches, Context());

        Assert.Equal(profile, loaded.DitchOf(id).Profile);
        Assert.Equal([pin], loaded.DitchOf(id).Pins);
        Assert.Equal(SavableStateRoundTrip.Hashed(ditches), SavableStateRoundTrip.Hashed(loaded));
    }

    [Theory]
    [InlineData(0, 3_000)]
    [InlineData(-1, 3_000)]
    [InlineData(50, 0)]
    [InlineData(50, -1)]
    public void Add_AWidthOrDepthThatIsNotPositive_ThrowsAndAddsNothing(int widthCm, int depthUnits)
    {
        var ditches = Empty();
        var profile = Profile with { WidthCm = widthCm, DepthUnits = depthUnits };

        Assert.Throws<ArgumentException>(
            () => ditches.Add(Straight(), 0, profile, Slope, [], ChainOf(Straight())));
        Assert.Equal(0, ditches.Count);
    }

    [Theory]
    [InlineData(0, 3_000)]
    [InlineData(-1, 3_000)]
    [InlineData(50, 0)]
    [InlineData(50, -1)]
    public void Load_AWidthOrDepthThatIsNotPositive_FailsNamingTheDitch(int widthCm, int depthUnits)
    {
        Dig(Empty(), Straight(), Earth);
        var profile = Profile with { WidthCm = widthCm, DepthUnits = depthUnits };
        var saved = Saved(profile, new(1_000, 5_000), new(21_000, 5_000), 0, 3, 1_000, 0, []);

        var error = Assert.Throws<InvalidDataException>(
            () => SavableStateRoundTrip.Load(Empty(), saved, 2, Context()));

        Assert.Contains("ditch 1 has a width or a depth", error.Message, StringComparison.Ordinal);
    }

    // What the data allow today does not rule what was dug (a mod may have changed them).
    [Theory]
    [InlineData(1, 1)]
    [InlineData(150, 50_000)]
    public void Load_AProfileOutOfTheRangesOfTheData_KeepsIt(int widthCm, int depthUnits)
    {
        var ditches = Empty();
        var profile = Profile with { WidthCm = widthCm, DepthUnits = depthUnits };
        var chain = ChainOf(Straight());
        PlaceCanals(chain, widthCm);
        var id = ditches.Add(Straight(), _types.IdOf(Earth), profile, Slope, [], chain);

        Assert.Equal(profile, Loaded(ditches, Context()).DitchOf(id).Profile);
    }

    [Fact]
    public void Load_AnEmptySectionOfVersion1_IsRead()
    {
        var saved = SavableStateRoundTrip.Written(writer =>
        {
            writer.Write(1L);
            writer.WriteCount(0);
            writer.WriteCount(0);
        });
        var loaded = Empty();

        SavableStateRoundTrip.Load(loaded, saved, 1, Context());

        Assert.Equal(0, loaded.Count);
    }

    [Fact]
    public void Load_ADitchOfVersion1_IsRefusedAsUnreadable()
    {
        Dig(Empty(), Straight(), Earth);
        var saved = Saved(null, new(1_000, 5_000), new(21_000, 5_000), 0, 3, 1_000, 0, []);

        var error = Assert.Throws<InvalidDataException>(
            () => SavableStateRoundTrip.Load(Empty(), saved, 1, Context()));

        Assert.Contains("cannot read ditches of state version 1", error.Message, StringComparison.Ordinal);
    }

    private byte[] HashWith(DitchProfile profile)
    {
        var ditches = Empty();
        ditches.Add(Straight(), _types.IdOf(Earth), profile, Slope, [], ChainOf(Straight()));

        return SavableStateRoundTrip.Hashed(ditches);
    }

    private void AssertUnreadable(
        Mm2 start, Mm2 end, int sagittaMm, long numerator, long denominator, byte state, params PinnedBed[] pins)
    {
        var saved = Saved(Profile, start, end, sagittaMm, numerator, denominator, state, pins);

        var error = Assert.Throws<InvalidDataException>(
            () => SavableStateRoundTrip.Load(Empty(), saved, 2, Context()));
        Assert.Contains("ditch 1 ", error.Message, StringComparison.Ordinal);
    }

    /// <summary>One ditch of earth as the section holds it; without a profile, as version 1 held it.</summary>
    private static byte[] Saved(
        DitchProfile? profile, Mm2 start, Mm2 end, int sagittaMm, long numerator, long denominator, byte state,
        PinnedBed[] pins) =>
        SavableStateRoundTrip.Written(writer =>
        {
            // The next id, one row with id 1, and its type as the first of a list of one.
            writer.Write(2L);
            writer.WriteCount(1);
            writer.Write(1L);
            writer.WriteCount(1);
            writer.Write(Earth);
            writer.Write(0);
            StrokeState.Write(writer, Line(start, end, sagittaMm));
            writer.Write(numerator);
            writer.Write(denominator);
            writer.WriteCount(pins.Length);
            foreach (var pin in pins)
            {
                writer.Write(pin.Face);
                writer.Write(pin.Bed.Units);
            }

            writer.Write(state);
            if (profile is { } own)
            {
                writer.Write(own.WidthCm);
                writer.Write(own.DepthUnits);
                writer.Write(own.OpensAtStart);
                writer.Write(own.OpensAtEnd);
            }
        });

    private void AssertCorrupt(Ditches saved, DitchId id, FaceIndex face)
    {
        var error = Assert.Throws<InvalidDataException>(() => Loaded(saved, Context()));

        Assert.Contains($"ditch {id.Value}", error.Message, StringComparison.Ordinal);
        Assert.Contains($"face {face.Value}", error.Message, StringComparison.Ordinal);
    }

    private Ditches Loaded(Ditches original, ILoadContext context)
    {
        var loaded = Empty();
        SavableStateRoundTrip.Load(loaded, SavableStateRoundTrip.Exported(original), original.StateVersion, context);

        return loaded;
    }

    private Ditches Empty() => new(_types, _terrain);

    private Catalogue Context() => new(_types);

    // What the handler of the command does: resolve the faces, dig them and register the ditch.
    private DitchId Dig(Ditches ditches, Stroke stroke, string type, params PinnedBed[] pins)
    {
        var chain = ChannelResolve.ResolveChannel(stroke, Side, Side, new Faces(_terrain));
        Assert.Equal(ChannelFault.None, chain.Fault);
        var typeId = _types.IdOf(type);
        var width = _types.Get(typeId).WidthCm;
        PlaceCanals(chain, width);

        return ditches.Add(stroke, typeId, Profile with { WidthCm = width }, Slope, pins, chain);
    }

    /// <param name="mouths">The places in the chain of the canals marked as a mouth.</param>
    private void PlaceCanals(ChannelChain chain, int widthCm, params int[] mouths) =>
        Edit(TerrainEdit.ChannelPlacement(chain.Faces
            .Select((face, place) => new FaceChannelRow(
                face.Face, (ushort)widthCm, 3_000, face.LengthMm, 1_000, false, mouths.Contains(place)))
            .ToArray()));

    // On a bare grid, whatever the terrain of the test already holds.
    private static ChannelChain ChainOf(Stroke stroke) =>
        ChannelResolve.ResolveChannel(stroke, Side, Side, new Faces(GentleTerrain()));

    private static PinnedBed[] PinsAt(int[] places) =>
        places.Select(place => new PinnedBed(place, new Elevation(90_000))).ToArray();

    private void Edit(TerrainEdit edit)
    {
        var editor = new TerrainEditor(_terrain);

        Assert.True(editor.CanApply(edit, out _));
        Assert.Empty(editor.Apply(edit));
    }

    private byte[] HashAfterOneStep(params (string Mod, Stroke Stroke, string Type)[] sent)
    {
        var types = new CommandTypeRegistry();
        types.Register<Trace, Ditches>(
            new CommandDeclaration("test.trace_ditch", 1, ApplyStage.Terrain, ImmutableArray.Create(CommandOrigin.Mod)),
            (in Trace _) => null);
        var queue = new CommandQueue(types, new EmitterTable([], ["mod.first", "mod.second"]));
        var terrain = GentleTerrain();
        var ditches = new Ditches(_types, terrain);
        queue.RegisterHandler<Trace>(new Tracer(command =>
            ditches.Add(
                command.Stroke,
                _types.IdOf(command.Type),
                Profile,
                Slope,
                [],
                ChannelResolve.ResolveChannel(command.Stroke, Side, Side, new Faces(terrain)))));
        foreach (var (mod, stroke, type) in sent)
        {
            queue.SinkForMod(mod).Emit(new Trace(stroke, type));
        }

        queue.ApplyPending(1);
        Assert.Equal(sent.Length, ditches.Count);

        return SavableStateRoundTrip.Hashed(ditches);
    }

    private static Stroke Straight() => Line(new Mm2(1_000, 5_000), new Mm2(21_000, 5_000), 0);

    private static Stroke Curved() => Line(new Mm2(1_000, 21_000), new Mm2(21_000, 41_000), 4_000);

    private static Stroke Other() => Line(new Mm2(1_000, 51_000), new Mm2(21_000, 57_000), 0);

    private static Stroke InsideOneCell() => Line(new Mm2(5_100, 5_100), new Mm2(5_900, 5_900), 0);

    private static Stroke Line(Mm2 start, Mm2 end, int sagittaMm) =>
        new([new StrokePoint(start), new StrokePoint(end)], [new Primitive(sagittaMm)]);

    // It climbs 0.1 mm per column: a canal can only be marked as a mouth between two cells of different elevation.
    private static TerrainGrid GentleTerrain()
    {
        var surface = Enumerable.Range(0, Shape.CellCount).Select(cell => 100_000 + (cell % Side)).ToArray();

        return new TerrainGrid(new InitialTerrain
        {
            Shape = Shape,
            SubstrateIds = ["substrate.earth"],
            Surface = surface,
            ReferenceSurface = surface,
            TopLayerSubstrate = new byte[Shape.CellCount],
            BottomSubstrate = new byte[Shape.CellCount],
            BottomTop = Enumerable.Repeat(50_000, Shape.CellCount).ToArray(),
            Occupancy = new byte[Shape.CellCount],
        });
    }

    private readonly record struct Trace(Stroke Stroke, string Type) : ICommand<Ditches>;

    private sealed class Tracer(Func<Trace, DitchId> trace) : ICommandHandler<Trace>
    {
        public CommandResult Validate(in Trace command, in CommandContext context) => new(true, default);

        public long Apply(in Trace command, in CommandContext context) => trace(command).Value;
    }

    private sealed class Faces(ITerrainReader terrain) : IFaceReader
    {
        public FaceUse UseOf(FaceIndex face) => terrain.TryGetChannel(face, out _) ? FaceUse.Channel : FaceUse.Free;
    }

    private sealed class Catalogue(TypeTable types) : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException("This test gives no header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds)
        {
            Assert.Equal("ditch_types", table);

            return savedTextIds.Select(types.IdOf).ToArray();
        }
    }

    private sealed class TypeTable(params string[] textIds) : IContentTable<DitchType>
    {
        public int EarthWidthCm { get; init; } = 50;

        public int Count => textIds.Length;

        public bool Contains(int id) => id >= 0 && id < Count;

        public int IdOf(string textId) => Array.IndexOf(textIds, textId);

        public DitchType Get(int id) => new()
        {
            MinWidthCm = 20,
            MaxWidthCm = 100,
            MinDepthUnits = 2_000,
            MaxChosenDepthUnits = 10_000,
            MinIntakeDepthUnits = 500,
            WidthCm = textIds[id] == Earth ? EarthWidthCm : 100,
            DepthUnits = 3_000,
            MaxDepthUnits = 12_000,
            DefaultSlope = Slope,
            MinCurveRadiusMm = 2_000,
        };

        public string TextIdOf(int id) => textIds[id];

        public string OriginOf(int id) => "base";
    }
}
