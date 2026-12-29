namespace TheGrass.Simulation.HydraulicWorks;

/// <summary>Stable ids of why a ditch cannot be traced, shared by the handler and the tool.</summary>
public static class DitchReasons
{
    /// <summary>A face would be cut deeper than its type allows. Parameter: the place of the face in the chain.</summary>
    public const string TooDeep = "ditch_too_deep";
}
