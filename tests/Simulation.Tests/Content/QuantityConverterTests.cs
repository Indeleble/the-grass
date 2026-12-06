using System;
using System.Globalization;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

public class QuantityConverterTests
{
    private const string File = "recursos.jsonc";

    // CA-RC006-1
    [Theory]
    [InlineData("volumen_m3", "0.000336", 336L)]
    [InlineData("volumen_m3", "0.0168", 16_800L)]
    [InlineData("volumen_m3", "3.36E-4", 336L)]
    [InlineData("volumen_m3", "2e+1", 20_000_000L)]
    [InlineData("volumen_m3", "0.000001", 1L)]
    [InlineData("volumen_m3", "-0.000001", -1L)]
    [InlineData("volumen_m3", "0", 0L)]
    [InlineData("volumen_m3", "0e999999999", 0L)]
    [InlineData("volumen_m3", "1.50000000000000000000000000000000", 1_500_000L)]
    [InlineData("limite_lena_m3_world", "2", 2_000_000L)]
    [InlineData("volumen_m3", "9223372036854.775807", long.MaxValue)]
    [InlineData("volumen_m3", "-9223372036854.775808", long.MinValue)]
    public void TryVolume_CubicMetres_GivesCubicCentimetres(string field, string number, long expected)
    {
        Assert.True(Read(field, number).TryVolume(PointerTo(field), out var volume, out _));

        Assert.Equal(new Volume(expected), volume);
    }

    // CA-RC006-1: the unit of water is 0.1 L (ADR-0001)
    [Theory]
    [InlineData("0.1", 1L)]
    [InlineData("12.5", 125L)]
    public void TryWater_Litres_GivesTenthsOfLitre(string number, long expected)
    {
        Assert.True(Read("agua_l", number).TryWater(PointerTo("agua_l"), out var water, out _));

        Assert.Equal(new WaterVolume(expected), water);
    }

    // CA-RC025-3 (TD-055): water is also written in cubic metres, in the same unit of 0.1 L
    [Theory]
    [InlineData("agua_m3", "0.0001", 1L)]
    [InlineData("agua_m3", "1", 10_000L)]
    [InlineData("deposito_agua_m3_world", "2.5", 25_000L)]
    public void TryWater_CubicMetres_GivesTenthsOfLitre(string field, string number, long expected)
    {
        Assert.True(Read(field, number).TryWater(PointerTo(field), out var water, out _));

        Assert.Equal(new WaterVolume(expected), water);
    }

    // CA-RC025-3: finer than 0.1 L, and a flow
    [Fact]
    public void TryWater_CubicMetresThatAreNoAmount_FailOrThrow()
    {
        Assert.False(Read("agua_m3", "0.00005").TryWater(PointerTo("agua_m3"), out _, out _));
        Assert.Throws<ArgumentException>(() => Read("caudal_m3_h", "1").TryWater(PointerTo("caudal_m3_h"), out _, out _));
    }

    // CA-RC025-3 (TD-055): an element of a list is written in the unit of the list
    [Fact]
    public void TryAmount_ElementOfAList_TakesTheUnitOfTheList()
    {
        Assert.True(Read("volumenes_m3", "[0, 2]").TryVolume(PointerTo("volumenes_m3/1"), out var volume, out _));
        Assert.True(Read("reservas_l", "[0.5]").TryWater(PointerTo("reservas_l/0"), out var water, out _));
        Assert.True(Read("masas_kg_world", "[3]").TryMass(PointerTo("masas_kg_world/0"), out var mass, out _));
        Assert.True(Read("tramos_s", "[[1], [2, 4]]").TryDuration(PointerTo("tramos_s/1/1"), out var duration, out _));

        Assert.Equal(
            (new Volume(2_000_000), new WaterVolume(5), new Mass(3_000), new Duration(4_000)),
            (volume, water, mass, duration));
    }

    // CA-RC025-3: CA-RC006-2 holds for each element
    [Fact]
    public void TryVolume_ElementThatIsNoExactAmount_FailsWithFileLineAndKey()
    {
        var converter = Read("volumenes_m3", "[1, 0.0000001]");

        var converted = converter.TryVolume(PointerTo("volumenes_m3/1"), out _, out var error);

        Assert.False(converted);
        Assert.StartsWith($"{File}:4 [recursos.lena.volumenes_m3.1] ", error!.ToString(), StringComparison.Ordinal);
    }

    // CA-RC025-3: a list lends its unit to its elements only, and not another one
    [Theory]
    [InlineData("caudales_m3_h", "[1]", "caudales_m3_h/0", true)]
    [InlineData("masas_kg", "[1]", "masas_kg/0")]
    [InlineData("tramos_s", "[ { \"valor\": 1 } ]", "tramos_s/0/valor")]
    [InlineData("tramos_s", "{ \"0\": 1 }", "tramos_s/0")]
    public void TryDuration_NameWithoutTheUnit_Throws(string field, string value, string place, bool isRate = false)
    {
        var converter = Read(field, value, isRate);

        Assert.Throws<ArgumentException>(() => converter.TryDuration(PointerTo(place), out _, out _));
    }

    // CA-RC006-1
    [Theory]
    [InlineData("0.001", 1L)]
    [InlineData("1.5", 1_500L)]
    public void TryMass_Kilograms_GivesGrams(string number, long expected)
    {
        Assert.True(Read("masa_por_unidad_kg", number).TryMass(PointerTo("masa_por_unidad_kg"), out var mass, out _));

        Assert.Equal(new Mass(expected), mass);
    }

    // CA-RC006-1
    [Theory]
    [InlineData("duracion_s", "0.001", 1L)]
    [InlineData("duracion_s", "600", 600_000L)]
    [InlineData("duracion_h", "0.5", 1_800_000L)]
    [InlineData("duracion_h_world", "24", 86_400_000L)]
    public void TryDuration_SecondsOrHours_GivesMilliseconds(string field, string number, long expected)
    {
        Assert.True(Read(field, number).TryDuration(PointerTo(field), out var duration, out _));

        Assert.Equal(new Duration(expected), duration);
    }

    // CA-RC006-2
    [Fact]
    public void TryVolume_NotAMultipleOfTheUnit_FailsWithFileLineAndKey()
    {
        var converted = Read("volumen_m3", "0.0000001").TryVolume(PointerTo("volumen_m3"), out _, out var error);

        Assert.False(converted);
        Assert.StartsWith($"{File}:4 [recursos.lena.volumen_m3] ", error!.ToString(), StringComparison.Ordinal);
    }

    // CA-RC006-2, and determinism: through a double or a decimal these digits would be lost
    [Theory]
    [InlineData("1.0000000000000000000000000000001")]
    [InlineData("0.0000001")]
    [InlineData("1e-999999999")]
    [InlineData("9223372036854.775808")]
    [InlineData("1e20")]
    [InlineData("\"1\"")]
    [InlineData("true")]
    [InlineData("null")]
    public void TryVolume_ValueWithoutExactAmount_Fails(string number)
    {
        var converted = Read("volumen_m3", number).TryVolume(PointerTo("volumen_m3"), out _, out var error);

        Assert.False(converted);
        Assert.Equal("recursos.lena.volumen_m3", error!.Key);
    }

    // CA-RC006-2
    [Fact]
    public void TryMassWaterAndDuration_NotAMultipleOfTheUnit_Fail()
    {
        Assert.False(Read("masa_kg", "0.0001").TryMass(PointerTo("masa_kg"), out _, out _));
        Assert.False(Read("agua_l", "0.05").TryWater(PointerTo("agua_l"), out _, out _));
        Assert.False(Read("duracion_s", "0.0001").TryDuration(PointerTo("duracion_s"), out _, out _));
    }

    // The unit in the name belongs to the schema: asking for another magnitude is a bug of the caller.
    [Fact]
    public void TryVolume_FieldNamedWithAnotherUnit_Throws()
    {
        var converter = Read("masa_kg", "1");

        Assert.Throws<ArgumentException>(() => converter.TryVolume(PointerTo("masa_kg"), out _, out _));
    }

    // CA-RC019-2, through the mark since CA-RC029-2: a flow ends in a unit of time, but it is not a time.
    [Theory]
    [InlineData("caudal_m3_h")]
    [InlineData("velocidad_m_s")]
    [InlineData("tasa_carga_kg_s")]
    [InlineData("caudal_l_s")]
    [InlineData("lluvia_mm_h")]
    [InlineData("caudal_m3_h_world")]
    [InlineData("m_s")]
    [InlineData("calor_desgaste_por_grado_h")]
    [InlineData("tasa_acarreo_t_h")]
    [InlineData("tasa_acarreo_t_h_world")]
    [InlineData("produccion_unit_h")]
    [InlineData("consumo_unit_s")]
    public void TryDuration_FieldNamedAsAFlow_Throws(string field)
    {
        var converter = Read(field, "1", isRate: true);

        Assert.Throws<ArgumentException>(() => converter.TryDuration(PointerTo(field), out _, out _));
    }

    // CA-RC019-2: the boundary. A word that only looks like part of a unit does not make a flow.
    [Theory]
    [InlineData("t_llenado_s")]
    [InlineData("paso_mundo_s")]
    [InlineData("jornada_max_h")]
    [InlineData("programa_s")]
    [InlineData("t_s")]
    [InlineData("tiempo_por_unidad_s")]
    [InlineData("jornada_referencia_h")]
    [InlineData("duracion_dia_real_s")]
    [InlineData("delta_fotograma_max_s")]
    [InlineData("duracion_grado_alto_h")]
    public void TryDuration_FieldNamedAsATime_Converts(string field)
    {
        Assert.True(Read(field, "1").TryDuration(PointerTo(field), out _, out _));
    }

    // ADR-0026 R3: the symbols of a unit of count and of an angle are English; the Spanish ones are plain words now.
    [Theory]
    [InlineData("calor_unit_m3")]
    [InlineData("calor_deg_m3")]
    public void TryVolume_NameWithAnEnglishSymbolBeforeTheUnit_IsAQuotient(string field)
    {
        Assert.Throws<ArgumentException>(() => Read(field, "1").TryVolume(PointerTo(field), out _, out _));
    }

    // ADR-0026 R3
    [Theory]
    [InlineData("calor_ud_m3")]
    [InlineData("calor_grado_m3")]
    public void TryVolume_NameWithASpanishSymbolBeforeTheUnit_IsNoQuotientAnyMore(string field)
    {
        Assert.True(Read(field, "1").TryVolume(PointerTo(field), out _, out _));
    }

    // CA-RC019-2: the same holds for any amount, such as a density read as a volume.
    [Fact]
    public void TryVolume_FieldNamedAsAQuotient_Throws()
    {
        var converter = Read("densidad_kg_m3", "1");

        Assert.Throws<ArgumentException>(() => converter.TryVolume(PointerTo("densidad_kg_m3"), out _, out _));
    }

    // CA-RC006-3
    [Theory]
    [InlineData("0.25", 1L, 4L)]
    [InlineData("\"4/1461\"", 4L, 1461L)]
    [InlineData("\"2/8\"", 1L, 4L)]
    [InlineData("\"0/5\"", 0L, 1L)]
    [InlineData("3", 3L, 1L)]
    [InlineData("-0.5", -1L, 2L)]
    [InlineData("2.5e-1", 1L, 4L)]
    public void TryFactor_DecimalOrFraction_GivesTheExactRatio(string value, long numerator, long denominator)
    {
        Assert.True(Read("fraccion", value).TryFactor(PointerTo("fraccion"), out var factor, out _));

        Assert.Equal(new Ratio(numerator, denominator), factor);
    }

    // CA-RC006-3
    [Theory]
    [InlineData("\"4/0\"")]
    [InlineData("\"4/\"")]
    [InlineData("\"/4\"")]
    [InlineData("\"a/b\"")]
    [InlineData("\"0.25\"")]
    [InlineData("\"-1/4\"")]
    [InlineData("\"1 / 4\"")]
    [InlineData("\"1/2/3\"")]
    [InlineData("\"1/9223372036854775808\"")]
    [InlineData("1e-19")]
    [InlineData("1e20")]
    [InlineData("true")]
    public void TryFactor_ZeroDenominatorOrBadText_FailsWithFileAndKey(string value)
    {
        var converted = Read("fraccion", value).TryFactor(PointerTo("fraccion"), out _, out var error);

        Assert.False(converted);
        Assert.Equal(File, error!.File);
        Assert.Equal("recursos.lena.fraccion", error.Key);
    }

    // CA-RC006-4
    [Fact]
    public void TryReal_SpanishCulture_ReadsAsTheInvariantOne()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-ES");
            Assert.Equal(",", CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator);

            Assert.True(Read("coeficiente", "1234.5e-1").TryReal(PointerTo("coeficiente"), out var real, out _));

            Assert.Equal(123.45, real);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void TryReal_NotANumber_FailsWithFileAndKey()
    {
        var converted = Read("coeficiente", "\"0,5\"").TryReal(PointerTo("coeficiente"), out _, out var error);

        Assert.False(converted);
        Assert.Equal("recursos.lena.coeficiente", error!.Key);
    }

    // TD-026: a number no validator can hold is an error of the file, not an exception
    [Theory]
    [InlineData("{\n  \"masa_kg\": 1e400\n}", "masa_kg")]
    [InlineData("{ \"a\":\n  [1, -1e400] }", "a.1")]
    public void Validate_EnormousNumber_GivesAnErrorWithFileLineAndKey(string text, string key)
    {
        const string schema = """{ "properties": { "masa_kg": { "type": "number", "maximum": 10 }, "a": { "items": { "type": "integer" } } } }""";

        var error = JsoncReader.TryRead(File, text, out var document, out var readError)
            ? Assert.Single(new SchemaValidator(schema).Validate(File, document), found => found.Key == key)
            : readError;

        Assert.Equal((File, 2, key), (error.File, error.Line, error.Key));
    }

    private static string PointerTo(string field) => $"/recursos/0/{field}";

    // The value is on line 4. Its schema marks the field as a duration, or as a rate.
    private static QuantityConverter Read(string field, string value, bool isRate = false)
    {
        var text = $"{{\n  \"recursos\": [\n    {{ \"id\": \"lena\",\n      \"{field}\": {value} }}\n  ]\n}}";
        var mark = isRate ? "true" : "false";
        var schema = $"{{ \"properties\": {{ \"recursos\": {{ \"items\": {{ \"properties\": {{ \"{field}\": {{ \"x-flow\": {mark} }} }} }} }} }} }}";
        var document = Document(File, text);
        document.DescribeWith(new ContentFile("recursos.schema.json", Document("recursos.schema.json", schema)));
        return new QuantityConverter(File, document);
    }

    private static JsoncDocument Document(string file, string text)
    {
        Assert.True(JsoncReader.TryRead(file, text, out var document, out var error), error?.ToString());
        return document;
    }
}
