namespace TheGrass.Presentation.Tools;

/// <summary>What a part of the plan shows: its own class of the presentation, so the drawing names no type of the simulation.</summary>
public enum PlanMarkClass
{
    /// <summary>The validity is not known: the preview is calculating, failed or has no answer for this part.</summary>
    Unknown = 0,
    Buildable = 1,
    Adjusted = 2,
    NotBuildable = 3,
}
