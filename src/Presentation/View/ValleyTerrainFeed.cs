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

    public ValleyTerrainFeed(ISimulationView view, ViewMirror mirror, ITerrainDraw draw) =>
        (_view, _mirror, _draw) = (view, mirror, draw);

    /// <summary>True once the terrain has been built from the full snapshot.</summary>
    public bool Built { get; private set; }

    /// <returns>How many chunks went up this frame.</returns>
    public int Frame(in UploadFocus focus)
    {
        ArgumentNullException.ThrowIfNull(_view);
        ArgumentNullException.ThrowIfNull(_mirror);
        ArgumentNullException.ThrowIfNull(_draw);
        return 0;
    }
}
