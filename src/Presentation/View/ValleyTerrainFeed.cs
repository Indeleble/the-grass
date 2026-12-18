using System;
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

    /// <summary>States the interest of the valley: the whole replica once, and no layer or region of a tool.</summary>
    public ValleyTerrainFeed(ISimulationView view, ViewMirror mirror, ITerrainDraw draw)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(mirror);
        ArgumentNullException.ThrowIfNull(draw);
        (_view, _mirror, _draw) = (view, mirror, draw);
        view.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
    }

    /// <summary>True once the terrain has been built from the full snapshot.</summary>
    public bool Built { get; private set; }

    /// <summary>Takes what is ready, then builds the terrain if its snapshot has arrived, or uploads the frame's batch.</summary>
    /// <returns>How many chunks went up this frame.</returns>
    public int Frame(in UploadFocus focus)
    {
        var snapshotArrived = TakeEverythingReady();
        if (snapshotArrived && !Built)
        {
            _draw.UploadSnapshot();
            Built = true;
        }

        return Built ? _draw.UploadFrame(in focus) : 0;
    }

    private bool TakeEverythingReady()
    {
        var snapshotArrived = false;
        while (_view.TryTakeNext(out var publication))
        {
            try
            {
                _mirror.Apply(publication);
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
}
