using System;
using System.Collections.Generic;
using Godot;
using TheGrass.Content;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Tools;

/// <summary>
/// The "queued" mark of the confirmed plans in the world (story 018b-2b-3): a dashed line along the sections of each plan
/// and a text over its first point, so it differs from a plan not yet confirmed without depending on colour. No shading
/// and no fog, and the ground hides it. From far away the line is wider and its dashes longer, so it keeps a size on the
/// screen (story 149): its mesh is built again only when the queue or that step of scale changes.
/// </summary>
internal sealed partial class QueuedPlanMarks : MeshInstance3D
{
    // Technical values: how far the line floats over the ground so it does not flicker, and its shape as parts of the
    // tile of the patterns of data/ (a dash and a gap are a tile each; the line is half a tile wide).
    private const float LiftOverGroundM = 0.1f;
    private const float TilesPerDashAndGap = 2f;
    private const float HalfWidthInTiles = 0.25f;
    private const int TextPriority = 2;

    private static readonly TextKey QueuedText = new("tools.mark.queued");

    private readonly ImmediateMesh _mesh = new();
    private readonly List<Label3D> _labels = [];
    private TerrainHeightSampler _ground = null!;
    private TerrainPicker _sight = null!;
    private ITextCatalogue _catalogue = null!;
    private PlanViewParameters _look = null!;
    private TrenchViewParameters _textLook = null!;
    private StandardMaterial3D _material = null!;
    private float _stepM;
    private IReadOnlyList<IReadOnlyList<IReadOnlyList<System.Numerics.Vector2>>> _plans = [];
    private double _scale = 1;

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
        _sight = new TerrainPicker(ground);
        _material = DashedMaterial(PlanMaterials.ColourOf(look.UnknownColour, look.PlanOpacity));
    }

    /// <param name="plans">The line of each section of each plan, in metres of the map.</param>
    public void Draw(IReadOnlyList<IReadOnlyList<IReadOnlyList<System.Numerics.Vector2>>> plans)
    {
        _plans = plans;
        foreach (var label in _labels)
        {
            label.Visible = false;
        }

        for (var plan = 0; plan < plans.Count; plan++)
        {
            ShowLabel(plan, ToGodot(plans[plan][0][0]));
        }

        _scale = ScreenScale();
        BuildLines();
    }

    public override void _Process(double delta)
    {
        if (_plans.Count == 0)
        {
            return;
        }

        var scale = ScreenScale();
        if (scale != _scale)
        {
            _scale = scale;
            BuildLines();
        }
    }

    public void Retext()
    {
        foreach (var label in _labels)
        {
            label.Text = _catalogue.Text(QueuedText);
        }
    }

    private void BuildLines()
    {
        _mesh.ClearSurfaces();
        if (_plans.Count == 0)
        {
            return;
        }

        _mesh.SurfaceBegin(Godot.Mesh.PrimitiveType.Triangles, _material);
        foreach (var plan in _plans)
        {
            foreach (var stroke in plan)
            {
                AddStroke(stroke);
            }
        }

        _mesh.SurfaceEnd();
    }

    // One scale for the whole screen, that of the ground at the centre of the view.
    private double ScreenScale()
    {
        var viewport = GetViewport();
        if (viewport.GetCamera3D() is not { } camera)
        {
            return _scale;
        }

        var from = camera.GlobalPosition;
        var ahead = -camera.GlobalBasis.Z;
        var distance = ScreenPattern.ViewDistanceM(
            _sight,
            new System.Numerics.Vector3(from.X, from.Y, from.Z),
            new System.Numerics.Vector3(ahead.X, ahead.Y, ahead.Z),
            camera.Far);
        var metresPerPixel = CameraProjection.MetresPerPixel(distance, camera.Fov, (int)viewport.GetVisibleRect().Size.Y);
        return ScreenPattern.Scale(metresPerPixel, _look.PatternTileM, _look.PatternMinTilePx);
    }

    // The dashes run on along the whole stroke: the length travelled is the U of the pattern.
    private void AddStroke(IReadOnlyList<System.Numerics.Vector2> axis)
    {
        var travelled = 0f;
        for (var i = 1; i < axis.Count; i++)
        {
            travelled = AddChord(ToGodot(axis[i - 1]), ToGodot(axis[i]), travelled);
        }
    }

    private float AddChord(Vector2 from, Vector2 to, float travelled)
    {
        var length = from.DistanceTo(to);
        var pieces = Math.Max(1, Mathf.CeilToInt(length / _stepM));
        var tileM = (float)(_look.PatternTileM * _scale);
        var aside = (to - from).Normalized().Orthogonal() * (HalfWidthInTiles * tileM);
        var period = TilesPerDashAndGap * tileM;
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
        // Lifted more as it widens: with vertices only at its edges, a wide line would sink into convex ground.
        _mesh.SurfaceAddVertex(OnGround(metres, (float)(LiftOverGroundM * _scale)));
    }

    private void ShowLabel(int index, Vector2 first)
    {
        if (index == _labels.Count)
        {
            _labels.Add(NewLabel());
        }

        var label = _labels[index];
        label.Text = _catalogue.Text(QueuedText);
        label.Position = OnGround(first, (float)_look.LabelLiftM);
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
            // It stands on its point, so the ground does not hide half of it, and the line does not paint over it.
            VerticalAlignment = VerticalAlignment.Bottom,
            RenderPriority = TextPriority,
            OutlineRenderPriority = TextPriority - 1,
        };
        AddChild(label);
        return label;
    }

    private Vector3 OnGround(Vector2 metres, float liftM) =>
        new(metres.X, _ground.HeightAt(new WorldPoint(metres.X, metres.Y)) + liftM, metres.Y);

    private static Vector2 ToGodot(System.Numerics.Vector2 metres) => new(metres.X, metres.Y);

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
