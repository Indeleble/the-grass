namespace TheGrass.Simulation.Resources;

/// <summary>
/// Test instrumentation that is told of what enters and leaves the game (F4). It is not state: nothing of it is
/// hashed or saved, and a game without one accumulates nothing.
/// </summary>
public interface IResourceAudit
{
    void Entered(LotVariant variant, long quantity);

    void Left(LotVariant variant, long quantity);
}
