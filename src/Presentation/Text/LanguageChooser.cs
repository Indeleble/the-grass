using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Text;

public sealed class LanguageChooser
{
    public LanguageChooser(
        ITextCatalogue catalogue,
        ILanguageSettingStore store,
        IReadOnlyList<LanguageInstallation> installed,
        string? systemLanguage) => throw new NotImplementedException();

    public event Action<LanguageCode>? LanguageChanged
    {
        add => throw new NotImplementedException();
        remove => throw new NotImplementedException();
    }

    public IReadOnlyList<LanguageOption> Options => throw new NotImplementedException();

    public LanguageCode ApplyStartupLanguage() => throw new NotImplementedException();

    public void Choose(LanguageCode code) => throw new NotImplementedException();

    public LanguageCode ResetToDefault() => throw new NotImplementedException();
}
