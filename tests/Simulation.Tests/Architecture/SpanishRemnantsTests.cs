using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace TheGrass.Simulation.Tests.Architecture;

// ADR-0026: technical identifiers, data and messages are English; only the game's own text (data/locale) is translated.
public class SpanishRemnantsTests
{
    [Theory]
    [InlineData("version_esquema")]
    [InlineData("x-clase")]
    [InlineData("paso_mundo_s")]
    [InlineData("term_dias")]
    [InlineData("a message with a ñ")]
    public void InText_OldNameOrNonAscii_IsFound(string text)
    {
        Assert.NotEmpty(SpanishRemnants.InText(text));
    }

    [Theory]
    [InlineData("schema_version")]
    [InlineData("x-class")]
    [InlineData("term_days")]
    [InlineData("plain English text")]
    public void InText_EnglishName_HasNoRemnants(string text)
    {
        Assert.Empty(SpanishRemnants.InText(text));
    }

    [Fact]
    public void InData_ProperNameLists_MayHaveAccents()
    {
        const string names = "{ \"female_names\": [\"María\", \"Inés\"], \"male_names\": [\"José\"],\n \"neutral_names\": [\n \"Ángel\"\n ] }";
        Assert.Empty(SpanishRemnants.InData(names));
    }

    [Fact]
    public void InData_SpanishKeyOrOtherAccentedValue_IsStillFound()
    {
        Assert.NotEmpty(SpanishRemnants.InData("{ \"version_esquema\": 1, \"female_names\": [\"Ana\"] }"));
        Assert.NotEmpty(SpanishRemnants.InData("{ \"label\": \"canción\", \"male_names\": [\"José\"] }"));
        Assert.NotEmpty(SpanishRemnants.InData("{ \"other_names\": [\"José\"] }"));
    }

    [Fact]
    public void InLiterals_OnlyLooksInsideStringLiterals()
    {
        Assert.Empty(SpanishRemnants.InLiterals("// the 'tiempo' folder\nvar a = \"time\";"));
        Assert.NotEmpty(SpanishRemnants.InLiterals("var a = \"tiempo\";"));
    }

    [Fact]
    public void Data_FilesAndKeys_AreInEnglish()
    {
        var data = Path.Combine(RepositoryRoot(), "data");
        var remnants = Files(data, "*", locale: Path.Combine(data, "locale"))
            .SelectMany(file => SpanishRemnants.InText(Path.GetRelativePath(data, file))
                .Concat(SpanishRemnants.InData(WithoutComments(File.ReadAllText(file))))
                .Select(found => $"{Path.GetRelativePath(data, file)}: {found}"))
            .ToList();

        Assert.Empty(remnants);
    }

    [Theory]
    [InlineData("Simulation")]
    [InlineData("Content")]
    [InlineData("ModApi")]
    public void Source_StringLiterals_AreInEnglish(string assembly)
    {
        var folder = Path.Combine(RepositoryRoot(), "src", assembly);
        var remnants = Files(folder, "*.cs", locale: null)
            .SelectMany(file => SpanishRemnants.InLiterals(File.ReadAllText(file))
                .Select(found => $"{Path.GetRelativePath(folder, file)}: {found}"))
            .ToList();

        Assert.Empty(remnants);
    }

    // A comment may cite a path of docs/, whose folders are still Spanish.
    private static string WithoutComments(string jsonc) =>
        string.Join(
            '\n',
            jsonc.Split('\n')
                .Select(line => line.TrimStart().StartsWith("//", StringComparison.Ordinal) ? string.Empty : line));

    private static IEnumerable<string> Files(string folder, string pattern, string? locale) =>
        Directory.EnumerateFiles(folder, pattern, SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && (locale is null || !file.StartsWith(locale, StringComparison.Ordinal)));

    private static string RepositoryRoot()
    {
        for (var current = new DirectoryInfo(AppContext.BaseDirectory); current is not null; current = current.Parent)
        {
            if (Directory.Exists(Path.Combine(current.FullName, "src")) && Directory.Exists(Path.Combine(current.FullName, "data")))
            {
                return current.FullName;
            }
        }

        throw new InvalidOperationException("No repository root above the build output.");
    }
}
