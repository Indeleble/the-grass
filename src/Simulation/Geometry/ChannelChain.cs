using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Geometry;

/// <summary>What already holds a face, as far as a new ditch cares.</summary>
public enum FaceUse
{
    Free,
    Channel,
    Occupied,
}

/// <summary>The view of the grid that resolving a ditch needs: the tool and the handler give the same one.</summary>
public interface IFaceReader
{
    FaceUse UseOf(FaceIndex face);
}

/// <summary>Why a stroke cannot be a ditch.</summary>
public enum ChannelFault
{
    None,
    OutsideMap,
    FaceHasChannel,
    FaceOccupied,

    /// <summary>The share of one face does not fit the length of a face row.</summary>
    FaceTooLong,
}

/// <param name="LengthMm">Its share of the length of the whole stroke.</param>
public readonly record struct ResolvedFace(FaceIndex Face, ushort LengthMm);

/// <summary>The faces of a ditch, from the start of its stroke.</summary>
/// <param name="Faces">Empty when there is a fault.</param>
/// <param name="LengthMm">The length of the stroke, T; zero outside the map.</param>
/// <param name="FaultFace">The first face at fault, if the fault is of one.</param>
public sealed record ChannelChain(
    IReadOnlyList<ResolvedFace> Faces, int LengthMm, ChannelFault Fault = ChannelFault.None, FaceIndex? FaultFace = null);
