using System;
using System.Collections.Generic;

namespace TheGrass.Game.Text;

/// <summary>The rectangle of a control, with the index it is known by.</summary>
public readonly record struct Rect2Like(int Index, float X, float Y, float Width, float Height);

/// <summary>Two controls on top of each other or, without a second one, a control that leaves its area.</summary>
public readonly record struct LayoutProblem(int First, int? Second);

/// <summary>Finds what a longer text breaks in a screen (CA-20). No engine types: tests compile it.</summary>
public static class LayoutOverlapChecker
{
    public static IReadOnlyList<LayoutProblem> Find(IEnumerable<Rect2Like> controls, Rect2Like area) =>
        throw new NotImplementedException();
}
