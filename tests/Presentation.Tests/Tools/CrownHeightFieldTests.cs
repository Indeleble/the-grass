using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Levels are in the units of the terrain: 10 000 to the metre.</summary>
public class CrownHeightFieldTests
{
    private const int Base = 1_025_000;
    private const int Height = 20_000;

    private readonly CrownHeightField _field = new() { HighestBaseUnits = Base };

    [Fact]
    public void TheCrown_StartsByFollowingTheTerrainAndTakesOnlyAHeight()
    {
        Assert.Equal(CrownMode.FollowsTerrain, _field.Mode);

        Assert.False(_field.TryWriteCrown(Base + Height));
        _field.WriteHeight(Height);

        Assert.Equal(Height, _field.HeightUnits);
        Assert.Null(_field.CrownUnits);
        Assert.Equal(CrownMode.FollowsTerrain, _field.Mode);
    }

    [Fact]
    public void WithAFlatTop_WritingTheHeightGivesTheLevel()
    {
        _field.SetMode(CrownMode.Flat);

        _field.WriteHeight(Height);

        Assert.Equal(Base + Height, _field.CrownUnits);
    }

    [Fact]
    public void WithAFlatTop_WritingTheLevelGivesTheHeight()
    {
        _field.SetMode(CrownMode.Flat);

        Assert.True(_field.TryWriteCrown(Base + Height));

        Assert.Equal(Height, _field.HeightUnits);
    }

    [Theory]
    [InlineData(1_019_000, -6_000)]
    [InlineData(1_025_000, 0)]
    public void TheEyedropper_SetsTheLevelAndAFlatTop_WhateverTheHeight(int level, int height)
    {
        _field.TakeSample(PointElevationSample.At(level, []));

        Assert.Equal(CrownMode.Flat, _field.Mode);
        Assert.Equal(level, _field.CrownUnits);
        Assert.Equal(height, _field.HeightUnits);
    }

    [Fact]
    public void AChangedLine_KeepsTheLevelTakenByTheEyedropper()
    {
        _field.TakeSample(PointElevationSample.At(1_019_000, []));

        _field.HighestBaseUnits = 1_000_000;

        Assert.Equal(1_019_000, _field.CrownUnits);
        Assert.Equal(19_000, _field.HeightUnits);
    }

    [Fact]
    public void AChangedLine_KeepsTheWrittenHeight()
    {
        _field.SetMode(CrownMode.Flat);
        _field.TryWriteCrown(Base);
        _field.WriteHeight(Height);

        _field.HighestBaseUnits = 1_000_000;

        Assert.Equal(Height, _field.HeightUnits);
        Assert.Equal(1_020_000, _field.CrownUnits);
    }

    [Fact]
    public void WithoutALine_OnlyWhatWasWrittenIsShown()
    {
        _field.HighestBaseUnits = null;
        _field.SetMode(CrownMode.Flat);

        _field.WriteHeight(Height);

        Assert.Equal(Height, _field.HeightUnits);
        Assert.Null(_field.CrownUnits);
    }

    [Theory]
    [InlineData(1_040_000, 15_000)]
    [InlineData(1_019_000, Height)]
    public void GoingBackToFollowTheTerrain_KeepsAHeightAboveZero(int level, int expected)
    {
        _field.WriteHeight(Height);
        _field.TakeSample(PointElevationSample.At(level, []));

        _field.SetMode(CrownMode.FollowsTerrain);

        Assert.Equal(expected, _field.HeightUnits);
        Assert.Null(_field.CrownUnits);
    }

    [Fact]
    public void ASample_GivesTheGroundWithoutAWall()
    {
        Assert.Equal(1_010_000, PointElevationSample.At(1_010_000, []).Units);
    }

    [Fact]
    public void ASample_GivesTheHighestCrownOverAWall()
    {
        Assert.Equal(1_019_000, PointElevationSample.At(1_010_000, [1_015_000, 1_019_000]).Units);
    }
}
