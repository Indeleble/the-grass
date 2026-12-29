using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Tests.Guardado;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Simulation.Tests.Water.WaterProcessesTests;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// The flow and remainder of the faces with channel as state of the water (obras hidráulicas 008; ADR-0020 D9).
/// </summary>
public sealed class WaterChannelFlowTests
{
    private const int StormStep = 2;
    private static readonly GridShape Shape = new(8, 8, 4);
    private static readonly FaceIndex Face = new(9);
    private static readonly FaceIndex OtherFace = new(12);
    private static readonly ChannelFace Ditch = new(50, 3_000, 200, 1_000, false);

    // The block of channels in the section: the marker, how many there are and the first of them, each with its
    // face, its flow and its remainder.
    private const int ChannelCountOffset = sizeof(long);
    private const int FirstFaceOffset = ChannelCountOffset + sizeof(int);
    private const int FirstFlowOffset = FirstFaceOffset + sizeof(int);
    private const int FirstChannelRemainderOffset = FirstFlowOffset + sizeof(double);
    private const int ChannelBytes = sizeof(int) + sizeof(double) + sizeof(int);

    // The section main wrote (commit c98ffcc26) after 5 steps of the test valley with the storm at step 2,
    // and the hash of that world.
    private const int FixtureSteps = 5;
    private const ulong FixtureHash = 6793498983546075888;
    private const string FixtureGzip =
        "H4sIAAAAAAACCmNjgAAHIFYBYhYcGCaXzsjAkAnF2UCcB8UsSPLZUJwDxcjy2VC9OVA6C4gzkORB4rlQ8VQgjgbiCCR5kFw+VE8M"
        + "EDsDsQKSfAFUP0g+HCrHgOYHXP5rgChVuHH6kp3nqnWyMPaWD2B2gl7lFDvZ59ogEw+k3/hqB6QFGKgHQObveyxx5R+aOMgN+66m"
        + "+T/CYy/YnemzNsiiqUF2c8Pku+/s/k/O5AayH1hzfrSLXaqlCmKXcP6zm3f6nCVIjfKdj3bJYlHiIEPzHH7a5d+RBJn5wPzeH7u1"
        + "OVOYQOa7q/2ws2Rv5gM7egKr/d7vjpIgvRcubrLL4LIXAbIXfKhmt2cOf8UKdc8+IP0BpEbdk9e+rklFBIvfYe7EBRb8dfllZ+3W"
        + "yQVyz8Xwn3Z5U96B7FV4J85k7/G0TxFkfgc70J2PWaxBZn4WZLL3NtWWALnB+hq3vWqVow1IvRX/bzunlv9KIHG7yyL2/ptaQeHQ"
        + "cOn6R7v8a/Eg9QqT4qTteb1kedHD+fV8aftX3lEsZMTvgU6tP3bnPy7lB7l/yo3vdrOvrDYEZT2uUn57A4EUHpAbJOcy259TMALb"
        + "VW4tYP/4YY8VSK/bBS77cyoaQiB/+bvx27PcMRQE6VXyl7a3P6kkB1KfofzfLrhrJTtI/P8vJXv5Q70W6GF48aGa/Q6WCdJkuL9h"
        + "91c2+221u4VB7G9/X9vtOC2pB7KLf52QPa93FDg8f4p+s+PtBSefB6uPy9rfMMrRBbmt8hSvfXh1pznI/bPPy9rb3nsIShsO827J"
        + "2EdJdIPi68EceXH7W+e8QGGr4KOtaS8eMM0I3Q2W2wztOVUNLMjIUwtS9nHZ60vsUQZJKB9dY5f5N4UTZK+RtqT97Sea9iB2+I2H"
        + "dnbZocYgNVP2KtsvDV4GYj9YvpTJPrX8gALIbQemadoHCGRqg8TvXhGzL5gSDFLTYFihaV+pXwkKhweH1TTtfdrLTNDTQJmJnf39"
        + "rU958LgTOf+C875TBzjvNxwU5rUPWF1viZanFMzyZOybb/eg26VwfJma/YdURjP0NPDjiKF92J5gCXQ35OXZ2d/0SUJ3G7JdyGyM"
        + "MkqsB+xOcFk0PR9cFpGax2lWfh6GuI0gYIZiWJ3BCnTtE2hpC6K4vZgY+kGG8qKKdQJpfzSxAiBdzwUR44OKwUAElOmCVD/B6Bsg"
        + "e5Hs/OfJxDAfSG/lQRVbDaTdeFHFeoB0JydEjBcqhm7nQqhlrEh2RgPxJyTzfwL1xYDkeDHFONDEooB0F9Sf/FAxdDsjcZSY00iK"
        + "YkYmJCfPAOKv/AinSAKDtw5Ip/GiiiUC6as8qGKBQLoPycmSWKLmEyNS24jh////9aME+QQA1zIoAGkKAAA=";

    [Fact]
    public void ChannelFlow_IsReadBack()
    {
        var state = WithChannel(Face);

        state.SetChannelFlow(Face, -2.5);
        state.SetChannelRemainder(Face, 7);

        Assert.Equal(-2.5, state.ChannelFlowAt(Face));
        Assert.Equal(7, state.ChannelRemainderAt(Face));
        Assert.Equal(0.0, state.FlowAt(Face));
    }

    [Fact]
    public void NewState_HasNoChannels()
    {
        var state = new WaterState(Shape);

        Assert.Equal(0, state.ChannelCount);
        Assert.Equal(0.0, state.ChannelFlowAt(Face));
    }

    [Fact]
    public void Channels_AreInFaceOrder_AndKeptWhenAddedAgain()
    {
        var state = WithChannel(new FaceIndex(30));
        state.AddChannel(new FaceIndex(2));
        state.AddChannel(new FaceIndex(11));
        state.SetChannelFlow(new FaceIndex(11), 1);

        state.AddChannel(new FaceIndex(11));

        Assert.Equal(3, state.ChannelCount);
        Assert.Equal([2, 11, 30], Enumerable.Range(0, 3).Select(at => state.ChannelFaceAt(at).Value));
        Assert.Equal(1.0, state.ChannelFlowAt(new FaceIndex(11)));
    }

    [Fact]
    public void RemovedRow_ForgetsItsFlow_AndANewOneStartsAtRest()
    {
        var state = WithChannel(Face);
        state.SetChannelFlow(Face, 3);
        state.SetChannelRemainder(Face, 5);

        state.RemoveChannel(Face);
        Assert.Equal(0, state.ChannelCount);
        state.AddChannel(Face);

        Assert.Equal(0.0, state.ChannelFlowAt(Face));
        Assert.Equal(0, state.ChannelRemainderAt(Face));
    }

    [Fact]
    public void FlowOfAFaceWithoutChannel_Throws() =>
        Assert.Throws<InvalidOperationException>(() => new WaterState(Shape).SetChannelFlow(Face, 1));

    [Theory]
    [InlineData(-0.0)]
    [InlineData(-1e-60)]
    public void NegativeZero_IsKeptAsZero(double flow)
    {
        var state = WithChannel(Face);

        state.SetChannelFlow(Face, flow);

        Assert.Equal(0L, BitConverter.DoubleToInt64Bits(state.ChannelFlowAt(Face)));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(1e39)]
    public void FlowThatDoesNotFit_Throws(double flow) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => WithChannel(Face).SetChannelFlow(Face, flow));

    // Since obras hidráulicas 009 the flow is computed: a face with no water has none, whatever it was loaded with.
    [Fact]
    public void Solver_KeepsOneChannelPerRow_AndADryOneIsStill()
    {
        using var solver = NewSolver();
        var loaded = WithChannel(Face);
        loaded.AddChannel(new FaceIndex(12));
        loaded.SetChannelFlow(Face, 4);
        solver.Load(loaded);

        // The first input after a load sends every channel again; the next removes one and adds another.
        Step(solver, 1, new(Face, Ditch), new(new FaceIndex(12), Ditch));
        var kept = solver.ExportState();
        Step(solver, 2, ChannelEdit.Removal(Face), new(new FaceIndex(20), Ditch));
        var edited = solver.ExportState();

        Assert.Equal(0.0, kept.ChannelFlowAt(Face));
        Assert.Equal([12, 20], Enumerable.Range(0, edited.ChannelCount).Select(at => edited.ChannelFaceAt(at).Value));
    }

    // ADR-0020 D1: otherwise the gate would give back its old flow on opening again.
    [Fact]
    public void ShutGate_LosesItsFlow_AndOpensAgainFromRest()
    {
        using var solver = NewSolver();
        solver.Load(TwoWetDitches());
        Step(solver, 1, new(Face, Ditch), new(OtherFace, Ditch));
        Assert.NotEqual(0.0, solver.ExportState().ChannelFlowAt(Face));

        Step(solver, 2, new ChannelEdit(Face, Ditch with { OpeningPermille = 0 }));
        var shut = solver.ExportState();
        Assert.Equal((0.0, 0), (shut.ChannelFlowAt(Face), shut.ChannelRemainderAt(Face)));
        Assert.NotEqual(0.0, shut.ChannelFlowAt(OtherFace));

        // The same water with a gate that never was: its channel starts at rest.
        shut.RemoveChannel(Face);
        using var fromRest = NewSolver();
        fromRest.Load(shut);
        Step(solver, 3, new ChannelEdit(Face, Ditch));
        Step(fromRest, 3, new(Face, Ditch), new(OtherFace, Ditch));
        AssertSameForTwoSteps(fromRest, solver);
        Assert.NotEqual(0.0, solver.ExportState().ChannelFlowAt(Face));
    }

    // The first input after a load is the whole table: what does not come in it has no row any more, and what does
    // goes on with the flow it was saved with.
    [Fact]
    public void FirstStepAfterALoad_ForgetsTheChannelsWithoutARow_AndKeepsTheFlowOfTheOthers()
    {
        using var uncut = NewSolver();
        uncut.Load(TwoWetDitches());
        Step(uncut, 1, new(Face, Ditch), new(OtherFace, Ditch));
        var saved = uncut.ExportState();
        Assert.NotEqual(0.0, saved.ChannelFlowAt(OtherFace));

        using var loaded = NewSolver();
        loaded.Load(saved);
        Step(uncut, 2, ChannelEdit.Removal(Face));
        Step(loaded, 2, new ChannelEdit(OtherFace, Ditch));

        Assert.Equal(1, loaded.ExportState().ChannelCount);
        AssertSameForTwoSteps(uncut, loaded);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(50)]
    public void SaveAndLoad_GiveTheSameHashAndFlows(int channels)
    {
        using var saved = Scripted();
        saved.Run(FixtureSteps);
        SetChannels(saved, channels);

        using var loaded = Scripted();
        loaded.Load(SavableStateRoundTrip.Exported(saved.Water.State), saved.CompletedSteps);

        Assert.Equal(saved.Hash(), loaded.Hash());
        Assert.Equal(
            SavableStateRoundTrip.Exported(saved.Water.State), SavableStateRoundTrip.Exported(loaded.Water.State));
    }

    [Fact]
    public void Hash_ChangesWithAChannelAndWithTheBitsOfItsFlow()
    {
        using var world = Scripted();
        world.Run(FixtureSteps);
        var dry = world.Hash();

        SetChannels(world, 1);
        var still = SavableStateRoundTrip.Exported(world.Water.State);
        Assert.NotEqual(dry, world.Hash());

        using var other = Scripted();
        other.Run(FixtureSteps);
        SetChannels(other, 1, flowOffset: 0.5);

        Assert.NotEqual(still, SavableStateRoundTrip.Exported(other.Water.State));
        Assert.NotEqual(world.Hash(), other.Hash());
    }

    [Fact]
    public void SaveWithoutChannels_OfMain_LoadsWithTheSameHash()
    {
        using var packed = new MemoryStream(Convert.FromBase64String(FixtureGzip));
        using var gzip = new GZipStream(packed, CompressionMode.Decompress);
        using var section = new MemoryStream();
        gzip.CopyTo(section);
        using var loaded = Scripted();

        loaded.Load(section.ToArray(), FixtureSteps);

        Assert.Equal(FixtureHash, loaded.Hash());
        Assert.Equal(section.ToArray(), SavableStateRoundTrip.Exported(loaded.Water.State));
    }

    [Fact]
    public void RowRemovedBetweenSteps_SavedAndLoaded_HashesAsWithoutSaving()
    {
        using var uncut = Scripted();
        uncut.PlaceChannels(new FaceChannelRow(Face, 50, 3_000, 2_000, 1_000, false));
        uncut.Run(2);
        uncut.RemoveChannels(Face);

        // The grid of the loaded world has no channel, as that of the save.
        using var loaded = Scripted();
        loaded.Load(SavableStateRoundTrip.Exported(uncut.Water.State), uncut.CompletedSteps);
        Assert.Equal(uncut.Hash(), loaded.Hash());

        uncut.Run(1);
        loaded.Run(1);

        Assert.Equal(uncut.Hash(), loaded.Hash());
    }

    [Theory]
    [InlineData(ChannelCountOffset, 0, "channels")]
    [InlineData(FirstFaceOffset, -1, "channel face")]
    [InlineData(FirstFaceOffset, 8 * 8 * 2, "channel face")]
    [InlineData(FirstFaceOffset + ChannelBytes, 0, "channel face")] // Repeated.
    [InlineData(FirstFaceOffset, 3, "channel face")] // The second, 2, is out of order.
    [InlineData(FirstChannelRemainderOffset, WaterKernelCoefficients.RemainderScale, "channel remainder")]
    [InlineData(FirstChannelRemainderOffset, -WaterKernelCoefficients.RemainderScale, "channel remainder")]
    public void CorruptChannel_FailsNamingIt(int offset, int value, string field)
    {
        var section = SectionWithTwoChannels();
        BinaryPrimitives.WriteInt32LittleEndian(section.AsSpan(offset), value);

        AssertRejected(section, $"a {field} of");
    }

    [Theory]
    [InlineData(0.1, "a channel flow of")] // Not of single precision.
    [InlineData(1e39, "a channel flow of")]
    [InlineData(-0.0, "a channel flow of")] // Kept as 0, so it would not be the state saved.
    [InlineData(double.NaN, "NaN and infinity")] // Refused by the reader itself.
    [InlineData(double.PositiveInfinity, "NaN and infinity")]
    public void ChannelFlowNoGameWrites_Fails(double flow, string message)
    {
        var section = SectionWithTwoChannels();
        BinaryPrimitives.WriteDoubleLittleEndian(section.AsSpan(FirstFlowOffset), flow);

        AssertRejected(section, message);
    }

    [Fact]
    public void SectionCutWithinTheChannels_Fails()
    {
        var section = SectionWithTwoChannels();
        using var target = Scripted();

        for (var length = 0; length <= FirstFaceOffset + (2 * ChannelBytes); length++)
        {
            var cut = section[..length];
            Assert.Throws<InvalidDataException>(() => Import(target, cut));
        }
    }

    // The channels of the faces 0 and 2.
    private static byte[] SectionWithTwoChannels()
    {
        using var world = Scripted();
        world.Run(1);
        SetChannels(world, 2);

        return SavableStateRoundTrip.Exported(world.Water.State);
    }

    private static void AssertRejected(byte[] section, string message)
    {
        using var target = Scripted();
        var before = SavableStateRoundTrip.Exported(target.Water.State);

        var error = Assert.Throws<InvalidDataException>(() => Import(target, section));

        Assert.Contains(message, error.Message, StringComparison.Ordinal);
        Assert.Equal(before, SavableStateRoundTrip.Exported(target.Water.State));
    }

    private static void Import(TestWorld target, byte[] section) => target.Water.State.ImportState(
        new CanonicalReader(section), target.Water.State.StateVersion, new WaterSavingTests.NoContent());

    // Through the snapshot, as the solver is who holds the state.
    private static void SetChannels(TestWorld world, int count, double flowOffset = 0)
    {
        if (count == 0)
        {
            return;
        }

        var snapshot = world.Simulation.Export();
        for (var i = count - 1; i >= 0; i--)
        {
            var face = new FaceIndex(i * 2);
            snapshot.State.AddChannel(face);
            snapshot.State.SetChannelFlow(face, (i * 0.25) + flowOffset);
            snapshot.State.SetChannelRemainder(face, i - 25);
        }

        world.Simulation.Load(snapshot);
    }

    private static TestWorld Scripted() => new(stormStep: StormStep);

    private static WaterState WithChannel(FaceIndex face)
    {
        var state = new WaterState(Shape);
        state.AddChannel(face);

        return state;
    }

    // Two ditches apart, each with a little more water on one side of its face than on the other, so that the flow
    // stays below the cap of the donor and the old one counts.
    private static WaterState TwoWetDitches()
    {
        var state = WithChannel(Face);
        state.AddChannel(OtherFace);
        state.SetWater(new CellIndex(4), 2_500);
        state.SetWater(new CellIndex(12), 2_300);
        state.SetWater(new CellIndex(6), 2_500);
        state.SetWater(new CellIndex(7), 2_300);

        return state;
    }

    // One more step, so that both states of each solver are seen.
    private static void AssertSameForTwoSteps(CpuWaterSolver expected, CpuWaterSolver actual)
    {
        ChannelTestSolver.AssertSameState(expected.ExportState(), actual.ExportState());
        Step(expected, 4);
        Step(actual, 4);
        ChannelTestSolver.AssertSameState(expected.ExportState(), actual.ExportState());
    }

    private static CpuWaterSolver NewSolver()
    {
        var bed = new Elevation[Shape.CellCount];
        Array.Fill(bed, new Elevation(100_000));

        return new CpuWaterSolver(
            Shape, bed, WaterTestValley.Parameters with { StepSeconds = 1 }, WaterTestValley.Runner);
    }

    private static void Step(CpuWaterSolver solver, long step, params ChannelEdit[] edits)
    {
        solver.BeginStep(step, new WaterStepInput { ChannelEdits = edits }, 1);
        solver.Advance(1);
    }
}
