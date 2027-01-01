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
    private readonly WallRibbon _ribbon = new();
    // Null until it is attached.
    private BuiltWallSight? _sight;
    private Look _plain = null!;
    private Look _marked = null!;

    public override void _Ready() => AddChild(_ribbon);

    /// <summary>Takes what says what to draw and the look of the plan, whose colour with no class and border shade the
    /// wall takes; one marked to be demolished takes the colour of what cannot be built, as what is marked to be
    /// erased does.</summary>
    public void Attach(BuiltWallSight sight, PlanViewParameters look)
    {
        _sight = sight;
        _plain = LookOf(PlanMaterials.ColourOf(look.UnknownColour, opacity: 1), (float)look.BorderShade);
        _marked = LookOf(PlanMaterials.ColourOf(look.NotBuildableColour, opacity: 1), (float)look.BorderShade);
    }

    /// <summary>Called once a frame, after the publications have been taken.</summary>
    public void Frame()
    {
        if (_sight?.TakeDrawing() is { } stretches)
        {
            _ribbon.Draw([.. stretches.Select(SheetOf)]);
        }
    }

    private WallSheet SheetOf(DrawnWall wall)
    {
        var look = wall.IsMarked ? _marked : _plain;
        return new WallSheet(wall.Stations, look.Fill, look.Edge);
    }

    // The line of the crown and the ends, shaded as the border of the elevation of the plan.
    private static Look LookOf(Color colour, float shade) =>
        new(SolidOf(colour), SolidOf(new Color(colour.R * shade, colour.G * shade, colour.B * shade)));

    private static StandardMaterial3D SolidOf(Color colour) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = colour,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
    };

    private sealed record Look(Material Fill, Material Edge);
}
