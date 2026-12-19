using System;
using System.Collections.Generic;
using Godot;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;

namespace TheGrass.Game.Tools;

/// <summary>What is shown over one part of the plan: its class (null while the validity is unknown) and its text.</summary>
public readonly record struct PartMark(PlanPartClass? Class, string Text);

/// <summary>The marks of the parts of the plan, in order; a part without one takes the fallback.</summary>
public sealed record PlanMarks(IReadOnlyList<PartMark> Parts, PartMark Fallback)
{
    public PartMark Of(int part) => part < Parts.Count ? Parts[part] : Fallback;
}

/// <summary>
/// The plan of a road on the ground (stories 018a-1 and 018a-2): a greybox strip of the width of the road along each
/// stroke, resting on the relief. Each part has the pattern and the colour of its class and a text over it with its
/// class and its reasons, so validity is never only a colour. It is rebuilt only when the plan or what it shows
/// changes, never every frame.
/// </summary>
public partial class PlanDrawing : MeshInstance3D
{
    private const double MillimetresPerMetre = 1000;

    // Technical values of the greybox: the strip floats a little over the ground so it does not flicker against it,
    // it is a flat colour with no light, and its pattern repeats every PatternTileM metres.
    private const float LiftOverGroundM = 0.08f;
    private const float PatternTileM = 1f;
    private const int PatternSizePx = 8;
    private const int PatternLinePx = 2;
    private const int PatternBlockPx = 4;
    private const float PatternShade = 0.55f;
    private const float LabelLiftM = 3f;
    private const float LabelPixelSizeM = 0.02f;
    private const int LabelFontSizePx = 48;
    private const int LabelOutlinePx = 12;

    // The colours differ in hue and in lightness, and each class has its own pattern as well (rule 3 of the tools).
    private static readonly Color UnknownColour = new(0.8f, 0.8f, 0.8f, 0.85f);
    private static readonly Color BuildableColour = new(0.35f, 0.65f, 0.95f, 0.85f);
    private static readonly Color AdjustedColour = new(0.98f, 0.75f, 0.2f, 0.85f);
    private static readonly Color NotBuildableColour = new(0.9f, 0.25f, 0.3f, 0.85f);

    private readonly ImmediateMesh _mesh = new();
    private readonly List<Vector2> _points = [];
    private readonly List<Vector2> _samples = [];
    private readonly List<Label3D> _labels = [];
    private readonly StandardMaterial3D[] _materials = new StandardMaterial3D[4];
    private TerrainHeightSampler _ground = null!;
    private float _widthM;
    private float _stepM;
    private int _drawnParts;
    private int _labelsUsed;

    public override void _Ready()
    {
        Mesh = _mesh;
        _materials[0] = MaterialOf(UnknownColour, PatternOf((x, y) => x % PatternBlockPx < PatternLinePx && y % PatternBlockPx < PatternLinePx));
        _materials[1] = MaterialOf(BuildableColour, null);
        _materials[2] = MaterialOf(AdjustedColour, PatternOf((x, y) => (x + y) % PatternSizePx < PatternLinePx));
        _materials[3] = MaterialOf(
            NotBuildableColour,
            PatternOf((x, y) => (x + y) % PatternSizePx < PatternLinePx || (x - y + PatternSizePx) % PatternSizePx < PatternLinePx));
        CastShadow = ShadowCastingSetting.Off;
    }

    /// <param name="ground">The relief the strip rests on.</param>
    /// <param name="widthM">The width of the road.</param>
    /// <param name="stepM">How far apart the strip is sampled along a stroke, so it follows the slope.</param>
    public void Attach(TerrainHeightSampler ground, float widthM, float stepM)
    {
        _ground = ground;
        _widthM = widthM;
        _stepM = stepM;
    }

    /// <summary>Draws again the strokes and the one being drawn, each part with its mark.</summary>
    public void Redraw(ToolPlan plan, PlanMarks marks)
    {
        _mesh.ClearSurfaces();
        foreach (var label in _labels)
        {
            label.Visible = false;
        }

        (_drawnParts, _labelsUsed) = (0, 0);
        foreach (var stroke in plan.Strokes)
        {
            DrawPart(stroke.Points, marks);
        }

        DrawPart(plan.CurrentStroke, marks);
    }

    // A stroke with fewer than two points draws no road and is no part of the plan.
    private void DrawPart(IReadOnlyList<Mm2> points, PlanMarks marks)
    {
        _points.Clear();
        foreach (var point in points)
        {
            _points.Add(MetresOf(point.X, point.Z));
        }

        if (_points.Count < 2)
        {
            return;
        }

        var mark = marks.Of(_drawnParts++);
        Sample();
        DrawStrip(MaterialIndexOf(mark.Class));
        ShowLabel(mark);
    }

    private void DrawStrip(int material)
    {
        _mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
        var alongM = 0f;
        for (var index = 0; index < _samples.Count; index++)
        {
            alongM += index == 0 ? 0 : _samples[index].DistanceTo(_samples[index - 1]);
            var side = SideOf(index) * (_widthM / 2);
            AddVertex(_samples[index] - side, new Vector2(alongM / PatternTileM, 0));
            AddVertex(_samples[index] + side, new Vector2(alongM / PatternTileM, _widthM / PatternTileM));
        }

        _mesh.SurfaceEnd();
        _mesh.SurfaceSetMaterial(_mesh.GetSurfaceCount() - 1, _materials[material]);
    }

    private void ShowLabel(PartMark mark)
    {
        if (mark.Text.Length == 0)
        {
            return;
        }

        if (_labelsUsed == _labels.Count)
        {
            _labels.Add(NewLabel());
        }

        var label = _labels[_labelsUsed++];
        var middle = _samples[_samples.Count / 2];
        label.Text = mark.Text;
        label.Modulate = ColourOf(mark.Class);
        label.Position = new Vector3(middle.X, _ground.HeightAt(new WorldPoint(middle.X, middle.Y)) + LabelLiftM, middle.Y);
        label.Visible = true;
    }

    private Label3D NewLabel()
    {
        var label = new Label3D
        {
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            PixelSize = LabelPixelSizeM,
            FontSize = LabelFontSizePx,
            OutlineSize = LabelOutlinePx,
            Visible = false,
        };
        AddChild(label);
        return label;
    }

    // The points of the stroke with more in between, in metres.
    private void Sample()
    {
        _samples.Clear();
        _samples.Add(_points[0]);
        for (var index = 1; index < _points.Count; index++)
        {
            var (from, to) = (_points[index - 1], _points[index]);
            var parts = Math.Max(1, (int)Math.Ceiling(from.DistanceTo(to) / _stepM));
            for (var part = 1; part <= parts; part++)
            {
                _samples.Add(from.Lerp(to, (float)part / parts));
            }
        }
    }

    // The unit vector across the stroke at a sample, from the direction between its neighbours.
    private Vector2 SideOf(int index)
    {
        var along = _samples[Math.Min(index + 1, _samples.Count - 1)] - _samples[Math.Max(index - 1, 0)];
        var direction = along.Normalized();
        return new Vector2(-direction.Y, direction.X);
    }

    private void AddVertex(Vector2 point, Vector2 uv)
    {
        _mesh.SurfaceSetUV(uv);
        _mesh.SurfaceAddVertex(new Vector3(point.X, _ground.HeightAt(new WorldPoint(point.X, point.Y)) + LiftOverGroundM, point.Y));
    }

    private static int MaterialIndexOf(PlanPartClass? partClass) => partClass is null ? 0 : 1 + (int)partClass.Value;

    private static Color ColourOf(PlanPartClass? partClass) => partClass switch
    {
        PlanPartClass.Buildable => BuildableColour,
        PlanPartClass.Adjusted => AdjustedColour,
        PlanPartClass.NotBuildable => NotBuildableColour,
        _ => UnknownColour,
    };

    private static StandardMaterial3D MaterialOf(Color colour, Texture2D? pattern) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = colour,
        AlbedoTexture = pattern,
        TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
    };

    // White with the pixels where 'dark' says darkened: the colour of the class shows through as stripes or blocks.
    private static ImageTexture PatternOf(Func<int, int, bool> dark)
    {
        var shade = new Color(PatternShade, PatternShade, PatternShade);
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

    private static Vector2 MetresOf(int xMm, int zMm) =>
        new((float)(xMm / MillimetresPerMetre), (float)(zMm / MillimetresPerMetre));
}
