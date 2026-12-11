using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Game.Text;

/// <summary>The rectangle of a control, with the index it is known by.</summary>
public readonly record struct Rect2Like(int Index, float X, float Y, float Width, float Height)
{
    public float Right => X + Width;

    public float Bottom => Y + Height;
}

/// <summary>Two controls on top of each other or, without a second one, a control that leaves its area.</summary>
public readonly record struct LayoutProblem(int First, int? Second);

/// <summary>Finds what a longer text breaks in a screen (CA-20). No engine types: tests compile it.</summary>
public static class LayoutOverlapChecker
{
    // Technical value: layout positions are floats, and a shared edge must not count because of rounding.
    private const float TolerancePx = 0.5f;

    /// <returns>First the controls that leave the area, then the overlapping pairs, both in the given order.</returns>
    public static IReadOnlyList<LayoutProblem> Find(IEnumerable<Rect2Like> controls, Rect2Like area)
    {
        ArgumentNullException.ThrowIfNull(controls);

        var list = controls.ToList();
        var outside = list.Where(control => Leaves(control, area)).Select(control => new LayoutProblem(control.Index, null));
        var overlapping = list.SelectMany((first, position) => list
            .Skip(position + 1)
            .Where(second => Overlap(first, second))
            .Select(second => new LayoutProblem(first.Index, second.Index)));
        return [.. outside, .. overlapping];
    }

    private static bool Leaves(Rect2Like control, Rect2Like area) =>
        control.X < area.X - TolerancePx
        || control.Y < area.Y - TolerancePx
        || control.Right > area.Right + TolerancePx
        || control.Bottom > area.Bottom + TolerancePx;

    private static bool Overlap(Rect2Like first, Rect2Like second) =>
        HasSize(first)
        && HasSize(second)
        && Math.Min(first.Right, second.Right) - Math.Max(first.X, second.X) > TolerancePx
        && Math.Min(first.Bottom, second.Bottom) - Math.Max(first.Y, second.Y) > TolerancePx;

    private static bool HasSize(Rect2Like control) => control.Width > 0 && control.Height > 0;
}
