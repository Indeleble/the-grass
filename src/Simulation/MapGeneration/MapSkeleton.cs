using System;
using System.Collections.Generic;
using System.Threading;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The roll purposes of the generator (ADR-0009 D6): one per phase and use.</summary>
public sealed class MapGenRollPurposes
{
    public const string AxisId = "mapgen.axis";
    public const string ChannelId = "mapgen.channel";
    public const string MeandersId = "mapgen.meanders";
    public const string WadisId = "mapgen.wadis";
    public const string NoiseId = "mapgen.noise";
    public const string OutcropsId = "mapgen.outcrops";
    public const string StarterPlantsId = "mapgen.starter_plants";
    public const string PricklyPearsId = "mapgen.prickly_pears";
    public const string RiparianId = "mapgen.riparian";
    public const string ScatteredId = "mapgen.scattered";

    public MapGenRollPurposes(RollPurposeRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ForAxis = registry.Get(AxisId);
        ForChannel = registry.Get(ChannelId);
        ForMeanders = registry.Get(MeandersId);
        ForWadis = registry.Get(WadisId);
        ForNoise = registry.Get(NoiseId);
        ForOutcrops = registry.Get(OutcropsId);
        ForStarterPlants = registry.Get(StarterPlantsId);
        ForPricklyPears = registry.Get(PricklyPearsId);
        ForRiparian = registry.Get(RiparianId);
        ForScattered = registry.Get(ScatteredId);
    }

    /// <summary>What the game declares to the registry.</summary>
    public static IReadOnlyList<string> TextIds { get; } =
    [
        AxisId, ChannelId, MeandersId, WadisId, NoiseId, OutcropsId, StarterPlantsId, PricklyPearsId, RiparianId,
        ScatteredId,
    ];

    internal RollPurpose ForAxis { get; }

    internal RollPurpose ForChannel { get; }

    internal RollPurpose ForMeanders { get; }

    internal RollPurpose ForWadis { get; }

    internal RollPurpose ForNoise { get; }

    internal RollPurpose ForOutcrops { get; }

    internal RollPurpose ForStarterPlants { get; }

    internal RollPurpose ForPricklyPears { get; }

    internal RollPurpose ForRiparian { get; }

    internal RollPurpose ForScattered { get; }
}

/// <summary>The rolls of one purpose. The words of the key are the piece and the quantity.</summary>
internal readonly record struct Rolls(KeyedRandom Random, RollPurpose Purpose)
{
    public double Uniform(double min, double max, ulong a, ulong b = 0) =>
        min + ((max - min) * Distributions.Unit(Random.Bits(new RollKey(Purpose, a, b))));

    public ulong Below(ulong bound, ulong a, ulong b = 0) => Random.Below(new RollKey(Purpose, a, b), bound);

    public bool Coin(ulong a, ulong b = 0) => Below(2, a, b) == 0;
}

/// <summary>The rolls of the shapes of the old river.</summary>
internal readonly record struct LandformRolls(Rolls Meanders, Rolls Wadis);

/// <summary>The global pieces fixed before any relief (ADR-0009 D1, phase 1).</summary>
internal sealed class MapSkeleton
{
    private readonly double _exitElevationM;
    private readonly double _slope;

    private MapSkeleton(ValleyAxis axis, RiverChannel channel, double exitElevationM, double slope)
    {
        Axis = axis;
        Channel = channel;
        _exitElevationM = exitElevationM;
        _slope = slope;
    }

    public ValleyAxis Axis { get; }

    public RiverChannel Channel { get; }

    // The start zone is set by Build, once the height of the valley is known: its pieces need the profile.
    public StartPoint Start { get; private set; } = null!;

    public StartBench Bench { get; private set; } = null!;

    public StartPond Pond { get; private set; } = null!;

    public AbandonedMeanders Meanders { get; private set; } = null!;

    public DryStreams Wadis { get; private set; } = null!;

    /// <summary>Placed by the finishing, on the drained ground; the start one is the first.</summary>
    public IReadOnlyList<Outcrop> Outcrops { get; set; } = [];

    public static MapSkeleton Build(ValleyAxis axis, RiverChannel channel, MapGenerationData data, LandformRolls rolls)
    {
        // The exit is high enough for the pond and the meanders to stay above zero (V18).
        var landforms = data.Landforms;
        var exit = Math.Max(
            landforms.PondDepthM, landforms.MeanderDepthM - data.Valley.FloodplainHeightAboveChannelM);

        var skeleton = new MapSkeleton(axis, channel, exit, data.River.MinChannelGradient / SteepestRatio(channel));
        var profile = new ValleyProfile(skeleton, data);
        skeleton.Start = StartPoint.Find(axis, profile, data);
        skeleton.Bench = new StartBench(skeleton.Start.Centre, data.Start.StartFlatRadiusM);
        skeleton.Pond = StartPond.Build(axis, data, profile.OuterIsPositive);
        skeleton.Meanders = AbandonedMeanders.Place(profile, axis, data, rolls.Meanders);
        skeleton.Wadis = DryStreams.Place(skeleton, profile, data, rolls.Wadis);
        return skeleton;
    }

    /// <summary>Height of the valley at a distance along its axis; it falls towards the exit.</summary>
    public double ElevationAt(double abscissa) => _exitElevationM + (_slope * (Axis.Line.Length - abscissa));

    public double ChannelElevationAt(int index) => ElevationAt(Channel.ValleyAbscissaAt(index));

    // The least advance along the valley per metre of channel, over its steps: with the valley slope divided
    // by it, every step of the channel falls the minimum gradient, not just the mean (ADR-0009 D3).
    private static double SteepestRatio(RiverChannel channel)
    {
        var line = channel.Line;
        var least = 1.0;
        for (var i = 0; i + 1 < line.Count; i++)
        {
            var advance = channel.ValleyAbscissaAt(i + 1) - channel.ValleyAbscissaAt(i);
            least = Math.Min(least, advance / (line.ArcLengthAt(i + 1) - line.ArcLengthAt(i)));
        }

        return least;
    }
}

/// <param name="bankFlatWidthM">
/// The flat bank the channel keeps to the edge of the dry bed: "separacion_nodos_min_m" of logistics.
/// </param>
internal sealed class SkeletonStep(MapGenRollPurposes purposes, double bankFlatWidthM) : IMapGenerationStep
{
    public MapGenerationPhase Phase => MapGenerationPhase.Skeleton;

    public void Run(MapDraft draft, CancellationToken cancellation)
    {
        var data = draft.Request.Data;
        var random = new KeyedRandom(draft.Seed);
        var axis = ValleyAxis.Build(data, new Rolls(random, purposes.ForAxis));
        cancellation.ThrowIfCancellationRequested();
        var channel = RiverChannel.Build(
            axis, StartPond.ChannelData(data), bankFlatWidthM, new Rolls(random, purposes.ForChannel));
        var landforms = new LandformRolls(new Rolls(random, purposes.ForMeanders), new Rolls(random, purposes.ForWadis));
        draft.Skeleton = MapSkeleton.Build(axis, channel, data, landforms);
    }
}
