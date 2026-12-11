using System;

namespace TheGrass.Presentation.Time;

/// <summary>
/// The guard against the reflex of resuming right after an automatic pause (partida/tiempo, rule 9). It goes by
/// time, not by state.
/// </summary>
public sealed class ResumeGuard
{
    private readonly TimeSpan _guard;
    private readonly TimeSpan _notice;

    private TimeSpan _until;
    private TimeSpan? _seenIn;
    private TimeSpan _noticeUntil;

    public ResumeGuard(TimeSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _guard = TimeSpan.FromMilliseconds(settings.ResumeGuardMs);
        _notice = TimeSpan.FromTicks(settings.GuardNoticeSeconds.FloorOf(TimeSpan.TicksPerSecond));
    }

    /// <summary>An automatic pause is published.</summary>
    /// <param name="effect">Instant at which the stretch of the pausing step ended.</param>
    /// <param name="frame">Instant of the frame in which the pause is seen.</param>
    /// <param name="late">The pause is seen later than the first frame after <paramref name="effect"/>.</param>
    public void Open(TimeSpan effect, TimeSpan frame, bool late)
    {
        _until = (late ? frame : effect) + _guard;
        _seenIn = frame;
    }

    /// <summary>Asked only about an input that would resume.</summary>
    /// <returns>True if it must not act; the notice is then shown.</returns>
    public bool Blocks(TimeInput input, TimeSpan frame)
    {
        // The frame that shows the pause counts as inside, whenever the key went down; a guard of 0 is no guard.
        var inside = input.At < _until || (_guard > TimeSpan.Zero && frame == _seenIn);
        if (input.FromPointer || !inside)
        {
            return false;
        }

        _noticeUntil = input.At + _notice;
        return true;
    }

    /// <returns>True while the indicator must say why the key did not resume.</returns>
    public bool IsNoticeVisible(TimeSpan now) => now < _noticeUntil;
}
