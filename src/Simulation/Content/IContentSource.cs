namespace TheGrass.Simulation.Content;

/// <summary>Where the content of a game comes from; implemented outside Simulation (ADR-0007).</summary>
public interface IContentSource
{
    ContentSet Load();
}
