using System;

namespace TheGrass.Content;

/// <summary>How the parameters of world time are loaded from data/. Both members must be given to the loader.</summary>
public static class WorldTimeBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "tiempo";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "partida/tiempo/tiempo.jsonc";

    public static ParameterBinding Parameters => throw new NotImplementedException();

    /// <summary>The rules between the values that a schema cannot write.</summary>
    public static ICrossValidator Validator => throw new NotImplementedException();

    /// <summary>Reads a time of day written as «hh:mm», from 00:00 to 24:00, as exact seconds of world.</summary>
    public static bool TryParseTimeOfDay(string text, out int secondOfDay) => throw new NotImplementedException();
}
