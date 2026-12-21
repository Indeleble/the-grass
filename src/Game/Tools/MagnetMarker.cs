using System;
using Godot;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Tools;

/// <summary>
/// The mark of the magnet in the valley (story 045): a ring with the real radius of the magnet around the point it
/// joins, and next to it the icon and the text of the announcement (rule 11). It only draws what
/// <see cref="RoadMagnetCursor"/> decided; each kind of join has its own icon shape, so it never reads by colour alone.
/// </summary>
public partial class MagnetMarker : Node3D
{
    // Technical values of the greybox: the ring floats over the ground like the plan does (and a little higher, so it is
    // drawn over it), is a band a fraction of its radius wide, and its circle and the icons have a fixed number of sides.
    private const float LiftOverGroundM = 0.12f;
    private const float RingBandFraction = 0.08f;
    private const int RingSides = 48;
    private const int IconCircleSides = 16;
    private const float IconLiftM = 3f;
    private const float IconSideM = 1.6f;
    private const float LabelPixelSizeM = 0.02f;
    private const int LabelFontSizePx = 48;
    private const int LabelOutlinePx = 12;
    private const int LabelOffsetPx = 60;
    private const int RenderOverThePlan = 1;
    private const float MillimetresPerMetre = 1000f;

    // Light and dark are told apart in greyscale; the not-joinable icon is warmer, but its shape is what says it.
    private static readonly Color RingColour = new(1f, 1f, 1f, 0.9f);
    private static readonly Color IconColour = new(1f, 1f, 1f, 1f);
    private static readonly Color RefusedColour = new(1f, 0.45f, 0.45f, 1f);

    private readonly ImmediateMesh _ring = new();
    private readonly ImmediateMesh _icon = new();
    private StandardMaterial3D _ringMaterial = null!;
    private StandardMaterial3D _iconMaterial = null!;
    private MeshInstance3D _iconInstance = null!;
    private Label3D _label = null!;
    private TerrainHeightSampler _ground = null!;
    private ITextCatalogue _catalogue = null!;
    private MagnetMark? _shown;

    public override void _Ready()
    {
        _ringMaterial = MaterialOf(billboard: false);
        _iconMaterial = MaterialOf(billboard: true);
        AddChild(new MeshInstance3D { Mesh = _ring, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _iconInstance = new MeshInstance3D { Mesh = _icon, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_iconInstance);
        _label = new Label3D
        {
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            PixelSize = LabelPixelSizeM,
            FontSize = LabelFontSizePx,
            OutlineSize = LabelOutlinePx,
            HorizontalAlignment = HorizontalAlignment.Left,
            Offset = new Vector2(LabelOffsetPx, 0),
        };
        AddChild(_label);
        Visible = false;
    }

    public void Attach(TerrainHeightSampler ground, ITextCatalogue catalogue) => (_ground, _catalogue) = (ground, catalogue);

    /// <summary>Draws the mark, or hides it for none. Called only when what the cursor shows changed.</summary>
    public void Show(MagnetMark? mark)
    {
        _shown = mark;
        Visible = mark is not null;
        if (mark is null)
        {
            return;
        }

        var centre = new Vector2(mark.Point.X / MillimetresPerMetre, mark.Point.Z / MillimetresPerMetre);
        DrawRing(centre, mark.RingRadiusM);
        var above = new Vector3(centre.X, HeightAt(centre) + IconLiftM, centre.Y);
        _iconInstance.Position = above;
        _label.Position = above;
        DrawIcon(mark.Announcement?.Join);
        ShowText(mark.Announcement);
    }

    /// <summary>The language changed: the same mark in the new texts.</summary>
    public void Retext() => ShowText(_shown?.Announcement);

    private void DrawRing(Vector2 centre, double? radiusM)
    {
        _ring.ClearSurfaces();
        if (radiusM is not { } outer)
        {
            return;
        }

        var inner = (float)outer * (1 - RingBandFraction);
        _ring.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip, _ringMaterial);
        for (var side = 0; side <= RingSides; side++)
        {
            var direction = Vector2.FromAngle(Mathf.Tau * side / RingSides);
            AddGroundVertex(centre + (direction * (float)outer));
            AddGroundVertex(centre + (direction * inner));
        }

        _ring.SurfaceEnd();
    }

    private void AddGroundVertex(Vector2 metres) =>
        _ring.SurfaceAddVertex(new Vector3(metres.X, HeightAt(metres) + LiftOverGroundM, metres.Y));

    private float HeightAt(Vector2 metres) => _ground.HeightAt(new WorldPoint(metres.X, metres.Y));

    // Each kind of join its own lines, in a square of IconSideM centred on the point, facing the camera.
    private void DrawIcon(MagnetJoin? join)
    {
        _icon.ClearSurfaces();
        if (join is not { } kind)
        {
            return;
        }

        _iconMaterial.AlbedoColor = kind == MagnetJoin.CannotJoin ? RefusedColour : IconColour;
        _icon.SurfaceBegin(Mesh.PrimitiveType.Lines, _iconMaterial);
        Shape(kind);
        _icon.SurfaceEnd();
    }

    private void Shape(MagnetJoin kind)
    {
        switch (kind)
        {
            case MagnetJoin.TJunction:
                Line(-0.5f, 0.5f, 0.5f, 0.5f);
                Line(0, 0.5f, 0, -0.5f);
                break;
            case MagnetJoin.Crossing:
                Line(-0.5f, -0.5f, 0.5f, 0.5f);
                Line(-0.5f, 0.5f, 0.5f, -0.5f);
                break;
            case MagnetJoin.NodeJoin:
                Star();
                break;
            case MagnetJoin.Extend:
                Line(-0.5f, 0, 0.5f, 0);
                Line(0.5f, 0, 0.2f, 0.3f);
                Line(0.5f, 0, 0.2f, -0.3f);
                break;
            case MagnetJoin.CloseRing:
                Circle(0, 0, 0.5f);
                break;
            case MagnetJoin.CannotJoin:
                Circle(0, 0, 0.5f);
                Line(-0.35f, -0.35f, 0.35f, 0.35f);
                break;
            case MagnetJoin.ZoomInToJoin:
                Circle(-0.1f, 0.1f, 0.3f);
                Line(0.12f, -0.12f, 0.5f, -0.5f);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "A join with no icon.");
        }
    }

    // Three lines through the centre: a node where several roads meet.
    private void Star()
    {
        for (var ray = 0; ray < 3; ray++)
        {
            var direction = Vector2.FromAngle((Mathf.Pi * ray / 3) + (Mathf.Pi / 2)) * 0.5f;
            Line(direction.X, direction.Y, -direction.X, -direction.Y);
        }
    }

    private void Circle(float x, float y, float radius)
    {
        for (var side = 0; side < IconCircleSides; side++)
        {
            var (from, to) = (Vector2.FromAngle(Mathf.Tau * side / IconCircleSides), Vector2.FromAngle(Mathf.Tau * (side + 1) / IconCircleSides));
            Line(x + (from.X * radius), y + (from.Y * radius), x + (to.X * radius), y + (to.Y * radius));
        }
    }

    private void Line(float x1, float y1, float x2, float y2)
    {
        _icon.SurfaceAddVertex(new Vector3(x1 * IconSideM, y1 * IconSideM, 0));
        _icon.SurfaceAddVertex(new Vector3(x2 * IconSideM, y2 * IconSideM, 0));
    }

    private void ShowText(MagnetAnnouncement? announcement)
    {
        if (announcement is null)
        {
            _label.Text = string.Empty;
            return;
        }

        var text = _catalogue.Format(announcement.Text, announcement.Arguments);
        _label.Text = announcement.Reason is { } reason ? string.Join('\n', text, _catalogue.Text(reason)) : text;
    }

    // Like every mark of the interface in the world (ADR-0017 D9): no shading and no fog; over the plan.
    private static StandardMaterial3D MaterialOf(bool billboard) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        DisableFog = true,
        AlbedoColor = billboard ? IconColour : RingColour,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        BillboardMode = billboard ? BaseMaterial3D.BillboardModeEnum.Enabled : BaseMaterial3D.BillboardModeEnum.Disabled,
        NoDepthTest = billboard,
        RenderPriority = RenderOverThePlan,
    };
}
