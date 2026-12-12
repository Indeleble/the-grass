using System;
using TheGrass.Content;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Partida;

/// <summary>The inputs of the creation of a game: seed and map size (inicio-y-fin, rules 2 and 3).</summary>
public class CreationRequestTests
{
    private const int OfferedSizeM = 4000;

    private static readonly CreationValidator Validator = new(OfferedSizeM);

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("\t \n")]
    public void Validate_BlankSeed_IsRejectedWithTheBlankSeedReason(string seed)
    {
        var reason = Validator.Validate(new CreationRequest(seed, OfferedSizeM));

        Assert.Equal(CreationValidator.BlankSeed, reason);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("ABC")]
    [InlineData("  abc  ")]
    [InlineData("á")]
    public void Validate_SeedWithText_IsAccepted(string seed)
    {
        var reason = Validator.Validate(new CreationRequest(seed, OfferedSizeM));

        Assert.Equal(ReasonCode.None, reason);
    }

    [Fact]
    public void Constructor_NullSeed_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new CreationRequest(null!, OfferedSizeM));

    [Fact]
    public void Validate_DefaultRequest_Throws() =>
        Assert.Throws<ArgumentNullException>(() => Validator.Validate(default!));

    // "a" followed by a combining acute accent: the entry layer normalises, the simulation does not.
    [Theory]
    [InlineData("  abc  ")]
    [InlineData("á")]
    public void Seed_IsKeptAsReceived(string seed) =>
        Assert.Equal(seed, new CreationRequest(seed, OfferedSizeM).Seed);

    [Fact]
    public void Request_SeedsDifferingOnlyInCase_AreDifferent() =>
        Assert.NotEqual(new CreationRequest("abc", OfferedSizeM), new CreationRequest("ABC", OfferedSizeM));

    [Theory]
    [InlineData(6000)]
    [InlineData(8000)]
    [InlineData(3999)]
    [InlineData(4001)]
    [InlineData(0)]
    [InlineData(-4000)]
    public void Validate_SizeNotOffered_IsRejectedWithTheSizeReason(int sizeM)
    {
        var reason = Validator.Validate(new CreationRequest("abc", sizeM));

        Assert.Equal(CreationValidator.MapSizeNotOffered, reason);
    }

    [Theory]
    [InlineData(4000, true)]
    [InlineData(6000, false)]
    public void Validate_WithTheSizeOfTheBaseGame_AdmitsOnlyFourKilometres(int sizeM, bool admitted)
    {
        var content = DataFolderTests.LoadBaseGame();
        var table = (IContentTable<MapGenerationData>)content.Tables[MapGenerationBinding.Name];
        var generation = table.Get(table.IdOf(MapGenerationBinding.Name));
        var validator = new CreationValidator(generation.River.MapSizeM);

        var reason = validator.Validate(new CreationRequest("abc", sizeM));

        Assert.Equal(admitted, reason == ReasonCode.None);
    }

    [Fact]
    public void RejectionReasons_AreStableOwnerIds()
    {
        Assert.Equal(new ReasonCode(1), CreationValidator.BlankSeed);
        Assert.Equal(new ReasonCode(2), CreationValidator.MapSizeNotOffered);
    }
}
