namespace TheGrass.Content.Saves;

/// <summary>What <see cref="AtomicFileWrite"/> does when the destination already exists at commit time (ADR-0025 D2).</summary>
public enum ExistingFilePolicy
{
    /// <summary>Creating a new save never overwrites a file: the commit throws.</summary>
    Fail,

    /// <summary>Saving over an existing save replaces it on purpose.</summary>
    Replace,
}
