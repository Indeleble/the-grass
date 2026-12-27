using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using TheGrass.Content;
using TheGrass.Presentation.Tools;

namespace TheGrass.Game.Tools;

/// <summary>
/// The materials of the drawn plan: each class its colour and its own pattern, so validity is never only a colour
/// (rule 3 of the tools), with the borders of what is placed and of the ghost. How they look is data. The fills of a
/// plan whose triangles overlap, that of the terrain, blend each pixel only once (story 101).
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
    // Technical values: the order of the fills that blend once, by class (unknown, buildable, adjusted and not
    // buildable). The first drawn is the one seen, so the gravest goes first; unknown, the ghost's, goes before
    // buildable so that it still shows over it. All of them before the borders, which they must not hide, and before
    // the marks of the road edit (from -6 up), which show over a pending plan of the terrain.
    private static readonly int[] SingleFillPriorities = [-8, -7, -9, -10];

    private const string SingleFillShaderPath = "res://Tools/plan_fill.gdshader";
    private static readonly StringName AlbedoUniform = "albedo";
    private static readonly StringName PatternUniform = "pattern";
    private static readonly StringName UvScaleUniform = "uv_scale";

    private readonly Material[] _fills = new Material[4];
    // Those of the fills that blend once, with their colour while not pending; empty for a plan without overlaps.
    private readonly List<(ShaderMaterial Material, Color Colour)> _singleFills = [];
    private readonly StandardMaterial3D[] _borders = new StandardMaterial3D[4];
    private readonly StandardMaterial3D[] _ghostBorders = new StandardMaterial3D[4];
    private readonly StandardMaterial3D _changingBorder;
    private readonly StandardMaterial3D _changingGhostBorder;
    private readonly PlanViewParameters _view;

    // Every material of the plan with its alpha while it is not pending.
    private readonly (StandardMaterial3D Material, float Alpha)[] _opacities;

    /// <param name="fillsBlendOnce">Where two fills overlap, only that of the gravest class is seen.</param>
    public PlanMaterials(PlanViewParameters view, bool fillsBlendOnce)
    {
        _view = view;
        BuildFills(fillsBlendOnce);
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
        [
            .. _fills.OfType<StandardMaterial3D>(), .. _borders, .. _ghostBorders,
            Changing, _changingBorder, _changingGhostBorder, Silhouette,
        ];
        _opacities = Array.ConvertAll(all, material => (material, material.AlbedoColor.A));
    }

    /// <summary>The dashed line of what was drawn under an adjusted part (story 041b).</summary>
    public StandardMaterial3D Silhouette { get; }

    /// <summary>The fill of a built road that changes, with no class yet.</summary>
    public StandardMaterial3D Changing { get; }

    public Material Fill(PlanMarkClass markClass) => _fills[(int)markClass];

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

        foreach (var (material, _) in _singleFills)
        {
            material.SetShaderParameter(UvScaleUniform, uvScale.X);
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

        foreach (var (material, colour) in _singleFills)
        {
            material.SetShaderParameter(AlbedoUniform, colour with { A = colour.A * factor });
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

    // Dots for unknown, plain for buildable, stripes for adjusted and crossed diagonals for not buildable.
    private void BuildFills(bool blendOnce)
    {
        ImageTexture?[] patterns =
        [
            PatternOf((x, y) => x % PatternBlockPx < PatternLinePx && y % PatternBlockPx < PatternLinePx),
            null,
            PatternOf((_, y) => y % PatternBlockPx < PatternLinePx),
            PatternOf((x, y) =>
                (x + y) % PatternSizePx < PatternLinePx || (x - y + PatternSizePx) % PatternSizePx < PatternLinePx),
        ];
        var shader = blendOnce ? GD.Load<Shader>(SingleFillShaderPath) : null;
        for (var index = 0; index < _fills.Length; index++)
        {
            var colour = ColourOf((PlanMarkClass)index);
            _fills[index] = shader is null
                ? MaterialOf(colour, patterns[index])
                : SingleFillOf(shader, colour, patterns[index], SingleFillPriorities[index]);
        }
    }

    private ShaderMaterial SingleFillOf(Shader shader, Color colour, Texture2D? pattern, int priority)
    {
        var material = new ShaderMaterial { Shader = shader, RenderPriority = priority };
        material.SetShaderParameter(AlbedoUniform, colour);
        if (pattern is not null)
        {
            material.SetShaderParameter(PatternUniform, pattern);
        }

        _singleFills.Add((material, colour));
        return material;
    }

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
