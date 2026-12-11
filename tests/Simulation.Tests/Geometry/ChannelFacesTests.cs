using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

public class ChannelFacesTests
{
    private const int Width = 10;
    private const int Depth = 10;

    // CA-G014-1
    [Fact]
    public void ResolveChannel_AnArc_SumsTheRoundedChords()
    {
        Mm2 start = new(1000, 9000);
        Mm2 end = new(9000, 9000);
        const int sagitta = 3000;
        var vertices = new Mm2[ArcSampling.ChordCount(start, end, sagitta) + 1];
        ArcSampling.WriteVertices(start, end, sagitta, vertices);
        var expected = vertices.Zip(vertices.Skip(1), Chord).Sum();

        var chain = Resolve(new Stroke([new(start), new(end)], [new(sagitta)]));

        Assert.True(expected > 8000);
        Assert.Equal(expected, chain.LengthMm);
        Assert.Equal(expected, chain.Faces.Sum(face => face.LengthMm));
    }

    // CA-G014-2
    [Fact]
    public void ResolveChannel_EastAlongARow_CrossesTheEastFaces()
    {
        var chain = Resolve(Lines((1000, 1000), (7000, 1000)));

        Assert.Equal([East(0, 0), East(1, 0), East(2, 0)], Faces(chain));
        Assert.Equal(ChannelFault.None, chain.Fault);
    }

    [Fact]
    public void ResolveChannel_WestAndNorth_CrossesTheSameFacesInTheOtherOrder()
    {
        var west = Resolve(Lines((7000, 1000), (1000, 1000)));
        var north = Resolve(Lines((1000, 5000), (1000, 1000)));

        Assert.Equal([East(2, 0), East(1, 0), East(0, 0)], Faces(west));
        Assert.Equal([South(0, 1), South(0, 0)], Faces(north));
    }

    [Theory]
    [InlineData(1000, 1000, 3000, 3000)]
    [InlineData(1000, 3000, 3000, 1000)]
    public void ResolveChannel_ThroughAnExactCorner_GoesByTheCellOfLowerIndex(int fromX, int fromZ, int toX, int toZ)
    {
        var chain = Resolve(Lines((fromX, fromZ), (toX, toZ)));

        // South-east goes by (1, 0); north-east by (0, 0).
        FaceIndex[] expected = fromZ < toZ ? [East(0, 0), South(1, 0)] : [South(0, 0), East(0, 0)];
        Assert.Equal(expected, Faces(chain));
    }

    [Fact]
    public void ResolveChannel_AControlPointOnACorner_ChangesNothing()
    {
        var whole = Resolve(Lines((1000, 3000), (3000, 1000)));

        var split = Resolve(Lines((1000, 3000), (2000, 2000), (3000, 1000)));

        Assert.Equal(Faces(whole), Faces(split));
    }

    [Fact]
    public void ResolveChannel_AStrokeNearTheCorner_TakesTheCellsItCrosses()
    {
        var chain = Resolve(Lines((1000, 1000), (3000, 3100)));

        Assert.Equal([South(0, 0), East(0, 1)], Faces(chain));
    }

    // CA-G014-3
    [Fact]
    public void ResolveChannel_GoingBackThroughTheLastFace_DropsTheExcursionButKeepsItsLength()
    {
        var chain = Resolve(Lines((1000, 1000), (3000, 1000), (1000, 1000), (1000, 3000)));

        Assert.Equal([new ResolvedFace(South(0, 0), 6000)], chain.Faces);
        Assert.Equal(6000, chain.LengthMm);
    }

    // CA-G014-4
    [Fact]
    public void ResolveChannel_ALengthThatDoesNotDivide_SharesItWithoutLosingAMillimetre()
    {
        var chain = Resolve(Lines((1000, 1000), (7001, 1000)));

        Assert.Equal([2000, 2000, 2001], chain.Faces.Select(face => (int)face.LengthMm));
    }

    [Fact]
    public void ResolveChannel_At45DegreesCentreToCentre_GivesEachFaceHalfTheDiagonal()
    {
        var chain = Resolve(Lines((1000, 1000), (5000, 5000)));

        // T = round(4000 * sqrt 2) = 5657, shared as floor(T (k + 1) / 4) - floor(T k / 4).
        Assert.Equal([1414, 1414, 1414, 1415], chain.Faces.Select(face => (int)face.LengthMm));
    }

    // CA-G014-5
    [Fact]
    public void ResolveChannel_PassingAgainThroughAFaceOfItsOwn_IsFaceHasChannel()
    {
        var chain = Resolve(Lines((1000, 1000), (3000, 1000), (3000, 3000), (1000, 3000), (1000, 1000), (3000, 1000)));

        Assert.Equal(ChannelFault.FaceHasChannel, chain.Fault);
        Assert.Equal(East(0, 0), chain.FaultFace);
        Assert.Empty(chain.Faces);
    }

    [Theory]
    [InlineData(FaceUse.Channel, ChannelFault.FaceHasChannel)]
    [InlineData(FaceUse.Occupied, ChannelFault.FaceOccupied)]
    public void ResolveChannel_AFaceAlreadyTaken_IsAFault(FaceUse use, ChannelFault fault)
    {
        var taken = new Dictionary<FaceIndex, FaceUse> { [East(1, 0)] = use };

        var chain = Resolve(Lines((1000, 1000), (7000, 1000)), taken);

        Assert.Equal(fault, chain.Fault);
        Assert.Equal(East(1, 0), chain.FaultFace);
        Assert.Equal(6000, chain.LengthMm);
    }

    [Theory]
    [InlineData(-1, 1000)]
    [InlineData(1000, 20000)]
    public void ResolveChannel_APointOutsideTheMap_IsAFault(int x, int z)
    {
        var chain = Resolve(Lines((1000, 1000), (x, z)));

        Assert.Equal(ChannelFault.OutsideMap, chain.Fault);
    }

    [Fact]
    public void ResolveChannel_MoreThanAFaceRowHolds_IsAFault()
    {
        var points = Enumerable.Range(0, 41).Select(i => (i % 2 == 0 ? 100 : 1900, 1000)).Append((3000, 1000));

        var chain = Resolve(Lines([.. points]));

        Assert.Equal(ChannelFault.FaceTooLong, chain.Fault);
    }

    private static int Chord(Mm2 a, Mm2 b)
    {
        double x = b.X - a.X;
        double z = b.Z - a.Z;
        return (int)Math.Round(Math.Sqrt((x * x) + (z * z)), MidpointRounding.AwayFromZero);
    }

    private static Stroke Lines(params (int X, int Z)[] points) => new(
        [.. points.Select(point => new StrokePoint(new Mm2(point.X, point.Z)))],
        new Primitive[points.Length - 1]);

    private static ChannelChain Resolve(Stroke stroke, Dictionary<FaceIndex, FaceUse>? taken = null) =>
        GridResolve.ResolveChannel(stroke, Width, Depth, new Taken(taken ?? []));

    private static IEnumerable<FaceIndex> Faces(ChannelChain chain) => chain.Faces.Select(face => face.Face);

    private static FaceIndex East(int x, int z) => new(2 * ((z * Width) + x));

    private static FaceIndex South(int x, int z) => new((2 * ((z * Width) + x)) + 1);

    private sealed class Taken(Dictionary<FaceIndex, FaceUse> uses) : IFaceReader
    {
        public FaceUse UseOf(FaceIndex face) => uses.GetValueOrDefault(face);
    }
}
