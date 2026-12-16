using System;
using System.Collections.Generic;
using TheGrass.Presentation.View;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

// From the byte the simulation publishes to the colour of its substrate (render-del-terreno-y-camara 028a).
public class SubstratePaletteTests
{
    private static readonly PaintColour Grey = new(1, 2, 3);
    private static readonly PaintColour Ochre = new(4, 5, 6);
    private static readonly PaintColour Red = new(7, 8, 9);

    private static readonly Dictionary<string, PaintColour> Colours =
        new(StringComparer.Ordinal) { ["rock"] = Grey, ["sand"] = Ochre, ["clay"] = Red };

    // CA-H028a-2
    [Fact]
    public void ColourOf_EachByte_IsTheColourOfTheIdAtThatPlace()
    {
        var palette = new SubstratePalette(["rock", "sand", "clay"], Colours);

        Assert.Equal([Grey, Ochre, Red], [palette.ColourOf(0), palette.ColourOf(1), palette.ColourOf(2)]);
    }

    // CA-H028a-2
    [Fact]
    public void ColourOf_TheSameIdsInAnotherOrder_KeepsTheColourOfEachSubstrate()
    {
        var palette = new SubstratePalette(["clay", "rock", "sand"], Colours);

        Assert.Equal([Red, Grey, Ochre], [palette.ColourOf(0), palette.ColourOf(1), palette.ColourOf(2)]);
    }

    // CA-H028a-2
    [Fact]
    public void Constructor_AnIdWithoutColour_FailsNamingIt()
    {
        var error = Assert.Throws<ArgumentException>(() => new SubstratePalette(["rock", "lava"], Colours));

        Assert.Contains("lava", error.Message, StringComparison.Ordinal);
    }

    // CA-H028a-2
    [Fact]
    public void Constructor_AColourOfASubstrateTheGameDoesNotList_IsNoError()
    {
        var palette = new SubstratePalette(["sand"], Colours);

        Assert.Equal(Ochre, palette.ColourOf(0));
    }
}
