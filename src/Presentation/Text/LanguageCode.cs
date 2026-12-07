using System;

namespace TheGrass.Presentation.Text;

public readonly record struct LanguageCode
{
    public LanguageCode(string value) => throw new NotImplementedException();

    public string Value => throw new NotImplementedException();

    public static bool TryCreate(string? value, out LanguageCode code) => throw new NotImplementedException();
}
