using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Presentation.Tools;

/// <summary>The level the eyedropper reads at a point, for the wall and for filling alike (rules 19 and 23).</summary>
/// <param name="Units">In the units of the terrain's elevation, 10 000 to the metre.</param>
public readonly record struct PointElevationSample(int Units)
{
    /// <summary>Over walls, the highest of their crowns; otherwise, the ground.</summary>
    public static PointElevationSample At(int groundUnits, IReadOnlyList<int> wallCrownUnits) =>
        new(wallCrownUnits.Count > 0 ? wallCrownUnits.Max() : groundUnits);
}
