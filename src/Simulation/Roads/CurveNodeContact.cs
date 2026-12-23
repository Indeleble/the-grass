using System;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>An end of an axis of a piece, or none.</summary>
internal enum AxisEnd
{
    None,
    First,
    Last,
}

/// <summary>The end vertex of each of two pieces whose contacts are let off (story 079b).</summary>
internal readonly record struct CurveNodeExemption(AxisEnd Piece, AxisEnd Other);

/// <summary>
/// Whether the bands of two pieces touch, leaving out the contacts at a node of a curve just past a crossing both reach
/// (story herramientas-de-trazado 079b, rule 11).
/// </summary>
internal static class CurveNodeContact
{
    public static bool Touch(ReadOnlyMemory<Mm2> piece, ReadOnlyMemory<Mm2> other, long widthSum, CurveNodeExemption exemption) =>
        throw new NotImplementedException();
}
