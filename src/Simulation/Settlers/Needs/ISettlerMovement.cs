using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>The places a settler is sent to by needs; transport and the choice of source resolve them.</summary>
public enum DestinationKind
{
    None,
    Home,
    Post,
    Source,
}

/// <param name="Kind">What kind of place.</param>
/// <param name="NeedId">The need the source serves; -1 for any other kind.</param>
public readonly record struct Destination(DestinationKind Kind, int NeedId = -1)
{
    public static Destination Home { get; } = new(DestinationKind.Home);

    public static Destination Post { get; } = new(DestinationKind.Post);

    public static Destination Source(int needId) => new(DestinationKind.Source, needId);
}

/// <summary>
/// What needs asks of settler transport (ADR-0014 D10): one intention in force per settler, sent only when it
/// changes, and the arrival that transport writes and everyone else reads.
/// </summary>
public interface ISettlerMovement
{
    void HeadTo(SettlerId settler, Destination destination);

    bool HasArrived(SettlerId settler, Destination destination);
}
