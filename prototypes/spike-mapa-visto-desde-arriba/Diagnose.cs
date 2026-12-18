using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.World.Terrain;

// Throwaway diagnosis of the relief (2026-12-19): raw heights, slope, laplacian, forms and corrections.
// usage: MapaCenital <repo root> <capture prefix> diagnose
internal static class Diagnose
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private const double CellM = 2;

    public static void Run(string root, string capturePrefix)
    {
        var here = Path.Combine(root, "prototypes", "spike-mapa-visto-desde-arriba");
        var dataDir = Path.Combine(root, "data");
        var noNoise = Variant(dataDir, here, "tmp-data-sin-ruido",
            ("tec_noise_floodplain_height_m", "0"), ("tec_noise_hillside_foot_height_m", "0"),
            ("tec_noise_plateau_height_m", "0"), ("tec_noise_fine_height_m", "0"));
        var noFine = Variant(dataDir, here, "tmp-data-sin-fino", ("tec_noise_fine_height_m", "0"));

        var baseMap = Analyse("semilla 1", dataDir, "1", capturePrefix, images: true);
        var bare = Analyse("semilla 1 sin ruido", noNoise, "1", capturePrefix + "-sin-ruido", images: true);
        Analyse("semilla 1 sin ruido fino", noFine, "1", null, images: false);
        foreach (var seed in new[] { "2", "3", "4" })
        {
            Analyse($"semilla {seed}", dataDir, seed, null, images: false);
        }

        // What the noise adds, cell by cell, on the free ground (before the drainage fills it).
        var added = new List<double>();
        for (var i = 0; i < baseMap.Raw.Length; i++)
        {
            if (baseMap.Forms[i] is ValleyForm.Plateau or ValleyForm.Hillside) added.Add(baseMap.Raw[i] - bare.Raw[i]);
        }

        added.Sort();
        Console.WriteLine($"noise offset on hillside+plateau: min={added[0]:F2} p1={P(added, 1):F2} p50={P(added, 50):F2} p99={P(added, 99):F2} max={added[^1]:F2}");

        Directory.Delete(noNoise, true);
        Directory.Delete(noFine, true);
    }

    private sealed record Result(double[] Final, double[] Raw, ValleyForm[] Forms);

    private static Result Analyse(string label, string dataDir, string seed, string? prefix, bool images)
    {
        var content = BaseGameContent.Load(dataDir);
        var table = (IContentTable<MapGenerationData>)content.Tables[MapGenerationBinding.Name];
        var size = table.Get(table.IdOf(MapGenerationBinding.Name)).River.MapSizeM;
        var valley = SessionValley.Generate(
            new ValleyRequest(content, TheGrass.Presentation.Input.SeedText.Normalise(seed), size, GameSession.ValidatePurposes()),
            null, default);
        var terrain = valley.Terrain;
        var side = terrain.Shape.WidthCells;
        var final = terrain.Surface.ToArray().Select(h => h / (double)Elevation.UnitsPerMetre).ToArray();

        var vc = Get(valley.Map, "Content")!;
        var relief = Get(vc, "Relief")!;
        var forms = (ValleyForm[])Get(relief, "Forms")!;
        var raised = new double[final.Length];
        var kinds = new Dictionary<string, (int Cells, double Sum, double Max)>();
        foreach (var row in (IEnumerable)Get(relief, "Corrections")!)
        {
            var cell = (int)Get(row, "Cell")!;
            var delta = (int)Get(row, "Delta")! / 10000.0;
            var kind = Get(row, "Kind")!.ToString()!;
            kinds.TryGetValue(kind, out var k);
            kinds[kind] = (k.Cells + 1, k.Sum + delta, Math.Max(k.Max, delta));
            if (kind is "Drainage" or "Outcrop") raised[cell] += delta;
        }

        var raw = final.Select((h, i) => h - raised[i]).ToArray();
        var skeleton = Get(vc, "Skeleton")!;
        var length = (double)Get(Get(Get(skeleton, "Axis")!, "Line")!, "Length")!;
        var elevation = skeleton.GetType().GetMethod("ElevationAt")!;
        var top = (double)elevation.Invoke(skeleton, [0.0])!;
        var bottom = (double)elevation.Invoke(skeleton, [length])!;

        var slope = new double[final.Length];
        var lap = new double[final.Length];
        for (var y = 1; y < side - 1; y++)
            for (var x = 1; x < side - 1; x++)
            {
                var i = y * side + x;
                var dx = (final[i + 1] - final[i - 1]) / (2 * CellM);
                var dy = (final[i + side] - final[i - side]) / (2 * CellM);
                slope[i] = Math.Atan(Math.Sqrt(dx * dx + dy * dy)) * 180 / Math.PI;
                lap[i] = (final[i + 1] + final[i - 1] + final[i + side] + final[i - side] - 4 * final[i]) / (CellM * CellM);
            }

        var sorted = final.OrderBy(h => h).ToList();
        var slopes = slope.OrderBy(s => s).ToList();
        var maxAt = Array.IndexOf(final, sorted[^1]);
        Console.WriteLine($"== {label}: valley axis {length:F0} m, valley ground {bottom:F2}..{top:F2} m (fall {top - bottom:F2} m)");
        Console.WriteLine($"height min={sorted[0]:F2} p50={P(sorted, 50):F2} p90={P(sorted, 90):F2} p99={P(sorted, 99):F2} max={sorted[^1]:F2} at ({maxAt % side},{maxAt / side}) form={forms[maxAt]} raw={raw[maxAt]:F2}");
        Console.WriteLine($"raw max (before drainage)={raw.Max():F2}; slope p50={P(slopes, 50):F2} p99={P(slopes, 99):F2} p99.9={P(slopes, 99.9):F2} max={slopes[^1]:F2} deg; >20deg {slope.Count(s => s > 20) * 100.0 / slope.Length:F3} %");
        foreach (var g in forms.GroupBy(f => f).OrderBy(g => g.Key))
        {
            var cells = g.Select((_, n) => n).Count();
            var idx = Enumerable.Range(0, forms.Length).Where(i => forms[i] == g.Key).ToArray();
            var flat = idx.Count(i => slope[i] < 0.5) * 100.0 / idx.Length;
            var filled = idx.Count(i => raised[i] > 0) * 100.0 / idx.Length;
            Console.WriteLine($"  form {g.Key,-16} {idx.Length * 100.0 / forms.Length,6:F2} %  h {idx.Min(i => final[i]),6:F2}..{idx.Max(i => final[i]),6:F2}  flat(<0.5deg) {flat,5:F1} %  filled {filled,5:F1} %");
        }

        foreach (var (kind, k) in kinds) Console.WriteLine($"  correction {kind}: cells={k.Cells} mean={(k.Cells == 0 ? 0 : k.Sum / k.Cells):F2} max={k.Max:F2} m");
        Periodicity(lap, forms, side);
        Wadis(skeleton);
        if (images && prefix is not null) Paint(prefix, side, slope, lap, forms, raised);
        return new Result(final, raw, forms);
    }

    // Does |laplacian| on the free ground peak on any lattice or chunk line? Ratio of the mean on the lines to the mean.
    private static void Periodicity(double[] lap, ValleyForm[] forms, int side)
    {
        foreach (var period in new[] { 4, 8, 16, 32, 64, 256 })
        {
            double onX = 0, onY = 0, all = 0;
            int nX = 0, nY = 0, n = 0;
            for (var y = 1; y < side - 1; y++)
                for (var x = 1; x < side - 1; x++)
                {
                    var i = y * side + x;
                    if (forms[i] != ValleyForm.Plateau) continue;
                    var a = Math.Abs(lap[i]);
                    all += a; n++;
                    if (x % period == 0) { onX += a; nX++; }
                    if (y % period == 0) { onY += a; nY++; }
                }

            Console.WriteLine($"  plateau |lap| on columns%{period}=0: x{onX / nX / (all / n):F3}  rows: x{onY / nY / (all / n):F3}");
        }
    }

    private static void Wadis(object skeleton)
    {
        var streams = (IEnumerable)Get(Get(skeleton, "Wadis")!, "Streams")!;
        var n = 0;
        foreach (var s in streams)
        {
            var line = Get(s, "Line")!;
            var count = (int)Get(line, "Count")!;
            var item = line.GetType().GetProperty("Item", Any)!;
            var head = item.GetValue(line, [0])!;
            var mouth = item.GetValue(line, [count - 1])!;
            double X(object p) => (double)Get(p, "X")!;
            double Z(object p) => (double)Get(p, "Z")!;
            var angle = Math.Atan2(X(mouth) - X(head), Z(mouth) - Z(head)) * 180 / Math.PI;
            Console.WriteLine($"  wadi {n++}: head ({X(head) / CellM:F0},{Z(head) / CellM:F0}) mouth ({X(mouth) / CellM:F0},{Z(mouth) / CellM:F0}) length {(double)Get(line, "Length")!:F0} m, {count} points, angle from image vertical {angle:F1} deg");
        }
    }

    private static void Paint(string prefix, int side, double[] slope, double[] lap, ValleyForm[] forms, double[] raised)
    {
        var a = new byte[side * side * 3];
        var b = new byte[side * side * 3];
        var c = new byte[side * side * 3];
        for (var i = 0; i < side * side; i++)
        {
            var s = (byte)Math.Clamp(slope[i] / 25 * 255, 0, 255);
            Set(a, i, slope[i] > 20 ? ((byte)255, (byte)0, (byte)0) : (s, s, s));
            var l = (byte)Math.Clamp(128 + lap[i] * 400, 0, 255);
            Set(b, i, (l, l, l));
            var g = (byte)(s / 2 + 40);
            var mark = forms[i] switch
            {
                ValleyForm.Wadi => ((byte)255, (byte)40, (byte)40),
                ValleyForm.Scarp => ((byte)255, (byte)220, (byte)0),
                ValleyForm.Channel or ValleyForm.Pond or ValleyForm.PondConnection => ((byte)60, (byte)120, (byte)255),
                ValleyForm.Hillside => ((byte)(g / 2), (byte)(g + 60), (byte)(g / 2)),
                _ when raised[i] > 0 => ((byte)(g / 2), (byte)(g / 2), (byte)(g + 90)),
                _ => (g, g, g),
            };
            Set(c, i, mark);
        }

        Png.Write($"{prefix}-pendiente.png", a, side, side);
        Png.Write($"{prefix}-laplaciano.png", b, side, side);
        Png.Write($"{prefix}-formas.png", c, side, side);
        Console.WriteLine($"  written {prefix}-pendiente/-laplaciano/-formas.png");
    }

    private static void Set(byte[] rgb, int i, (byte R, byte G, byte B) v)
    {
        rgb[i * 3] = v.R; rgb[i * 3 + 1] = v.G; rgb[i * 3 + 2] = v.B;
    }

    private static string Variant(string dataDir, string here, string name, params (string Key, string Value)[] overrides)
    {
        var target = Path.Combine(here, name);
        if (Directory.Exists(target)) Directory.Delete(target, true);
        foreach (var file in Directory.EnumerateFiles(dataDir, "*", SearchOption.AllDirectories))
        {
            var to = Path.Combine(target, Path.GetRelativePath(dataDir, file));
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(file, to);
        }

        var path = Path.Combine(target, "world", "map_generation", "map_generation.jsonc");
        var text = File.ReadAllText(path);
        foreach (var (key, value) in overrides)
        {
            text = Regex.Replace(text, $"\"{key}\":\\s*[0-9.]+", $"\"{key}\": {value}");
        }

        File.WriteAllText(path, text);
        return target;
    }

    private static double P(List<double> sorted, double pct) => sorted[(int)Math.Min(sorted.Count - 1, pct / 100 * sorted.Count)];

    private static object? Get(object o, string name) => o.GetType().GetProperty(name, Any)?.GetValue(o);
}
