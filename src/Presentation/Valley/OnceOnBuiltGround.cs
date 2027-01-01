using System;

namespace TheGrass.Presentation.Valley;

/// <summary>Something that needs the built ground and is done once: asked every frame, it waits for it.</summary>
public sealed class OnceOnBuiltGround(Action connect)
{
    /// <summary>Whether it is still to be done.</summary>
    public bool IsAwaiting { get; private set; } = true;

    public void Frame(bool groundIsBuilt)
    {
        if (!groundIsBuilt || !IsAwaiting)
        {
            return;
        }

        // Done only once it has not thrown: else the next frame tries again.
        connect();
        IsAwaiting = false;
    }
}
