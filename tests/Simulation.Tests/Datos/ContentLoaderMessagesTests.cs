using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Datos;

/// <summary>The files the loader passes over and what it says of some mistakes (story 026).</summary>
public sealed class ContentLoaderMessagesTests : IDisposable
{
    private const string Mod = "mod_a";
    private const string Resources = "recursos";
    private const string ResourceData = "recursos/recursos.jsonc";
    private const string ResourceSchema = "recursos/recursos.schema.json";
    private const string Time = "tiempo";
    private const string TimeData = "partida/tiempo.jsonc";
    private const string TimeSchema = "partida/tiempo.schema.json";

    private const string TooDeep =
        "anidado demasiado: un archivo admite como mucho 64 objetos o listas uno dentro de otro, "
        + "contando su raíz y, en una tabla, la lista de entradas";

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "$schema": { "type": "string" },
            "version_esquema": { "type": "integer" },
            "recursos": { "type": "array", "items": {
              "type": "object", "properties": { "id": { "type": "string" } } } }
          }
        }
        """;

    private const string ParameterSchema = """
        {
          "type": "object",
          "properties": {
            "$schema": { "type": "string" },
            "version_esquema": { "type": "integer" }
          }
        }
        """;

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-messages-");

    public ContentLoaderMessagesTests()
    {
        Write(ResourceData, """
            { "$schema": "recursos.schema.json", "version_esquema": 1, "recursos": [ { "id": "agua" } ] }
            """);
        Write(ResourceSchema, Schema);
        Write(TimeData, """{ "$schema": "tiempo.schema.json", "version_esquema": 1 }""");
        Write(TimeSchema, ParameterSchema);
    }

    public void Dispose()
    {
        // A hidden or read only attribute must not keep the folder from being deleted.
        foreach (var entry in _folder.EnumerateFileSystemInfos("*", new EnumerationOptions
        {
            RecurseSubdirectories = true,
            AttributesToSkip = 0,
        }))
        {
            entry.Attributes = FileAttributes.Normal;
        }

        _folder.Delete(recursive: true);
    }

    // CA-RC026-1
    [Theory]
    [InlineData(".borrador.jsonc")]
    [InlineData("partida/.borrador.jsonc")]
    [InlineData(".copias/recursos.jsonc")]
    [InlineData("partida/.copias/vieja/tiempo.jsonc")]
    public void Load_UnclaimedJsoncFileUnderANameStartingWithADot_IsIgnored(string path)
    {
        Write(path, "{");

        Assert.Equal([Resources, Time], Loader().Load().Tables.Keys.Order(StringComparer.Ordinal));
    }

    // CA-RC026-1
    [Fact]
    public void Load_HiddenUnclaimedJsoncFile_IsIgnored()
    {
        Write("partida/oculto.jsonc", "{");
        Hide("partida/oculto.jsonc");

        Assert.Equal(2, Loader().Load().Tables.Count);
    }

    // CA-RC026-1
    [Fact]
    public void Load_UnclaimedJsoncFileInsideAHiddenFolder_IsIgnored()
    {
        Write("copias/vieja/recursos.jsonc", "{");
        Hide("copias");

        Assert.Equal(2, Loader().Load().Tables.Count);
    }

    // CA-RC026-1: a dot elsewhere in a name hides nothing, and the others are still reported.
    [Fact]
    public void Load_OtherUnclaimedJsoncFiles_AreStillErrors()
    {
        Write("recursos/recursos.copia.jsonc", "{}");
        Write("partida.v2/notas.jsonc", "{}");
        Write("nuevo.jsonc", "{}");
        Write(".borrador.jsonc", "{}");

        Assert.Equal(
            ["nuevo.jsonc", "partida.v2/notas.jsonc", "recursos/recursos.copia.jsonc"],
            Failure().Errors.Select(error => error.File));
    }

    // CA-RC026-1: what counts is what lies inside the content folder, not where the folder is.
    [Fact]
    public void Load_ContentFolderThatStartsWithADot_StillReportsItsUnclaimedFiles()
    {
        Write(".datos/nuevo.jsonc", "{}");

        var failure = Assert.Throws<ContentLoadException>(
            () => new ContentLoader(PathOf(".datos"), [], []).Load());

        Assert.Equal("nuevo.jsonc", Assert.Single(failure.Errors).File);
    }

    // CA-RC026-1: only files nothing reads are passed over.
    [Fact]
    public void Load_HiddenFileWithABinding_IsRead()
    {
        Write(ResourceData, "{");
        Hide(ResourceData);

        Assert.Equal(ResourceData, Assert.Single(Failure().Errors).File);
    }

    // CA-RC026-2: the file of the mod can be read, but not once the root and the list surround its entry.
    [Fact]
    public void LoadWithMods_ModTooDeepOnceComposed_IsLeftOutSayingSoAndTheMaximum()
    {
        var mod = ModThatAdds(Resources, DeepEntry(nestedLists: 62));

        var loaded = Loader(mod).LoadWithMods();

        var rejected = Assert.Single(loaded.WithError);
        Assert.Equal(Mod, rejected.Origin);
        var error = Assert.Single(rejected.Errors);
        Assert.Equal((Mod, TooDeep), (error.File, error.Reason));
        Assert.Null(error.Line);

        // Like every error of composition, it names the entry by its id and not by its position.
        Assert.StartsWith("recursos.mijo.extra.0.0.", error.Key, StringComparison.Ordinal);
    }

    // CA-RC026-2: the deepest entry that still fits.
    [Fact]
    public void LoadWithMods_ModAsDeepAsAFileAdmits_IsAccepted()
    {
        var mod = ModThatAdds(Resources, DeepEntry(nestedLists: 61));

        Assert.Empty(Loader(mod).LoadWithMods().WithError);
    }

    // CA-RC026-2: the file of a mod that is too deep by itself says the same.
    [Fact]
    public void TryRead_FileDeeperThanTheMaximum_SaysSoWithItsLine()
    {
        var text = "\n" + new string('[', 65) + new string(']', 65);

        Assert.False(JsoncReader.TryRead($"{Mod}.jsonc", text, out _, out var error));

        Assert.Equal((TooDeep, 2), (error.Reason, error.Line));
    }

    // CA-RC026-2
    [Fact]
    public void TryRead_FileAsDeepAsTheMaximum_IsRead()
    {
        var text = new string('[', 64) + new string(']', 64);

        Assert.True(JsoncReader.TryRead($"{Mod}.jsonc", text, out _, out var error), error?.ToString());
    }

    // CA-RC026-3
    [Fact]
    public void LoadWithMods_ModThatChangesAParameterFile_IsToldItIsNotATable()
    {
        var loaded = Loader(ModThatAdds(Time, """{ "id": "tiempo" }""")).LoadWithMods();

        var error = Assert.Single(Assert.Single(loaded.WithError).Errors);
        Assert.Equal("«tiempo» es un archivo de parámetros, no una tabla", error.Reason);
        Assert.Equal(1, error.Line);
    }

    // CA-RC026-3
    [Fact]
    public void Load_ReferenceThatNamesAParameterFile_SaysItIsNotATable()
    {
        Write(ResourceSchema, Schema.Replace(
            "\"id\": { \"type\": \"string\" }",
            "\"id\": { \"type\": \"string\" }, \"de\": { \"type\": \"string\", \"x-ref\": \"tiempo\" }",
            StringComparison.Ordinal));

        var error = Assert.Single(Failure().Errors);

        Assert.Equal(
            (ResourceSchema, "«tiempo» es un archivo de parámetros, no una tabla"),
            (error.File, error.Reason));
    }

    // CA-RC026-3: a name nothing has is still an unknown table.
    [Fact]
    public void LoadWithMods_ModThatChangesAnUnknownName_IsToldTheTableDoesNotExist()
    {
        var loaded = Loader(ModThatAdds("cultivos", """{ "id": "x" }""")).LoadWithMods();

        var error = Assert.Single(Assert.Single(loaded.WithError).Errors);
        Assert.Equal("la tabla «cultivos» no existe", error.Reason);
    }

    private static string DeepEntry(int nestedLists) =>
        $$"""{ "id": "mijo", "extra": {{new string('[', nestedLists)}}{{new string(']', nestedLists)}} }""";

    private static SourcedLayer ModThatAdds(string table, string entry)
    {
        var text = $$"""{ "e": {{entry}} }""";
        Assert.True(JsoncReader.TryRead($"{Mod}.jsonc", text, out var document, out var error), error?.ToString());
        var source = new ContentFile($"{Mod}.jsonc", document);
        return new SourcedLayer(Mod, [new SourcedChange(table, LayerOperation.Add, source, "/e")]);
    }

    private ContentLoader Loader(params SourcedLayer[] mods) =>
        new(
            _folder.FullName,
            [TableBinding.Of(Resources, ResourceData, new SchemaMigrations(1), (_, _) => new EmptyRecord())],
            [],
            mods,
            [ParameterBinding.Of(Time, TimeData, new SchemaMigrations(1), (_, _) => new EmptyRecord())]);

    private ContentLoadException Failure() => Assert.Throws<ContentLoadException>(() => Loader().Load());

    private string PathOf(string relative) => Path.Combine(_folder.FullName, relative);

    // Outside Windows only a name starting with a dot hides a file, so these tests need Windows.
    private void Hide(string relative) => File.SetAttributes(
        PathOf(relative), File.GetAttributes(PathOf(relative)) | FileAttributes.Hidden);

    private void Write(string relative, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathOf(relative))!);
        File.WriteAllText(PathOf(relative), text);
    }

    private sealed record EmptyRecord : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer)
        {
        }
    }
}
