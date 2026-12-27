using System;
using Godot;
using TheGrass.Content;
using TheGrass.Presentation.Tools;

namespace TheGrass.Game.Tools;

/// <summary>
/// The materials of the drawn plan: each class its colour and its own pattern, so validity is never only a colour
/// (rule 3 of the tools), with the borders of what is placed and of the ghost. How they look is data.
/// </summary>
internal sealed class PlanMaterials
{
    // Technical values: the texture of a pattern and the widths of its stripes, in its pixels.
    private const int PatternSizePx = 8;
    private const int PatternLinePx = 2;
    private const int PatternBlockPx = 4;

    // Technical values: the plan is drawn before the texts and the magnet, which keep the priorities of the engine
    // (their outlines take -1), and the silhouette, a mesh of its own, over the pieces.
    private const int PiecePriority = -3;
    private const int SilhouettePriority = -2;

    private readonly StandardMaterial3D[] _fills = new StandardMaterial3D[4];
    private readonly StandardMaterial3D[] _borders = new StandardMaterial3D[4];
    private readonly StandardMaterial3D[] _ghostBorders = new StandardMaterial3D[4];
    private readonly StandardMaterial3D _changingBorder;
    private readonly StandardMaterial3D _changingGhostBorder;
    private readonly PlanViewParameters _view;

    // Every material of the plan with its alpha while it is not pending.
    private readonly (StandardMaterial3D Material, float Alpha)[] _opacities;

    public PlanMaterials(PlanViewParameters view)
    {
        _view = view;
        // Dots for unknown, plain for buildable, stripes for adjusted and crossed diagonals for not buildable.
        _fills[0] = FillOf(PlanMarkClass.Unknown, (x, y) => x % PatternBlockPx < PatternLinePx && y % PatternBlockPx < PatternLinePx);
        _fills[1] = FillOf(PlanMarkClass.Buildable, null);
        _fills[2] = FillOf(PlanMarkClass.Adjusted, (_, y) => y % PatternBlockPx < PatternLinePx);
        _fills[3] = FillOf(
            PlanMarkClass.NotBuildable,
            (x, y) => (x + y) % PatternSizePx < PatternLinePx || (x - y + PatternSizePx) % PatternSizePx < PatternLinePx);
        for (var index = 0; index < _borders.Length; index++)
        {
            var colour = ColourOf((PlanMarkClass)index);
            _borders[index] = MaterialOf(BorderOf(colour), null);
            _ghostBorders[index] = MaterialOf(GhostBorderOf(colour), null);
        }

        // "Existing that changes" (ADR-0017 D9): a built road the plan splits or joins, with wide vertical stripes.
        var changing = ColourOf(view.ChangingColour, view.PlanOpacity);
        Changing = MaterialOf(changing, PatternOf((x, _) => x % PatternSizePx < PatternBlockPx));
        _changingBorder = MaterialOf(BorderOf(changing), null);
        _changingGhostBorder = MaterialOf(GhostBorderOf(changing), null);
        // The dark of the adjusted border.
        Silhouette = MaterialOf(BorderOf(ColourOf(PlanMarkClass.Adjusted)), null);
        Silhouette.RenderPriority = SilhouettePriority;
        StandardMaterial3D[] all =
            [.. _fills, .. _borders, .. _ghostBorders, Changing, _changingBorder, _changingGhostBorder, Silhouette];
        _opacities = Array.ConvertAll(all, material => (material, material.AlbedoColor.A));
    }

    /// <summary>The dashed line of what was drawn under an adjusted part (story 041b).</summary>
    public StandardMaterial3D Silhouette { get; }

    /// <summary>The fill of a built road that changes, with no class yet.</summary>
    public StandardMaterial3D Changing { get; }

    public StandardMaterial3D Fill(PlanMarkClass markClass) => _fills[(int)markClass];

    /// <param name="faint">The border is that of the ghost.</param>
    public StandardMaterial3D Border(PlanMarkClass markClass, bool faint) =>
        faint ? _ghostBorders[(int)markClass] : _borders[(int)markClass];

    public StandardMaterial3D ChangingBorder(bool faint) => faint ? _changingGhostBorder : _changingBorder;

    /// <summary>
    /// Widens the patterns that many times (story 149b): through the UV of the materials, so no mesh is cut again.
    /// </summary>
    public void Widen(double scale)
    {
        var uvScale = Vector3.One / (float)scale;
        foreach (var (material, _) in _opacities)
        {
            material.Uv1Scale = uvScale;
        }
    }

    /// <summary>Fades the plan while it is that of another tool than the open one (rule 7).</summary>
    public void Fade(bool pending)
    {
        var factor = pending ? (float)_view.PendingOpacityFactor : 1f;
        foreach (var (material, alpha) in _opacities)
        {
            material.AlbedoColor = material.AlbedoColor with { A = alpha * factor };
        }
    }

    public Color ColourOf(PlanMarkClass markClass) => ColourOf(
        markClass switch
        {
            PlanMarkClass.Buildable => _view.BuildableColour,
            PlanMarkClass.Adjusted => _view.AdjustedColour,
            PlanMarkClass.NotBuildable => _view.NotBuildableColour,
            _ => _view.UnknownColour,
        },
        _view.PlanOpacity);

    /// <summary>A colour of data/ with its opacity.</summary>
    public static Color ColourOf(TerrainColour colour, double opacity) =>
        Color.Color8(colour.Red, colour.Green, colour.Blue) with { A = (float)opacity };

    private Color BorderOf(Color colour)
    {
        var shade = (float)_view.BorderShade;
        return new(colour.R * shade, colour.G * shade, colour.B * shade);
    }

    private Color GhostBorderOf(Color colour) => BorderOf(colour) with { A = (float)_view.GhostBorderOpacity };

    private StandardMaterial3D FillOf(PlanMarkClass markClass, Func<int, int, bool>? dark) =>
        MaterialOf(ColourOf(markClass), dark is null ? null : PatternOf(dark));

    private static StandardMaterial3D MaterialOf(Color colour, Texture2D? pattern) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = colour,
        AlbedoTexture = pattern,
        TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        RenderPriority = PiecePriority,
    };

    // White with the pixels where 'dark' says darkened: the colour of the class shows through as stripes or blocks.
    private ImageTexture PatternOf(Func<int, int, bool> dark)
    {
        var value = (float)_view.PatternShade;
        var shade = new Color(value, value, value);
        var image = Image.CreateEmpty(PatternSizePx, PatternSizePx, false, Image.Format.Rgba8);
        image.Fill(Colors.White);
        for (var x = 0; x < PatternSizePx; x++)
        {
            for (var y = 0; y < PatternSizePx; y++)
            {
                if (dark(x, y))
                {
                    image.SetPixel(x, y, shade);
                }
            }
        }

        return ImageTexture.CreateFromImage(image);
    }
}
