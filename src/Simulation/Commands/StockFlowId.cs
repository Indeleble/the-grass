using System;
using System.Text.RegularExpressions;

namespace TheGrass.Simulation.Commands;

/// <summary>
/// The number of a type of entry or exit, which is what a command carries (ADR-0003 D1). The default value is
/// "no type". <see cref="StockFlowOwners"/> assigns it when the declarations close.
/// </summary>
public readonly record struct StockFlowKey(int Value);

/// <summary>
/// A type of entry or exit of resources, as <c>&lt;system&gt;.&lt;name&gt;</c>. The default value is "no type",
/// which no owner can declare and every check rejects.
/// </summary>
public readonly partial record struct StockFlowId
{
    /// <summary>Throws <see cref="ArgumentException"/> on a text that is not of the form.</summary>
    public StockFlowId(string textId)
    {
        if (textId is null || !TextIdForm().IsMatch(textId))
        {
            throw new ArgumentException(
                $"Stock flow id '{textId}' is not of the form <system>.<name>.", nameof(textId));
        }

        TextId = textId;
    }

    /// <summary>Null on the default value.</summary>
    public string? TextId { get; }

    // The form of the command ids. \z, because $ accepts a final newline.
    [GeneratedRegex(@"\A[a-z0-9_]+\.[a-z0-9_]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex TextIdForm();
}
