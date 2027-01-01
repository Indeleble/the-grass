using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>An end of a ditch: where another one goes on from it, or flat and this far beyond the trace.</summary>
internal readonly record struct DitchAxisEnd(bool GoesOn, double CapMm);

/// <summary>What one sample would say of a ditch.</summary>
/// <param name="EdgeMm">To the drawn edge, negative inside.</param>
/// <param name="OffsetMm">To the axis, signed by the side.</param>
/// <param name="NormalX">Towards where the offset grows.</param>
/// <param name="PastMm">Beyond the cap of the nearer end, growing towards that end.</param>
/// <param name="GoesOn">Whether that end goes on into another ditch.</param>
/// <param name="AlongMm">Along the trace.</param>
internal readonly record struct DitchAxisMeasure(
    double EdgeMm, double OffsetMm, double NormalX, double NormalZ, double PastMm, bool GoesOn, double AlongMm);

/// <summary>One ditch as the field of the axes sees it: the straight chords of its trace.</summary>
internal sealed class DitchAxisShape
{
    // The bed and the cover of a point are the ones the other field of the ditches gives.
    private readonly DitchShape _band;
    private readonly Chord[] _chords;

    public DitchAxisShape(PublishedDitch ditch)
    {
        Ditch = ditch;
        _band = new DitchShape(ditch, null, null);
        _chords = new Chord[ditch.Trace.Count - 1];
        for (var i = 0; i < _chords.Length; i++)
        {
            var (from, to) = (ditch.Trace[i], ditch.Trace[i + 1]);
            var (dx, dz) = ((double)to.X - from.X, (double)to.Z - from.Z);
            var length = Math.Sqrt((dx * dx) + (dz * dz));
            var (dirX, dirZ) = length > 0 ? (dx / length, dz / length) : (1, 0);
            _chords[i] = new Chord(from, to, dirX, dirZ, length, TotalMm);
            TotalMm += length;
        }

        (West, East) = (ditch.Trace.Min(point => point.X), ditch.Trace.Max(point => point.X));
        (North, South) = (ditch.Trace.Min(point => point.Z), ditch.Trace.Max(point => point.Z));
    }

    public PublishedDitch Ditch { get; }

    public double RadiusMm => _band.RadiusMm;

    public double TotalMm { get; }

    public int West { get; }

    public int East { get; }

    public int North { get; }

    public int South { get; }

    public int ChordCount => _chords.Length;

    /// <summary>The turn of the samples it takes where it comes near others, 0 to 3.</summary>
    public int Turn { get; set; }

    public DitchAxisEnd Start { get; set; }

    public DitchAxisEnd End { get; set; }

    public (Mm2 From, Mm2 To) Ends(int chord) => (_chords[chord].From, _chords[chord].To);

    public bool Covers(Mm2 point) => _band.Covers(point);

    public int BedUnits(double alongMm) => _band.BedUnits(alongMm);

    public double SquaredToAxis(int chord, double x, double z)
    {
        ref readonly var part = ref _chords[chord];
        var (fromX, fromZ) = (x - part.From.X, z - part.From.Z);
        var along = Math.Clamp((fromX * part.DirX) + (fromZ * part.DirZ), 0, part.LengthMm);
        var (offX, offZ) = (fromX - (along * part.DirX), fromZ - (along * part.DirZ));

        return (offX * offX) + (offZ * offZ);
    }

    public double DistanceToAxis(double x, double z)
    {
        var nearest = double.MaxValue;
        for (var chord = 0; chord < ChordCount; chord++)
        {
            nearest = Math.Min(nearest, SquaredToAxis(chord, x, z));
        }

        return Math.Sqrt(nearest);
    }

    /// <summary>Whether some point of this trace lies within a reach of the other, looked for every step.</summary>
    public bool ComesWithin(DitchAxisShape other, double reachMm, int stepMm)
    {
        if (East + reachMm < other.West || other.East + reachMm < West
            || South + reachMm < other.North || other.South + reachMm < North)
        {
            return false;
        }

        foreach (var chord in _chords)
        {
            var steps = (int)Math.Ceiling(chord.LengthMm / stepMm);
            for (var i = 0; i <= steps; i++)
            {
                var along = steps == 0 ? 0 : chord.LengthMm * i / steps;
                if (other.DistanceToAxis(chord.From.X + (chord.DirX * along), chord.From.Z + (chord.DirZ * along)) < reachMm)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>The straight piece of the ditch that a sample nearest to one chord describes.</summary>
    public DitchAxisMeasure Measure(int chord, double x, double z)
    {
        ref readonly var part = ref _chords[chord];
        var (fromX, fromZ) = (x - part.From.X, z - part.From.Z);
        var along = (fromX * part.DirX) + (fromZ * part.DirZ);
        var offset = (fromZ * part.DirX) - (fromX * part.DirZ);
        var (normalX, normalZ) = (-part.DirZ, part.DirX);

        // Beside an inner vertex, outside both chords, the piece faces the vertex; past the ends the chord goes on.
        var isBefore = along < 0 && chord > 0;
        if (isBefore || (along > part.LengthMm && chord < ChordCount - 1))
        {
            var vertex = isBefore ? part.From : part.To;
            var (offX, offZ) = (x - vertex.X, z - vertex.Z);
            var distance = Math.Sqrt((offX * offX) + (offZ * offZ));
            if (distance > 1)
            {
                var side = offset < 0 ? -1 : 1;
                (offset, normalX, normalZ) = (side * distance, side * offX / distance, side * offZ / distance);
            }
        }

        var travelled = part.BeforeMm + along;

        return Capped(offset, normalX, normalZ, travelled);
    }

    // Seen from the start it is turned round, so that «past the end» always grows the way the piece is read.
    private DitchAxisMeasure Capped(double offset, double normalX, double normalZ, double travelled)
    {
        var pastStart = -travelled - Start.CapMm;
        var pastEnd = travelled - TotalMm - End.CapMm;
        var isStart = pastStart > pastEnd;
        var (past, end) = isStart ? (pastStart, Start) : (pastEnd, End);
        if (isStart)
        {
            (offset, normalX, normalZ) = (-offset, -normalX, -normalZ);
        }

        var beside = Math.Abs(offset) - RadiusMm;
        var edge = !end.GoesOn ? Math.Max(beside, past)
            : past > 0 ? Math.Sqrt((offset * offset) + (past * past)) - RadiusMm
            : beside;

        return new DitchAxisMeasure(
            edge, offset, normalX, normalZ, past, end.GoesOn, Math.Clamp(travelled, 0, TotalMm));
    }

    private readonly record struct Chord(Mm2 From, Mm2 To, double DirX, double DirZ, double LengthMm, double BeforeMm);
}
