using System;
using System.Collections.Generic;
using Godot;
using TheGrass.Content;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Game.Tools;

/// <summary>
/// The "queued" mark of the confirmed plans in the world (story 018b-2b-3): a dashed line along the strokes of each plan
/// and a text over its first point, so it differs from a plan not yet confirmed without depending on colour. No shading
/// and no fog, and the ground hides it. It is built again only when the queue or the language changes.
/// </summary>
internal sealed partial class QueuedPlanMarks : MeshInstance3D
{
    // Technical values: how far the line floats over the ground so it does not flicker, and its shape as parts of the
    // tile of the patterns of data/ (a dash and a gap are a tile each; the line is half a tile wide).
    private const float LiftOverGroundM = 0.1f;
    private const float TilesPerDashAndGap = 2f;
    private const float HalfWidthInTiles = 0.25f;
    private const float MillimetresPerMetre = 1000f;

    private static readonly TextKey QueuedText = new("tools.mark.queued");

    private readonly ImmediateMesh _mesh = new();
    private readonly List<Label3D> _labels = [];
    private readonly List<(Vector2 From, Vector2 To)> _chords = [];
    private TerrainHeightSampler _ground = null!;
    private ITextCatalogue _catalogue = null!;
    private PlanViewParameters _look = null!;
    private TrenchViewParameters _textLook = null!;
    private StandardMaterial3D _material = null!;
    private float _stepM;

    public override void _Ready()
    {
        Mesh = _mesh;
        CastShadow = ShadowCastingSetting.Off;
    }

    /// <param name="textLook">The size of a text that keeps it on the screen at any distance, that of the warnings.</param>
    /// <param name="stepM">The longest piece of the line, so it follows the relief.</param>
    public void Attach(
        TerrainHeightSampler ground, ITextCatalogue catalogue, PlanViewParameters look, TrenchViewParameters textLook, float stepM)
    {
        (_ground, _catalogue, _look, _textLook, _stepM) = (ground, catalogue, look, textLook, stepM);
        _material = DashedMaterial(PlanMaterials.ColourOf(look.UnknownColour, look.PlanOpacity));
    }

    public void Draw(IReadOnlyList<IReadOnlyList<PlanStroke>> plans)
    {
        _mesh.ClearSurfaces();
        foreach (var label in _labels)
        {
            label.Visible = false;
        }

        if (plans.Count == 0)
        {
            return;
        }

        _mesh.SurfaceBegin(Godot.Mesh.PrimitiveType.Triangles, _material);
        for (var plan = 0; plan < plans.Count; plan++)
        {
            foreach (var stroke in plans[plan])
            {
                AddStroke(stroke);
            }

            ShowLabel(plan, plans[plan][0].Points[0]);
        }

        _mesh.SurfaceEnd();
    }

    public void Retext()
    {
        foreach (var label in _labels)
        {
            label.Text = _catalogue.Text(QueuedText);
        }
    }

    // The dashes run on along the whole stroke: the length travelled is the U of the pattern.
    private void AddStroke(PlanStroke stroke)
    {
        _chords.Clear();
        for (var i = 0; i < stroke.Spans.Count; i++)
        {
            var (start, end, sagitta) = (stroke.Points[i], stroke.Points[i + 1], stroke.Spans[i].Primitive.SagittaMm);
            var vertices = new Mm2[ArcSampling.ChordCount(start, end, sagitta) + 1];
            ArcSampling.WriteVertices(start, end, sagitta, vertices);
            for (var chord = 1; chord < vertices.Length; chord++)
            {
                _chords.Add((MetresOf(vertices[chord - 1]), MetresOf(vertices[chord])));
            }
        }

        var travelled = 0f;
        foreach (var (from, to) in _chords)
        {
            travelled = AddChord(from, to, travelled);
        }
    }

    private float AddChord(Vector2 from, Vector2 to, float travelled)
    {
        var length = from.DistanceTo(to);
        var pieces = Math.Max(1, Mathf.CeilToInt(length / _stepM));
        var aside = (to - from).Normalized().Orthogonal() * (HalfWidthInTiles * (float)_look.PatternTileM);
        var period = TilesPerDashAndGap * (float)_look.PatternTileM;
        for (var piece = 0; piece < pieces; piece++)
        {
            var (near, far) = (from.Lerp(to, (float)piece / pieces), from.Lerp(to, (piece + 1f) / pieces));
            var nearU = (travelled + (length * piece / pieces)) / period;
            var farU = (travelled + (length * (piece + 1) / pieces)) / period;
            AddVertex(near - aside, nearU);
            AddVertex(far - aside, farU);
            AddVertex(far + aside, farU);
            AddVertex(near - aside, nearU);
            AddVertex(far + aside, farU);
            AddVertex(near + aside, nearU);
        }

        return travelled + length;
    }

    private void AddVertex(Vector2 metres, float u)
    {
        _mesh.SurfaceSetUV(new Vector2(u, 0.5f));
        _mesh.SurfaceAddVertex(OnGround(metres, LiftOverGroundM));
    }

    private void ShowLabel(int index, Mm2 first)
    {
        if (index == _labels.Count)
        {
            _labels.Add(NewLabel());
        }

        var label = _labels[index];
        label.Text = _catalogue.Text(QueuedText);
        label.Position = OnGround(MetresOf(first), (float)_look.LabelLiftM);
        label.Visible = true;
    }

    // With depth test, unlike the texts of the plan being drawn: the ground hides the marks of the work.
    private Label3D NewLabel()
    {
        var label = new Label3D
        {
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FixedSize = true,
            PixelSize = (float)_textLook.WarningPixelSizeRatio,
            FontSize = _textLook.WarningFontSizePx,
            OutlineSize = _textLook.WarningOutlinePx,
        };
        AddChild(label);
        return label;
    }

    private Vector3 OnGround(Vector2 metres, float liftM) =>
        new(metres.X, _ground.HeightAt(new WorldPoint(metres.X, metres.Y)) + liftM, metres.Y);

    private static Vector2 MetresOf(Mm2 point) => new(point.X / MillimetresPerMetre, point.Z / MillimetresPerMetre);

    // Half of the texture is clear: repeated along U it is the dashed line.
    private static StandardMaterial3D DashedMaterial(Color colour)
    {
        var image = Image.CreateEmpty(2, 1, false, Image.Format.Rgba8);
        image.SetPixel(0, 0, Colors.White);
        image.SetPixel(1, 0, Colors.Transparent);
        return new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            DisableFog = true,
            AlbedoColor = colour,
            AlbedoTexture = ImageTexture.CreateFromImage(image),
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
    }
}
