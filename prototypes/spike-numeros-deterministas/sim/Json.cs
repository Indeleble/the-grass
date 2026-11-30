// SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1
using System.Text.Json;

namespace Base;

/// <summary>Loads typed parameters from JSON. Unknown keys (e.g. "_nota") are ignored. Design values live in the JSON, not in the code.</summary>
public static class Json
{
    private static readonly JsonSerializerOptions Opt = new() { IncludeFields = false, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    public static T Load<T>(string path) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(path), Opt) ?? throw new InvalidDataException(path);

    /// <summary>Path next to the executable, overridable with --name on the command line.</summary>
    public static string Path_(Args a, string argName, string fileName) =>
        a.Str(argName, Path.Combine(AppContext.BaseDirectory, fileName));
}
