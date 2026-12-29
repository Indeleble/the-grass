using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;

// Declared here and loaded by the bindings of Content, like the other tables of the simulation (ADR-0029).
namespace TheGrass.Simulation.HydraulicWorks;

/// <summary>One type of ditch the player can trace (hydraulic works, rule 1).</summary>
public sealed record DitchType : IContentRecord
{
    public required int WidthCm { get; init; }

    /// <summary>Depth of the bed below the ground, in units of elevation.</summary>
    public required int DepthUnits { get; init; }

    /// <summary>The deepest the ditch may be cut, in units of elevation.</summary>
    public required int MaxDepthUnits { get; init; }

    /// <summary>Fall of the bed per metre of ditch that a new trace takes.</summary>
    public required Ratio DefaultSlope { get; init; }

    public required int MinCurveRadiusMm { get; init; }

    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteInteger(WidthCm);
        writer.WriteInteger(DepthUnits);
        writer.WriteInteger(MaxDepthUnits);
        writer.WriteInteger(DefaultSlope.Numerator);
        writer.WriteInteger(DefaultSlope.Denominator);
        writer.WriteInteger(MinCurveRadiusMm);
    }
}
