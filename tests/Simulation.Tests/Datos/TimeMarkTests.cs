using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Datos;

/// <summary>The mandatory mark of duration or rate on fields named with a unit of time (story 029).</summary>
public sealed class TimeMarkTests : IDisposable
{
    private const string NoMark =
        "falta «x-flujo» en un campo que acaba en una unidad de tiempo: true si es una tasa, false si es una duración";

    private const string BothMarks = "«x-flujo» está como true y como false: el campo es una tasa o una duración";

    private const string Integer = "\"type\": \"integer\", \"x-clase\": \"natural\"";

    private const string Time = "tiempo";
    private const string TimeData = "partida/tiempo.jsonc";
    private const string TimeSchema = "partida/tiempo.schema.json";
    private const string Resources = "recursos";
    private const string ResourceData = "recursos/recursos.jsonc";
    private const string ResourceSchema = "recursos/recursos.schema.json";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-time-mark-");

    public void Dispose() => _folder.Delete(recursive: true);

    // CA-RC029-1: every unit of time a name can end in.
    [Theory]
    [InlineData("espera_s")]
    [InlineData("jornada_h")]
    [InlineData("consumo_m3_dia")]
    [InlineData("plazo_dias")]
    [InlineData("velocidad_m_s")]
    [InlineData("s_s")]
    public void Check_TimeFieldWithoutMark_IsAnError(string name)
    {
        var report = Check($"{{ \"properties\": {{ \"{name}\": {{ {Integer} }} }} }}");

        Assert.Equal([$"a.schema.json:1 [{name}] {NoMark}"], Texts(report));
    }

    // CA-RC029-1: «_mundo» goes after the unit and does not hide it.
    [Fact]
    public void Check_WorldTimeFieldWithoutMark_IsAnError()
    {
        var report = Check("{ \"properties\": { \"tope_h_mundo\": { \"type\": \"integer\", \"x-clase\": \"mundo\" } } }");

        Assert.Equal([$"a.schema.json:1 [tope_h_mundo] {NoMark}"], Texts(report));
    }

    // CA-RC029-1: a list of numbers named with the unit, and a number brought by "$ref".
    [Theory]
    [InlineData("{ \"properties\": { \"tramos_s\": { \"type\": \"array\", \"x-clase\": \"natural\", \"items\": { \"type\": \"integer\" } } } }")]
    [InlineData("{ \"properties\": { \"tramos_s\": { \"$ref\": \"#/$defs/d\" } }, \"$defs\": { \"d\": { " + Integer + " } } }")]
    public void Check_NestedTimeFieldWithoutMark_IsAnError(string schema)
    {
        Assert.Equal([$"a.schema.json:1 [tramos_s] {NoMark}"], Texts(Check(schema)));
    }

    // CA-RC029-1: either mark is a declaration, wherever it holds for the field.
    [Theory]
    [InlineData("{ \"properties\": { \"n_s\": { " + Integer + ", \"x-flujo\": false } } }")]
    [InlineData("{ \"properties\": { \"n_s\": { " + Integer + ", \"x-flujo\": true } } }")]
    [InlineData("{ \"properties\": { \"n_s\": { \"$ref\": \"#/$defs/d\" } }, \"$defs\": { \"d\": { " + Integer + ", \"x-flujo\": false } } }")]
    [InlineData("{ \"properties\": { \"n_s\": { \"type\": \"array\", \"x-clase\": \"natural\", \"items\": { \"type\": \"integer\", \"x-flujo\": false } } } }")]
    [InlineData("{ \"properties\": { \"n_s\": { " + Integer + ", \"x-flujo\": false } }, \"then\": { \"properties\": { \"n_s\": { \"const\": 1 } } } }")]
    public void Check_TimeFieldWithAMark_Passes(string schema)
    {
        Assert.Empty(Texts(Check(schema)));
    }

    // CA-RC029-1: the boundary. What does not end in a unit of time, or is not a number, needs no mark.
    [Theory]
    [InlineData("\"dias_por_estacion\": { " + Integer + " }")]
    [InlineData("\"pasos_por_s_max\": { " + Integer + " }")]
    [InlineData("\"volumen_m3\": { " + Integer + " }")]
    [InlineData("\"programas\": { " + Integer + " }")]
    [InlineData("\"hora_inicio_h\": { \"type\": \"string\" }")]
    public void Check_FieldThatIsNoAmountOfTime_AsksNoMark(string field)
    {
        Assert.Empty(Texts(Check($"{{ \"properties\": {{ {field} }} }}")));
    }

    // CA-RC029-1: declaring both is not declaring which one.
    [Theory]
    [InlineData("{ \"properties\": { \"n_s\": { " + Integer + ", \"x-flujo\": false } }, \"then\": { \"properties\": { \"n_s\": { \"x-flujo\": true } } } }", 1)]
    [InlineData("{ \"properties\": { \"n_s\": { \"type\": \"array\", \"x-clase\": \"natural\", \"x-flujo\": true, \"items\": { \"type\": \"integer\", \"x-flujo\": false } } } }", 1)]
    public void Check_TimeFieldMarkedBothWays_IsAnError(string schema, int errors)
    {
        var report = Check(schema);

        Assert.Equal(errors, report.Errors.Count);
        Assert.All(report.Errors, error => Assert.Equal(("n_s", BothMarks), (error.Key, error.Reason)));
    }

    // CA-RC029-2
    [Fact]
    public void TryDuration_FieldMarkedAsARate_ThrowsSayingSo()
    {
        var converter = Described("{ \"espera_s\": 1 }", "\"espera_s\": { \"x-flujo\": true }");

        var thrown = Assert.Throws<ArgumentException>(() => converter.TryDuration("/espera_s", out _, out _));

        Assert.Contains("'/espera_s' is marked as a rate, not a duration", thrown.Message, StringComparison.Ordinal);
    }

    // CA-RC029-2: the other way round.
    [Fact]
    public void TryRate_FieldMarkedAsADuration_ThrowsSayingSo()
    {
        var converter = Described("{ \"espera_s\": 1 }", "\"espera_s\": { \"x-flujo\": false }");

        var thrown = Assert.Throws<ArgumentException>(() => converter.TryRate("/espera_s", out _, out _));

        Assert.Contains("'/espera_s' is marked as a duration, not a rate", thrown.Message, StringComparison.Ordinal);
    }

    // CA-RC029-2: a rate is read exactly, in the units it is written in.
    [Theory]
    [InlineData("0.25", 1L, 4L)]
    [InlineData("12", 12L, 1L)]
    [InlineData("-1.5e-1", -3L, 20L)]
    public void TryRate_FieldMarkedAsARate_GivesTheExactRatio(string number, long numerator, long denominator)
    {
        var converter = Described($"{{ \"caudal_m3_h\": {number} }}", "\"caudal_m3_h\": { \"x-flujo\": true }");

        Assert.True(converter.TryRate("/caudal_m3_h", out var rate, out _));

        Assert.Equal(new Ratio(numerator, denominator), rate);
    }

    // A value of the file that is no number is a fault of the file, not of the caller.
    [Fact]
    public void TryRate_NotANumber_FailsWithFileAndKey()
    {
        var converter = Described("{ \"caudal_m3_h\": \"1/2\" }", "\"caudal_m3_h\": { \"x-flujo\": true }");

        Assert.False(converter.TryRate("/caudal_m3_h", out _, out var error));
        Assert.Equal(("a.jsonc", "caudal_m3_h", "debe ser un número"), (error.File, error.Key, error.Reason));
    }

    // CA-RC029-2: the mark of a list holds for its elements, also through "allOf", "$ref" and a map.
    [Theory]
    [InlineData("\"tramos_s\": { \"x-flujo\": false, \"items\": { } }")]
    [InlineData("\"tramos_s\": { \"items\": { \"x-flujo\": false } }")]
    [InlineData("\"tramos_s\": { \"allOf\": [{ \"prefixItems\": [{ }, { \"$ref\": \"#/$defs/d\" }] }] }")]
    public void TryDuration_ElementOfAMarkedList_Converts(string property)
    {
        var converter = Described("{ \"tramos_s\": [1, 2] }", property, "\"d\": { \"x-flujo\": false }");

        Assert.True(converter.TryDuration("/tramos_s/1", out var duration, out _));
        Assert.Equal(new Duration(2_000), duration);
    }

    // CA-RC029-2: a field of an entry inside a map and a list.
    [Fact]
    public void TryDuration_FieldDeepInTheFile_FindsItsMark()
    {
        var converter = Described(
            "{ \"grupos\": { \"a\": [ { \"espera_s\": 3 } ] } }",
            "\"grupos\": { \"additionalProperties\": { \"items\": { \"properties\": { \"espera_s\": { \"x-flujo\": false } } } } }");

        Assert.True(converter.TryDuration("/grupos/a/0/espera_s", out var duration, out _));
        Assert.Equal(new Duration(3_000), duration);
    }

    // The manifest rule: no field with a unit of time is read without the schema saying what it is.
    [Theory]
    [InlineData("\"espera_s\": { }")]
    [InlineData("\"otro_s\": { \"x-flujo\": false }")]
    [InlineData("\"espera_s\": { \"x-flujo\": false, \"allOf\": [{ \"x-flujo\": true }] }")]
    public void TryDurationAndTryRate_FieldWithoutOneMark_Throw(string property)
    {
        var converter = Described("{ \"espera_s\": 1 }", property);

        Assert.Throws<ArgumentException>(() => converter.TryDuration("/espera_s", out _, out _));
        Assert.Throws<ArgumentException>(() => converter.TryRate("/espera_s", out _, out _));
    }

    [Fact]
    public void TryDuration_DocumentWithoutSchema_Throws()
    {
        var converter = new QuantityConverter("a.jsonc", Document("a.jsonc", "{ \"espera_s\": 1 }"));

        Assert.Throws<ArgumentException>(() => converter.TryDuration("/espera_s", out _, out _));
    }

    // CA-RC029-2: whoever loads a file reads it with the marks of its schema, also one of another file.
    [Theory]
    [InlineData("{ \"type\": \"integer\", \"x-flujo\": false }")]
    [InlineData("{ \"$ref\": \"comun.schema.json#/$defs/espera\" }")]
    public void Load_ParameterMarkedAsADuration_IsReadAsOne(string property)
    {
        Write("partida/comun.schema.json", "{ \"$defs\": { \"espera\": { \"type\": \"integer\", \"x-flujo\": false } } }");
        WriteParameter(property);
        var read = new List<Duration>();

        Loader(read).Load();

        Assert.Equal([new Duration(2_000)], read);
    }

    // CA-RC029-2
    [Fact]
    public void Load_ParameterMarkedAsARate_FailsWhenReadAsADuration()
    {
        WriteParameter("{ \"type\": \"integer\", \"x-flujo\": true }");

        var thrown = Assert.Throws<ArgumentException>(() => Loader([]).Load());

        Assert.Contains("is marked as a rate, not a duration", thrown.Message, StringComparison.Ordinal);
    }

    // CA-RC029-2: the entries of mods are read with the marks of the schema of the base game.
    [Fact]
    public void LoadWithMods_EntryAddedByAMod_IsReadWithTheMarksOfTheSchema()
    {
        Write(ResourceData, "{ \"$schema\": \"recursos.schema.json\", \"version_esquema\": 1, \"recursos\": [ { \"id\": \"agua\", \"espera_s\": 1 } ] }");
        Write(ResourceSchema, """
            { "type": "object", "properties": {
              "$schema": { "type": "string" }, "version_esquema": { "type": "integer" },
              "recursos": { "type": "array", "items": { "type": "object", "properties": {
                "id": { "type": "string" }, "espera_s": { "type": "integer", "x-flujo": false } } } } } }
            """);
        var source = new ContentFile("mod_a.jsonc", Document("mod_a.jsonc", "{ \"e\": { \"id\": \"mijo\", \"espera_s\": 5 } }"));
        var mod = new SourcedLayer("mod_a", [new SourcedChange(Resources, LayerOperation.Add, source, "/e")]);
        var read = new List<Duration>();
        var table = TableBinding.Of(Resources, ResourceData, new SchemaMigrations(1), (entry, errors) =>
            ReadDuration(entry, errors, read));

        var loaded = new ContentLoader(_folder.FullName, [table], [], [mod]).LoadWithMods();

        Assert.Empty(loaded.WithError);
        Assert.Contains(new Duration(5_000), read);
    }

    private static Nothing ReadDuration(SourceEntry entry, ICollection<ContentError> errors, List<Duration> read)
    {
        if (entry.Quantities.TryDuration($"{entry.EntryPointer}/espera_s", out var duration, out var error))
        {
            read.Add(duration);
        }
        else
        {
            errors.Add(error);
        }

        return new Nothing();
    }

    private ContentLoader Loader(List<Duration> read) => new(
        _folder.FullName,
        [],
        [],
        parameters: [ParameterBinding.Of(Time, TimeData, new SchemaMigrations(1), (root, errors) => ReadDuration(root, errors, read))]);

    private void WriteParameter(string property)
    {
        Write(TimeData, "{ \"$schema\": \"tiempo.schema.json\", \"version_esquema\": 1, \"espera_s\": 2 }");
        Write(TimeSchema, $$"""
            { "type": "object", "properties": {
              "$schema": { "type": "string" }, "version_esquema": { "type": "integer" },
              "espera_s": {{property}} } }
            """);
    }

    private void Write(string relative, string text)
    {
        var path = Path.Combine(_folder.FullName, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private static ConventionReport Check(string schema) =>
        SchemaConventions.Check([new ContentFile("a.schema.json", Document("a.schema.json", schema))]);

    private static QuantityConverter Described(string data, string properties, string definitions = "")
    {
        var schema = $"{{ \"properties\": {{ {properties} }}, \"$defs\": {{ {definitions} }} }}";
        var document = Document("a.jsonc", data);
        document.DescribeWith(new ContentFile("a.schema.json", Document("a.schema.json", schema)));
        return new QuantityConverter("a.jsonc", document);
    }

    private static JsoncDocument Document(string file, string text)
    {
        Assert.True(JsoncReader.TryRead(file, text, out var document, out var error), error?.ToString());
        return document;
    }

    private static IEnumerable<string> Texts(ConventionReport report) =>
        report.Errors.Select(error => error.ToString() ?? string.Empty);

    private sealed record Nothing : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer) => writer.WriteInteger(0);
    }
}
