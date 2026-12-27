using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using TheGrass.Content;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Game.Tools;

/// <summary>What the drawing of Edit needs.</summary>
/// <param name="Ground">The relief the roads rest on.</param>
/// <param name="Shape">The map the bands are cut to.</param>
/// <param name="StepM">The longest edge of a triangle, so the drawing follows the relief.</param>
/// <param name="Look">How what the tools draw looks, from data/.</param>
public sealed record RoadEditDrawingSetup(
    TerrainHeightSampler Ground, GridShape Shape, float StepM, PlanViewParameters Look, ITextCatalogue Catalogue);

/// <summary>
/// What Edit draws over the roads (drawing tools, rules 3, 7, 8 and 15). Each look has its own shape, so none is told by
/// its colour: only an outline for what is under the cursor, filled and outlined for what is selected, diagonal stripes
/// for what is marked, and stripes with no outline and the text "queued" for what waits in the queue. Each is built
/// again only when its list changes.
/// </summary>
internal sealed partial class RoadEditMarksDrawing : Node3D
{
    // Technical values: the parts of the tile of the patterns of data/ that an outline and its dark edge take.
    private const float OutlineInTiles = 0.25f;
    private const float EdgeInTiles = 0.5f;

    // Technical values: the order they are drawn in, all of them before the texts and the magnet.
    private const int SelectedPriority = -6;
    private const int StripesPriority = -5;
    private const int HighlightEdgePriority = -4;
    private const int HighlightPriority = -3;

    private static readonly TextKey PendingText = new("tools.mark.pending_plan");
    private static readonly TextKey QueuedText = new("tools.mark.queued");

    private Layer _highlighted = null!;
    private Layer _selected = null!;
    private Layer _marked = null!;
    private Layer _queued = null!;
    private StandardMaterial3D[] _ofMarked = [];
    private float[] _alphaOfMarked = [];
    private float _pendingFactor;
    private ToolKind? _tool;

    public void Attach(RoadEditDrawingSetup setup)
    {
        var look = setup.Look;
        var (changing, erased) = (
            PlanMaterials.ColourOf(look.ChangingColour, 1), PlanMaterials.ColourOf(look.NotBuildableColour, 1));
        var dark = Darkened(changing, (float)look.BorderShade);
        var tile = (float)look.PatternTileM;
        _selected = new Layer(
            setup,
            MaterialOf(changing with { A = (float)look.PlanOpacity }, SelectedPriority),
            [(OutlineInTiles * tile, MaterialOf(dark, SelectedPriority))]);
        _marked = new Layer(
            setup, StripesOf(erased), [(OutlineInTiles * tile, MaterialOf(erased, StripesPriority))], PendingText);
        _queued = new Layer(setup, StripesOf(erased), [], QueuedText) { TextVisible = true };
        _highlighted = new Layer(
            setup,
            null,
            [
                (EdgeInTiles * tile, MaterialOf(dark, HighlightEdgePriority)),
                (OutlineInTiles * tile, MaterialOf(changing, HighlightPriority)),
            ]);
        foreach (var layer in new[] { _selected, _marked, _queued, _highlighted })
        {
            AddChild(layer);
        }

        _ofMarked = [.. _marked.Materials];
        _alphaOfMarked = Array.ConvertAll(_ofMarked, material => material.AlbedoColor.A);
        _pendingFactor = (float)look.PendingOpacityFactor;
        _marked.Visible = false;
    }

    /// <summary>Called every frame.</summary>
    /// <param name="tool">The open tool: what is marked is a plan not confirmed, seen only with one, and faint with
    /// another than the roads. What is in the queue is always seen.</param>
    public void Show(RoadEditDrawing drawing, ToolKind? tool)
    {
        _highlighted.Draw(drawing.Highlighted);
        _selected.Draw(drawing.Selected);
        _marked.Draw(drawing.Marked);
        _queued.Draw(drawing.Queued);
        if (tool == _tool)
        {
            return;
        }

        _tool = tool;
        _marked.Visible = tool is not null;
        var isPending = tool != ToolKind.Roads;
        _marked.TextVisible = isPending;
        for (var index = 0; index < _ofMarked.Length; index++)
        {
            var alpha = _alphaOfMarked[index] * (isPending ? _pendingFactor : 1);
            _ofMarked[index].AlbedoColor = _ofMarked[index].AlbedoColor with { A = alpha };
        }
    }

    public void Retext()
    {
        _marked.Retext();
        _queued.Retext();
    }

    private static Color Darkened(Color colour, float shade) => new(colour.R * shade, colour.G * shade, colour.B * shade);

    // Like every mark of the interface in the world (ADR-0017 D9): no shading and no fog; the ground hides it.
    private static StandardMaterial3D MaterialOf(Color colour, int priority) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        DisableFog = true,
        AlbedoColor = colour,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        RenderPriority = priority,
    };

    // Diagonal stripes in a single way, with the road seen between them: what cannot be built has crossed ones, over a
    // fill. With mipmaps, so that from far away they turn into an even tint and do not shimmer.
    private static StandardMaterial3D StripesOf(Color colour)
    {
        // Technical value: the side of the texture, in its pixels; half of each row is stripe.
        const int SidePx = 32;
        var image = Image.CreateEmpty(SidePx, SidePx, false, Image.Format.Rgba8);
        image.Fill(Colors.White with { A = 0 });
        for (var x = 0; x < SidePx; x++)
        {
            for (var y = 0; y < SidePx; y++)
            {
                if ((x + y) % SidePx < SidePx / 2)
                {
                    image.SetPixel(x, y, Colors.White);
                }
            }
        }

        image.GenerateMipmaps();
        var material = MaterialOf(colour, StripesPriority);
        material.AlbedoTexture = ImageTexture.CreateFromImage(image);
        material.TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps;
        return material;
    }

    // One look: the mesh of its shapes and, if it has one, a text over the first of them.
    private sealed partial class Layer : MeshInstance3D
    {
        // Technical values: it floats over the ground, and a little over the plan, so that it does not flicker; the
        // sides of the disc of a node, and how much wider than its road it is, so that it stands out on it.
        private const float LiftOverGroundM = 0.1f;
        private const int DiscSides = 32;
        private const float DiscOverRoad = 1.6f;
        private const float MillimetresPerMetre = 1000f;

        private readonly ImmediateMesh _mesh = new();
        private readonly RoadEditDrawingSetup _setup;
        private readonly StandardMaterial3D? _fill;
        private readonly (float WidthM, StandardMaterial3D Material)[] _outlines;
        private readonly TextKey? _text;
        private readonly Label3D? _label;
        private readonly int _maxEdgeMm;
        private IReadOnlyList<RoadShape> _drawn = [];
        private bool _textVisible;

        public Layer(
            RoadEditDrawingSetup setup, StandardMaterial3D? fill,
            (float WidthM, StandardMaterial3D Material)[] outlines, TextKey? text = null)
        {
            (_setup, _fill, _outlines, _text) = (setup, fill, outlines, text);
            _maxEdgeMm = Math.Max(1, (int)Math.Round(setup.StepM * MillimetresPerMetre));
            Mesh = _mesh;
            CastShadow = ShadowCastingSetting.Off;
            if (text is not null)
            {
                _label = NewLabel(setup.Look);
                AddChild(_label);
                Retext();
            }
        }

        public IEnumerable<StandardMaterial3D> Materials =>
            _outlines.Select(outline => outline.Material).Concat(_fill is null ? [] : [_fill]);

        /// <summary>Whether the text is seen while there is something drawn.</summary>
        public bool TextVisible
        {
            get => _textVisible;
            set
            {
                _textVisible = value;
                ShowText();
            }
        }

        public void Draw(IReadOnlyList<RoadShape> shapes)
        {
            if (ReferenceEquals(shapes, _drawn))
            {
                return;
            }

            _drawn = shapes;
            _mesh.ClearSurfaces();
            var mesh = PlanPieceMesh.Of(PiecesOf(shapes), _maxEdgeMm);
            foreach (var part in mesh.Parts)
            {
                DrawFill(mesh, part.Triangles);
                foreach (var (widthM, material) in _outlines)
                {
                    DrawOutline(mesh, part.BorderLines, widthM, material);
                }
            }

            ShowText();
        }

        public void Retext()
        {
            if (_label is not null && _text is { } text)
            {
                _label.Text = _setup.Catalogue.Text(text);
            }
        }

        // A piece and its whole border per ring: a section shows where it ends, as it is what a click selects.
        private PlanPieceSet PiecesOf(IReadOnlyList<RoadShape> shapes)
        {
            var vertices = ImmutableArray.CreateBuilder<PlanPointMm>();
            var pieces = ImmutableArray.CreateBuilder<PlanPiece>();
            var border = ImmutableArray.CreateBuilder<PlanEdge>();
            foreach (var ring in shapes.SelectMany(RingsOf))
            {
                var first = vertices.Count;
                vertices.AddRange(ring.Select(point => new PlanPointMm(point.X, point.Z)));
                pieces.Add(new PlanPiece(PlanMarkClass.Unknown, [.. Enumerable.Range(first, ring.Length)]));
                border.AddRange(Enumerable.Range(0, ring.Length)
                    .Select(side => new PlanEdge(first + side, first + ((side + 1) % ring.Length))));
            }

            return new PlanPieceSet(vertices.ToImmutable(), pieces.ToImmutable(), border.ToImmutable());
        }

        private Mm2[][] RingsOf(RoadShape shape) => shape.Axis.Length == 1
            ? [DiscOf(shape.Axis.Span[0], DiscOverRoad * shape.WidthMm / 2)]
            : StrokeBand.Outline(shape.Axis, shape.WidthMm, _setup.Shape);

        private static Mm2[] DiscOf(Mm2 centre, float radiusMm) =>
            [.. Enumerable.Range(0, DiscSides).Select(side => Vector2.FromAngle(Mathf.Tau * side / DiscSides) * radiusMm)
                .Select(offset => new Mm2(centre.X + Mathf.RoundToInt(offset.X), centre.Z + Mathf.RoundToInt(offset.Y)))];

        private void DrawFill(PlanMesh mesh, ImmutableArray<int> triangles)
        {
            if (_fill is null || triangles.IsEmpty)
            {
                return;
            }

            _mesh.SurfaceBegin(Godot.Mesh.PrimitiveType.Triangles, _fill);
            foreach (var index in triangles)
            {
                AddVertex(PointOf(mesh, index));
            }

            _mesh.SurfaceEnd();
        }

        // A band along the border, and a line in it so that it is seen from any distance.
        private void DrawOutline(PlanMesh mesh, ImmutableArray<int> lines, float widthM, StandardMaterial3D material)
        {
            if (lines.IsEmpty)
            {
                return;
            }

            _mesh.SurfaceBegin(Godot.Mesh.PrimitiveType.Triangles, material);
            for (var at = 0; at < lines.Length; at += 2)
            {
                var (from, to) = (PointOf(mesh, lines[at]), PointOf(mesh, lines[at + 1]));
                var aside = (to - from).Normalized().Orthogonal() * (widthM / 2);
                AddVertex(from - aside);
                AddVertex(to - aside);
                AddVertex(to + aside);
                AddVertex(from - aside);
                AddVertex(to + aside);
                AddVertex(from + aside);
            }

            _mesh.SurfaceEnd();
            _mesh.SurfaceBegin(Godot.Mesh.PrimitiveType.Lines, material);
            foreach (var index in lines)
            {
                AddVertex(PointOf(mesh, index));
            }

            _mesh.SurfaceEnd();
        }

        private static Vector2 PointOf(PlanMesh mesh, int index) =>
            new(mesh.VerticesMm[index].X / MillimetresPerMetre, mesh.VerticesMm[index].Z / MillimetresPerMetre);

        // The stripes are laid in metres of the map, so neighbouring sections continue them without a seam.
        private void AddVertex(Vector2 metres)
        {
            _mesh.SurfaceSetUV(metres / (float)_setup.Look.PatternTileM);
            _mesh.SurfaceAddVertex(OnGround(metres, LiftOverGroundM));
        }

        private Vector3 OnGround(Vector2 metres, float liftM) =>
            new(metres.X, _setup.Ground.HeightAt(new WorldPoint(metres.X, metres.Y)) + liftM, metres.Y);

        private void ShowText()
        {
            if (_label is null)
            {
                return;
            }

            _label.Visible = TextVisible && _drawn.Count > 0;
            if (_drawn.Count > 0)
            {
                var axis = _drawn[0].Axis.Span;
                var middle = MetresOf(axis[(axis.Length - 1) / 2]).Lerp(MetresOf(axis[axis.Length / 2]), 0.5f);
                _label.Position = OnGround(middle, (float)_setup.Look.LabelLiftM);
            }
        }

        private static Vector2 MetresOf(Mm2 point) => new(point.X / MillimetresPerMetre, point.Z / MillimetresPerMetre);

        // As the texts of the plan: it keeps its size on the screen.
        private static Label3D NewLabel(PlanViewParameters look) => new()
        {
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            FixedSize = true,
            PixelSize = (float)look.LabelPixelSizeRatio,
            FontSize = look.LabelFontSizePx,
            OutlineSize = look.LabelOutlinePx,
            Visible = false,
        };
    }
}
