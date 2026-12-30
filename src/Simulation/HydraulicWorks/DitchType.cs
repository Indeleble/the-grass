using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;

// Declared here and loaded by the bindings of Content, like the other tables of the simulation (ADR-0029).
namespace TheGrass.Simulation.HydraulicWorks;

/// <summary>One type of ditch the player can trace (hydraulic works, rule 1).</summary>
public sealed record DitchType : IContentRecord
{
    public required int MinWidthCm { get; init; }

    public required int MaxWidthCm { get; init; }

    /// <summary>The width a new ditch takes unless the player chooses another.</summary>
    public required int WidthCm { get; init; }

    public required int MinDepthUnits { get; init; }

    /// <summary>The deepest the player may choose; a ditch may still be cut down to <see cref="MaxDepthUnits"/>.
    /// </summary>
    public required int MaxChosenDepthUnits { get; init; }

    /// <summary>The shallowest the player may leave the bed of the first face, where the water comes in.</summary>
    public required int MinIntakeDepthUnits { get; init; }

    /// <summary>Depth of the bed below the ground that a new ditch takes, in units of elevation.</summary>
    public required int DepthUnits { get; init; }

    /// <summary>The deepest the ditch may be cut where the ground rises, in units of elevation.</summary>
    public required int MaxDepthUnits { get; init; }

    /// <summary>Fall of the bed per metre of ditch that a new trace takes.</summary>
    public required Ratio DefaultSlope { get; init; }

    public required int MinCurveRadiusMm { get; init; }

    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteInteger(MinWidthCm);
        writer.WriteInteger(MaxWidthCm);
        writer.WriteInteger(WidthCm);
        writer.WriteInteger(MinDepthUnits);
        writer.WriteInteger(MaxChosenDepthUnits);
        writer.WriteInteger(DepthUnits);
        writer.WriteInteger(MinIntakeDepthUnits);
        writer.WriteInteger(MaxDepthUnits);
        writer.WriteInteger(DefaultSlope.Numerator);
        writer.WriteInteger(DefaultSlope.Denominator);
        writer.WriteInteger(MinCurveRadiusMm);
    }
}
