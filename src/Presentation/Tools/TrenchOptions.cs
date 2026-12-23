#pragma warning disable CA1822 // Empty signatures until the implementation.
namespace TheGrass.Presentation.Tools;

/// <summary>The limits and first values of the trench, in metres, as the data of the drawing tools says them.</summary>
public sealed record TrenchLimits(
    double MinWidthM,
    double MaxWidthM,
    double WidthStepM,
    double DefaultWidthM,
    double HeightStepM,
    double DefaultDepthM,
    double MaxDepthM);

/// <summary>The width and depth of the next trench.</summary>
public sealed class TrenchOptions
{
    public TrenchOptions(ToolPlan plan, TrenchLimits limits)
    {
    }

    public int WidthMm { get; }

    public int Depth { get; }

    public void Widen()
    {
    }

    public void Narrow()
    {
    }

    public void Deepen()
    {
    }

    public void Shallow()
    {
    }
}
