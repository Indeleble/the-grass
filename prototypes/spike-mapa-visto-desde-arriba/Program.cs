using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using TheGrass.Content;
using TheGrass.Presentation.Input;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.World.Terrain;

// usage: MapaCenital <repo root> <output prefix without extension>
// Generates the valley of seed 1 through the public path of the game and paints it from above (throwaway).
var root = args[0];
var outputPrefix = args[1];
if (args.Length > 2 && args[2] == "diagnose")
{
    Diagnose.Run(root, outputPrefix);
    return;
}

var content = BaseGameContent.Load(Path.Combine(root, "data"));
var table = (IContentTable<MapGenerationData>)content.Tables[MapGenerationBinding.Name];
var size = table.Get(table.IdOf(MapGenerationBinding.Name)).River.MapSizeM;

var clock = Stopwatch.StartNew();
var valley = SessionValley.Generate(
    new ValleyRequest(content, SeedText.Normalise("1"), size, GameSession.ValidatePurposes()), null, default);
clock.Stop();
var terrain = valley.Terrain;
var side = terrain.Shape.WidthCells;
var heights = terrain.Surface.ToArray();
var metres = heights.Select(h => h / (double)Elevation.UnitsPerMetre).ToArray();
double min = metres.Min(), max = metres.Max();
var cellM = size / (double)side;

var colours = ReadColours(Path.Combine(root, "data/game/terrain_view/terrain_view.jsonc"));
var palette = terrain.SubstrateIds.Select(id => colours[id]).ToArray();
var top = terrain.TopLayerSubstrate.ToArray();
var counts = new int[palette.Length];
foreach (var s in top) counts[s]++;
var channel = terrain.StaticWater.Channel.Select(c => c.Value).ToHashSet();
var start = StartOf(valley.Map);

Console.WriteLine($"generation_ms={clock.ElapsedMilliseconds} side={side} cell_m={cellM} min_m={min:F2} max_m={max:F2}");
for (var i = 0; i < counts.Length; i++) Console.WriteLine($"substrate {terrain.SubstrateIds[i]}={counts[i]}");
Console.WriteLine($"channel_cells={channel.Count} start={start}");

foreach (var exaggeration in new[] { 1, 3 })
{
    Paint(exaggeration);
}

void Paint(int exaggeration)
{
    const int Footer = 64;
    var width = side;
    var height = side + Footer;
    var rgb = new byte[width * height * 3];
    Array.Fill(rgb, (byte)30);
    const double El = 45 * Math.PI / 180;
    var (lx, ly, lz) = (-Math.Cos(El) * 0.7071, -Math.Cos(El) * 0.7071, Math.Sin(El)); // light from the north-west
    for (var y = 0; y < side; y++)
    {
        for (var x = 0; x < side; x++)
        {
            var i = y * side + x;
            var dx = (metres[y * side + Math.Min(x + 1, side - 1)] - metres[y * side + Math.Max(x - 1, 0)]) / (2 * cellM);
            var dy = (metres[Math.Min(y + 1, side - 1) * side + x] - metres[Math.Max(y - 1, 0) * side + x]) / (2 * cellM);
            dx *= exaggeration;
            dy *= exaggeration;
            var shade = (-dx * lx - dy * ly + lz) / Math.Sqrt(dx * dx + dy * dy + 1) / lz;
            var k = Math.Clamp(0.25 + 0.75 * shade, 0.2, 1.7);
            var (r, g, b) = palette[top[i]];
            double rr = r * k, gg = g * k, bb = b * k;
            if (channel.Contains(i))
            {
                rr = rr * 0.4 + 50 * 0.6;
                gg = gg * 0.4 + 110 * 0.6;
                bb = bb * 0.4 + 210 * 0.6;
            }

            var o = i * 3;
            rgb[o] = (byte)Math.Clamp(rr, 0, 255);
            rgb[o + 1] = (byte)Math.Clamp(gg, 0, 255);
            rgb[o + 2] = (byte)Math.Clamp(bb, 0, 255);
        }
    }

    if (start is { } p) Dot(rgb, p.Column, p.Row);
    var white = ((byte)255, (byte)255, (byte)255);
    var barPx = (int)(500 / cellM);
    for (var x = 20; x < 20 + barPx; x++)
        for (var y = side + 12; y < side + 18; y++)
        {
            var o = (y * width + x) * 3;
            rgb[o] = rgb[o + 1] = rgb[o + 2] = 255;
        }

    Png.Text(rgb, width, 20 + barPx + 12, side + 8, "500 m", 3, white);
    Png.Text(rgb, width, 20, side + 34, $"min {min:F1} m  max {max:F1} m  x{exaggeration}", 3, white);
    var path = $"{outputPrefix}-x{exaggeration}.png";
    Png.Write(path, rgb, width, height);
    Console.WriteLine($"written {path}");
}

void Dot(byte[] rgb, int column, int row)
{
    const int Outer = 9;
    const int Inner = 6;
    for (var dy = -Outer; dy <= Outer; dy++)
        for (var dx = -Outer; dx <= Outer; dx++)
        {
            var d2 = dx * dx + dy * dy;
            var (x, y) = (column + dx, row + dy);
            if (d2 > Outer * Outer || x < 0 || y < 0 || x >= side || y >= side) continue;
            var o = (y * side + x) * 3;
            var red = d2 <= Inner * Inner;
            rgb[o] = 255;
            rgb[o + 1] = (byte)(red ? 0 : 255);
            rgb[o + 2] = (byte)(red ? 0 : 255);
        }
}

static Dictionary<string, (byte, byte, byte)> ReadColours(string path) =>
    Regex.Matches(File.ReadAllText(path), "\"substrate\":\\s*\"(\\w+)\",\\s*\"colour\":\\s*\"#([0-9a-fA-F]{6})\"")
        .ToDictionary(
            m => m.Groups[1].Value,
            m =>
            {
                var v = int.Parse(m.Groups[2].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                return ((byte)(v >> 16), (byte)(v >> 8), (byte)v);
            });

static (int Column, int Row)? StartOf(GeneratedMap map)
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    var valleyContent = typeof(GeneratedMap).GetProperty("Content", Any)?.GetValue(map);
    var skeleton = valleyContent?.GetType().GetProperty("Skeleton", Any)?.GetValue(valleyContent);
    var point = skeleton?.GetType().GetProperty("Start", Any)?.GetValue(skeleton);
    if (point is null) return null;
    var t = point.GetType();
    return ((int)t.GetProperty("Column", Any)!.GetValue(point)!, (int)t.GetProperty("Row", Any)!.GetValue(point)!);
}
