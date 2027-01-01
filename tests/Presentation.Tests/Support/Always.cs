using TheGrass.Presentation.Input;

namespace TheGrass.Presentation.Tests.Support;

/// <summary>Conditions that are all met, for the tests that only ask which action a key resolves.</summary>
internal sealed class Always : IActionConditions
{
    public static readonly Always Met = new();

    public bool IsMet(string action) => true;
}
