namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>What a settler is doing (necesidades, states of the activity).</summary>
public enum ActivityKind
{
    Free,
    Sleep,
    Service,
    Work,
}

/// <summary>What was decided for a settler; state that is hashed and saved.</summary>
/// <param name="Kind">The activity; a settler walking to a source or home from a service is already in it.</param>
/// <param name="Destination">Where the settler is or is going.</param>
/// <param name="ServiceStepsLeft">Steps left of the service since arriving at the source; 0 while not there.</param>
public readonly record struct SettlerActivity(ActivityKind Kind, Destination Destination, int ServiceStepsLeft)
{
    /// <summary>The need being served or walked to, or -1.</summary>
    public int ServingNeedId => Destination.Kind == DestinationKind.Source ? Destination.NeedId : -1;
}
