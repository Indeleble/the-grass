using System.Linq;
using Godot;
using TheGrass.Content;
using TheGrass.Presentation.Tools;

namespace TheGrass.Game.Tools;

/// <summary>
/// The built walls (story 088d4b): what <see cref="BuiltWallSight"/> gives, as a solid <see cref="WallRibbon"/> that is
/// there with any tool or with none. It decides nothing.
/// </summary>
public partial class BuiltWallsNode : Node3D
{
    // Technical value: how much darker than the wall the line of its crown and ends is, so it reads at a slant.
    private const float EdgeShade = 0.5f;

    private readonly WallRibbon _ribbon = new();
    // Null until it is attached.
    private BuiltWallSight? _sight;
    private Material _fill = null!;
    private Material _edge = null!;

    public override void _Ready() => AddChild(_ribbon);

    /// <summary>Takes what says what to draw and the look of the plan, whose colour with no class the wall takes.</summary>
    public void Attach(BuiltWallSight sight, PlanViewParameters look)
    {
        _sight = sight;
        var colour = PlanMaterials.ColourOf(look.UnknownColour, opacity: 1);
        _fill = SolidOf(colour);
        _edge = SolidOf(colour.Darkened(EdgeShade));
    }

    /// <summary>Called once a frame, after the publications have been taken.</summary>
    public void Frame()
    {
        if (_sight?.TakeDrawing() is { } stretches)
        {
            _ribbon.Draw([.. stretches.Select(stations => new WallSheet(stations, _fill, _edge))]);
        }
    }

    private static StandardMaterial3D SolidOf(Color colour) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = colour,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
    };
}
