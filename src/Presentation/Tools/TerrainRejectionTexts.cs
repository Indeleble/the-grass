using TheGrass.Presentation.Text;

namespace TheGrass.Presentation.Tools;

/// <summary>The text that says why a part of a terrain plan cannot be dug or is dug in part (story 088b3).</summary>
public static class TerrainRejectionTexts
{
    private static readonly TextKey UnknownReasonKey = new("tools.reason.unknown");

    /// <param name="id">The id of the reason in the glossary; one nobody here knows, such as a mod's, has the general text.</param>
    public static TextKey Of(string id) => UnknownReasonKey;
}
