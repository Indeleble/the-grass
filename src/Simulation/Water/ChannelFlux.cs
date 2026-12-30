using System;

namespace TheGrass.Simulation.Water;

/// <summary>The two moves of a face with channel: that of the sheet over the ground and that of the channel.</summary>
internal readonly record struct ChannelledMove(FaceMove Sheet, FaceMove Channel);

/// <summary>
/// The movement through a face with channel (ADR-0020 D1; spikes S-7 and S-7c): a rectangular section of the width
/// of its row, with its bed below the elevation of the face (above it where the row is negative, as in a mouth) and the
/// same free surface as the two cells, over the length of its share of the stroke. Water falls freely off a bed above a
/// cell: that cell does not count below it. The sheet takes the rest of the side of the cell. No θ diffusion in the
/// channel.
/// </summary>
internal static class ChannelFlux
{
    // Unit conversions, not design values.
    private const double CmPerMetre = 100;

    private const double CellSideMetres = WaterKernelCoefficients.CellSideMetres;

    /// <summary>Whether water goes along the channel of a face: not through a shut gate, nor, until the conduits
    /// are computed (obras hidráulicas, OH7), through a conduit.</summary>
    public static bool Carries(in ChannelFace channel) => channel.OpeningPermille > 0 && !channel.IsConduit;

    /// <param name="flux">The equation of the step.</param>
    /// <param name="from">The first side of the face, its surface that of its ditch.</param>
    /// <param name="to">The second side.</param>
    /// <param name="channel">The channel of the face.</param>
    /// <param name="sheet">What the face carried over the ground.</param>
    /// <param name="inChannel">What it carried along the channel; it has no neighbour flow.</param>
    public static ChannelledMove Move(
        SurfaceFlux flux, in FaceSide from, in FaceSide to, in ChannelFace channel, in FaceMemory sheet,
        in FaceMemory inChannel)
    {
        var width = channel.WidthCm / CmPerMetre;
        var sheetWidth = CellSideMetres - width;
        var sheetDepth = SurfaceFlux.DepthUnits(from, to);
        var bed = BedOf(from, to, channel);
        var channelFrom = SurfaceSeenFrom(bed, from);
        var channelTo = SurfaceSeenFrom(bed, to);
        var channelDepth = Math.Max(channelFrom, channelTo) - bed;

        var sheetFlows = !flux.IsFilm(sheetDepth);
        var channelFlows = !flux.IsFilm(channelDepth);
        var sheetFlow = sheetFlows ? flux.SheetFlow(from, to, sheet, sheetDepth) : 0;
        var channelFlow = channelFlows
            ? AlongFlow(flux, channelTo - channelFrom, channel, inChannel, channelDepth)
            : 0;

        // The quarter of the donor is for the two flows together.
        var discharge = (sheetFlow * sheetWidth) + (channelFlow * width);
        var most = Quarter(discharge, from, to) * WaterKernelCoefficients.UnitDepthMetres
            * CellSideMetres * CellSideMetres / flux.SubstepSeconds;
        if (Math.Abs(discharge) > most)
        {
            var share = most / Math.Abs(discharge);
            sheetFlow *= share;
            channelFlow *= share;
        }

        var sheetMove = sheetFlows ? Carry(flux, sheetFlow, sheetWidth, sheet.Remainder) : default;
        var channelMove = channelFlows ? Carry(flux, channelFlow, width, inChannel.Remainder) : default;

        return Capped(new ChannelledMove(sheetMove, channelMove), from, to);
    }

    // The section of the channel stands on its bed, under or over the elevation of the face.
    private static long BedOf(in FaceSide from, in FaceSide to, in ChannelFace channel) =>
        Math.Min(from.Bed, to.Bed) - (channel.BedUnits * WaterKernelCoefficients.UnitsPerElevationUnit);

    // Only for a bed above the cell, as in a conduit (ADR-0020 D5): a lower surface of a cell whose own ground is
    // under the bed pulls no harder than the bed. A step inside a ditch keeps the whole difference.
    private static long SurfaceSeenFrom(long channelBed, in FaceSide side) =>
        channelBed > side.Bed ? Math.Max(side.Surface, channelBed) : side.Surface;

    // Its slope is over the share of the length of the stroke, not over the side of the cell.
    private static double AlongFlow(
        SurfaceFlux flux, long surfaceRiseUnits, in ChannelFace channel, in FaceMemory inChannel, long depthUnits)
    {
        var slope = surfaceRiseUnits * WaterKernelCoefficients.UnitDepthMetres / (channel.LengthCm / CmPerMetre);

        return flux.ChannelFlow(inChannel.Flow, depthUnits, slope, channel);
    }

    private static FaceMove Carry(SurfaceFlux flux, double flow, double width, int remainder)
    {
        var movement = flow * width * flux.SubstepSeconds * WaterKernelCoefficients.UnitsPerCubicMetre;
        var (units, left) = FaceCarry.Apply(movement, remainder, int.MaxValue);

        return new FaceMove(flow, units, left);
    }

    // The whole units of both, with their remainders, may still add up to more than the quarter of the cell that
    // gives them: the channel gives way, and keeps no remainder.
    private static ChannelledMove Capped(ChannelledMove move, in FaceSide from, in FaceSide to)
    {
        var units = move.Sheet.Units + move.Channel.Units;
        var most = (int)Quarter(units, from, to);
        if (Math.Abs(units) <= most)
        {
            return move;
        }

        var channel = (Math.Sign(units) * most) - move.Sheet.Units;

        return move with { Channel = move.Channel with { Units = channel, Remainder = 0 } };
    }

    // Of the water of the cell that a movement of this sign leaves.
    private static long Quarter(double movement, in FaceSide from, in FaceSide to) =>
        (movement > 0 ? from.Water : to.Water) / WaterKernelCoefficients.DonorShare;
}
