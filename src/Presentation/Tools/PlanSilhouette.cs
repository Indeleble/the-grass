using System;
using System.Collections.Generic;
using System.Numerics;

namespace TheGrass.Presentation.Tools;

/// <summary>What the player drew under an adjusted part, as dashes (rule 3 of the tools).</summary>
public static class PlanSilhouette
{
    public static IReadOnlyList<(Vector2 From, Vector2 To)> Of(IReadOnlyList<PlanMark> marks, float dashM, float gapM) =>
        throw new NotImplementedException();
}
