using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>
/// One ditch as the field draws it: the chords of its trace, with round joins, and the bed along it. An end is round
/// where another ditch goes on from it and flat elsewhere, so that the bank closes it.
/// </summary>
internal sealed class DitchShape
{
    private readonly PublishedDitch _ditch;
    private readonly Chord[] _chords;
    private readonly double _totalMm;
    private readonly int? _startCapMm;
    private readonly int? _endCapMm;
    // The box of the trace, to leave out at once what lies far from the whole ditch.
    private readonly int _west;
    private readonly int _east;
    private readonly int _north;
    private readonly int _south;

    /// <param name="ditch">With one face at least.</param>
    /// <param name="startCapMm">How far past the start the flat end lies; null for a round one.</param>
    /// <param name="endCapMm">The same, past the end.</param>
    public DitchShape(PublishedDitch ditch, int? startCapMm, int? endCapMm)
    {
        (_ditch, _startCapMm, _endCapMm) = (ditch, startCapMm, endCapMm);
        _chords = new Chord[ditch.Trace.Count - 1];
        for (var i = 0; i < _chords.Length; i++)
        {
            var (from, to) = (ditch.Trace[i], ditch.Trace[i + 1]);
            var (dx, dz) = ((double)to.X - from.X, (double)to.Z - from.Z);
            var length = Math.Sqrt((dx * dx) + (dz * dz));
            var (dirX, dirZ) = length > 0 ? (dx / length, dz / length) : (0, 0);
            _chords[i] = new Chord(from, to, dirX, dirZ, length, _totalMm);
            _totalMm += length;
        }

        (_west, _east) = (ditch.Trace.Min(point => point.X), ditch.Trace.Max(point => point.X));
        (_north, _south) = (ditch.Trace.Min(point => point.Z), ditch.Trace.Max(point => point.Z));
    }

    public long Id => _ditch.Id;

    public double RadiusMm => _ditch.WidthMm / 2.0;

    public int ChordCount => _chords.Length;

    public (Mm2 From, Mm2 To) Ends(int chord) => (_chords[chord].From, _chords[chord].To);

    /// <summary>
    /// The signed distance from a point to the edge of one chord, negative inside, when it is nearer than one already
    /// known; with how far along the trace the point of the chord nearest to it lies.
    /// </summary>
    public bool IsNearer(int chord, double x, double z, ref double distanceMm, ref double alongMm)
    {
        ref readonly var part = ref _chords[chord];
        var (fromX, fromZ) = (x - part.From.X, z - part.From.Z);
        var along = (fromX * part.DirX) + (fromZ * part.DirZ);
        var clamped = Math.Clamp(along, 0, part.LengthMm);
        var (offX, offZ) = (fromX - (clamped * part.DirX), fromZ - (clamped * part.DirZ));
        var squared = (offX * offX) + (offZ * offZ);
        var reach = distanceMm + RadiusMm;

        // The flat ends only push a point further out: what the round chord does not beat needs no root.
        if (part.LengthMm <= 0 || squared >= reach * reach)
        {
            return false;
        }

        var distance = Flattened(Math.Sqrt(squared) - RadiusMm, in part, along);
        if (distance >= distanceMm)
        {
            return false;
        }

        (distanceMm, alongMm) = (distance, part.BeforeMm + clamped);
        return true;
    }

    /// <summary>Whether a point lies within half the width of the trace.</summary>
    public bool Covers(Mm2 point)
    {
        if (point.X < _west - RadiusMm || point.X > _east + RadiusMm
            || point.Z < _north - RadiusMm || point.Z > _south + RadiusMm)
        {
            return false;
        }

        var (distance, along) = (double.Epsilon, 0.0);
        for (var chord = 0; chord < ChordCount; chord++)
        {
            if (IsNearer(chord, point.X, point.Z, ref distance, ref along))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The bed at a length along the trace, in the units of the relief: face i of n lies at (i + 1/2) of the length
    /// over n, and before the first and after the last the bed stays level.
    /// </summary>
    public int BedUnits(double alongMm)
    {
        var faces = _ditch.Faces;
        var position = _totalMm > 0 ? (alongMm * faces.Count / _totalMm) - 0.5 : 0;
        position = Math.Clamp(position, 0, faces.Count - 1);
        var first = (int)position;
        var next = Math.Min(first + 1, faces.Count - 1);

        return (int)Math.Round(double.Lerp(
            faces[first].BedElevationUnits, faces[next].BedElevationUnits, position - first));
    }

    // The round cap of a chord that lies within a radius of a flat end would stick out of it.
    private double Flattened(double distance, in Chord chord, double along)
    {
        if (_startCapMm is { } startCap && chord.BeforeMm < RadiusMm)
        {
            distance = Math.Max(distance, -(chord.BeforeMm + along) - startCap);
        }

        if (_endCapMm is { } endCap && _totalMm - chord.BeforeMm - chord.LengthMm < RadiusMm)
        {
            distance = Math.Max(distance, chord.BeforeMm + along - _totalMm - endCap);
        }

        return distance;
    }

    private readonly record struct Chord(Mm2 From, Mm2 To, double DirX, double DirZ, double LengthMm, double BeforeMm);
}
