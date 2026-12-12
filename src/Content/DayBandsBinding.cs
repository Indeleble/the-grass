using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Content;

/// <summary>A day band of world time, [start, end), and how much real time its hours take at 1x.</summary>
public sealed record DayBand(int StartSecondOfDay, int EndSecondOfDay, Ratio Weight);

/// <summary>How the day bands are loaded from data/.</summary>
public static class DayBandsBinding
{
    /// <summary>The name of the table and of the list that holds its entries.</summary>
    public const string Name = "day_bands";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "game/time/day_bands.jsonc";

    public static TableBinding Table => throw new NotImplementedException();

    public static ICrossValidator Validator => throw new NotImplementedException();
}
