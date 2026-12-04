using System.Linq;
using TheGrass.Simulation.Randomness;
using Xunit;

namespace TheGrass.Simulation.Tests.Randomness;

public class SplitMix64Tests
{
    // Rosetta Code, "Pseudo-random numbers/Splitmix64", task description: first five outputs for this seed.
    private const ulong RosettaSeed = 1234567UL;

    private static readonly ulong[] RosettaOutputs =
    [
        6457827717110365317UL,
        3203168211198807973UL,
        9817491932198370423UL,
        4593380528125082431UL,
        16408922859458223821UL,
    ];

    // rust-random/rngs, rand_xoshiro/src/splitmix64.rs, test "reference", whose comment says the values
    // were produced with Vigna's reference implementation (splitmix64.c).
    private const ulong RustSeed = 1477776061723855037UL;

    private static readonly ulong[] RustOutputs =
    [
        1985237415132408290UL, 2979275885539914483UL, 13511426838097143398UL, 8488337342461049707UL,
        15141737807933549159UL, 17093170987380407015UL, 16389528042912955399UL, 13177319091862933652UL,
        10841969400225389492UL, 17094824097954834098UL, 3336622647361835228UL, 9678412372263018368UL,
        11111587619974030187UL, 7882215801036322410UL, 5709234165213761869UL, 7799681907651786826UL,
        4616320717312661886UL, 4251077652075509767UL, 7836757050122171900UL, 5054003328188417616UL,
        12919285918354108358UL, 16477564761813870717UL, 5124667218451240549UL, 18099554314556827626UL,
        7603784838804469118UL, 6358551455431362471UL, 3037176434532249502UL, 3217550417701719149UL,
        9958699920490216947UL, 5965803675992506258UL, 12000828378049868312UL, 12720568162811471118UL,
        245696019213873792UL, 8351371993958923852UL, 14378754021282935786UL, 5655432093647472106UL,
        5508031680350692005UL, 8515198786865082103UL, 6287793597487164412UL, 14963046237722101617UL,
        3630795823534910476UL, 8422285279403485710UL, 10554287778700714153UL, 10871906555720704584UL,
        8659066966120258468UL, 9420238805069527062UL, 10338115333623340156UL, 13514802760105037173UL,
        14635952304031724449UL, 15419692541594102413UL,
    ];

    [Fact]
    public void Output_RosettaCodeVectors_MatchBitForBit()
    {
        var outputs = Sequence(RosettaSeed, RosettaOutputs.Length);

        Assert.Equal(RosettaOutputs, outputs);
    }

    [Fact]
    public void Output_RandXoshiroReferenceVectors_MatchBitForBit()
    {
        var outputs = Sequence(RustSeed, RustOutputs.Length);

        Assert.Equal(RustOutputs, outputs);
    }

    // (index + 1) must be computed in 64 bits. The expected value comes from an independent Python
    // implementation that reproduces both vector sets above.
    [Fact]
    public void Output_LargestIndex_DoesNotWrapIn32Bits()
    {
        var output = SplitMix64.Output(0UL, uint.MaxValue);

        Assert.Equal(0xBEEB67EAF1FC5E61UL, output);
    }

    private static ulong[] Sequence(ulong state, int length) =>
        Enumerable.Range(0, length).Select(index => SplitMix64.Output(state, (uint)index)).ToArray();
}
