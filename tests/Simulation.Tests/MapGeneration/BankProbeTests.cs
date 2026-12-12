using System;
using TheGrass.Simulation.MapGeneration;
using Xunit;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>The reading of widths and banks over maps made by hand (historia 023).</summary>
public sealed class BankProbeTests
{
    private const int Side = 16;
    private const int Row = 5;
    private const int ChannelColumn = 5;
    private const double MaxSlopeDeg = 5;
    private const int DryBed = 5_000;

    // On the row of the channel cell, 0.5 m short of its east edge (x = 12).
    private static readonly MapPoint At = new(11.5, 11);

    private static readonly Direction East = new(1, 0);

    [Fact]
    public void Run_IsTheExactDistanceToTheEdgeOfTheLastCell()
    {
        var map = new Grid();

        Assert.Equal(0.7, map.Probe.Run(new MapPoint(11.3, 11), East, ValleyForm.Channel), 9);
    }

    [Fact]
    public void Run_Askew_IsWhereTheRayLeavesTheCells()
    {
        var map = new Grid();
        var askew = new Direction(Math.Sqrt(0.5), Math.Sqrt(0.5));

        Assert.Equal(0.5 * Math.Sqrt(2), map.Probe.Run(At, askew, ValleyForm.Channel), 9);
    }

    [Fact]
    public void FlatBank_IsNotSteep()
    {
        Assert.False(new Grid().IsSteep());
    }

    [Fact]
    public void SteepBank_WithNoConnection_IsFound()
    {
        var map = new Grid();
        map.Set(ChannelColumn + 2, Row, ValleyForm.DryBed, 0);

        Assert.True(map.IsSteep());
    }

    [Fact]
    public void SteepBank_BesideTheConnectionButNotOnItsWay_IsFound()
    {
        var map = new Grid();
        map.Set(ChannelColumn + 2, Row, ValleyForm.DryBed, 0);
        map.Set(ChannelColumn + 2, Row + 1, ValleyForm.PondConnection, 0);

        Assert.True(map.IsSteep());
    }

    [Fact]
    public void SteepBank_ShortOfAConnectionFartherThanANodeSpacing_IsFound()
    {
        var map = new Grid();
        map.Set(ChannelColumn + 2, Row, ValleyForm.DryBed, 0);
        map.Set(ChannelColumn + 3, Row, ValleyForm.PondConnection, 0);

        Assert.True(map.IsSteep());
    }

    // The case of valle-57: one cell of dry bed between the channel and the connection.
    [Fact]
    public void Bank_WithTheConnectionOneCellPastTheEdge_IsTheMouth()
    {
        var map = new Grid();
        map.Set(ChannelColumn + 2, Row, ValleyForm.PondConnection, 0);

        Assert.False(map.IsSteep());
    }

    private sealed class Grid
    {
        private readonly ValleyForm[] _forms = new ValleyForm[Side * Side];
        private readonly int[] _heights = new int[Side * Side];

        public Grid()
        {
            for (var cell = 0; cell < _forms.Length; cell++)
            {
                (_forms[cell], _heights[cell]) = (ValleyForm.DryBed, DryBed);
            }

            for (var row = 0; row < Side; row++)
            {
                Set(ChannelColumn, row, ValleyForm.Channel, 0);
            }
        }

        public BankProbe Probe => new(_forms, _heights, Side);

        public void Set(int column, int row, ValleyForm form, int height) =>
            (_forms[(row * Side) + column], _heights[(row * Side) + column]) = (form, height);

        public bool IsSteep()
        {
            var edge = Probe.Run(At, East, ValleyForm.Channel);
            return Probe.IsSteepBank(At, East, edge, MaxSlopeDeg);
        }
    }
}
