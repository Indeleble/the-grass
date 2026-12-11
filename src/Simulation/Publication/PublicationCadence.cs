using System;

namespace TheGrass.Simulation.Publication;

/// <summary>How often a datum changes, as its owner declares it in the data (ADR-0010 D4).</summary>
public enum PublicationCadence
{
    /// <summary>Not declared: nothing can be published with it.</summary>
    None = 0,

    Daily = 1,

    PerStep = 2,
}

/// <summary>The cadences as the data writes them. Owners parse them once, when they load.</summary>
public static class PublicationCadences
{
    public static PublicationCadence Parse(string text) => throw new NotImplementedException();
}

/// <summary>A datum of an owner that can be published in either form.</summary>
public interface ICadencedDatum<out TSnapshot>
    where TSnapshot : SharedSnapshot
{
    /// <summary>The immutable object of the day, built by the owner once a day.</summary>
    TSnapshot DailySnapshot { get; }

    /// <summary>Copies its rows, or its dirty chunks, into the publication of the step.</summary>
    void CopyTo(PublicationWriter writer);
}
