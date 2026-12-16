using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Routing;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 024c: what a settler can walk under a deck and onto it (roads rules 8 and 9; ADR-0014 D4). The
// ground is a double: heights are in tenths of a millimetre.
public sealed class FootbridgePassabilityTests
{
    private const int Width = 8;
    private const int Depth = 8;

    // min_clearance_height_m of data/.
    private const int ClearanceTenthMm = 20_000;

    // tan 30 degrees, as in data/.
    private static readonly Ratio MaxRise = new(577_350, 1_000_000);
    private static readonly RouteGridRule Rule = new(MaxRise, new(1, 2), new(1, 2), SectorSideCells: 16);

    private readonly FakeGround _ground = new();

    // CA-62, with the boundary.
    [Theory]
    [InlineData(17_500, false)]
    [InlineData(19_999, false)]
    [InlineData(20_000, true)]
    [InlineData(20_001, true)]
    public void UnderADeck_ACellIsWalkedOnlyWithTheClearance(int deckTenthMm, bool expected)
    {
        _ground.Decks[(3, 3)] = deckTenthMm;
        var steps = Steps();

        Assert.Equal(expected, steps.CanStep(2, 3, StepDirection.East));
        Assert.Equal(expected, steps.CanStep(3, 3, StepDirection.West));
    }

    // CA-62: the clearance is measured from the ground of the cell, a dry bed here.
    [Fact]
    public void UnderADeck_TheClearanceIsMeasuredFromTheGround()
    {
        _ground.Heights[(2, 3)] = -5_000;
        _ground.Heights[(3, 3)] = -5_000;
        _ground.Decks[(3, 3)] = 15_000;

        Assert.True(Steps().CanStep(2, 3, StepDirection.East));
    }

    // CA-62, on the grid routes read.
    [Theory]
    [InlineData(17_500, false)]
    [InlineData(20_000, true)]
    public void TheRouteGrid_TakesALowDeckForAWall(int deckTenthMm, bool expected)
    {
        _ground.Decks[(3, 3)] = deckTenthMm;
        var passability = Create(Grid());

        Assert.Equal(expected, passability.CanStep(Node(2, 3), Node(3, 3)));
        Assert.Equal(expected, passability.ZoneOf(Node(3, 3)) != ZoneId.None);
    }

    [Fact]
    public void TheRouteGrid_ClosesTheStepsUnderADeckThatIsFinishedLater()
    {
        var grid = Grid();
        var passability = Create(grid);
        _ground.Decks[(3, 3)] = 17_500;

        new RouteGridProcess(passability, new Dirty(Node(3, 3))).Run(
            new(5, 60, default, default, 5, new Ratio(1, 1), ClosesDay: false));

        Assert.False(passability.CanStep(Node(2, 3), Node(3, 3)));
        Assert.NotEmpty(passability.StepsClosedThisStep.ToArray());
        Assert.Equal(Grid().Cells.ToArray(), grid.Cells.ToArray());
    }

    // CA-62b: not from under the end of the deck nor from beside it under the deck, however low the deck is.
    [Theory]
    [InlineData(3, 3, 20_000)]
    [InlineData(3, 3, 5_000)]
    [InlineData(4, 3, 20_000)]
    [InlineData(4, 3, 5_000)]
    public void FromTheBedUnderADeck_ThereIsNoStepOntoIt(int x, int z, int deckTenthMm)
    {
        _ground.Decks[(3, 3)] = deckTenthMm;
        _ground.Decks[(4, 3)] = deckTenthMm;

        Assert.False(Steps().CanStepBetweenGroundAndDeck(x, z, new DeckSite(3, 3, deckTenthMm, IsEnd: true)));
    }

    // CA-60 at its two angles, 26.57 and 36.87 degrees, over the 2 m of a cell, and the limit of 30 degrees.
    [Theory]
    [InlineData(10_000, true)]
    [InlineData(11_547, true)]
    [InlineData(11_548, false)]
    [InlineData(15_000, false)]
    public void OntoTheFirstSiteOfADetachedFootbridge_TheStepIsThatOfTheGround(int deckTenthMm, bool expected)
    {
        _ground.Decks[(3, 3)] = deckTenthMm;

        Assert.Equal(expected, Steps().CanStepBetweenGroundAndDeck(2, 3, new DeckSite(3, 3, deckTenthMm, IsEnd: true)));
    }

    // CA-60b.
    [Fact]
    public void FromAFinishedAccess_TheStepOntoTheDeckIsOpen()
    {
        _ground.Decks[(3, 3)] = 15_000;
        _ground.Road.Add((2, 3));
        _ground.Road.Add((3, 3));

        Assert.True(Steps().CanStepBetweenGroundAndDeck(2, 3, new DeckSite(3, 3, 15_000, IsEnd: true)));
    }

    // ADR-0014 D4: a deck meets the ground only at its ends.
    [Fact]
    public void OntoASiteThatIsNoEnd_ThereIsNoStep()
    {
        _ground.Decks[(3, 3)] = 5_000;

        Assert.False(Steps().CanStepBetweenGroundAndDeck(2, 3, new DeckSite(3, 3, 5_000, IsEnd: false)));
    }

    [Theory]
    [InlineData(3, 3)]
    [InlineData(1, 3)]
    public void OntoAnEnd_OnlyFromANeighbouringCell(int x, int z)
    {
        Assert.False(Steps().CanStepBetweenGroundAndDeck(x, z, new DeckSite(3, 3, 5_000, IsEnd: true)));
    }

    [Fact]
    public void OntoAnEnd_AWallClosesTheStep()
    {
        _ground.EastWalls.Add((2, 3));

        Assert.False(Steps().CanStepBetweenGroundAndDeck(2, 3, new DeckSite(3, 3, 5_000, IsEnd: true)));
    }

    [Fact]
    public void OntoAnEnd_NotFromACellNobodyStandsOn()
    {
        _ground.Closed.Add((2, 3));

        Assert.False(Steps().CanStepBetweenGroundAndDeck(2, 3, new DeckSite(3, 3, 5_000, IsEnd: true)));
    }

    private static NodeId Node(int x, int z) => new((z * Width) + x);

    private static Passability Create(RouteGrid grid) => new(grid, new StepCost(new ToblerTable(), 1_000));

    private UnderDeckRule UnderDeck() => new(_ground, ClearanceTenthMm);

    private StepPassability Steps() => new(_ground, MaxRise, UnderDeck());

    private RouteGrid Grid() => new(Width, Depth, Rule, _ground, UnderDeck());

    private sealed class Dirty(NodeId node) : IRouteDirtyCells
    {
        private readonly CellIndex[] _cells = [new(node.Value)];

        public ReadOnlySpan<CellIndex> OfThisStep() => _cells;
    }

    private sealed class FakeGround : IRouteCellSource, IDeckSurface
    {
        public Dictionary<(int X, int Z), int> Heights { get; } = [];

        public Dictionary<(int X, int Z), int> Decks { get; } = [];

        public HashSet<(int X, int Z)> EastWalls { get; } = [];

        public HashSet<(int X, int Z)> Closed { get; } = [];

        public HashSet<(int X, int Z)> Road { get; } = [];

        public int? LowestDeckTenthMm(int x, int z) => Decks.TryGetValue((x, z), out var height) ? height : null;

        public bool HasEastWall(int x, int z) => EastWalls.Contains((x, z));

        public bool HasSouthWall(int x, int z) => false;

        public CellOccupancy Occupancy(int x, int z) =>
            Closed.Contains((x, z)) ? CellOccupancy.NoWalking : CellOccupancy.None;

        public bool IsWaterImpassable(int x, int z) => false;

        public bool IsWading(int x, int z) => false;

        public int WalkedHeightTenthMm(int x, int z) => Heights.GetValueOrDefault((x, z));

        public bool IsBuiltRoad(int x, int z) => Road.Contains((x, z));

        public bool IsSameBuiltRoad(int x, int z, int otherX, int otherZ) =>
            IsBuiltRoad(x, z) && IsBuiltRoad(otherX, otherZ);

        public bool IsMuddy(int x, int z) => false;

        public Ratio SurfaceFactor(int x, int z) => new(1, 1);

        public Ratio VegetationFactor(int x, int z) => new(1, 1);
    }
}
