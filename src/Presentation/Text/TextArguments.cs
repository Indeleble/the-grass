using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Text;

/// <summary>
/// The named values of a phrase. Allowed values: text, <c>int</c>, <c>long</c> and <c>decimal</c> (already rounded to
/// the decimals shown). <c>default</c> holds no values.
/// </summary>
public readonly struct TextArguments
{
    public static TextArguments Of(params (string Name, object Value)[] values)
    {
        _ = values;
        throw new NotImplementedException();
    }

    public IReadOnlyDictionary<string, object> Values => throw new NotImplementedException();
}
