using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>A side wadi, its axis from the head down to the mouth and the height of its bed over the valley.</summary>
internal sealed record DryStream(Polyline Line, IReadOnlyList<double> Beds);

/// <summary>
/// The side wadis of rule 4: dry gullies that run square to the valley from the top of a hillside, across the
/// terraces and the dry bed, to the channel. Their bed always falls: where the ground is flatter than they must
/// fall, near the mouth, they are deeper or shallower than their depth, but never under the channel they reach.
/// </summary>
internal sealed class DryStreams
{
    private const double CellM = GridResolve.CellSizeMm / 1000.0;

    // Half a diagonal of a cell: every cell the axis crosses has its centre this near.
    private static readonly double AxisReachM = CellM * DetMath.Sqrt(2) / 2;

    // Step of the walk that looks for the channel, narrower than it. Technical.
    private const double MouthStepM = 1;

    // The most of the crossing slope the walls of a mouth may take, and what they and the fall of the valley may
    // take together: the rest is room for the rounding of the heights. Technical.
    private const double MouthSlopeShare = 0.9;
    private const double MouthRoundingShare = 0.99;

    // How much deeper per metre a wadi gets again on the flats under a scarp, where it was cut shallower: all at
    // once it would be a step in its bed. Technical.
    private const double DepthRecovery = 0.1;

    // The least of its depth a wadi keeps down an askew scarp: shallower, its cells would stand too far over the bed
    // that reaches the lip from the terrace (CA-04c). Technical.
    private const double LeastScarpDepthShare = 0.66;

    // The most a cell the axis crosses stands over the bed there (CA-04c): at the lip of an askew scarp the bed
    // comes from the terrace deeper than the ground of the scarp is cut. Technical.
    private const double MostOverBedM = 0.3;

    // Room under the steepest wall for the rounding of the heights to whole units. Technical.
    private const double WallRoundingShare = 0.99;

    // How far past its footprint a wadi still takes the cells of a scarp: the grid leaves those next to its wall
    // without a steep neighbour (CA-05d). Technical; more would pass the width of CA-12c.
    private const double ScarpReachM = 0.25;

    private readonly Section _section;
    private readonly double _bedReach;

    private DryStreams(IReadOnlyList<DryStream> streams, Section section, double bedReach)
    {
        Streams = streams;
        _section = section;
        _bedReach = bedReach;
    }

    public IReadOnlyList<DryStream> Streams { get; }

    /// <summary>
    /// The wadis of a skeleton, one per slot of the length of the valley that is free of the start zone and of
    /// the meanders, on the bank a coin says.
    /// </summary>
    public static DryStreams Place(MapSkeleton skeleton, ValleyProfile profile, MapGenerationData data, Rolls rolls)
    {
        var axis = skeleton.Axis;
        var free = Free(skeleton, data);
        var valleyFall = skeleton.ElevationAt(0) - skeleton.ElevationAt(1);
        var section = Section.Of(data, valleyFall);
        var trace = new Trace(skeleton, profile, data, section);
        var streams = new DryStream[data.Landforms.SideWadis];
        for (var i = 0; i < streams.Length; i++)
        {
            var abscissa = free.At((i + rolls.Uniform(0.1, 0.9, (ulong)i, 0)) / streams.Length);
            var side = rolls.Coin((ulong)i, 1) ? 1 : -1;

            // A bank cut by the edge of the map before its terraces gives way to the other.
            if (trace.Head(abscissa, side) < profile.FirstScarpTop(axis.ApexAbscissa) + data.Valley.TerraceWidthM)
            {
                side = trace.Head(abscissa, -side) > trace.Head(abscissa, side) ? -side : side;
            }

            streams[i] = trace.Stream(abscissa, side);
        }

        // On the flats the wadi takes every cell whose centre is within half a diagonal of its axis, and so every
        // cell the axis crosses, or there would be holes along it (CA-04c); farther if the steepest floor is wider.
        var steepest = Tangent(data.Valley.MaxNaturalSlopeDeg);
        var bedReach = Math.Max(HalfFloor(data, steepest), AxisReachM);
        return new DryStreams(streams, section, bedReach);
    }

    /// <summary>The surface with the wadis cut into it.</summary>
    /// <param name="ground">The height of the valley here.</param>
    public ProfileSample Carve(in ProfileSample surface, MapPoint at, double ground)
    {
        var cut = surface;
        foreach (var stream in Streams)
        {
            var (head, mouth) = (stream.Line[0], stream.Line[stream.Line.Count - 1]);
            var (distance, fraction) = Polyline.ToSegment(at, head, mouth);
            var reach = surface.Form == ValleyForm.Scarp ? _section.Footprint + ScarpReachM : _section.Footprint;
            if (distance > reach)
            {
                continue;
            }

            var (segment, between) = stream.Line.Locate(fraction * stream.Line.Length);
            var bed = stream.Beds[segment] + ((stream.Beds[segment + 1] - stream.Beds[segment]) * between);
            var height = ground + bed + (Math.Max(distance - _section.HalfFloor, 0) * _section.WallSlope);
            if (surface.Form == ValleyForm.Scarp)
            {
                // Cut into the ground of the cell, but never under the bed where the mouth holds it up.
                var cutGround = surface.Height - _section.ScarpCut(distance, surface.CrossSlope);
                var cap = distance <= AxisReachM ? ground + bed + MostOverBedM : double.MaxValue;
                height = Math.Max(height, Math.Min(cutGround, cap));
            }

            // Near its mouth the floor of a wadi may reach the flats it crosses: that ground is still its bed.
            var onFloor = surface.Form is ValleyForm.DryBed or ValleyForm.Floodplain && distance <= _bedReach;
            // A scarp cell under the wall of a wadi has lost the steep neighbour that made it a scarp: it is the wadi's.
            var onScarp = surface.Form == ValleyForm.Scarp;
            if (height < cut.Height || onFloor || onScarp)
            {
                cut = new ProfileSample(Math.Min(height, cut.Height), ValleyForm.Wadi, 0);
            }
        }

        return cut;
    }

    // Half the flat floor: what is left of the width once the walls climb so much per metre.
    private static double HalfFloor(MapGenerationData data, double wallTangent)
    {
        var run = data.Landforms.WadiDepthM / wallTangent;
        return Math.Max((data.Landforms.MaxWadiWidthM / 2) - run, 0);
    }

    private static double Tangent(double degrees)
    {
        var radians = degrees * Math.PI / 180;
        return DetMath.Sin(radians) / DetMath.Cos(radians);
    }

    // The start flat keeps its distance, the pond its room and the meanders their arcs.
    private static FreeStretches Free(MapSkeleton skeleton, MapGenerationData data)
    {
        var (axis, width) = (skeleton.Axis, data.Landforms.MaxWadiWidthM);
        var start = new ValleyProjection(axis.Line).Over(skeleton.Start.Centre, 0).Of(skeleton.Start.Centre);
        var flat = data.Start.StartFlatRadiusM + data.Start.FinishingBlendWidthM
            + data.Landforms.MinWadiToStartFlatDistanceM + width;
        var free = FreeStretches.Of(width, axis.Line.Length - width)
            .Without(start.Abscissa - flat, start.Abscissa + flat)
            .Without(axis.ApexAbscissa - width, axis.ApexAbscissa + StartPond.AlongReach(data) + width);

        var arc = data.Landforms.MeanderRadiusM + data.Landforms.MeanderWidthM + width;
        foreach (var meander in skeleton.Meanders.Arcs)
        {
            free = free.Without(meander.Abscissa - arc, meander.Abscissa + arc);
        }

        return free;
    }

    /// <summary>The cross-section of the wadis: the cells they take and how their walls climb.</summary>
    private readonly record struct Section(double Footprint, double HalfFloor, double WallSlope, double LeastCutSlope)
    {
        public static Section Of(MapGenerationData data, double valleyFall)
        {
            var halfWidth = data.Landforms.MaxWadiWidthM / 2;

            // A cell taken reaches half a diagonal past its centre, and a width may be one cell over the maximum
            // (CA-12c): the centres taken stay that much inside, yet never leave out a cell the axis crosses.
            var footprint = Math.Max(halfWidth + (CellM / 2) - AxisReachM, AxisReachM);

            // Down a scarp the bed falls as the scarp does, square to the wall, and the valley falls along it: the
            // wall takes what those two leave of the slope the ground may have (CA-05d and CA-12f).
            var steepest = Tangent(data.Valley.MaxNaturalSlopeDeg);
            var scarp = Tangent(data.TechnicalShape.TargetScarpSlopeDeg);
            var spare = DetMath.Sqrt(Math.Max((steepest * steepest) - (scarp * scarp), 0));
            var floor = DryStreams.HalfFloor(data, Math.Max((WallRoundingShare * spare) - valleyFall, 0));
            var leastCut = LeastScarpDepthShare * data.Landforms.WadiDepthM / (footprint - floor);
            return new Section(footprint, floor, data.Landforms.WadiDepthM / (halfWidth - floor), leastCut);
        }

        // Down a scarp the wadi is cut into the ground of each cell and not down to the bed of its axis: on a scarp
        // askew to the valley that bed leaves a step on the high side. The cut dies at the edge of the footprint,
        // and its walls give up what the ground already falls across the wadi, down to the least depth.
        public double ScarpCut(double distance, double crossSlope) =>
            Math.Max(Footprint - Math.Max(distance, HalfFloor), 0) * Math.Max(WallSlope - crossSlope, LeastCutSlope);
    }

    private readonly struct Trace(MapSkeleton skeleton, ValleyProfile profile, MapGenerationData data, Section section)
    {
        private readonly ValleyProjection _channel = new(skeleton.Channel.Line);
        private readonly double _halfChannel = ChunkRelief.HalfChannelOf(data);

        // The top of the hillside, or as far towards it as the map goes.
        public double Head(double abscissa, int side)
        {
            var high = profile.HillsideStart(abscissa) + data.Valley.MinHillsideWidthM;
            var edge = data.Landforms.MaxWadiWidthM;
            var size = data.River.MapSizeM - edge;
            while (high > 0)
            {
                var at = skeleton.Axis.PointAt(abscissa, side * high);
                if (at.X >= edge && at.X <= size && at.Z >= edge && at.Z <= size)
                {
                    break;
                }

                high -= CellM;
            }

            return high;
        }

        public DryStream Stream(double abscissa, int side)
        {
            var axis = skeleton.Axis;
            var from = Head(abscissa, side);
            var head = axis.PointAt(abscissa, side * from);
            var mouth = Mouth(abscissa, side);

            var count = (int)Math.Ceiling((from - mouth) / CellM) + 1;
            var points = new MapPoint[count];
            var foot = axis.PointAt(abscissa, side * mouth);
            for (var i = 0; i < count; i++)
            {
                var part = (double)i / (count - 1);
                points[i] = new MapPoint(head.X + ((foot.X - head.X) * part), head.Z + ((foot.Z - head.Z) * part));
            }

            return new DryStream(new Polyline(points), Beds(abscissa, side, from, mouth, count));
        }

        // Signed distance from the axis, on the side of the wadi, of the first point inside the channel.
        private double Mouth(double abscissa, int side)
        {
            var bed = data.Valley.DryBedWidthM / 2;
            var window = _channel.Over(skeleton.Axis.PointAt(abscissa), bed + CellM);
            for (var distance = bed; distance > -bed; distance -= MouthStepM)
            {
                var at = skeleton.Axis.PointAt(abscissa, side * distance);
                var cell = new MapPoint((Math.Floor(at.X / CellM) + 0.5) * CellM, (Math.Floor(at.Z / CellM) + 0.5) * CellM);
                if (ChunkRelief.IsInChannel(window, cell, _halfChannel, data.River.MapSizeM))
                {
                    return distance;
                }
            }

            return -bed;
        }

        // How high over the channel bed a wadi stays. So that the banks of the channel can be crossed at its
        // mouth too (CA-12d), what it is under the dry bed and what the valley falls from a cell to the next add up
        // to no more than two neighbouring cells may differ by.
        private double MouthSill()
        {
            var bank = CellM * Tangent(data.River.MaxCrossingBankSlopeDeg);
            var fall = CellM * (skeleton.ElevationAt(0) - skeleton.ElevationAt(1));
            var depth = Math.Max(Math.Min(MouthSlopeShare * bank, (MouthRoundingShare * bank) - fall), 0);
            return Math.Max(data.River.ChannelDepthM - depth, 0);
        }

        // The depth under the surface where that falls enough; elsewhere the least fall, over the mouth sill.
        private double[] Beds(double abscissa, int side, double from, double mouth, int count)
        {
            var sill = MouthSill();
            var step = (from - mouth) / (count - 1);
            var slope = data.Landforms.MinWadiGradient;
            var ground = skeleton.ElevationAt(abscissa);
            var beds = new double[count];
            var depth = data.Landforms.WadiDepthM;
            for (var i = 0; i < count; i++)
            {
                var distance = from - (i * step);
                var onSide = distance >= 0 ? side : -side;
                var sample = profile.At(new Projection(Math.Abs(distance), abscissa, onSide > 0));
                depth = sample.Form == ValleyForm.Scarp
                    ? section.ScarpCut(0, sample.CrossSlope)
                    : Math.Min(data.Landforms.WadiDepthM, depth + (DepthRecovery * step));
                var wanted = Math.Max(sample.Height - ground - depth, sill + (slope * (count - 1 - i) * step));
                beds[i] = i == 0 ? wanted : Math.Min(beds[i - 1] - (slope * step), wanted);
            }

            return beds;
        }
    }
}
