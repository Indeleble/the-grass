namespace TheGrass.ModApi;

/// <summary>What a mod can subscribe to. On a step that closes a day they are delivered in this order.</summary>
public enum Announcement
{
    Step,
    DayClosed,
    SeasonClosed,
    YearClosed,
}

/// <summary>One announcement. <paramref name="Step"/> is the number of the step it happens on.</summary>
/// <param name="Subject">
/// What closes: the number of the day for <see cref="Announcement.DayClosed"/>, the season (0 for spring to 3 for
/// winter) for <see cref="Announcement.SeasonClosed"/>, the year for <see cref="Announcement.YearClosed"/>, and 0
/// for <see cref="Announcement.Step"/>.
/// </param>
public readonly record struct AnnouncementInfo(Announcement Kind, long Step, long Subject);

/// <summary>The world time. During an announcement, the date is the one the step started with.</summary>
public interface ITimeReader
{
    /// <summary>Steps of the game, the one being run included once its daily work starts.</summary>
    long CurrentStep { get; }

    /// <summary>Days of the calendar since the start of the game, counted from 1.</summary>
    long Day { get; }

    /// <summary>World seconds of one step.</summary>
    int WorldStepSeconds { get; }

    /// <summary>Most steps that one real second may ask for.</summary>
    int MaxStepsPerSecond { get; }
}
