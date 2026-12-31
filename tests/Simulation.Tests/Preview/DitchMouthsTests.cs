using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Preview;

/// <summary>Story obras-hidraulicas 041: the stretches of a chain of cells that stay out of the holes.</summary>
public sealed class DitchMouthsTests
{
    private const int Land = 100;
    private const int Low = 50;

    // A chain is told a letter per cell: L land, h a lower cell of water or trench, f one filled back to the land.
    [Theory]
    [InlineData("LLLhhh", "0+3>")]
    [InlineData("hhhLLL", "<2+3")]
    [InlineData("LLhLL", "0+2>,<2+2")]
    [InlineData("LhLhL", "0+1>,<1+2>,<3+1")]
    [InlineData("hhLhh", "<1+2>")]
    [InlineData("hhhh", "")]
    [InlineData("LLLL", "0+3")]
    [InlineData("LLfffLL", "0+6")]
    public void Split_GivesTheStretchesOfLandWithTheirMouths(string cells, string expected)
    {
        var chain = cells.Select((_, i) => new CellIndex(i)).ToList();
        var candidates = chain.Where(cell => cells[cell.Value] != 'L').ToHashSet();

        var stretches = DitchMouths.Split(chain, candidates, cell => cells[cell.Value] == 'h' ? Low : Land);

        Assert.Equal(expected, string.Join(",", stretches.Select(Told)));
    }

    // Through corners, grazing the lines of the grid and bent: no stretch is left without a cut.
    [Theory]
    [InlineData(0)]
    [InlineData(2_500)]
    [InlineData(-4_000)]
    public void Cut_AtAnyAngle_GivesEveryStretchFromItsFirstCellToItsLast(int sagittaMm)
    {
        var shape = new GridShape(32, 32, 16);
        var free = new Free();
        for (var endZ = 11_000; endZ <= 49_000; endZ += 1_000)
        {
            var stroke = new Stroke(
                [new(new(11_000, 11_000)), new(new(49_000, endZ))], [new Primitive(sagittaMm)]);
            var faces = GridResolve.ResolveChannel(stroke, 32, 32, free).Faces.Select(face => face.Face).ToList();
            var cells = CellsOf(stroke, faces, shape);
            var holes = Enumerable.Range(0, shape.CellCount).Select(cell => new CellIndex(cell))
                .Where(cell => shape.CellAt(cell).X is 8 or 15 or 16).ToHashSet();
            var stretches = DitchMouths.Split(cells, holes, cell => holes.Contains(cell) ? Low : Land);

            Assert.NotEmpty(stretches);
            var cuts = DitchMouths.Cut(stroke, faces, stretches, shape, minRadiusMm: 2_000, holes.Contains);
            Assert.Equal(stretches, cuts.Select(cut => cut.Stretch));
            Assert.All(cuts, cut =>
            {
                var (stretch, piece) = cut;

                Assert.True(piece is not null, $"to z {endZ}: {Told(stretch)} of {faces.Count}");
                var given = GridResolve.ResolveChannel(piece.Stroke, 32, 32, free).Faces;
                var ends = CellsOf(piece.Stroke, [.. given.Select(face => face.Face)], shape);
                Assert.Equal(
                    (cells[stretch.FirstFace], cells[stretch.FirstFace + stretch.FaceCount]), (ends[0], ends[^1]));
            });
        }
    }

    // With every other cell a hole there is no way through; it has to be said, not left out.
    [Fact]
    public void Cut_AStretchThatNoCutGives_IsToldWithoutAPiece()
    {
        var shape = new GridShape(32, 32, 16);
        var stroke = new Stroke([new(new(11_000, 11_000)), new(new(49_000, 11_000))], [default(Primitive)]);
        var faces = GridResolve.ResolveChannel(stroke, 32, 32, new Free()).Faces.Select(face => face.Face).ToList();
        var stretch = new DitchStretch(2, 5, OpensAtStart: true, OpensAtEnd: true);

        var cut = Assert.Single(DitchMouths.Cut(stroke, faces, [stretch], shape, minRadiusMm: 2_000, _ => true));

        Assert.Equal((stretch, null), (cut.Stretch, cut.Piece));
    }

    private static List<CellIndex> CellsOf(Stroke stroke, List<FaceIndex> faces, GridShape shape)
    {
        var cells = new List<CellIndex> { GridResolve.StartCellOf(GridResolve.PolylineOf(stroke), shape.WidthCells) };
        foreach (var face in faces)
        {
            var owner = face.Value / 2;
            var other = owner + (face.Value % 2 == 1 ? shape.WidthCells : 1);
            cells.Add(new CellIndex(cells[^1].Value == owner ? other : owner));
        }

        return cells;
    }

    private sealed class Free : IFaceReader
    {
        public FaceUse UseOf(FaceIndex face) => FaceUse.Free;
    }

    // "<" is a mouth at the start, ">" one at the end; then the first face and how many.
    private static string Told(DitchStretch stretch) =>
        $"{(stretch.OpensAtStart ? "<" : string.Empty)}{stretch.FirstFace}+{stretch.FaceCount}" +
        (stretch.OpensAtEnd ? ">" : string.Empty);
}
