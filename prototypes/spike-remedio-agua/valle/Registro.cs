// SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1
using System.Diagnostics;
using System.Globalization;

namespace Base;

/// <summary>Console + file log with the machine header. Output goes to resultados/&lt;date&gt;-&lt;name&gt;.txt unless --out is given.</summary>
public sealed class Registro : IDisposable
{
    private readonly StreamWriter? _file;

    public Registro(Args a, string commandName)
    {
        string outPath = a.Str("out", "");
        if (outPath.Length == 0 && !a.Flag("no-file"))
            // The date is harness metadata for the file name, never simulation input.
            outPath = Path.Combine("resultados", $"{DateTime.Now:yyyy-MM-dd}-{commandName}.txt");
        if (outPath.Length > 0)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
            _file = new StreamWriter(outPath, false);
        }
        Line($"# {commandName} {string.Join(' ', Environment.GetCommandLineArgs().Skip(1))}");
        Line($"# {DateTime.Now:yyyy-MM-dd HH:mm} {Machine()}");
    }

    public static string Machine() =>
        $"logical_processors={Environment.ProcessorCount} runtime={Environment.Version} os={Environment.OSVersion.Platform} " +
        $"server_gc={System.Runtime.GCSettings.IsServerGC} gc_latency={System.Runtime.GCSettings.LatencyMode} " +
        $"affinity=0x{Process.GetCurrentProcess().ProcessorAffinity.ToInt64():X} 64bit={Environment.Is64BitProcess}";

    public void Line(string s)
    {
        Console.WriteLine(s);
        _file?.WriteLine(s);
        _file?.Flush();
    }

    public static string F(double v, string fmt = "0.###") => v.ToString(fmt, CultureInfo.InvariantCulture);

    public void Dispose() => _file?.Dispose();
}
