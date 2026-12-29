using System;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>
/// Keeps the drawn terrain up to date with the relief replica: listens to what the replica takes and, once per frame,
/// sends the capped batch to the view. No rules here; the batching lives in <see cref="TerrainUploadPump"/>.
/// </summary>
public sealed class TerrainUploader : IDisposable
{
    private readonly ITerrainView _view;
    private readonly ViewMirror _mirror;
    private readonly TerrainBuildSource _source;
    private readonly TerrainUploadPump _pump;

    /// <param name="limits">The two caps, already loaded from the presentation data (ADR-0029 D1).</param>
    /// <param name="drawn">What is drawn instead of the replica; none draws it as it is.</param>
    public TerrainUploader(
        ITerrainView view, ViewMirror mirror, TerrainBuildSource source, UploadLimits limits,
        IDrawnGround? drawn = null)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(mirror);
        ArgumentNullException.ThrowIfNull(source);
        (_view, _mirror, _source) = (view, mirror, source);
        Layout = UploadLayoutOf(source);
        // With a colour feed the pump sends the substrate in sight next to its heights (story 028b-2).
        _pump = source.Colours is { } colours
            ? new TerrainUploadPump(source.Relief, limits, Layout, colours)
            : new TerrainUploadPump(source.Relief, limits, Layout);
        _pump.Drawn = drawn;
        _mirror.ChunkApplied += _pump.OnChunkApplied;
    }

    /// <summary>The chunks and regions the uploads are scheduled over: the one place it is worked out from the source.</summary>
    public UploadLayout Layout { get; }

    /// <summary>
    /// Draws the whole replica, outside the cap: for a new game or a load, once the <c>FullSnapshot</c> has been applied
    /// and behind the loading screen. What the snapshot marked as changed goes up here and not again.
    /// </summary>
    public void UploadSnapshot()
    {
        _view.Build(_source);
        _pump.Clear();
    }

    /// <summary>Call once per frame, after the frame's publications have been applied to the replica.</summary>
    /// <returns>How many chunks went up.</returns>
    public int UploadFrame(in UploadFocus focus) => _pump.UploadFrame(in focus, _view);

    /// <summary>Queues a chunk to go up again, though the replica has not changed.</summary>
    public void Redraw(int chunk) => _pump.OnChunkApplied(_source.Relief.Id, chunk);

    public void Dispose() => _mirror.ChunkApplied -= _pump.OnChunkApplied;

    private static UploadLayout UploadLayoutOf(TerrainBuildSource source)
    {
        var chunkSide = source.Layout.ChunkSideCells;
        return new UploadLayout(
            source.Layout.WidthCells / chunkSide,
            source.Layout.HeightCells / chunkSide,
            source.RegionSizeCells / chunkSide,
            chunkSide * source.Layout.CellSideMetres);
    }
}
