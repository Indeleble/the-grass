using System;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>Where the replica of the relief is drawn: the engine side of the valley, behind an interface.</summary>
public interface ITerrainDraw
{
    /// <summary>Draws the whole replica, outside the cap of a frame; called once, after the full snapshot is applied.</summary>
    void UploadSnapshot();

    /// <summary>Sends the capped batch of one frame.</summary>
    /// <returns>How many chunks went up.</returns>
    int UploadFrame(in UploadFocus focus);

    /// <summary>Queues a chunk to go up again, with the caps of the others, though the replica has not changed.</summary>
    void Redraw(int chunk);
}

/// <summary>Who else, besides the drawn terrain, takes what the valley takes. Each one is optional.</summary>
public readonly record struct ValleyConsumers
{
    public WaterCeilingMirror? Water { get; init; }

    public ValleyRoadField? Roads { get; init; }

    public BuiltWalls? Walls { get; init; }

    public GreeneryFeed? Greenery { get; init; }

    public ValleyDug? Dug { get; init; }

    public ValleyDitches? Ditches { get; init; }
}

/// <summary>
/// What the valley does with the publications once per frame: takes them, applies them to the replica, gives each
/// one back and keeps the drawn terrain up to date. It has no engine types: the view only calls it.
/// </summary>
public sealed class ValleyTerrainFeed
{
    private readonly ISimulationView _view;
    private readonly ViewMirror _mirror;
    private readonly ITerrainDraw _draw;
    private readonly ValleyConsumers _consumers;

    /// <summary>States the interest of the valley: the whole replica once, and no layer or region of a tool.</summary>
    public ValleyTerrainFeed(
        ISimulationView view, ViewMirror mirror, ITerrainDraw draw, ValleyConsumers consumers = default)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(mirror);
        ArgumentNullException.ThrowIfNull(draw);
        (_view, _mirror, _draw, _consumers) = (view, mirror, draw, consumers);
        // Before anything is applied, so no change of grass is missed; Frame drops what the build has already drawn.
        if (consumers.Greenery is { } greenery)
        {
            mirror.ChunkApplied += greenery.OnChunkApplied;
        }

        // For the same reason as the grass: no change of the ground around a trench is missed.
        if (consumers.Dug is { } dug)
        {
            mirror.ChunkApplied += dug.OnChunkApplied;
        }

        // And none of those a ribbon of water reads.
        if (consumers.Ditches is { } ditches)
        {
            mirror.ChunkApplied += ditches.OnChunkApplied;
        }

        view.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
    }

    // Universal unit conversion, and the side of a published chunk (ADR-0008 D5, technical).
    private const int MillimetresPerMetre = 1_000;
    private const int PublishedChunkSideCells = 16;

    // The ids of the layers as the simulation publishes them: the view may not name its types
    // (ArchitectureTests), so tests hold them equal to TerrainViewLayers and VegetationViewLayers.
    internal static readonly LayerId ReliefLayer = new(1);
    internal static readonly LayerId SubstrateLayer = new(2);
    private static readonly LayerId GrassGreenLayer = new(8);
    private static readonly LayerId GrassDryLayer = new(9);

    /// <returns>The layout of the square map that the game draws, from the side of its map in metres.</returns>
    public static TerrainHeightLayout LayoutOf(int mapSizeM)
    {
        var cells = mapSizeM * MillimetresPerMetre / GridResolve.CellSizeMm;
        return new TerrainHeightLayout(
            cells, cells, PublishedChunkSideCells, (float)GridResolve.CellSizeMm / MillimetresPerMetre);
    }

    /// <returns>The replica of what the valley draws: the relief, which comes out too, and the substrate.</returns>
    public static ViewMirror NewMirror(TerrainHeightLayout layout, out MirrorLayer<int> relief) =>
        NewMirror(layout, out relief, out _);

    /// <returns>The replica of what the valley draws, with its relief and its substrate, which come out too.</returns>
    public static ViewMirror NewMirror(
        TerrainHeightLayout layout, out MirrorLayer<int> relief, out MirrorLayer<byte> substrate) =>
        NewMirror(layout, out relief, out substrate, out _);

    /// <returns>The replica of what the valley draws, with its relief, its substrate and its grass.</returns>
    public static ViewMirror NewMirror(
        TerrainHeightLayout layout, out MirrorLayer<int> relief, out MirrorLayer<byte> substrate,
        out GreeneryReplica greenery)
    {
        var chunks = (layout.WidthCells / layout.ChunkSideCells) * (layout.HeightCells / layout.ChunkSideCells);
        relief = new MirrorLayer<int>(ReliefLayer, chunks);
        substrate = new MirrorLayer<byte>(SubstrateLayer, chunks);
        greenery = new(
            new MirrorLayer<byte>(GrassGreenLayer, chunks), new MirrorLayer<byte>(GrassDryLayer, chunks));
        return new ViewMirror(relief, substrate, greenery.Green, greenery.Dry);
    }

    /// <summary>True once the terrain has been built from the full snapshot.</summary>
    public bool Built { get; private set; }

    /// <summary>Takes what is ready, then builds the terrain if its snapshot has arrived, or uploads the frame's batch.</summary>
    /// <returns>How many chunks of terrain went up this frame, without the tiles of the roads or the grass.</returns>
    public int Frame(in UploadFocus focus)
    {
        var snapshotArrived = TakeEverythingReady();
        if (snapshotArrived && !Built)
        {
            _draw.UploadSnapshot();
            // Applied and built in this same call: what the snapshot queued is on the card already (story 032c).
            _consumers.Greenery?.Clear();
            Built = true;
        }

        if (!Built)
        {
            return 0;
        }

        _consumers.Roads?.UploadFrame();
        // Before the uploads of ground and grass, which read what it draws.
        RedrawWhatWasDug();
        _consumers.Ditches?.Frame();
        var uploaded = _draw.UploadFrame(in focus);
        _consumers.Greenery?.UploadFrame(in focus);
        return uploaded;
    }

    private void RedrawWhatWasDug()
    {
        if (_consumers.Dug is not { } dug)
        {
            return;
        }

        var chunks = dug.Frame();
        for (var i = 0; i < chunks.Count; i++)
        {
            _draw.Redraw(chunks[i]);
            _consumers.Greenery?.OnChunkApplied(GrassGreenLayer, chunks[i]);
        }
    }

    private bool TakeEverythingReady()
    {
        var snapshotArrived = false;
        while (_view.TryTakeNext(out var publication))
        {
            try
            {
                _mirror.Apply(publication);
                _consumers.Water?.Apply(publication);
                _consumers.Walls?.Apply(publication);
                _consumers.Dug?.Take(publication);
                // After the replica has its relief, which the ribbons read.
                _consumers.Ditches?.Apply(publication);
                TakeRoads(publication);
                snapshotArrived |= publication.Shared<FullSnapshot>().Length > 0;
            }
            finally
            {
                // The valley does not interpolate: nothing of the publication is kept.
                _view.Release(publication);
            }
        }

        return snapshotArrived;
    }

    // A merged publication carries only what its newest step shared, so there is one network at most.
    private void TakeRoads(StepPublication publication)
    {
        var networks = publication.Shared<PublishedRoadNetwork>();
        if (networks.Length > 0)
        {
            _consumers.Roads?.Take(networks[^1]);
        }
    }
}
