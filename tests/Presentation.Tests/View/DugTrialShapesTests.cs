#if DEBUG
using System.Linq;
using TheGrass.Presentation.View;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

// The made-up shapes of the trial scene reach the field as the game publishes them.
public class DugTrialShapesTests
{
    private static readonly DugFieldSettings Settings = new(500, 6_000, BankSlopeRatio: 1, ToeInsetMm: 300);

    [Fact]
    public void Field_OfTheTrialScene_GivesWhatIsFilledBackAsFilledAndNotAsCut()
    {
        var field = DugTrialShapes.Field(Settings, new TerrainHeightLayout(256, 256, 16, 2f));

        var fill = field.Taken.Last();

        Assert.Empty(fill.Shapes);
        Assert.Empty(fill.Cells);
        Assert.NotEmpty(fill.Filled);
    }

    [Fact]
    public void Ditches_OfTheTrialScene_AreOfBothWidthsWithTheirBedUnderTheGround()
    {
        const int Ground = 10_000;

        var ditches = DugTrialShapes.Ditches((_, _) => Ground);

        Assert.Equal([500, 1_000], ditches.Select(ditch => ditch.WidthMm).Distinct().Order());
        Assert.Equal(ditches.Count, ditches.Select(ditch => ditch.Id).Distinct().Count());
        Assert.All(ditches.SelectMany(ditch => ditch.Faces), face => Assert.Equal(Ground - 3_000, face.BedElevationUnits));
        // A face of about a cell each, as the game resolves them.
        Assert.All(ditches.SelectMany(ditch => ditch.Faces), face => Assert.InRange(face.LengthMm, 1, 3_000));
    }

    [Fact]
    public void DenseDitches_OfTheTrialScene_LieOneEveryFourMetres()
    {
        var ditches = DugTrialShapes.DenseDitches((_, _) => 10_000);

        var rows = ditches.Select(ditch => ditch.Trace[0].Z).Order().ToList();
        Assert.True(rows.Count >= 20);
        Assert.All(rows.Zip(rows.Skip(1)), pair => Assert.Equal(4_000, pair.Second - pair.First));
    }
}
#endif
