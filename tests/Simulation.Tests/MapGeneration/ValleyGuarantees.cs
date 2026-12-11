using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.MapGeneration;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>
/// The one check of the guarantees of pruebas.md over a generated valley, shared by the seed criteria and the long
/// sweep. It holds CA-03 to CA-12 as far as they are stated over the seeds; the ones that need other data, a hook or
/// another system (CA-03e, 05g, 07c, 08c, 08d, 09c, 10b, 11e, 11f, 11h to 11k, 11m, 11n) have tests of their own.
/// </summary>
internal static partial class ValleyGuarantees
{
    private const double CellM = 2;
    private const double UnitsPerMetre = 10_000;

    /// <summary>The broken guarantees, one line for each criterion with its first case and how many there are.</summary>
    public static IReadOnlyList<string> Violations(ValleyContent valley, MapGenerationData data)
    {
        var map = new Checked(valley, data);
        var report = new Report();
        CheckChannel(map, report);
        CheckWadis(map, report);
        CheckWater(map, report);
        CheckProfile(map, report);
        CheckTerraces(map, report);
        CheckStrata(map, report);
        CheckLandforms(map, report);
        CheckStart(map, report);
        CheckGround(map, report);
        CheckStarterPlants(map, report);
        CheckOtherPlants(map, report);
        return report.Lines;
    }

    private static int Units(double metres) => (int)Math.Floor((metres * UnitsPerMetre) + 0.5);

    private static double Tangent(double degrees) => Math.Tan(degrees * Math.PI / 180);

    private sealed class Report
    {
        private readonly List<(string Id, string First, int Count)> _found = [];

        public IReadOnlyList<string> Lines => [.. _found.Select(f => $"{f.Id} ({f.Count}): {f.First}")];

        public void Require(bool holds, string id, Func<string> detail)
        {
            if (holds)
            {
                return;
            }

            var at = _found.FindIndex(found => found.Id == id);
            if (at < 0)
            {
                _found.Add((id, detail(), 1));
            }
            else
            {
                _found[at] = (id, _found[at].First, _found[at].Count + 1);
            }
        }

        public void Require(bool holds, string id) => Require(holds, id, () => "broken");
    }

    /// <summary>A generated valley with what every check asks of it.</summary>
    private sealed class Checked
    {
        public Checked(ValleyContent valley, MapGenerationData data)
        {
            Valley = valley;
            Data = data;
            var size = data.River.MapSizeM;
            Middle = new MapPoint(size / 2.0, size / 2.0);
            Axis = new ValleyProjection(valley.Skeleton.Axis.Line).Over(Middle, size);
            Corrected = [.. valley.Relief.Corrections.Select(row => row.Cell)];
        }

        public ValleyContent Valley { get; }

        public MapGenerationData Data { get; }

        public MapPoint Middle { get; }

        public ValleyProjection.Window Axis { get; }

        public HashSet<int> Corrected { get; }

        public MapSkeleton Skeleton => Valley.Skeleton;

        public int Side => Valley.Relief.SideCells;

        public int[] Heights => Valley.Relief.Heights;

        public ValleyForm[] Forms => Valley.Relief.Forms;

        public MapPoint CentreOf(int cell) => new(((cell % Side) + 0.5) * CellM, ((cell / Side) + 0.5) * CellM);

        public int? CellAt(MapPoint at)
        {
            var (column, row) = ((int)Math.Floor(at.X / CellM), (int)Math.Floor(at.Z / CellM));
            return column < 0 || row < 0 || column >= Side || row >= Side ? null : (row * Side) + column;
        }

        public IEnumerable<int> Cells(params ValleyForm[] forms) =>
            Enumerable.Range(0, Forms.Length).Where(cell => forms.Contains(Forms[cell]));

        /// <summary>The cells at "reach" columns and rows or less, the cell itself left out.</summary>
        public IEnumerable<int> Around(int cell, int reach)
        {
            var (column, row) = (cell % Side, cell / Side);
            for (var r = Math.Max(row - reach, 0); r <= Math.Min(row + reach, Side - 1); r++)
            {
                for (var c = Math.Max(column - reach, 0); c <= Math.Min(column + reach, Side - 1); c++)
                {
                    if (r != row || c != column)
                    {
                        yield return (r * Side) + c;
                    }
                }
            }
        }

        public IEnumerable<int> Disc(MapPoint centre, double radiusM)
        {
            var reach = (int)(radiusM / CellM) + 1;
            return Around(CellAt(centre)!.Value, reach).Append(CellAt(centre)!.Value)
                .Where(cell => CentreOf(cell).DistanceTo(centre) <= radiusM);
        }

        /// <summary>F1: the rise over the run between the centres of two cells.</summary>
        public double Slope(int from, int to) =>
            Math.Abs(Heights[to] - Heights[from]) / UnitsPerMetre / CentreOf(from).DistanceTo(CentreOf(to));

        public int GroundAt(int cell) => Units(Skeleton.ElevationAt(Axis.Of(CentreOf(cell)).Abscissa));
    }
}
