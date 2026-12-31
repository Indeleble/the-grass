using TheGrass.Presentation.Text;
using TheGrass.Simulation.Commands;

namespace TheGrass.Presentation.Tools;

/// <summary>The text that says why a ditch cannot be dug.</summary>
public static class DitchRejectionTexts
{
    public static TextKey Of(string id) => default;

    public static TextKey Of(ReasonCode code) => default;
}
