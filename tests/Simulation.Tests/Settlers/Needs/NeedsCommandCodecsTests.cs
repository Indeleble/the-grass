using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Settlers.Needs;
using Xunit;
using static TheGrass.Simulation.Tests.Commands.CommandCodecChecks;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

// Fields of set_workday, in this order: building, start second, end second; int32, little-endian. The queue with
// the four codecs of the story is in LifecycleCommandCodecsTests.
public class NeedsCommandCodecsTests
{
    private const string TextId = "needs.set_workday";

    private readonly CommandCodecs _codecs = Codecs();

    // CA-MON001-1: the shape is checked by the type, not by the codec, so any value goes through.
    [Theory]
    [InlineData(1, 28_800, 61_200)]
    [InlineData(int.MaxValue, int.MaxValue, int.MaxValue)]
    [InlineData(int.MinValue, int.MinValue, 0)]
    [InlineData(0, 0, 0)]
    public void WriteThenRead_SetWorkday_GivesAnEqualCommand(int building, int start, int end)
    {
        var command = new SetWorkdayCommand(building, start, end);

        Assert.Equal(command, RoundTrip(_codecs, command));
    }

    // CA-MON001-2
    [Fact]
    public void Write_SetWorkday_GivesTheGoldenBytes() =>
        Assert.Equal(
            Framed(TextId, 1, "0C000000" + "80700000" + "10EF0000"),
            Bytes(_codecs, new SetWorkdayCommand(12, 28_800, 61_200)));

    // CA-MON001-3
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(int.MinValue)]
    public void Read_AnUnknownVersion_IsInvalidData(int version) =>
        AssertInvalid(_codecs, Framed(TextId, version, "0C000000" + "80700000" + "10EF0000"));

    // CA-MON001-3
    [Fact]
    public void Read_DataCutShortAnywhere_IsInvalidData() =>
        AssertEveryCutIsInvalid(_codecs, Bytes(_codecs, new SetWorkdayCommand(12, 28_800, 61_200)));

    // CA-MON001-3 (TD-314)
    [Fact]
    public void Read_WithAnyByteSpoilt_GivesACommandOrInvalidData() =>
        AssertNoSpoiltByteThrowsOtherThanInvalidData(_codecs, Bytes(_codecs, new SetWorkdayCommand(12, 28_800, 61_200)));

    private static CommandCodecs Codecs()
    {
        var types = new CommandTypeRegistry();
        types.Register<SetWorkdayCommand, DayScheduleBook>(SetWorkdayCommand.Declaration, SetWorkdayCommand.CheckShape);
        types.Close();
        var codecs = new CommandCodecs(types);
        NeedsCommandCodecs.AddTo(codecs);
        return codecs;
    }
}
