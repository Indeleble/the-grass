using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Entities;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>Identity of a settler; <c>default</c> is none (ADR-0006, D1).</summary>
public readonly record struct SettlerId : IEntityId<SettlerId>
{
    public SettlerId(long value) => Value = EntityIdValue.Checked(value);

    public long Value { get; }

    public static SettlerId FromValue(long value) => new(value);

    public int CompareTo(SettlerId other) => Value.CompareTo(other.Value);

    public static bool operator <(SettlerId left, SettlerId right) => left.Value < right.Value;

    public static bool operator >(SettlerId left, SettlerId right) => left.Value > right.Value;

    public static bool operator <=(SettlerId left, SettlerId right) => left.Value <= right.Value;

    public static bool operator >=(SettlerId left, SettlerId right) => left.Value >= right.Value;
}

public enum Sex
{
    Female,
    Male,
}

public enum Orientation
{
    Heterosexual,
    Homosexual,
    Bisexual,
}

/// <summary>Which of the three lists of given names a name comes from.</summary>
public enum NameList
{
    Female,
    Male,
    Neutral,
}

/// <summary>A given name as a position in a list of <c>data/</c>; names may repeat.</summary>
public readonly record struct NameRef(NameList List, int Index);

/// <summary>How a settler died: the counter of natural days, the age in years and the cause code.</summary>
public readonly record struct Death(Ratio Counter, Ratio AgeYears, int CauseCode);

/// <summary>What is needed to open a sheet. No parents means a founder.</summary>
public readonly record struct NewSettler(
    Sex Sex,
    Orientation Orientation,
    NameRef Name,
    Ratio BirthCounter,
    SettlerId Mother = default,
    SettlerId Father = default);

/// <summary>A copy of one sheet; the age is not here because it is computed from the counter.</summary>
public readonly record struct SettlerRecord(
    SettlerId Id,
    Sex Sex,
    Orientation Orientation,
    NameRef Name,
    Ratio BirthCounter,
    SettlerId Mother,
    SettlerId Father,
    SettlerId Partner,
    LifecycleState State,
    Death Death);
