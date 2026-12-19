using System;
using System.Collections.Generic;
using Godot;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Tools;

/// <summary>
/// The plan of a road on the ground (stories 018a-1 and 018a-2): a greybox strip of the width of the road along each
/// stroke, resting on the relief. Each part has the pattern and the colour of its class and a text over it with its
/// class and its reasons, so validity is never only a colour. It is rebuilt only when the plan or what it shows
/// changes, never every frame.
/// </summary>
public partial class PlanDrawing : MeshInstance3D
{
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

    // The colours differ in hue and in lightness, and each class has its own pattern as well (rule 3 of the tools):
    // dots for unknown, plain for buildable, stripes along the road for adjusted and crossed diagonals for not buildable.
    private static readonly Color UnknownColour = new(0.8f, 0.8f, 0.8f, 0.85f);
    private static readonly Color BuildableColour = new(0.35f, 0.65f, 0.95f, 0.85f);
    private static readonly Color AdjustedColour = new(0.98f, 0.75f, 0.2f, 0.85f);
    private static readonly Color NotBuildableColour = new(0.9f, 0.25f, 0.3f, 0.85f);

    private readonly ImmediateMesh _mesh = new();
    private readonly List<Vector2> _samples = [];
    private readonly List<string> _lines = [];
    private readonly List<Label3D> _labels = [];
    private readonly StandardMaterial3D[] _materials = new StandardMaterial3D[4];
    private ITextCatalogue _catalogue = null!;
    private TerrainHeightSampler _ground = null!;
    private float _widthM;
    private float _stepM;
    private int _labelsUsed;

    public override void _Ready()
    {
        Mesh = _mesh;
        _materials[0] = MaterialOf(UnknownColour, PatternOf((x, y) => x % PatternBlockPx < PatternLinePx && y % PatternBlockPx < PatternLinePx));
        _materials[1] = MaterialOf(BuildableColour, null);
        _materials[2] = MaterialOf(AdjustedColour, PatternOf((_, y) => y % PatternBlockPx < PatternLinePx));
        _materials[3] = MaterialOf(
            NotBuildableColour,
            PatternOf((x, y) => (x + y) % PatternSizePx < PatternLinePx || (x - y + PatternSizePx) % PatternSizePx < PatternLinePx));
        CastShadow = ShadowCastingSetting.Off;
    }

    /// <param name="ground">The relief the strip rests on.</param>
    /// <param name="widthM">The width of the road.</param>
    /// <param name="stepM">How far apart the strip is sampled along a stroke, so it follows the slope.</param>
    /// <param name="catalogue">Gives the text of each key of a mark.</param>
    public void Attach(TerrainHeightSampler ground, float widthM, float stepM, ITextCatalogue catalogue)
    {
        _catalogue = catalogue;
        _ground = ground;
        _widthM = widthM;
        _stepM = stepM;
    }

    /// <summary>Draws again each mark of the model: its strip, with its pattern and colour, and its text.</summary>
    public void Redraw(IReadOnlyList<PlanMark> marks)
    {
        _mesh.ClearSurfaces();
        foreach (var label in _labels)
        {
            label.Visible = false;
        }

        _labelsUsed = 0;
        foreach (var mark in marks)
        {
            Sample(mark.Metres);
            DrawStrip(MaterialIndexOf(mark.Class));
            ShowLabel(mark);
        }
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

    private void ShowLabel(PlanMark mark)
    {
        if (mark.Texts.Count == 0)
        {
            return;
        }

        if (_labelsUsed == _labels.Count)
        {
            _labels.Add(NewLabel());
        }

        var label = _labels[_labelsUsed++];
        var middle = _samples[_samples.Count / 2];
        label.Text = TextOf(mark);
        label.Modulate = ColourOf(mark.Class);
        label.Position = new Vector3(middle.X, _ground.HeightAt(new WorldPoint(middle.X, middle.Y)) + LabelLiftM, middle.Y);
        label.Visible = true;
    }

    private string TextOf(PlanMark mark)
    {
        _lines.Clear();
        foreach (var key in mark.Texts)
        {
            _lines.Add(_catalogue.Text(key));
        }

        return string.Join('\n', _lines);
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
    private void Sample(IReadOnlyList<System.Numerics.Vector2> points)
    {
        _samples.Clear();
        _samples.Add(ToGodot(points[0]));
        for (var index = 1; index < points.Count; index++)
        {
            var (from, to) = (ToGodot(points[index - 1]), ToGodot(points[index]));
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

    private static int MaterialIndexOf(PlanMarkClass markClass) => (int)markClass;

    private static Color ColourOf(PlanMarkClass markClass) => markClass switch
    {
        PlanMarkClass.Buildable => BuildableColour,
        PlanMarkClass.Adjusted => AdjustedColour,
        PlanMarkClass.NotBuildable => NotBuildableColour,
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

    private static Vector2 ToGodot(System.Numerics.Vector2 metres) => new(metres.X, metres.Y);
}
