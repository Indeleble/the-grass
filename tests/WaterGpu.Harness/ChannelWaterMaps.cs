using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// A map with ditches for the parity cases (obras hidráulicas 012): the valley, the channels its first step brings,
/// what comes in at each step and the substeps, fixed by hand until the planner sees the channels (012a).
/// </summary>
internal sealed record DitchMap(
    CoreValley Valley, ChannelEdit[] Channels, Func<long, WaterStepInput> InputOf, int Steps, int Substeps)
{
    /// <summary>The cell that the water has to reach for the case to prove anything.</summary>
    public required CellIndex Far { get; init; }

    /// <summary>The water from which a cell counts for the extent of the case.</summary>
    public int WetUnits { get; init; } = CoreValley.WetUnits;

    /// <summary>The cells of the ditch, those of the hole of a mouth aside.</summary>
    public CellIndex[] Ditch { get; init; } = [];

    /// <summary>The cell of the hole that a mouth opens into.</summary>
    public CellIndex Hole { get; init; }

    /// <summary>The input of a step, with the channels in the first one.</summary>
    public WaterStepInput StepInput(long step) =>
        step == 1 ? InputOf(step) with { ChannelEdits = Channels } : InputOf(step);
}

/// <summary>The maps of the cases of the twin (obras hidráulicas 009), rebuilt for the GPU.</summary>
internal static class ChannelWaterMaps
{
    private const int ElevationPerMetre = 10_000;
    private const int CellMm = GridResolve.CellSizeMm;
    private const int ChunkSide = 16;
    private const int ActivationPeriod = 8;

    // The pit of ChannelFlowTests: 20 × 20 cells with 1 m of water and a chain of 10 faces out of it.
    private const int PitSide = 20;
    public const int PitRow = 10;
    private const int ChainFaces = 10;
    private const double Ground = 10.1;
    private const double PitBed = 9;
    private const double Sill = 9.7;
    private const double OutOfThePit = 8.7;

    // The mouths (obras hidráulicas 038): flat ditches over land at 10 m, out of the pit or into a small hole.
    private const double Land = 10;
    private const double HoleBed = 9;
    private const double ShallowHoleBed = 9.5;
    private const int HoleSide = 3;
    private const int HoleRiseFrom = 200;
    private const int HoleRiseSteps = 100;
    private const int HoleRiseUnits = 150;
    private const int MouthInflowUnits = 100;
    private const double MouthInDepth = 0.3;

    /// <summary>The water of a cell of the hole whose surface is level with the bed of a ditch that ends in it.
    /// </summary>
    public const int UnitsAtTheBedOfTheMouth =
        (int)((Land - MouthInDepth - HoleBed) * CoreValley.UnitsPerMetre);

    // The ditch of ChannelFidelityTests (spike S-7c).
    private const int TotalMm = 300_000;
    private const int MarginMm = 24_000;
    private const double BaseMetres = 100;
    private const double DitchFall = 0.001;
    private const double SideFall = 0.01;
    private const double DitchDepthMetres = 0.3;
    private const int InflowUnitsPerStep = 600;

    // The two sections of obras hidráulicas 036, each with an inflow that it can carry: 4 and 300 L/s.
    private static readonly StrokeSection NarrowSection = new(20, 0.2, 80);
    private static readonly StrokeSection WideSection = new(100, 1, 6_000);
    private static readonly StrokeSection SpikeSection = new(50, DitchDepthMetres, InflowUnitsPerStep);

    // The open end of obras hidráulicas 046: a flat ditch of 20 faces and, beyond it, a gully of one cell or a
    // slope as wide as the map, falling. The sheet on the slope only runs for a while: later its edges sit on the wet
    // threshold, 1 unit apart between the solvers (IoU 0.973).
    private const int OpenEndHead = 2;
    private const int OpenEndFaces = 20;
    private const double OpenEndGround = 9.5;
    private const double OpenEndFall = 0.02;
    private const int OpenEndInflowUnits = 300;
    private const int OpenEndShutStep = 200;
    private const int OpenEndReopenStep = 300;

    // Half a centimetre: its water never gets to the 5 cm of the other maps.
    public const int StrokeWetUnits = CoreValley.UnitsPerMetre / 200;

    // A river down the middle of a valley and a ditch that leaves it along the contour.
    private const int RiverSide = 64;
    private const int RiverDitchFaces = 40;
    private const int RiverDitchAt = 16;
    private const int RiverPeakUnits = 40_000;
    private const int RiverPeakStep = 150;

    // A field under 0.3 m of water that runs east, with a ditch of 0.5 × 0.3 m along it, and what keeps it covered:
    // about the flow of Manning, 0.24 m³/s in each row, in a step of 2 s.
    private const int FloodedRow = 10;
    private const int FloodedDitchFaces = 24;
    private const double FloodedFall = 0.002;
    private const double FloodedSheet = 0.3;
    private const int FloodedInflowUnits = 4_900;

    // The cost loads: spike S-7d (4 km with a sheet of 5 cm, ditches of 100 cells anywhere) and a comb of ditches.
    private const int DitchCells = 100;
    private const double DitchDepth = 0.3;
    private const int SpikeSide = 2_000;
    private const int SpikeGroupSide = 500;
    private const int SpikeSeed = 11;
    private const double SpikeSheet = 0.05;
    private const int DenseSide = 2_048;

    public static readonly GridShape PitShape = new(32, 32, ChunkSide);

    private static readonly WaterSolverParameters Parameters = CoreValley.TwinParameters with
    {
        StepSeconds = 2,
        ActivationPeriodSubsteps = ActivationPeriod,
    };

    public static DitchMap Pit(int steps = 600, double depth = 1)
    {
        var valley = Valley(
            PitShape, (x, z) => x < PitSide && z < PitSide ? PitBed : Ground,
            (x, z) => x < PitSide && z < PitSide ? depth : 0, Parameters);
        var chain = Enumerable.Range(PitSide - 1, ChainFaces)
            .Select(x => Channel(valley, East(valley, x, PitRow), x == PitSide - 1 ? OutOfThePit : Sill))
            .ToArray();

        return new DitchMap(valley, chain, _ => new WaterStepInput(), steps, 8)
        {
            Far = valley.Cell(PitSide - 1 + ChainFaces, PitRow),
        };
    }

    /// <summary>Out of a hole 1 m deep with 0.5 m of water, 0.6 m below the land: 10 cm over the bed.</summary>
    public static DitchMap MouthOut(int steps) => FromTheHole(steps, HoleBed, water: 0.5, depth: 0.6);

    /// <summary>As <see cref="MouthOut"/> with its bed 20 cm above the water.</summary>
    public static DitchMap MouthDry(int steps) => FromTheHole(steps, HoleBed, water: 0.5, depth: 0.3);

    /// <summary>Out of a hole 0.5 m deep with 5 cm of water, the ditch 10 cm deeper than it.</summary>
    public static DitchMap MouthDeep(int steps) => FromTheHole(steps, ShallowHoleBed, water: 0.05, depth: 0.6);

    /// <summary>Fed at its closed head, it ends at a hole with 0.3 m of water that later rises over its bed.
    /// </summary>
    public static DitchMap MouthIn(int steps)
    {
        const int head = PitSide - ChainFaces;
        static bool InHole(int x, int z) =>
            x >= PitSide && x < PitSide + HoleSide && Math.Abs(z - PitRow) <= HoleSide / 2;
        var valley = Valley(
            PitShape, (x, z) => InHole(x, z) ? HoleBed : Land, (x, z) => InHole(x, z) ? MouthInDepth : 0,
            Parameters);
        var chain = Enumerable.Range(head, ChainFaces)
            .Select(x => Channel(valley, East(valley, x, PitRow), Land - MouthInDepth))
            .ToArray();
        var rise = Enumerable.Range(0, PitShape.CellCount)
            .Select(i => new CellIndex(i))
            .Where(cell => InHole(PitShape.CellAt(cell).X, PitShape.CellAt(cell).Z))
            .Select(cell => new WaterDeposit(cell, HoleRiseUnits))
            .ToArray();
        var source = new WaterDeposit(valley.Cell(head, PitRow), MouthInflowUnits);

        WaterStepInput InputOf(long step) => new()
        {
            RiverInflows = step >= HoleRiseFrom && step < HoleRiseFrom + HoleRiseSteps
                ? [.. rise.Append(source).OrderBy(deposit => deposit.Cell.Value)]
                : [source],
        };

        return new DitchMap(valley, chain, InputOf, steps, 8)
        {
            Far = valley.Cell(PitSide - 1, PitRow),
            Hole = valley.Cell(PitSide, PitRow),
            WetUnits = StrokeWetUnits,
        };
    }

    // The trench and the ditch of obras hidráulicas 031: 10 cells 1 m deep at one end of a ditch of 100 m.
    private const int TrenchCells = 10;
    private const int DitchHead = 10;
    private const int DitchEnd = 60;
    private const int TrenchRow = 8;
    private const double TrenchBed = 9;
    private const double TrenchFall = 0.02;
    private const int TrenchInflowUnits = 600;

    private static readonly GridShape TrenchShape = new(80, 16, ChunkSide);

    /// <summary>A fed trench with 0.5 m of water that a flat ditch 0.6 m deep takes from (obras hidráulicas 031).
    /// </summary>
    public static DitchMap TrenchOut(int steps)
    {
        static bool InTrench(int x, int z) => z == TrenchRow && x is >= 1 and <= TrenchCells;
        var valley = Valley(
            TrenchShape, (x, z) => InTrench(x, z) ? TrenchBed : Land, (x, z) => InTrench(x, z) ? 0.5 : 0,
            Parameters);
        var chain = Enumerable.Range(DitchHead, DitchEnd - DitchHead)
            .Select(x => Channel(valley, East(valley, x, TrenchRow), Land - 0.6))
            .ToArray();
        var input = new WaterStepInput
        {
            RiverInflows = [new WaterDeposit(valley.Cell(1, TrenchRow), TrenchInflowUnits)],
            Outlets = [valley.Cell(DitchEnd, TrenchRow)],
        };

        return new DitchMap(valley, chain, _ => input, steps, 8)
        {
            Far = valley.Cell(DitchEnd - 1, TrenchRow),
            WetUnits = StrokeWetUnits,
        };
    }

    /// <summary>A falling ditch that pours into a dry trench, which fills until it backs up into it (obras
    /// hidráulicas 031).</summary>
    public static DitchMap TrenchIn(int steps)
    {
        static double GroundAt(int x) => Land + (TrenchFall * Math.Max(0, DitchEnd - 1 - x));
        var valley = Valley(
            TrenchShape,
            (x, z) => z == TrenchRow && x >= DitchEnd && x < DitchEnd + TrenchCells ? TrenchBed : GroundAt(x),
            (_, _) => 0, Parameters);

        // F1: 0.3 m under the land of each face and never rising; the last face runs on the land of its mouth.
        var bed = double.MaxValue;
        var chain = Enumerable.Range(DitchHead, DitchEnd - DitchHead)
            .Select(x =>
            {
                bed = Math.Min(bed - (TrenchFall / 2), GroundAt(Math.Min(x + 1, DitchEnd - 1)) - 0.3);

                return Channel(valley, East(valley, x, TrenchRow), bed);
            })
            .ToArray();
        var input = new WaterStepInput
        {
            RiverInflows = [new WaterDeposit(valley.Cell(DitchHead, TrenchRow), TrenchInflowUnits)],
        };

        return new DitchMap(valley, chain, _ => input, steps, 8)
        {
            Far = valley.Cell(DitchEnd - 1, TrenchRow),
            WetUnits = StrokeWetUnits,
        };
    }

    // The junctions of obras hidráulicas 032: arms of 100 m whose beds fall 3 mm a metre.
    private const int ArmFaces = 50;
    private const int JunctionColumn = 55;
    private const int JunctionRow = 56;
    private const int CrossColumn = 30;
    private const double ArmFall = 0.006;
    private const double ArmDepth = 0.5;

    /// <summary>A ditch that splits in two alike, the ground in mirror (obras hidráulicas 032).</summary>
    public static DitchMap Union3(int steps)
    {
        var valley = Valley(
            new GridShape(64, 112, ChunkSide),
            (x, z) => Land + (ArmFall * (JunctionColumn - x)) - (ArmFall * Math.Abs(z - JunctionRow)),
            (_, _) => 0, Parameters);
        const int head = JunctionColumn - ArmFaces;
        ChannelEdit[] chain =
        [
            .. Falling(valley, Enumerable.Range(head, ArmFaces).Select(x => East(valley, x, JunctionRow)), ArmFall / 2),
            .. Falling(
                valley,
                Enumerable.Range(1, ArmFaces).Select(i => South(valley, JunctionColumn, JunctionRow - i)),
                ArmFall / 2),
            .. Falling(
                valley,
                Enumerable.Range(0, ArmFaces).Select(i => South(valley, JunctionColumn, JunctionRow + i)),
                ArmFall / 2),
        ];
        var input = new WaterStepInput
        {
            RiverInflows = [new WaterDeposit(valley.Cell(head, JunctionRow), TrenchInflowUnits)],
            Outlets =
            [
                valley.Cell(JunctionColumn, JunctionRow - ArmFaces),
                valley.Cell(JunctionColumn, JunctionRow + ArmFaces),
            ],
        };

        return new DitchMap(valley, Sorted(chain), _ => input, steps, 8)
        {
            Far = valley.Cell(JunctionColumn, JunctionRow + ArmFaces - 1),
            WetUnits = StrokeWetUnits,
        };
    }

    /// <summary>A ditch that crosses a level dry one, free at both ends (obras hidráulicas 032).</summary>
    public static DitchMap Union4(int steps)
    {
        const int head = JunctionColumn - ArmFaces;
        const int halfCross = ArmFaces / 2;
        var valley = Valley(
            new GridShape(64, 96, ChunkSide), (x, _) => Land - (ArmFall * (x - head)), (_, _) => 0, Parameters);
        ChannelEdit[] chain =
        [
            .. Falling(valley, Enumerable.Range(head, ArmFaces).Select(x => East(valley, x, JunctionRow)), ArmFall / 2),
            .. Falling(
                valley,
                Enumerable.Range(JunctionRow - halfCross, ArmFaces).Select(z => South(valley, CrossColumn, z)),
                fall: 0),
        ];
        var input = new WaterStepInput
        {
            RiverInflows = [new WaterDeposit(valley.Cell(head, JunctionRow), TrenchInflowUnits)],
            Outlets =
            [
                valley.Cell(CrossColumn, JunctionRow - halfCross),
                valley.Cell(JunctionColumn, JunctionRow),
                valley.Cell(CrossColumn, JunctionRow + halfCross),
            ],
        };

        return new DitchMap(valley, Sorted(chain), _ => input, steps, 8)
        {
            Far = valley.Cell(CrossColumn, JunctionRow + halfCross - 1),
            WetUnits = StrokeWetUnits,
        };
    }

    // F1 along the faces of one trace, in its order: ArmDepth under the land of each and never rising.
    private static ChannelEdit[] Falling(CoreValley valley, IEnumerable<FaceIndex> faces, double fall)
    {
        var bed = double.MaxValue;

        return [.. faces.Select(face =>
        {
            var owner = face.Value / 2;
            var other = owner + (face.Value % 2 == 0 ? 1 : valley.Shape.WidthCells);
            var ground = Math.Min(valley.Bed[owner].Units, valley.Bed[other].Units) / (double)ElevationPerMetre;
            bed = Math.Min(bed - fall, ground - ArmDepth);

            return Channel(valley, face, bed);
        })];
    }

    /// <summary>A ditch fed at its head, whose end opens to ground below its bed (obras hidráulicas 046).</summary>
    /// <param name="steps">How long it runs.</param>
    /// <param name="shutsOnTheWay">Whether the open face goes for a while, as when the hole is covered and dug
    /// again.</param>
    /// <param name="wide">Whether the lower ground is a slope as wide as the map, not a gully of one cell.</param>
    public static DitchMap OpenEnd(int steps, bool shutsOnTheWay = false, bool wide = false)
    {
        const int end = OpenEndHead + OpenEndFaces;
        var valley = Valley(
            PitShape,
            (x, z) => x > end && (wide || z == PitRow) ? OpenEndGround - (OpenEndFall * (x - end - 1)) : Land,
            (_, _) => 0,
            Parameters);
        var open = Channel(valley, East(valley, end, PitRow), Land - MouthInDepth);
        open = open with { Channel = open.Channel!.Value with { IsOpenEnd = true } };
        ChannelEdit[] chain =
        [
            .. Enumerable.Range(OpenEndHead, OpenEndFaces)
                .Select(x => Channel(valley, East(valley, x, PitRow), Land - MouthInDepth)),
            open,
        ];
        var source = new WaterDeposit(valley.Cell(OpenEndHead, PitRow), OpenEndInflowUnits);

        WaterStepInput InputOf(long step) => new()
        {
            RiverInflows = [source],
            Outlets = CoreValley.EastColumn(PitShape),
            ChannelEdits = !shutsOnTheWay ? []
                : step == OpenEndShutStep ? [ChannelEdit.Removal(open.Face)]
                : step == OpenEndReopenStep ? [open]
                : [],
        };

        return new DitchMap(valley, chain, InputOf, steps, 8)
        {
            Far = valley.Cell(end + 2, PitRow),
            WetUnits = StrokeWetUnits,
        };
    }

    /// <summary>The water of the cells that are neither of the pit nor of the ditch.</summary>
    public static long OutOfTheDitch(DitchMap map, WaterState state) =>
        Enumerable.Range(0, map.Valley.Shape.CellCount)
            .Select(i => new CellIndex(i))
            .Where(cell => !IsInThePit(map.Valley.Shape.CellAt(cell)) && !map.Ditch.Contains(cell))
            .Sum(cell => (long)state.WaterAt(cell));

    private static bool IsInThePit(GridCell cell) => cell.X < PitSide && cell.Z < PitSide;

    // The chain of the pit over flat land, the first face its mouth.
    private static DitchMap FromTheHole(int steps, double holeBed, double water, double depth)
    {
        var valley = Valley(
            PitShape, (x, z) => IsInThePit(new GridCell(x, z)) ? holeBed : Land,
            (x, z) => IsInThePit(new GridCell(x, z)) ? water : 0, Parameters);
        var chain = Enumerable.Range(PitSide - 1, ChainFaces)
            .Select(x => Channel(valley, East(valley, x, PitRow), Land - depth))
            .ToArray();
        CellIndex[] ditch = [.. Enumerable.Range(PitSide, ChainFaces).Select(x => valley.Cell(x, PitRow))];

        return new DitchMap(valley, chain, _ => new WaterStepInput(), steps, 8)
        {
            Far = ditch[^1],
            Ditch = ditch,
            WetUnits = StrokeWetUnits,
        };
    }

    /// <summary>The straight stroke with a ditch of 0.2 × 0.2 m, where the walls rub the most for its width.</summary>
    public static DitchMap Narrow(int steps) => Stroke("straight0", steps, NarrowSection);

    /// <summary>The straight stroke with a ditch of 1 × 1 m.</summary>
    public static DitchMap Wide(int steps) => Stroke("straight0", steps, WideSection);

    public static DitchMap Stroke(string name, int steps) => Stroke(name, steps, SpikeSection);

    private static DitchMap Stroke(string name, int steps, StrokeSection section)
    {
        var (placed, cellsX, cellsZ) = OnAMap(StrokeOf(name));
        var polyline = PolylineOf(placed);
        var chain = ChannelResolve.ResolveChannel(placed, cellsX, cellsZ, new Free());
        var shape = new GridShape(cellsX, cellsZ, ChunkSide);
        var valley = Valley(
            shape, (x, z) => FallingGround(polyline, x, z), (_, _) => 0,
            CoreValley.TwinParameters with { StepSeconds = 2 });

        var head = new CellIndex(
            shape.IndexOf(new GridCell((int)(polyline[0].X / CellMm), (int)(polyline[0].Z / CellMm))).Value);
        var at = head.Value;
        var beforeTail = at;
        var bed = BaseMetres - (DitchFall * chain.Faces[0].LengthMm / 2000.0) - section.DepthMetres;
        var edits = new List<ChannelEdit>();
        for (var k = 0; k < chain.Faces.Count; k++)
        {
            var (face, length) = chain.Faces[k];
            bed -= k > 0 ? DitchFall * length / 1000.0 : 0;
            edits.Add(Channel(valley, face, bed, ChannelQuantisation.LengthCm(length), section.WidthCm));
            var owner = face.Value / 2;
            beforeTail = at;
            at = at == owner ? owner + (face.Value % 2 == 0 ? 1 : shape.WidthCells) : owner;
        }

        var tail = new CellIndex(at);
        var input = new WaterStepInput
        {
            RiverInflows = [new WaterDeposit(head, section.InflowUnitsPerStep)],
            Outlets = [tail],
        };

        // The outlet empties the last cell at every substep.
        return new DitchMap(valley, Sorted(edits), _ => input, steps, 4)
        {
            Far = new CellIndex(beforeTail),
            WetUnits = StrokeWetUnits,
        };
    }

    public static DitchMap River(int steps)
    {
        const int middle = RiverSide / 2;
        var valley = Valley(
            new GridShape(RiverSide, RiverSide, ChunkSide),
            (x, z) => (0.002 * (RiverSide - x)) + (0.1 * Math.Abs(z - middle)), (_, _) => 0,
            CoreValley.TwinParameters with { StepSeconds = 2 });

        // Out of the bottom of the river towards the south, then east along the bank, with a slight fall.
        var row = middle + 3;
        var start = (0.002 * (RiverSide - RiverDitchAt)) - 0.2;
        var edits = Enumerable.Range(middle, row - middle)
            .Select(z => Channel(valley, South(valley, RiverDitchAt, z), start))
            .Concat(Enumerable.Range(0, RiverDitchFaces)
                .Select(i => Channel(valley, East(valley, RiverDitchAt + i, row), start - (0.002 * (i + 1)))))
            .ToList();

        WaterStepInput InputOf(long step)
        {
            var units = (int)(RiverPeakUnits / 8 * Math.Max(0.25, 1 - (Math.Abs(step - RiverPeakStep) / 150.0)));

            return new WaterStepInput
            {
                RiverInflows = [.. Enumerable.Range(middle - 1, 3).Select(z => new WaterDeposit(valley.Cell(0, z), units))],
                Outlets = CoreValley.EastColumn(valley.Shape),
            };
        }

        return new DitchMap(valley, Sorted(edits), InputOf, steps, 8)
        {
            // At 5 cm a cell of the edge, 2 units apart, falls on each side of the threshold.
            WetUnits = StrokeWetUnits,
            Far = valley.Cell(RiverDitchAt + RiverDitchFaces, row),
        };
    }

    /// <summary>A ditch well under the water, whose walls end at the ground (obras hidráulicas 036).</summary>
    public static DitchMap Flooded(int steps)
    {
        static double GroundAt(int x) => Ground - (FloodedFall * x);
        var valley = Valley(PitShape, (x, _) => GroundAt(x), (_, _) => FloodedSheet, Parameters);
        var chain = Enumerable.Range(2, FloodedDitchFaces)
            .Select(x => Channel(valley, East(valley, x, FloodedRow), GroundAt(x + 1) - DitchDepthMetres))
            .ToArray();
        var input = new WaterStepInput
        {
            RiverInflows = [.. Enumerable.Range(0, PitShape.HeightCells)
                .Select(z => new WaterDeposit(valley.Cell(0, z), FloodedInflowUnits))],
            Outlets = CoreValley.EastColumn(PitShape),
        };

        return new DitchMap(valley, chain, _ => input, steps, 8) { Far = valley.Cell(2 + FloodedDitchFaces, FloodedRow) };
    }

    /// <summary>The cost loads of spike S-7d: ditches to the east, to the south or in stairs, full to the brim.</summary>
    public static (CoreValley Valley, ChannelEdit[] Channels) SpikeLoad(int ditches, bool grouped)
    {
        var random = new Random(SpikeSeed);
        var shape = new GridShape(SpikeSide, SpikeSide, ChunkSide);
        var bed = new double[shape.CellCount];
        for (var i = 0; i < bed.Length; i++)
        {
            bed[i] = 20 - (0.002 * ((i % SpikeSide) + (i / SpikeSide))) + (random.NextDouble() * 0.1) - 0.05;
        }

        var span = grouped ? SpikeGroupSide : SpikeSide;
        var first = (SpikeSide - span) / 2;
        var faces = new SortedSet<int>();
        for (var ditch = 0; ditch < ditches; ditch++)
        {
            var kind = random.Next(3);
            var cell = first + random.Next(span - DitchCells - 2)
                + ((first + random.Next(span - DitchCells - 2)) * SpikeSide);
            for (var i = 0; i < DitchCells - 1; i++)
            {
                var south = kind == 1 || (kind == 2 && i % 2 == 1);
                faces.Add((cell * 2) + (south ? 1 : 0));
                cell += south ? SpikeSide : 1;
            }
        }

        // A ditch of 0.5 m takes a quarter of a cell of 2 m: that much of its depth fills it.
        var ditched = faces.SelectMany(face => (int[])[face / 2, OtherCell(face, SpikeSide)]).ToHashSet();
        var valley = Valley(
            shape, (x, z) => bed[(z * SpikeSide) + x],
            (x, z) => SpikeSheet + (ditched.Contains((z * SpikeSide) + x) ? DitchDepth / 4 : 0),
            CoreValley.TwinParameters with { StepSeconds = 8 });

        return (valley, [.. faces.Select(face => Channel(
            valley, new FaceIndex(face), Math.Min(bed[face / 2], bed[OtherCell(face, SpikeSide)]) - DitchDepth))]);
    }

    /// <summary>Ditches to the east every ten rows, which leave almost no chunk of 4 km without one.</summary>
    public static (CoreValley Valley, ChannelEdit[] Channels) DenseLoad(int ditches, bool uneven)
    {
        var random = new Random(SpikeSeed);
        var valley = Valley(
            new GridShape(DenseSide, DenseSide, ChunkSide),
            (x, z) => 10 + (uneven ? random.NextDouble() * 0.1 : ((x + z) % 2) * 0.01), (_, _) => 0.2,
            CoreValley.TwinParameters with { StepSeconds = 2 });
        var edits = Enumerable.Range(0, ditches)
            .SelectMany(ditch => Enumerable.Range(0, DitchCells).Select(i => Channel(
                valley, East(valley, (ditch % 10 * 200) + 3 + i, (ditch / 10 * 10) + 3), Sill)));

        return (valley, Sorted(edits));
    }

    /// <summary>The chunks whose header says that they have a ditch near.</summary>
    public static int MarkedChunks(CoreValley valley, ChannelEdit[] channels)
    {
        var records = new GpuChannelRecords(valley.Shape, valley.Bed);
        records.Apply([], channels);

        return Enumerable.Range(0, valley.Shape.ChunkCount)
            .Count(chunk => records.HeaderOf(chunk)[GpuChannelRecords.HeaderWords - 1] != 0);
    }

    private static int OtherCell(int face, int width) => (face / 2) + (face % 2 == 0 ? 1 : width);

    public static CoreValley Valley(
        GridShape shape, Func<int, int, double> bedMetres, Func<int, int, double> depthMetres,
        WaterSolverParameters parameters)
    {
        var bed = new Elevation[shape.CellCount];
        var start = new WaterState(shape);
        for (var i = 0; i < shape.CellCount; i++)
        {
            var cell = shape.CellAt(new CellIndex(i));
            bed[i] = new Elevation((int)Math.Round(bedMetres(cell.X, cell.Z) * ElevationPerMetre));
            start.SetWater(new CellIndex(i), (int)Math.Round(depthMetres(cell.X, cell.Z) * CoreValley.UnitsPerMetre));
        }

        return new CoreValley(shape, bed, start, parameters);
    }

    /// <summary>Junctions, ends and shut gates anywhere, with water under and over the ground and fast flows
    /// everywhere: every face takes all it may.</summary>
    public static (CoreValley Valley, ChannelEdit[] Channels) AnyNet(int seed, bool isShut = false)
    {
        const double fast = 6;
        const double deep = 0.15;
        var random = new Random(seed);
        var valley = Valley(
            new GridShape(16, 16, ChunkSide), (_, _) => Land, (_, _) => random.NextDouble() * deep, Parameters);
        var channels = new List<ChannelEdit>();
        for (var index = 0; index < valley.Shape.FaceCount; index++)
        {
            var (x, z) = (index / 2 % 16, index / 2 / 16);
            if ((index % 2 == 0 ? x : z) == 15)
            {
                continue;
            }

            var face = new FaceIndex(index);
            valley.Start.SetFlow(face, (random.NextDouble() - 0.5) * fast);
            if (random.Next(3) != 0)
            {
                continue;
            }

            valley.Start.AddChannel(face);
            valley.Start.SetChannelFlow(face, (random.NextDouble() - 0.5) * fast);
            var edit = Channel(valley, face, Land - DitchDepthMetres, widthCm: random.Next(20, 101));
            channels.Add(isShut || random.Next(8) == 0
                ? edit with { Channel = edit.Channel!.Value with { OpeningPermille = 0 } }
                : edit);
        }

        return (valley, [.. channels]);
    }

    public static FaceIndex East(CoreValley valley, int x, int z) => new(valley.Cell(x, z).Value * 2);

    public static FaceIndex South(CoreValley valley, int x, int z) => new((valley.Cell(x, z).Value * 2) + 1);

    /// <summary>The channel of a face with its bed at an absolute height.</summary>
    public static ChannelEdit Channel(
        CoreValley valley, FaceIndex face, double bedMetres, int lengthCm = 200, int widthCm = 50)
    {
        var cell = face.Value / 2;
        var other = cell + (face.Value % 2 == 0 ? 1 : valley.Shape.WidthCells);
        var ground = Math.Min(valley.Bed[cell].Units, valley.Bed[other].Units);

        return new ChannelEdit(face, new ChannelFace(
            (ushort)widthCm, ground - (int)Math.Round(bedMetres * ElevationPerMetre), (ushort)lengthCm, 1_000, false));
    }

    public static ChannelEdit[] Sorted(IEnumerable<ChannelEdit> edits) => [.. edits.OrderBy(edit => edit.Face.Value)];

    private static double FallingGround(IReadOnlyList<Mm2> polyline, int x, int z)
    {
        double px = (x * CellMm) + (CellMm / 2), pz = (z * CellMm) + (CellMm / 2);
        double best = double.MaxValue, along = 0, side = 0, before = 0;
        for (var k = 0; k + 1 < polyline.Count; k++)
        {
            double ax = polyline[k].X, az = polyline[k].Z;
            double dx = polyline[k + 1].X - ax, dz = polyline[k + 1].Z - az;
            var length = Math.Sqrt((dx * dx) + (dz * dz));
            var u = Math.Clamp((((px - ax) * dx) + ((pz - az) * dz)) / (length * length), 0, 1);
            double qx = ax + (u * dx) - px, qz = az + (u * dz) - pz;
            var distance = (qx * qx) + (qz * qz);
            if (distance < best)
            {
                best = distance;
                along = before + (u * length);
                side = Math.Sign((dx * (pz - az)) - (dz * (px - ax))) * Math.Sqrt(distance);
            }

            before += length;
        }

        return BaseMetres - (DitchFall * along / 1000) - (SideFall * side / 1000);
    }

    // The same chords as the resolution of the stroke (ADR-0016 D3).
    private static List<Mm2> PolylineOf(Stroke stroke)
    {
        var polyline = new List<Mm2> { stroke.Points[0].Position };
        for (var i = 0; i < stroke.Primitives.Length; i++)
        {
            var (start, end) = (stroke.Points[i].Position, stroke.Points[i + 1].Position);
            var sagitta = stroke.Primitives[i].SagittaMm;
            var vertices = new Mm2[ArcSampling.ChordCount(start, end, sagitta) + 1];
            ArcSampling.WriteVertices(start, end, sagitta, vertices);
            polyline.AddRange(vertices.Skip(1));
        }

        return polyline;
    }

    // The stroke moved by whole cells to the margin of a map of whole chunks.
    private static (Stroke Placed, int CellsX, int CellsZ) OnAMap(Stroke stroke)
    {
        var polyline = PolylineOf(stroke);
        var (minX, minZ) = (polyline.Min(p => p.X), polyline.Min(p => p.Z));
        var (maxX, maxZ) = (polyline.Max(p => p.X), polyline.Max(p => p.Z));
        var moveX = (int)Math.Floor((MarginMm - minX) / (double)CellMm) * CellMm;
        var moveZ = (int)Math.Floor((MarginMm - minZ) / (double)CellMm) * CellMm;
        int Cells(long top) => (int)Math.Ceiling((top + MarginMm) / (double)(CellMm * ChunkSide)) * ChunkSide;

        var points = stroke.Points.ToArray()
            .Select(p => new StrokePoint(new Mm2(p.Position.X + moveX, p.Position.Z + moveZ)));

        return (
            new Stroke([.. points], stroke.Primitives.ToArray()),
            Cells(maxX + moveX),
            Cells(maxZ + moveZ));
    }

    private static Stroke StrokeOf(string name) => name switch
    {
        "straight0" => Lines(new(1_000, 1_000), new(1_000 + TotalMm, 1_000)),

        // Off the centre of its cell, or every corner of the grid would be on the trace.
        "straight45" => Lines(new(1_300, 1_700), new(1_300 + 212_132, 1_700 + 212_132)),
        _ => Meander(radiusMm: 5_000),
    };

    private static Stroke Lines(params Mm2[] points) =>
        new([.. points.Select(point => new StrokePoint(point))], new Primitive[points.Length - 1]);

    // Quarter arcs, two to the right and two to the left, and a straight end up to 300 m.
    private static Stroke Meander(int radiusMm)
    {
        var sagitta = (int)Math.Round(radiusMm * (1 - Math.Sqrt(0.5)));
        var chord = radiusMm * Math.Sqrt(2);
        var quarter = Math.PI * radiusMm / 2;
        int[] turns = [1, 1, -1, -1];
        var points = new List<StrokePoint> { new(new Mm2(1_000, 1_000)) };
        var primitives = new List<Primitive>();
        var heading = 0;
        for (var k = 0; (k + 1) * quarter <= TotalMm - 1; k++)
        {
            var turn = turns[k % turns.Length];
            var angle = ((heading * 90) + (45 * turn)) * Math.PI / 180;
            var from = points[^1].Position;
            points.Add(new(new Mm2(
                from.X + (int)Math.Round(chord * Math.Cos(angle)),
                from.Z + (int)Math.Round(chord * Math.Sin(angle)))));
            primitives.Add(new Primitive(turn * sagitta));
            heading += turn;
        }

        var rest = TotalMm - (int)(primitives.Count * quarter);
        var end = heading * Math.PI / 2;
        var last = points[^1].Position;
        points.Add(new(new Mm2(
            last.X + (int)Math.Round(rest * Math.Cos(end)), last.Z + (int)Math.Round(rest * Math.Sin(end)))));
        primitives.Add(default);

        return new Stroke([.. points], [.. primitives]);
    }

    private sealed record StrokeSection(int WidthCm, double DepthMetres, int InflowUnitsPerStep);

    private sealed class Free : IFaceReader
    {
        public FaceUse UseOf(FaceIndex face) => FaceUse.Free;
    }
}
