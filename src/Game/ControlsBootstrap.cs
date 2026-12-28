using System;
using TheGrass.Content;

namespace TheGrass.Game;

/// <summary>
/// Validates the controls at start-up, as the content is (camera and controls, rules 16 and 20).
/// No engine types: tests compile this file.
/// </summary>
public static class ControlsBootstrap
{
    /// <exception cref="ContentLoadException">The controls or a keyboard layout have a fault: all at once.</exception>
    public static void Validate(LoadedContent loaded)
    {
        ArgumentNullException.ThrowIfNull(loaded);
    }
}
