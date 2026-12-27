namespace TheGrass.Presentation.Input;

/// <summary>For actions with no condition (rule 2): each of them can always act.</summary>
internal sealed class Unconditioned : IActionConditions
{
    public static readonly Unconditioned Instance = new();

    public bool IsMet(string action) => true;
}
