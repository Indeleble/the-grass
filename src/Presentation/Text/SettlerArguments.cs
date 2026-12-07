using System;

namespace TheGrass.Presentation.Text;

public enum SettlerSex
{
    Unknown,
    Female,
    Male,
}

/// <summary>One settler: the composer delivers the proper name and <c>X_sex</c>.</summary>
public sealed record SettlerArgument
{
    public SettlerArgument(string name, SettlerSex sex) => throw new NotImplementedException();

    public string Name { get; }

    public SettlerSex Sex { get; }
}

/// <summary>Several settlers: the composer delivers only <c>count</c>.</summary>
public sealed record SettlerGroupArgument
{
    public SettlerGroupArgument(int count) => throw new NotImplementedException();

    public int Count { get; }
}
