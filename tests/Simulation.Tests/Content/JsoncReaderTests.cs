using TheGrass.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

public class JsoncReaderTests
{
    private const string File = "resources.jsonc";

    private const string Commented = """
        // header comment
        {
          "schema_version": 1, // trailing comment
          /* block comment
             over two lines */
          "resources": [
            { "id": "firewood", "tags": ["wood", "fuel",], },
            {
              "id": "water",
              "mass_kg":
                1.5,
              "potable": true,
              "note": null,
            },
          ],
        }
        """;

    [Fact]
    public void TryRead_CommentsAndTrailingCommas_ReadsTheTree()
    {
        var document = Read(Commented);

        var root = document.Root!;
        var resources = root["resources"]!.AsArray();
        Assert.Equal(1, root["schema_version"]!.GetValue<int>());
        Assert.Equal(2, resources.Count);
        Assert.Equal("firewood", resources[0]!["id"]!.GetValue<string>());
        Assert.Equal(2, resources[0]!["tags"]!.AsArray().Count);
        Assert.Equal(1.5m, resources[1]!["mass_kg"]!.GetValue<decimal>());
        Assert.True(resources[1]!["potable"]!.GetValue<bool>());
        Assert.Null(resources[1]!["note"]);
    }

    // Pointers follow RFC 6901. A node is on the line where its value starts.
    [Theory]
    [InlineData("", 2)]
    [InlineData("/schema_version", 3)]
    [InlineData("/resources", 6)]
    [InlineData("/resources/0", 7)]
    [InlineData("/resources/0/id", 7)]
    [InlineData("/resources/0/tags/1", 7)]
    [InlineData("/resources/1", 8)]
    [InlineData("/resources/1/id", 9)]
    [InlineData("/resources/1/mass_kg", 11)]
    [InlineData("/resources/1/potable", 12)]
    [InlineData("/resources/1/note", 13)]
    public void LineOf_AnyNode_ReturnsTheLineWhereItsValueStarts(string jsonPointer, int expectedLine)
    {
        var document = Read(Commented);

        Assert.Equal(expectedLine, document.LineOf(jsonPointer));
    }

    [Theory]
    [InlineData("{\r\n  \"a\": 1,\r\n  \"b\": 2\r\n}", "/b", 3)]
    [InlineData("{\n  \"ñandú_€\": \"árbol 🌳\",\n  \"b\": 2\n}", "/b", 3)]
    [InlineData("{\n  \"a/b~c\": 1\n}", "/a~1b~0c", 2)]
    [InlineData("\n\n7", "", 3)]
    public void LineOf_UnusualText_StillCountsLines(string text, string jsonPointer, int expectedLine)
    {
        var document = Read(text);

        Assert.Equal(expectedLine, document.LineOf(jsonPointer));
    }

    // The key is the innermost one already identified when the reader fails; "$" is the root.
    [Theory]
    [InlineData("", 1, "$")]
    [InlineData("// only a comment\n", 2, "$")]
    [InlineData("{}\n{}", 2, "$")]
    [InlineData("{\n  \"a\": 1\n  \"b\": 2\n}", 3, "$")]
    [InlineData("{\n  \"firewood\": {\n    \"mass_kg\" 1\n  }\n}", 3, "firewood")]
    [InlineData("{\n  \"firewood\": {\n    \"mass_kg\": tru\n  }\n}", 3, "firewood.mass_kg")]
    [InlineData("{\n  \"firewood\": {\n    \"name\": \"\\uD800\"\n  }\n}", 3, "firewood.name")]
    [InlineData("{\n  \"list\": [1, 2 3]\n}", 2, "list")]
    [InlineData("{\n  \"a\": 1 /* never closed\n}", 2, "$")]
    public void TryRead_SyntaxError_GivesOneErrorWithFileLineAndKey(string text, int line, string key)
    {
        var error = ReadError(text);

        Assert.Equal(File, error.File);
        Assert.Equal(line, error.Line);
        Assert.Equal(key, error.Key);
        Assert.StartsWith("invalid syntax (", error.Reason, System.StringComparison.Ordinal);
        Assert.StartsWith($"{File}:{line} [{key}] invalid syntax", error.ToString(), System.StringComparison.Ordinal);
        // The library counts lines from 0: only the line of the message is shown.
        Assert.DoesNotContain("LineNumber", error.Reason, System.StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{\n  \"a\": 1,\n  \"a\": 2\n}", 3, "a")]
    [InlineData("{\n  \"firewood\": {\n    \"id\": 1,\n    \"id\": 1\n  }\n}", 4, "firewood.id")]
    [InlineData("{\n  \"list\": [\n    {},\n    { \"id\": 1,\n      \"id\": 2 }\n  ]\n}", 5, "list.1.id")]
    [InlineData("{ \"a\": 1, \"\\u0061\": 2 }", 1, "a")]
    [InlineData("{\n  \"a\": {},\n  \"a\": [],\n  \"a\": 3,\n  broken", 3, "a")]
    public void TryRead_RepeatedKey_GivesOneErrorAtTheRepetition(string text, int line, string key)
    {
        var error = ReadError(text);

        Assert.Equal($"{File}:{line} [{key}] repeated key", error.ToString());
    }

    [Theory]
    [InlineData("{ \"a\": { \"id\": 1 }, \"b\": { \"id\": 2 } }")]
    [InlineData("[ { \"id\": 1 }, { \"id\": 2 } ]")]
    [InlineData("{ \"id\": { \"id\": 1 } }")]
    [InlineData("{ \"id\": 1, \"Id\": 2 }")]
    public void TryRead_SameNameInDifferentPlaces_IsNotRepeated(string text)
    {
        Assert.True(JsoncReader.TryRead(File, text, out _, out var error), error?.ToString());
    }

    // Composition errors carry the origin without a line (ADR-0007, question 1).
    [Fact]
    public void ToString_ErrorWithoutLine_OmitsIt()
    {
        var error = new ContentError(File, null, "firewood", "reason");

        Assert.Equal("resources.jsonc [firewood] reason", error.ToString());
    }

    private static JsoncDocument Read(string text)
    {
        Assert.True(JsoncReader.TryRead(File, text, out var document, out var error), error?.ToString());
        return document;
    }

    private static ContentError ReadError(string text)
    {
        Assert.False(JsoncReader.TryRead(File, text, out var document, out var error));
        Assert.Null(document);
        return error;
    }
}
