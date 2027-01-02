using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// Criterion 2 of ADR-0020 (obras hidráulicas 009): the cases of spike S-7c on the twin. A ditch of 300 m, 0.3 m
/// deep, falling 0.001 along its trace over ground that also falls 0.01 to its side, fed at its head for 2 h with
/// no other water on the map. The references are those of the same ditch along the grid with 8 times the substeps,
/// measured again with the friction of the walls (obras hidráulicas 036): the spike had none.
/// </summary>
[Trait("Category", "Slow")]
public sealed class ChannelFidelityTests(ITestOutputHelper output)
{
    private const int CellMm = GridResolve.CellSizeMm;
    private const int TotalMm = 300_000;
    private const int MarginMm = 24_000;
    private const int ChunkSide = 16;
    private const double BaseMetres = 100;
    private const double DitchFall = 0.001;
    private const double SideFall = 0.01;
    private const double DitchDepthMetres = 0.3;

    // Steps of 2 s with 4 substeps: a Courant number below 1 on the shortest face, of 1.41 m.
    private const int StepSeconds = 2;
    private const int Substeps = 4;
    private const int StepsPerMinute = 60 / StepSeconds;
    private const int Minutes = 120;
    private const int SteadyMinutes = 10;
    private const double CubicMetresPerUnit = 0.0001;

    private const int Narrow = 50;
    private const int Wide = 100;
    private const double NarrowInflow = 0.03;
    private const double WideInflow = 0.06;

    // For 0.5 m of width: arrival at 225 m in minutes and water stored in m³ (without walls, S-7c: 11 and 28.7).
    private const double ReferenceArrivalMinute = 13;
    private const double ReferenceStored = 34.9;
    private static readonly int[] ControlsMm = [75_000, 150_000, 225_000];

    public static TheoryData<string> Strokes => ["straight0", "straight45", "arcs5", "turn90"];

    [Theory]
    [MemberData(nameof(Strokes))]
    public void ADitchOfAnyShape_CarriesTheWaterOfTheReference(string name)
    {
        var run = Run(StrokeOf(name), Narrow, NarrowInflow);

        output.WriteLine($"{name}: {run}");
        Assert.All(run.Steady, flow => Assert.InRange(flow, 0.95 * NarrowInflow, 1.05 * NarrowInflow));
        Assert.InRange(run.ArrivalMinute, 0.9 * ReferenceArrivalMinute, 1.1 * ReferenceArrivalMinute);
        Assert.InRange(run.Stored, 0.9 * ReferenceStored, 1.1 * ReferenceStored);
        Assert.Equal(0, run.Imbalance);
    }

    // OH12: the first filling of a dry ditch 1 m wide arrives some 20 % late, an accepted datum: only noted.
    [Fact]
    public void AWideDitch_FilledDry_Arrives()
    {
        var run = Run(StrokeOf("straight0"), Wide, WideInflow);

        output.WriteLine($"OH12, 1 m wide: {run} (reference with 8 times the substeps: 12 min, 62.5 m3)");
        Assert.True(run.ArrivalMinute < Minutes);
        Assert.Equal(0, run.Imbalance);
    }

    private sealed record Result(double ArrivalMinute, double[] Steady, double Stored, long Imbalance)
    {
        public override string ToString() =>
            $"arrival {ArrivalMinute} min, steady {string.Join(" / ", Steady.Select(flow => $"{flow:0.0000}"))} m3/s, "
            + $"stored {Stored:0.0} m3, imbalance {Imbalance}";
    }

    private static Result Run(Stroke stroke, int widthCm, double inflow)
    {
        var (placed, cellsX, cellsZ) = OnAMap(stroke);
        var polyline = PolylineOf(placed);
        var chain = ChannelResolve.ResolveChannel(placed, cellsX, cellsZ, new Free());
        Assert.Equal(ChannelFault.None, chain.Fault);

        var shape = new GridShape(cellsX, cellsZ, ChunkSide);
        var parameters = WaterTestValley.Parameters with { StepSeconds = StepSeconds };
        using var canal = new ChannelTestSolver(
            shape, (x, z) => Ground(polyline, x, z), parameters: parameters);

        var (cells, signs) = Walk(shape, polyline[0], chain.Faces);
        var edits = new List<ChannelEdit>();
        var bed = BaseMetres - (DitchFall * chain.Faces[0].LengthMm / 2000.0) - DitchDepthMetres;
        for (var k = 0; k < chain.Faces.Count; k++)
        {
            var (face, length) = chain.Faces[k];
            bed -= k > 0 ? DitchFall * length / 1000.0 : 0;
            edits.Add(canal.Channel(face, bed, widthCm, ChannelQuantisation.LengthCm(length)));
        }

        var controls = ControlsMm.Select(at => FaceAt(chain.Faces, at)).ToArray();
        var unitsPerStep = (int)Math.Round(inflow * StepSeconds / CubicMetresPerUnit);
        var input = new WaterStepInput
        {
            RiverInflows = [new WaterDeposit(cells[0], unitsPerStep)],
            Outlets = [cells[^1]],
        };
        var first = input with { ChannelEdits = ChannelTestSolver.Edits(edits).ChannelEdits };
        var flows = controls.Select(_ => new double[Minutes]).ToArray();
        var width = widthCm / 100.0;
        var outflow = 0L;
        for (var step = 0; step < Minutes * StepsPerMinute; step++)
        {
            outflow += canal.Step(Substeps, step == 0 ? first : input).OutflowUnits;
            var state = canal.State;
            for (var c = 0; c < controls.Length; c++)
            {
                var face = chain.Faces[controls[c]].Face;
                var discharge = (state.ChannelFlowAt(face) * width) + (state.FlowAt(face) * ((CellMm / 1000.0) - width));
                flows[c][step / StepsPerMinute] += signs[controls[c]] * discharge / StepsPerMinute;
            }
        }

        var arrival = Array.FindIndex(flows[^1], flow => flow >= inflow / 2);
        var total = canal.Total;

        return new Result(
            arrival < 0 ? Minutes : arrival,
            [.. flows.Select(flow => flow.TakeLast(SteadyMinutes).Average())],
            total * CubicMetresPerUnit,
            ((long)unitsPerStep * Minutes * StepsPerMinute) - outflow - total);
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

    private static int FaceAt(IReadOnlyList<ResolvedFace> faces, int alongMm)
    {
        var along = 0;
        for (var k = 0; k < faces.Count; k++)
        {
            along += faces[k].LengthMm;
            if (along >= alongMm)
            {
                return k;
            }
        }

        return faces.Count - 1;
    }

    // The cells of the chain from its head, and for each face +1 if the ditch crosses it east or south.
    private static (List<CellIndex> Cells, int[] Signs) Walk(
        GridShape shape, Mm2 head, IReadOnlyList<ResolvedFace> faces)
    {
        var at = shape.IndexOf(new GridCell((int)(head.X / CellMm), (int)(head.Z / CellMm))).Value;
        var cells = new List<CellIndex> { new(at) };
        var signs = new int[faces.Count];
        for (var k = 0; k < faces.Count; k++)
        {
            var owner = faces[k].Face.Value / 2;
            var other = owner + (faces[k].Face.Value % 2 == 0 ? 1 : shape.WidthCells);
            Assert.True(at == owner || at == other, $"Face {k} does not follow the chain.");
            signs[k] = at == owner ? 1 : -1;
            at = at == owner ? other : owner;
            cells.Add(new CellIndex(at));
        }

        return (cells, signs);
    }

    // It falls with the distance along the trace and, on its right, with the distance from it.
    private static double Ground(IReadOnlyList<Mm2> polyline, int x, int z)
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
        "turn90" => Lines(new(1_000, 1_000), new(151_000, 1_000), new(151_000, 151_000)),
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

        var rest = TotalMm - (int)((primitives.Count) * quarter);
        var end = heading * Math.PI / 2;
        var last = points[^1].Position;
        points.Add(new(new Mm2(
            last.X + (int)Math.Round(rest * Math.Cos(end)), last.Z + (int)Math.Round(rest * Math.Sin(end)))));
        primitives.Add(default);

        return new Stroke([.. points], [.. primitives]);
    }

    private sealed class Free : IFaceReader
    {
        public FaceUse UseOf(FaceIndex face) => FaceUse.Free;
    }
}
