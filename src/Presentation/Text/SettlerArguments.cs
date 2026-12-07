using System;

namespace TheGrass.Presentation.Text;

/// <summary><see cref="Unknown"/> comes first so that a sex nobody set is never read as a known one.</summary>
public enum SettlerSex
{
    Unknown,
    Female,
    Male,
}

/// <summary>One settler: the composer delivers the proper name and <c>X_sex</c>.</summary>
public sealed record SettlerArgument
{
    public SettlerArgument(string name, SettlerSex sex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (!Enum.IsDefined(sex))
        {
            throw new ArgumentOutOfRangeException(nameof(sex), sex, "Unknown settler sex.");
        }

        Name = name;
        Sex = sex;
    }

    public string Name { get; }

    public SettlerSex Sex { get; }

    // ADR-0027 D5: the three fixed values, the same in every language.
    internal string SexValue => Sex switch
    {
        SettlerSex.Female => "female",
        SettlerSex.Male => "male",
        _ => AgreementArguments.Other,
    };
}

/// <summary>Several settlers: the composer delivers only <c>count</c>.</summary>
public sealed record SettlerGroupArgument
{
    public SettlerGroupArgument(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        Count = count;
    }

    public int Count { get; }
}
