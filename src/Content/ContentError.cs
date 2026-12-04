namespace TheGrass.Content;

/// <summary>One problem found in a content file.</summary>
public sealed record ContentError(string File, int? Line, string Key, string Reason)
{
    /// <summary>The line is absent for errors that only appear once layers are composed (ADR-0007).</summary>
    public override string ToString() =>
        Line is null ? $"{File} [{Key}] {Reason}" : $"{File}:{Line} [{Key}] {Reason}";
}
