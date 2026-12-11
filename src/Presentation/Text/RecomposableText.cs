using System;

namespace TheGrass.Presentation.Text;

public sealed class RecomposableText(TextKey key, TextArguments arguments = default)
{
    public string Recompose(ITextCatalogue catalogue) => throw new NotImplementedException($"{key}{arguments}");
}
