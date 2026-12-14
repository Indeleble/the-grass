using System;
using TheGrass.Content;
using TheGrass.Presentation.Time;

namespace TheGrass.Game;

/// <summary>Gathers the time data of the presentation and validates it at start-up. No engine types: tests compile this file.</summary>
public static class TimeSettingsBootstrap
{
    /// <exception cref="ContentLoadException">The time data is out of range.</exception>
    public static TimeSettings Settings(LoadedContent loaded) => throw new NotImplementedException();
}
