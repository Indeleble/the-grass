using System;
using System.IO;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Session;

/// <summary>
/// What the final screen shows (partida/inicio-y-fin, rule 12): facts of the game, with no score. It is built once,
/// when the game finishes, and saved as it is: nothing in it is recomputed on load.
/// </summary>
public sealed record GameSummary
{
    private readonly string _seed = string.Empty;
    private readonly int _mapSizeM;
    private readonly long _daysLived;
    private readonly int _peakPopulation;
    private readonly int _born;
    private readonly int _dead;
    private readonly string _lastSettlerName = string.Empty;
    private readonly int _lastSettlerAgeYears;

    public required string Seed { get => _seed; init => _seed = NotBlank(value); }

    public required int MapSizeM
    {
        get => _mapSizeM;
        init
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            _mapSizeM = value;
        }
    }

    public required WorldDate ExtinctionDate { get; init; }

    public required long DaysLived { get => _daysLived; init => _daysLived = NotNegative(value); }

    public required int PeakPopulation { get => _peakPopulation; init => _peakPopulation = (int)NotNegative(value); }

    /// <summary>Born during the game, founders aside.</summary>
    public required int Born { get => _born; init => _born = (int)NotNegative(value); }

    /// <summary>Deceased, founders included.</summary>
    public required int Dead { get => _dead; init => _dead = (int)NotNegative(value); }

    public required string LastSettlerName
    {
        get => _lastSettlerName;
        init => _lastSettlerName = NotBlank(value);
    }

    public required int LastSettlerAgeYears
    {
        get => _lastSettlerAgeYears;
        init => _lastSettlerAgeYears = (int)NotNegative(value);
    }

    internal void Write(ICanonicalWriter writer)
    {
        writer.Write(Seed);
        writer.Write(MapSizeM);
        writer.Write(ExtinctionDate.Year);
        writer.Write((byte)ExtinctionDate.Season);
        writer.Write(ExtinctionDate.Day);
        writer.Write(ExtinctionDate.SecondOfDay);
        writer.Write(DaysLived);
        writer.Write(PeakPopulation);
        writer.Write(Born);
        writer.Write(Dead);
        writer.Write(LastSettlerName);
        writer.Write(LastSettlerAgeYears);
    }

    /// <summary>Reads what <see cref="Write"/> wrote; throws <see cref="InvalidDataException"/> on a bad value.</summary>
    internal static GameSummary Read(ICanonicalReader reader)
    {
        try
        {
            return new GameSummary
            {
                Seed = reader.ReadString(),
                MapSizeM = reader.ReadInt32(),
                ExtinctionDate = ReadDate(reader),
                DaysLived = reader.ReadInt64(),
                PeakPopulation = reader.ReadInt32(),
                Born = reader.ReadInt32(),
                Dead = reader.ReadInt32(),
                LastSettlerName = reader.ReadString(),
                LastSettlerAgeYears = reader.ReadInt32(),
            };
        }
        catch (ArgumentException error)
        {
            throw new InvalidDataException($"The saved game summary is not valid: {error.Message}", error);
        }
    }

    private static WorldDate ReadDate(ICanonicalReader reader)
    {
        // A day has 86 400 seconds: a universal constant.
        const int secondsPerDay = 86_400;

        var year = reader.ReadInt64();
        var season = (Season)reader.ReadByte();
        var day = reader.ReadInt32();
        var secondOfDay = reader.ReadInt32();
        if (year < 1 || !Enum.IsDefined(season) || day < 1 || secondOfDay is < 0 or >= secondsPerDay)
        {
            throw new InvalidDataException("The saved game summary has an impossible extinction date.");
        }

        return new WorldDate(year - 1, season, day - 1, secondOfDay);
    }

    private static long NotNegative(long value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        return value;
    }

    private static string NotBlank(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        return value;
    }
}
