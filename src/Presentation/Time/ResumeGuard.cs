using System;

namespace TheGrass.Presentation.Time;

/// <summary>
/// The guard against the reflex of resuming right after an automatic pause (partida/tiempo, rule 9). It goes by
/// time, not by state.
/// </summary>
public sealed class ResumeGuard
{
    public ResumeGuard(TimeSettings settings) => throw new NotImplementedException();

    /// <summary>An automatic pause is published.</summary>
    /// <param name="effect">Instant at which the stretch of the pausing step ended.</param>
    /// <param name="frame">Instant of the frame in which the pause is seen.</param>
    /// <param name="late">The pause is seen later than the first frame after <paramref name="effect"/>.</param>
    public void Open(TimeSpan effect, TimeSpan frame, bool late) => throw new NotImplementedException();

    /// <summary>Asked only about an input that would resume.</summary>
    /// <returns>True if it must not act; the notice is then shown.</returns>
    public bool Blocks(TimeInput input, TimeSpan frame) => throw new NotImplementedException();

    /// <returns>True while the indicator must say why the key did not resume.</returns>
    public bool IsNoticeVisible(TimeSpan now) => throw new NotImplementedException();
}
