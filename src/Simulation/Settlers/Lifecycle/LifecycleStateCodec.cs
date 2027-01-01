using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Settlers.Lifecycle;

internal readonly record struct PregnancyRow(SettlerId Mother, Pregnancy Pregnancy);

internal readonly record struct LastBirthRow(SettlerId Mother, Ratio Counter);

/// <summary>The sheets and pregnancies of one instant; the sheets are in id order, from 1.</summary>
internal sealed record LifecycleRows(
    ReadOnlyMemory<SettlerRecord> Sheets,
    ReadOnlyMemory<PregnancyRow> Pregnancies,
    ReadOnlyMemory<LastBirthRow> LastBirths);

/// <summary>A sheet as read: the given name is still a text.</summary>
internal readonly record struct SavedSheet(SettlerRecord Record, string Name);

internal sealed record SavedLifecycle(
    IReadOnlyList<SavedSheet> Sheets,
    IReadOnlyList<PregnancyRow> Pregnancies,
    IReadOnlyList<LastBirthRow> LastBirths);

/// <summary>
/// The bytes of the life cycle section. Given names go as text, so a load with other name lists neither renames
/// anybody nor changes the hash; causes of death go as ordinals over a list of text ids (ADR-0012 D11).
/// </summary>
internal static class LifecycleStateCodec
{
    public const string DeathCauseTable = "death_causes";

    public static void Write(ICanonicalWriter writer, LifecycleRows rows, Func<NameRef, string> nameOf)
    {
        var causes = rows.Sheets.ToArray()
            .Where(sheet => sheet.State == LifecycleState.Deceased)
            .Select(sheet => DeathCauses.IdOf(sheet.Death.CauseCode))
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();

        // The next id: sheets are never removed, so it follows the last one.
        writer.Write(rows.Sheets.Length + 1L);
        writer.WriteCount(rows.Sheets.Length);
        writer.WriteCount(causes.Count);
        causes.ForEach(writer.Write);
        foreach (var sheet in rows.Sheets.Span)
        {
            WriteSheet(writer, sheet, nameOf(sheet.Name), causes);
        }

        WritePregnancies(writer, rows);

        // Funerary species and pending trees: laid out already, empty until the trees exist.
        writer.WriteCount(0);
        writer.WriteCount(0);
    }

    /// <summary>Reads and validates the whole section before anything is applied.</summary>
    public static SavedLifecycle Read(ICanonicalReader reader, ILoadContext context)
    {
        var nextId = reader.ReadInt64();
        var count = reader.ReadCount();
        Require(nextId == count + 1L, "the next id does not follow the sheets");

        var causeIds = new string[reader.ReadCount()];
        for (var i = 0; i < causeIds.Length; i++)
        {
            causeIds[i] = reader.ReadString();
        }

        var causeCodes = context.ResolveContentIds(DeathCauseTable, causeIds);
        var sheets = new SavedSheet[count];
        for (var i = 0; i < count; i++)
        {
            sheets[i] = ReadSheet(reader, i + 1, count, causeCodes);
        }

        var pregnancies = ReadByMother(reader, count, mother => new PregnancyRow(
            mother, new Pregnancy(ReadId(reader, 1, count), ReadRatio(reader))));
        var lastBirths = ReadByMother(reader, count, mother => new LastBirthRow(mother, ReadRatio(reader)));

        Require(reader.ReadCount() == 0 && reader.ReadCount() == 0, "there are trees, which this version has not");
        LifecycleCoherence.Require(sheets, pregnancies);
        return new SavedLifecycle(sheets, pregnancies, lastBirths);
    }

    private static void WriteSheet(
        ICanonicalWriter writer, in SettlerRecord sheet, string name, List<string> causes)
    {
        writer.Write(sheet.Id.Value);
        writer.Write((byte)sheet.Sex);
        writer.Write((byte)sheet.Orientation);
        writer.Write((byte)sheet.Name.List);
        writer.Write(name);
        WriteRatio(writer, sheet.BirthCounter);
        writer.Write(sheet.Mother.Value);
        writer.Write(sheet.Father.Value);
        writer.Write(sheet.Partner.Value);
        writer.Write((byte)sheet.State);
        if (sheet.State == LifecycleState.Deceased)
        {
            WriteRatio(writer, sheet.Death.Counter);
            WriteRatio(writer, sheet.Death.AgeYears);
            writer.Write(causes.IndexOf(DeathCauses.IdOf(sheet.Death.CauseCode)));
        }
    }

    private static SavedSheet ReadSheet(ICanonicalReader reader, long expectedId, int count, int[] causeCodes)
    {
        var id = ReadId(reader, 1, count);
        Require(id.Value == expectedId, "the ids are not in order");
        var sex = ReadEnum<Sex>(reader);
        var orientation = ReadEnum<Orientation>(reader);
        var list = ReadEnum<NameList>(reader);
        var name = reader.ReadString();
        var birthCounter = ReadRatio(reader);

        // Parents are older than their children, so their ids are lower.
        var mother = ReadId(reader, 0, expectedId - 1);
        var father = ReadId(reader, 0, expectedId - 1);
        var partner = ReadId(reader, 0, count);
        var state = ReadEnum<LifecycleState>(reader);
        var death = state == LifecycleState.Deceased ? ReadDeath(reader, causeCodes) : default;

        var record = new SettlerRecord(
            id, sex, orientation, new NameRef(list, 0), birthCounter, mother, father, partner, state, death);
        return new SavedSheet(record, name);
    }

    private static Death ReadDeath(ICanonicalReader reader, int[] causeCodes)
    {
        var counter = ReadRatio(reader);
        var age = ReadRatio(reader);
        var cause = reader.ReadInt32();
        Require(cause >= 0 && cause < causeCodes.Length, "a cause of death is out of the list");
        return new Death(counter, age, causeCodes[cause]);
    }

    private static void WritePregnancies(ICanonicalWriter writer, LifecycleRows rows)
    {
        writer.WriteCount(rows.Pregnancies.Length);
        foreach (var row in rows.Pregnancies.Span)
        {
            writer.Write(row.Mother.Value);
            writer.Write(row.Pregnancy.Father.Value);
            WriteRatio(writer, row.Pregnancy.DueCounter);
        }

        writer.WriteCount(rows.LastBirths.Length);
        foreach (var row in rows.LastBirths.Span)
        {
            writer.Write(row.Mother.Value);
            WriteRatio(writer, row.Counter);
        }
    }

    // One row per mother, in id order.
    private static TRow[] ReadByMother<TRow>(ICanonicalReader reader, int sheets, Func<SettlerId, TRow> read)
    {
        var rows = new TRow[reader.ReadCount()];
        var previous = 0L;
        for (var i = 0; i < rows.Length; i++)
        {
            var mother = ReadId(reader, previous + 1, sheets);
            previous = mother.Value;
            rows[i] = read(mother);
        }

        return rows;
    }

    private static SettlerId ReadId(ICanonicalReader reader, long lowest, long highest)
    {
        var value = reader.ReadInt64();
        Require(value >= lowest && value <= highest, $"the settler id {value} is out of range");
        return value == 0 ? default : new SettlerId(value);
    }

    private static TEnum ReadEnum<TEnum>(ICanonicalReader reader)
        where TEnum : struct, Enum
    {
        var value = (TEnum)Enum.ToObject(typeof(TEnum), reader.ReadByte());
        Require(Enum.IsDefined(value), $"{value} is not a {typeof(TEnum).Name}");
        return value;
    }

    private static void WriteRatio(ICanonicalWriter writer, Ratio value)
    {
        writer.Write(value.Numerator);
        writer.Write(value.Denominator);
    }

    private static Ratio ReadRatio(ICanonicalReader reader)
    {
        var numerator = reader.ReadInt64();
        var denominator = reader.ReadInt64();
        Require(denominator > 0, "a denominator is not positive");
        return new Ratio(numerator, denominator);
    }

    internal static void Require(bool condition, string problem)
    {
        if (!condition)
        {
            throw new InvalidDataException($"The life cycle section is corrupt: {problem}.");
        }
    }
}
