using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>A cell of an outcrop and the height, in units, the ground would have there without it.</summary>
internal readonly record struct OutcropCell(int Cell, int Base);

/// <summary>A relief of rock over its base (rule 4). The cells and their base never change again.</summary>
internal sealed record Outcrop(IReadOnlyList<OutcropCell> Cells, Volume Volume);

/// <summary>How many units of height an outcrop adds to a cell.</summary>
internal readonly record struct DomeCell(int Cell, int Rise);

/// <summary>
/// Where the outcrops go and what shape they have: round domes, as steep on average as natural ground may be,
/// on the hills, apart from each other. The start one is the first.
/// </summary>
internal static class Outcrops
{
    /// <summary>The volume of rock of one unit of height over one cell.</summary>
    public const long CubicCentimetresPerUnit = 400;

    private const double CellM = GridResolve.CellSizeMm / 1000.0;

    // One candidate per tile of this size, which is also the least gap between two domes. Technical.
    private const double TileM = ChunkRelief.ChunkSideCells * CellM;

    private const double CubicCentimetresPerCubicMetre = 1_000_000;

    public static IReadOnlyList<IReadOnlyList<DomeCell>> Place(
        MapSkeleton skeleton, MapGenerationData data, MapRelief relief, Rolls rolls)
    {
        var hills = relief.Forms.Count(IsHill);
        var wanted = (int)Math.Round(
            data.Outcrops.OutcropsPerKm2 * hills * CellM * CellM / 1e6, MidpointRounding.AwayFromZero);
        var slope = Tangent(data.Valley.MaxNaturalSlopeDeg);

        var start = Dome.Of(skeleton.Start.OutcropSite, Volume(data, rolls, ulong.MaxValue, true), slope);
        var placed = new List<(Dome Dome, IReadOnlyList<DomeCell> Cells)> { (start, start.Raise(relief.SideCells)) };
        foreach (var (centre, tile) in Candidates(data.River.MapSizeM, rolls))
        {
            if (placed.Count >= wanted)
            {
                break;
            }

            var dome = Dome.Of(centre, Volume(data, rolls, tile, false), slope);
            if (dome.IsInside(data.River.MapSizeM) && placed.TrueForAll(p => dome.IsApartFrom(p.Dome)))
            {
                var cells = dome.Raise(relief.SideCells);
                if (cells.All(c => IsHill(relief.Forms[c.Cell])))
                {
                    placed.Add((dome, cells));
                }
            }
        }

        return [.. placed.Select(p => p.Cells)];
    }

    private static bool IsHill(ValleyForm form) => form is ValleyForm.Hillside or ValleyForm.Plateau;

    private static double Tangent(double degrees)
    {
        var radians = degrees * Math.PI / 180;
        return DetMath.Sin(radians) / DetMath.Cos(radians);
    }

    // The places to try, in the order of a random key; the same for any thread count.
    private static IEnumerable<(MapPoint Centre, ulong Tile)> Candidates(int mapSizeM, Rolls rolls)
    {
        var across = (int)(mapSizeM / TileM);
        return Enumerable.Range(0, across * across)
            .Select(tile => (ulong)tile)
            .OrderBy(tile => rolls.Below(1UL << 62, tile, 2))
            .ThenBy(tile => tile)
            .Select(tile => (new MapPoint(
                ((int)tile % across + rolls.Uniform(0, 1, tile, 0)) * TileM,
                ((int)tile / across + rolls.Uniform(0, 1, tile, 1)) * TileM), tile));
    }

    // In cubic metres. A cubic metre is kept under the maximum: rounding each cell up may only add less.
    private static double Volume(MapGenerationData data, Rolls rolls, ulong piece, bool start)
    {
        var from = start ? data.Outcrops.MinStartOutcropVolume : data.Outcrops.MinOutcropVolume;
        var least = from.CubicCentimetres / CubicCentimetresPerCubicMetre;
        var most = (data.Outcrops.MaxOutcropVolume.CubicCentimetres / CubicCentimetresPerCubicMetre) - 1;
        return rolls.Uniform(least, Math.Max(least, most), piece, 3);
    }

    /// <summary>A paraboloid of revolution: its volume is half that of the cylinder that holds it.</summary>
    private readonly record struct Dome(MapPoint Centre, double RadiusM, double VolumeM3)
    {
        public static Dome Of(MapPoint centre, double volumeM3, double slope)
        {
            // The height is the radius times the slope, so the volume is pi * slope * radius^3 / 2.
            var radius = CubeRoot(2 * volumeM3 / (Math.PI * slope));
            return new Dome(centre, radius, volumeM3);
        }

        // Newton from above, with plain arithmetic: the same bits on every machine. Math.Cbrt does not promise it,
        // and the power of DetMath does not reach these sizes.
        private static double CubeRoot(double x)
        {
            var root = Math.Max(x, 1);
            for (var i = 0; i < 40; i++)
            {
                root = ((2 * root) + (x / (root * root))) / 3;
            }

            return root;
        }

        public bool IsInside(int mapSizeM) =>
            Centre.X >= RadiusM && Centre.Z >= RadiusM
            && Centre.X <= mapSizeM - RadiusM && Centre.Z <= mapSizeM - RadiusM;

        public bool IsApartFrom(Dome other) => Centre.DistanceTo(other.Centre) >= RadiusM + other.RadiusM + TileM;

        /// <summary>The rise of each cell, scaled so that the cells hold the volume.</summary>
        public IReadOnlyList<DomeCell> Raise(int side)
        {
            var weights = Weights(side).ToList();
            var perWeight = VolumeM3 * CubicCentimetresPerCubicMetre / CubicCentimetresPerUnit
                / weights.Sum(w => w.Weight);
            return
            [
                .. weights.Select(w =>
                    new DomeCell(w.Cell, (int)DetMath.ToInt64Checked(Math.Ceiling(perWeight * w.Weight)))),
            ];
        }

        private IEnumerable<(int Cell, double Weight)> Weights(int side)
        {
            var (fromRow, toRow) = (Index(Centre.Z - RadiusM, side), Index(Centre.Z + RadiusM, side));
            var (fromColumn, toColumn) = (Index(Centre.X - RadiusM, side), Index(Centre.X + RadiusM, side));
            for (var row = fromRow; row <= toRow; row++)
            {
                for (var column = fromColumn; column <= toColumn; column++)
                {
                    var (x, z) = (((column + 0.5) * CellM) - Centre.X, ((row + 0.5) * CellM) - Centre.Z);
                    var weight = 1 - (((x * x) + (z * z)) / (RadiusM * RadiusM));
                    if (weight > 0)
                    {
                        yield return ((row * side) + column, weight);
                    }
                }
            }
        }

        private static int Index(double metres, int side) => Math.Clamp((int)Math.Floor(metres / CellM), 0, side - 1);
    }
}
