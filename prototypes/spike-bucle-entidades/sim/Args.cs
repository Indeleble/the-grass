// SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1
using System.Globalization;

namespace Base;

/// <summary>Command line: first token is the command, then <c>--key value</c> pairs or <c>--flag</c>.</summary>
public sealed class Args
{
    private readonly Dictionary<string, string> _v = new();
    public string Command { get; }

    public Args(string[] a)
    {
        Command = a.Length > 0 && !a[0].StartsWith("--") ? a[0] : "help";
        for (int i = Command == "help" && a.Length > 0 && a[0].StartsWith("--") ? 0 : 1; i < a.Length; i++)
        {
            if (!a[i].StartsWith("--")) continue;
            string k = a[i][2..];
            string v = i + 1 < a.Length && !a[i + 1].StartsWith("--") ? a[++i] : "true";
            _v[k] = v;
        }
    }

    public bool Flag(string k) => _v.ContainsKey(k);
    public string Str(string k, string d) => _v.TryGetValue(k, out var s) ? s : d;
    public int Int(string k, int d) => _v.TryGetValue(k, out var s) ? int.Parse(s, CultureInfo.InvariantCulture) : d;
    public uint UInt(string k, uint d) => _v.TryGetValue(k, out var s) ? uint.Parse(s, CultureInfo.InvariantCulture) : d;
    public double Dbl(string k, double d) => _v.TryGetValue(k, out var s) ? double.Parse(s, CultureInfo.InvariantCulture) : d;
}
