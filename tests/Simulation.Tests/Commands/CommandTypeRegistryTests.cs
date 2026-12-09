using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

public class CommandTypeRegistryTests
{
    private const string TransferId = "resources.transfer";
    private const long MaxAmount = 1_000;

    [Fact]
    public void Register_OpenRegistry_CanBeQueriedByTypeAndById()
    {
        var registry = new CommandTypeRegistry();

        registry.Register<FakeTransfer, FakeOwner>(
            Declaration(TransferId, version: 3, ApplyStage.Terrain, CommandOrigin.System, CommandOrigin.Mod),
            Accept);

        var byType = registry.Get(typeof(FakeTransfer));
        Assert.Same(byType, registry.Get(TransferId));
        Assert.Equal(TransferId, byType.Declaration.TextId);
        Assert.Equal(3, byType.Declaration.Version);
        Assert.Equal(ApplyStage.Terrain, byType.Declaration.Stage);
        Assert.Equal([CommandOrigin.System, CommandOrigin.Mod], byType.Declaration.Origins);
        Assert.Equal(typeof(FakeTransfer), byType.CommandType);
        Assert.Equal(typeof(FakeOwner), byType.OwnerType);
    }

    [Fact]
    public void Get_NeverRegistered_FailsNamingIt()
    {
        var registry = new CommandTypeRegistry();

        var byId = Assert.Throws<KeyNotFoundException>(() => registry.Get(TransferId));
        var byType = Assert.Throws<KeyNotFoundException>(() => registry.Get(typeof(FakeTransfer)));

        Assert.Contains($"'{TransferId}'", byId.Message, StringComparison.Ordinal);
        Assert.Contains(nameof(FakeTransfer), byType.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Register_RepeatedTextId_FailsNamingItAndRegistersNothing()
    {
        var registry = RegistryWithTransfer();

        var error = Assert.Throws<InvalidOperationException>(
            () => registry.Register<FakeOther, FakeOwner>(Declaration(TransferId), AcceptOther));

        Assert.Contains($"'{TransferId}'", error.Message, StringComparison.Ordinal);
        Assert.Throws<KeyNotFoundException>(() => registry.Get(typeof(FakeOther)));
    }

    [Fact]
    public void Register_RepeatedCommandType_FailsNamingTheIdAndRegistersNothing()
    {
        var registry = RegistryWithTransfer();

        var error = Assert.Throws<InvalidOperationException>(
            () => registry.Register<FakeTransfer, FakeOwner>(Declaration("resources.other"), Accept));

        Assert.Contains("'resources.other'", error.Message, StringComparison.Ordinal);
        Assert.Throws<KeyNotFoundException>(() => registry.Get("resources.other"));
    }

    [Fact]
    public void Register_ClosedRegistry_FailsNamingTheId()
    {
        var registry = RegistryWithTransfer();
        registry.Close();

        var error = Assert.Throws<InvalidOperationException>(
            () => registry.Register<FakeOther, FakeOwner>(Declaration("resources.other"), AcceptOther));

        Assert.Contains("'resources.other'", error.Message, StringComparison.Ordinal);
        Assert.Throws<KeyNotFoundException>(() => registry.Get("resources.other"));
    }

    [Fact]
    public void CheckShape_UnregisteredType_FailsNamingTheType()
    {
        var registry = RegistryWithTransfer();

        var error = Assert.Throws<ArgumentException>(
            () => registry.CheckShape(CommandOrigin.System, new FakeOther()));

        Assert.Contains(nameof(FakeOther), error.Message, StringComparison.Ordinal);
        Assert.Contains("not registered", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(CommandOrigin.Player)]
    [InlineData(CommandOrigin.Mod)]
    public void CheckShape_OriginNotAllowed_FailsNamingTypeAndOrigin(CommandOrigin origin)
    {
        var registry = RegistryWithTransfer();

        var error = Assert.Throws<ArgumentException>(
            () => registry.CheckShape(origin, new FakeTransfer(ContentId: 0, Amount: 1)));

        Assert.Contains($"'{TransferId}'", error.Message, StringComparison.Ordinal);
        Assert.Contains($"origin {origin}", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(-1, 1, "unknown content id")]
    [InlineData(2, 1, "unknown content id")]
    [InlineData(0, 0, "amount out of range")]
    [InlineData(0, MaxAmount + 1, "amount out of range")]
    public void CheckShape_BadField_FailsNamingTypeAndReason(int contentId, long amount, string reason)
    {
        var registry = RegistryWithTransfer();

        var error = Assert.Throws<ArgumentException>(
            () => registry.CheckShape(CommandOrigin.System, new FakeTransfer(contentId, amount)));

        Assert.Contains($"'{TransferId}'", error.Message, StringComparison.Ordinal);
        Assert.Contains(reason, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, MaxAmount)]
    public void CheckShape_CorrectCommand_ReturnsItsRegistration(int contentId, long amount)
    {
        var registry = RegistryWithTransfer();
        registry.Close();

        var registration = registry.CheckShape(CommandOrigin.System, new FakeTransfer(contentId, amount));

        Assert.Same(registry.Get(TransferId), registration);
    }

    [Theory]
    [InlineData(TransferId)]
    [InlineData("soil.apply_amendment")]
    [InlineData("a1._2")]
    public void Register_WellFormedTextId_IsAccepted(string textId)
    {
        var registry = new CommandTypeRegistry();

        registry.Register<FakeTransfer, FakeOwner>(Declaration(textId), Accept);

        Assert.Equal(textId, registry.Get(typeof(FakeTransfer)).Declaration.TextId);
    }

    // '/', ':', '`' and '{' sit right next to the allowed ranges.
    [Theory]
    [InlineData("")]
    [InlineData("Resources.transfer")]
    [InlineData("resources")]
    [InlineData("resources.after step")]
    [InlineData("resources.añadir")]
    [InlineData(".transfer")]
    [InlineData("resources.")]
    [InlineData("resources.transfer.other")]
    [InlineData("resources.transfer\n")]
    [InlineData("resources.after-step")]
    [InlineData("resources.a/")]
    [InlineData("resources.a:")]
    [InlineData("resources.a`")]
    [InlineData("resources.a{")]
    [InlineData("resources.a٣")]
    public void Register_MalformedTextId_FailsNamingIt(string textId)
    {
        var registry = new CommandTypeRegistry();

        var error = Assert.Throws<ArgumentException>(
            () => registry.Register<FakeTransfer, FakeOwner>(Declaration(textId), Accept));

        Assert.Contains($"'{textId}'", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Register_VersionBelowOne_FailsNamingTheId(int version)
    {
        var registry = new CommandTypeRegistry();

        var error = Assert.Throws<ArgumentOutOfRangeException>(
            () => registry.Register<FakeTransfer, FakeOwner>(Declaration(TransferId, version), Accept));

        Assert.Contains($"'{TransferId}'", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Register_WithoutOrigins_FailsNamingTheId(bool leftDefault)
    {
        var registry = new CommandTypeRegistry();
        var declaration = new CommandDeclaration(TransferId, 1, ApplyStage.General, leftDefault ? default : []);

        var error = Assert.Throws<ArgumentException>(
            () => registry.Register<FakeTransfer, FakeOwner>(declaration, Accept));

        Assert.Contains($"'{TransferId}'", error.Message, StringComparison.Ordinal);
    }

    // CA-C016-3
    [Theory]
    [InlineData("resources.transfer")]
    [InlineData("author_mod.give_birth")]
    public void Register_BirthsStageForAnotherType_FailsNamingTheId(string textId)
    {
        var registry = new CommandTypeRegistry();

        var error = Assert.Throws<ArgumentException>(
            () => registry.Register<FakeTransfer, FakeOwner>(
                Declaration(textId, 1, ApplyStage.Births, CommandOrigin.Mod), Accept));

        Assert.Contains($"'{textId}'", error.Message, StringComparison.Ordinal);
        Assert.Throws<KeyNotFoundException>(() => registry.Get(textId));
    }

    [Fact]
    public void Register_BirthsStageForGiveBirth_IsAccepted()
    {
        var registry = new CommandTypeRegistry();

        registry.Register<FakeTransfer, FakeOwner>(
            Declaration("lifecycle.give_birth", 1, ApplyStage.Births, CommandOrigin.System), Accept);

        Assert.Equal(ApplyStage.Births, registry.Get("lifecycle.give_birth").Declaration.Stage);
    }

    [Fact]
    public void Defaults_MeanPlayerFirstEmitterAndNoReason()
    {
        Assert.Equal(CommandOrigin.Player, default(CommandOrigin));
        Assert.Equal(0, default(EmitterId).OrderIndex);
        Assert.Equal(0, default(ReasonCode).Id);
        Assert.Equal(ReasonCode.None, default);
    }

    private static CommandTypeRegistry RegistryWithTransfer()
    {
        var content = new ContentTable<string>(
            [new ContentEntry<string>("water", "water", "base"), new ContentEntry<string>("firewood", "firewood", "base")]);
        int[] knownIds = [content.IdOf("water"), content.IdOf("firewood")];
        var registry = new CommandTypeRegistry();

        // The check closes over loaded content only: it has no way to reach any state.
        registry.Register<FakeTransfer, FakeOwner>(
            Declaration(TransferId, 1, ApplyStage.General, CommandOrigin.System),
            (in FakeTransfer command) =>
                Array.IndexOf(knownIds, command.ContentId) < 0 ? "unknown content id"
                : command.Amount is < 1 or > MaxAmount ? "amount out of range"
                : null);
        return registry;
    }

    private static CommandDeclaration Declaration(
        string textId, int version = 1, ApplyStage stage = ApplyStage.General, params CommandOrigin[] origins) =>
        new(textId, version, stage, origins.Length == 0 ? [CommandOrigin.System] : [.. origins]);

    private static string? Accept(in FakeTransfer command) => null;

    private static string? AcceptOther(in FakeOther command) => null;

    private sealed class FakeOwner;

    private readonly record struct FakeTransfer(int ContentId, long Amount) : ICommand<FakeOwner>;

    private readonly record struct FakeOther : ICommand<FakeOwner>;
}
