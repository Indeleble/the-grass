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
}
#endif
