using System;

namespace TheGrass.Presentation.Time;

/// <summary>The injected real clock (ADR-0002 D8): time elapsed since any fixed instant, never going back.</summary>
public interface IRealTimeSource
{
    TimeSpan Now { get; }
}
