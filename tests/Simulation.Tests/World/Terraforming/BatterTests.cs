using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

public class BatterTests
{
    private const double Gravel = 35;
    private const double Silt = 25;
    private const double Rock = 90;
    private const double MaxWidthM = 50;

    [Theory]
    [InlineData(0, Silt, 0)]
    [InlineData(2, Silt, 4.29)]
    [InlineData(2, 10, 11.34)]
    [InlineData(2, Gravel, 2.86)]
    [InlineData(2, Rock, 0)]
    public void Width_on_flat_ground(double dropM, double angleDeg, double expectedM) // CA-11
    {
        Assert.Equal(expectedM, Width(0, Stratum(dropM, angleDeg))!.Value, 0.01);
    }

    [Fact]
    public void No_drop_needs_no_batter_even_on_a_steeper_slope() // CA-11
    {
        Assert.Equal(0, Width(30, Stratum(0, Silt)));
    }

    [Theory]
    [InlineData(20, 19.54)]
    [InlineData(-20, 2.41)]
    [InlineData(23.08, 49.77)]
    public void Width_on_a_uniform_slope(double slopeDeg, double expectedM) // CA-12
    {
        Assert.Equal(expectedM, Width(slopeDeg, Stratum(2, Silt))!.Value, 0.01);
    }

    [Theory]
    [InlineData(23.09)]
    [InlineData(24.99)]
    [InlineData(25.00)]
    [InlineData(30)]
    public void A_batter_that_does_not_meet_the_ground_has_no_width(double slopeDeg) // CA-12
    {
        Assert.Null(Width(slopeDeg, Stratum(2, Silt)));
    }

    [Fact]
    public void With_a_wall_the_same_drop_holds_on_that_slope() // CA-12
    {
        var profile = RetainingWallProfile.Of(TerraformingSamples.Wall("stone"), Units(2));

        Assert.Equal(0, Width(30, new BatterStratum(profile.ExcessUnits, Silt)));
    }

    [Fact]
    public void Each_stratum_takes_its_own_angle() // CA-13
    {
        Assert.Equal(5.00, Width(0, Stratum(2, Gravel), Stratum(1, Silt))!.Value, 0.01);
    }

    [Fact]
    public void Rock_under_silt_is_vertical() // CA-13
    {
        Assert.Equal(2.14, Width(0, Stratum(2, Rock), Stratum(1, Silt))!.Value, 0.01);
    }

    [Fact]
    public void A_cut_into_a_slope_as_steep_as_one_of_its_strata_does_not_land() // CA-13
    {
        Assert.Null(Width(30, Stratum(2, Gravel), Stratum(1, Silt)));
    }

    [Fact]
    public void Strata_on_a_rising_slope_add_their_widths() // CA-13
    {
        Assert.Equal(15.72, Width(20, Stratum(2, Gravel), Stratum(1, Silt))!.Value, 0.01);
    }

    [Fact]
    public void A_rock_stratum_half_way_up_adds_no_width() // CA-13
    {
        var width = Width(0, Stratum(1, Gravel), Stratum(1, Rock), Stratum(1, Silt));

        Assert.Equal(3.57, width!.Value, 0.01);
    }

    [Theory]
    [InlineData("stone", 3.00, 3.00, 0)]
    [InlineData("stone", 3.01, 3.00, 0.01)]
    [InlineData("wood", 1.50, 1.50, 0)]
    [InlineData("wood", 1.51, 1.50, 0.01)]
    [InlineData("stone", 4.00, 3.00, 1.00)]
    [InlineData("stone", 0, 0, 0)]
    public void A_wall_holds_up_to_its_maximum_and_leaves_the_rest(
        string material, double dropM, double wallM, double excessM) // CA-14
    {
        var profile = RetainingWallProfile.Of(TerraformingSamples.Wall(material), Units(dropM));

        Assert.Equal(new RetainingWallProfile(Units(wallM), Units(excessM)), profile);
    }

    [Fact]
    public void The_rest_above_the_wall_is_battered() // CA-14
    {
        var profile = RetainingWallProfile.Of(TerraformingSamples.Wall("stone"), Units(4));

        Assert.Equal(2.14, Width(0, new BatterStratum(profile.ExcessUnits, Silt))!.Value, 0.01);
    }

    [Fact]
    public void A_fill_of_5_1_m_over_a_20_degree_slope_lands() // CA-79
    {
        Assert.InRange(Width(20, Stratum(5.1, Silt))!.Value, 49, MaxWidthM);
    }

    [Fact]
    public void A_fill_of_5_2_m_over_a_20_degree_slope_does_not_land() // CA-79
    {
        Assert.Null(Width(20, Stratum(5.2, Silt)));
    }

    private static double? Width(double slopeDeg, params BatterStratum[] strata) =>
        Batter.WidthM(strata, Slope(slopeDeg), MaxWidthM);

    private static BatterStratum Stratum(double thicknessM, double angleDeg) => new(Units(thicknessM), angleDeg);

    private static int Units(double metres) => (int)Math.Round(metres * Elevation.UnitsPerMetre);

    // The slope as the exact rise over run nearest to the angle the criteria name.
    private static Ratio Slope(double degrees)
    {
        const long Run = 1_000_000_000;
        return new Ratio((long)Math.Round(Math.Tan(degrees * Math.PI / 180) * Run), Run);
    }
}
