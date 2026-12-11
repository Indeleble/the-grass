using System.Collections.Generic;
using System.Linq;
using Godot;

namespace TheGrass.Game.Text;

/// <summary>
/// The engine side of <see cref="LayoutOverlapChecker"/>: it takes the visible controls without controls inside and
/// checks them against the screen, or against its container when they are inside one that scrolls.
/// </summary>
public static class ControlTreeLayout
{
    /// <returns>One line in English per problem, naming the controls and the screen.</returns>
    public static IReadOnlyList<string> Check(Node screen, Rect2 viewport)
    {
        var problems = new List<string>();
        CheckArea(screen, [screen], viewport, problems);
        return problems;
    }

    private static void CheckArea(Node screen, IEnumerable<Node> roots, Rect2 area, List<string> problems)
    {
        var controls = new List<Control>();
        var scrolls = new List<ScrollContainer>();
        foreach (var root in roots)
        {
            Collect(root, controls, scrolls);
        }

        var boxes = controls.Select((control, index) => ToBox(index, control.GetGlobalRect()));
        foreach (var problem in LayoutOverlapChecker.Find(boxes, ToBox(-1, area)))
        {
            var first = screen.GetPathTo(controls[problem.First]);
            problems.Add(problem.Second is { } second
                ? $"screen '{screen.Name}': '{first}' overlaps '{screen.GetPathTo(controls[second])}'"
                : $"screen '{screen.Name}': '{first}' leaves its area");
        }

        foreach (var scroll in scrolls)
        {
            CheckArea(screen, scroll.GetChildren(), ContentArea(scroll), problems);
        }
    }

    private static void Collect(Node node, List<Control> controls, List<ScrollContainer> scrolls)
    {
        if (node is CanvasItem { Visible: false })
        {
            return;
        }

        if (node is ScrollContainer scroll)
        {
            controls.Add(scroll);
            scrolls.Add(scroll);
        }
        else if (node is Control control && !node.GetChildren().OfType<Control>().Any())
        {
            controls.Add(control);
        }
        else
        {
            foreach (var child in node.GetChildren())
            {
                Collect(child, controls, scrolls);
            }
        }
    }

    // Along an axis that scrolls, what is further than the container can still be reached.
    private static Rect2 ContentArea(ScrollContainer scroll)
    {
        var area = scroll.GetGlobalRect();
        foreach (var content in scroll.GetChildren().OfType<Control>())
        {
            var rect = content.GetGlobalRect();
            if (scroll.VerticalScrollMode != ScrollContainer.ScrollMode.Disabled)
            {
                area = area.Expand(new Vector2(area.Position.X, rect.Position.Y)).Expand(new Vector2(area.Position.X, rect.End.Y));
            }

            if (scroll.HorizontalScrollMode != ScrollContainer.ScrollMode.Disabled)
            {
                area = area.Expand(new Vector2(rect.Position.X, area.Position.Y)).Expand(new Vector2(rect.End.X, area.Position.Y));
            }
        }

        return area;
    }

    private static Rect2Like ToBox(int index, Rect2 rect) =>
        new(index, rect.Position.X, rect.Position.Y, rect.Size.X, rect.Size.Y);
}
