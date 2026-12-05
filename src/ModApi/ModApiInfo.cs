namespace TheGrass.ModApi;

/// <summary>Identity of the public mod API (ADR-0021 D6).</summary>
public static class ModApiInfo
{
    /// <summary>Semantic version of the API surface: MAJOR.MINOR.PATCH, major 0 until the mod loader exists.</summary>
    public const string Version = "0.2.0";
}
