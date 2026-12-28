using System;
using Godot;
using TheGrass.Content;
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
    // Technical values of the mesh: the ring floats over the ground like the plan does (and a little higher, so it is
    // drawn over it), and its circle and the icons have a fixed number of sides.
    private const float LiftOverGroundM = 0.12f;
    private const int RingSides = 48;
    private const int IconCircleSides = 16;
    private const int RenderOverThePlan = 1;
    // The icon is drawn scaled by its depth, but culled by the box of its unscaled mesh: the box is widened so it does
    // not vanish while part of it is still on screen.
    private const float IconCullMarginM = 100f;
    private const float MillimetresPerMetre = 1000f;

    private readonly ImmediateMesh _ring = new();
    private readonly ImmediateMesh _icon = new();
    private StandardMaterial3D _ringMaterial = null!;
    private StandardMaterial3D _iconMaterial = null!;
    private MeshInstance3D _iconInstance = null!;
    private Label3D _label = null!;
    private TerrainHeightSampler _ground = null!;
    private ITextCatalogue _catalogue = null!;
    private MagnetViewParameters _look = null!;
    private MagnetMark? _shown;

    // The width and height of the text in pixels of its font, measured when it changes; zero with none.
    private Vector2 _textSize;

    public override void _Ready()
    {
        AddChild(new MeshInstance3D { Mesh = _ring, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _iconInstance = new MeshInstance3D
        {
            Mesh = _icon,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            ExtraCullMargin = IconCullMarginM,
        };
        AddChild(_iconInstance);
        _label = new Label3D
        {
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            // As the texts of the plan (story 028c): its offset, in pixels of the text, keeps on screen with it.
            FixedSize = true,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        AddChild(_label);
        Visible = false;
    }

    /// <summary>Once, before the first <see cref="Show"/>.</summary>
    public void Attach(TerrainHeightSampler ground, ITextCatalogue catalogue, MagnetViewParameters look)
    {
        (_ground, _catalogue, _look) = (ground, catalogue, look);
        _ringMaterial = MaterialOf(ColourOf(look.RingColour, look.RingOpacity), billboard: false);
        _iconMaterial = MaterialOf(ColourOf(look.IconColour), billboard: true);
        _label.PixelSize = (float)look.LabelPixelSizeRatio;
        _label.FontSize = look.LabelFontSizePx;
        _label.OutlineSize = look.LabelOutlinePx;
        _label.Offset = new Vector2(look.LabelOffsetPx, 0);
    }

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
        var above = new Vector3(centre.X, HeightAt(centre) + (float)_look.IconLiftM, centre.Y);
        _iconInstance.Position = above;
        _label.Position = above;
        DrawIcon(mark.Announcement?.Join);
        ShowText(mark.Announcement);
    }

    /// <summary>The language changed: the same mark in the new texts.</summary>
    public void Retext() => ShowText(_shown?.Announcement);

    /// <summary>Where the announcement, text and icon, is drawn, in pixels of the window; null while none is.</summary>
    public ScreenRect? AnnouncementOnScreen()
    {
        var camera = GetViewport().GetCamera3D();
        if (!IsVisibleInTree() || _textSize == Vector2.Zero || camera.IsPositionBehind(_label.GlobalPosition))
        {
            return null;
        }

        // With a fixed size, a unit of the mark covers the same pixels at any distance: those it would cover at 1 m.
        var unit = (float)(GetViewport().GetVisibleRect().Size.Y / (2 * Math.Tan(Mathf.DegToRad(camera.Fov) / 2)));
        var pixels = (float)_look.LabelPixelSizeRatio * unit;
        var anchor = camera.UnprojectPosition(_label.GlobalPosition);
        // The text starts at its offset, centred in height on the point; the outline sticks out of it.
        var from = anchor + (new Vector2(_look.LabelOffsetPx - _look.LabelOutlinePx, -(_textSize.Y / 2) - _look.LabelOutlinePx) * pixels);
        var to = anchor + (new Vector2(_look.LabelOffsetPx + _textSize.X + _look.LabelOutlinePx, (_textSize.Y / 2) + _look.LabelOutlinePx) * pixels);
        return new ScreenRect(from.X, from.Y, to.X, to.Y).WithIcon(anchor.X, (float)_look.IconSizeRatio * unit);
    }

    private void DrawRing(Vector2 centre, double? radiusM)
    {
        _ring.ClearSurfaces();
        if (radiusM is not { } outer)
        {
            return;
        }

        var inner = (float)outer * (1 - (float)_look.RingWidthRatio);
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

    // Each kind of join its own lines, in a square of the side of the icons centred on the point, facing the camera.
    private void DrawIcon(MagnetJoin? join)
    {
        _icon.ClearSurfaces();
        if (join is not { } kind)
        {
            return;
        }

        _iconMaterial.AlbedoColor = ColourOf(kind == MagnetJoin.CannotJoin ? _look.RefusedIconColour : _look.IconColour);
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
        var side = (float)_look.IconSizeRatio;
        _icon.SurfaceAddVertex(new Vector3(x1 * side, y1 * side, 0));
        _icon.SurfaceAddVertex(new Vector3(x2 * side, y2 * side, 0));
    }

    private void ShowText(MagnetAnnouncement? announcement)
    {
        if (announcement is null)
        {
            _label.Text = string.Empty;
            _textSize = Vector2.Zero;
            return;
        }

        var text = _catalogue.Format(announcement.Text, announcement.Arguments);
        var written = announcement.Reason is { } reason ? string.Join('\n', text, _catalogue.Text(reason)) : text;
        _label.Text = written;
        // The label has no font of its own.
        _textSize = ThemeDB.FallbackFont.GetMultilineStringSize(written, HorizontalAlignment.Left, -1, _label.FontSize);
    }

    // Like every mark of the interface in the world (ADR-0017 D9): no shading and no fog; over the plan.
    // The icon, the only billboard, keeps its size on screen as the text next to it does, so they never overlap.
    private static StandardMaterial3D MaterialOf(Color colour, bool billboard) => new()
    {
        FixedSize = billboard,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        DisableFog = true,
        AlbedoColor = colour,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        BillboardMode = billboard ? BaseMaterial3D.BillboardModeEnum.Enabled : BaseMaterial3D.BillboardModeEnum.Disabled,
        NoDepthTest = billboard,
        RenderPriority = RenderOverThePlan,
    };

    private static Color ColourOf(TerrainColour colour, double opacity = 1) =>
        Color.Color8(colour.Red, colour.Green, colour.Blue) with { A = (float)opacity };
}
