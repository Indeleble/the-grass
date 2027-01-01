using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using TheGrass.Content;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Tools;

/// <summary>What the drawing of Edit needs.</summary>
/// <param name="Ground">The relief the roads rest on.</param>
/// <param name="Pieces">Gives the pieces of each shape.</param>
/// <param name="StepM">The longest edge of a triangle, so the drawing follows the relief.</param>
/// <param name="Look">How what the tools draw looks, from data/.</param>
public sealed record RoadEditDrawingSetup(
    TerrainHeightSampler Ground, RoadShapePieces Pieces, float StepM, PlanViewParameters Look, ITextCatalogue Catalogue);

/// <summary>
/// What Edit draws over the roads (drawing tools, rules 3, 7, 8 and 15). Each look has its own shape, so none is told by
/// its colour: only an outline for what is under the cursor, filled and outlined for what is selected, diagonal stripes
/// for what is marked, and stripes with no outline and the text "queued" for what waits in the queue. Each is built
/// again only when its list changes or, for an outline, when the step of the scale does: from far away the outlines
/// and the stripes widen (story 149b).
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
    private Layer[] _layers = [];
    private ViewScreenScale _screen = null!;
    private double _scale = 1;
    private StandardMaterial3D[] _ofMarked = [];
    private float[] _alphaOfMarked = [];
    private float _pendingFactor;
    private ToolKind? _tool;

    public void Attach(RoadEditDrawingSetup setup)
    {
        var look = setup.Look;
        _screen = new ViewScreenScale(setup.Ground, look);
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

        // As the other marks of the work (QueuedPlanMarks), the ground hides its text too.
        _queued = new Layer(setup, StripesOf(erased), [], QueuedText) { TextVisible = true, GroundHidesText = true };
        _highlighted = new Layer(
            setup,
            null,
            [
                (EdgeInTiles * tile, MaterialOf(dark, HighlightEdgePriority)),
                (OutlineInTiles * tile, MaterialOf(changing, HighlightPriority)),
            ]);
        _layers = [_selected, _marked, _queued, _highlighted];
        foreach (var layer in _layers)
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
        // With nothing to draw the ray of the scale is not cast. Before drawing, so nothing comes out with an old one.
        if (drawing.Highlighted.Count + drawing.Selected.Count + drawing.Marked.Count + drawing.Queued.Count > 0)
        {
            FollowScale();
        }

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

    private void FollowScale()
    {
        var scale = _screen.Of(this, _scale);
        if (scale == _scale)
        {
            return;
        }

        _scale = scale;
        foreach (var layer in _layers)
        {
            layer.Widen(scale);
        }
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

    // One look: the mesh of its shapes and, if it has one, a text over each of them.
    private sealed partial class Layer : MeshInstance3D
    {
        // Technical value: it floats over the ground, and a little over the plan, so that it does not flicker.
        private const float LiftOverGroundM = 0.1f;
        private const float MillimetresPerMetre = 1000f;

        private readonly ImmediateMesh _mesh = new();
        private readonly RoadEditDrawingSetup _setup;
        private readonly StandardMaterial3D? _fill;
        private readonly (float WidthM, StandardMaterial3D Material)[] _outlines;
        private readonly TextKey? _text;
        private readonly List<Label3D> _labels = [];
        private readonly int _maxEdgeMm;
        private IReadOnlyList<RoadShape> _drawn = [];

        // Kept for a new scale: only the widths and the height change with it, not the triangles.
        private (PlanMesh Mesh, RoadShape Surface)[] _pieces = [];
        // Of the mesh being built.
        private RoadShape? _surface;
        private bool _textVisible;
        private double _scale = 1;

        public Layer(
            RoadEditDrawingSetup setup, StandardMaterial3D? fill,
            (float WidthM, StandardMaterial3D Material)[] outlines, TextKey? text = null)
        {
            (_setup, _fill, _outlines, _text) = (setup, fill, outlines, text);
            _maxEdgeMm = Math.Max(1, (int)Math.Round(setup.StepM * MillimetresPerMetre));
            Mesh = _mesh;
            CastShadow = ShadowCastingSetting.Off;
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
                ShowTexts();
            }
        }

        /// <summary>Set before anything is drawn.</summary>
        public bool GroundHidesText { get; init; }

        public void Draw(IReadOnlyList<RoadShape> shapes)
        {
            if (ReferenceEquals(shapes, _drawn))
            {
                return;
            }

            _drawn = shapes;
            _pieces =
            [
                .. RoadShapePieces.BySurface(shapes).Select(surface => (MeshOf(surface), surface[0])),
            ];
            BuildMesh();
            PlaceTexts();
        }

        /// <summary>
        /// The stripes widen through the UV of their material; the outlines are built again that many times wider.
        /// </summary>
        public void Widen(double scale)
        {
            _scale = scale;
            foreach (var material in Materials)
            {
                material.Uv1Scale = Vector3.One / (float)scale;
            }

            if (_outlines.Length > 0 && _drawn.Count > 0)
            {
                BuildMesh();
            }
        }

        // A look with no fill draws only the border, so nothing is refined inside its pieces.
        private PlanMesh MeshOf(IReadOnlyList<RoadShape> shapes)
        {
            var pieces = _setup.Pieces.Of(shapes);
            return _fill is null ? PlanPieceMesh.EarsOnly(pieces, _maxEdgeMm) : PlanPieceMesh.Of(pieces, _maxEdgeMm);
        }

        private void BuildMesh()
        {
            _mesh.ClearSurfaces();
            // Lifted more as the outlines widen: with vertices only at its edges, a wide outline would sink into convex
            // ground. The fill goes at their height, or from a slanted camera the outline would show on one side only.
            // With no outline nothing is rebuilt on a new scale, so the height is the fixed one.
            var liftM = (float)(LiftOverGroundM * (_outlines.Length > 0 ? _scale : 1));
            // One surface per look and not per shape: a mesh takes no more than 256 of them.
            DrawFill(liftM);
            foreach (var (widthM, material) in _outlines)
            {
                DrawBand((float)(widthM * _scale), liftM, material);
                DrawLines(liftM, material);
            }
        }

        public void Retext()
        {
            foreach (var label in _labels)
            {
                label.Text = _setup.Catalogue.Text(_text!.Value);
            }
        }

        // A surface with no vertex is an error, so each one is begun only with something to put in it.
        private void DrawFill(float liftM)
        {
            if (_fill is null || !HasAny(part => part.Triangles))
            {
                return;
            }

            _mesh.SurfaceBegin(Godot.Mesh.PrimitiveType.Triangles, _fill);
            AddPoints(part => part.Triangles, liftM);
            _mesh.SurfaceEnd();
        }

        // A band along the border of what is drawn.
        private void DrawBand(float widthM, float liftM, StandardMaterial3D material)
        {
            if (!HasAny(part => part.BorderLines))
            {
                return;
            }

            _mesh.SurfaceBegin(Godot.Mesh.PrimitiveType.Triangles, material);
            foreach (var (mesh, surface) in _pieces)
            {
                _surface = surface;
                foreach (var part in mesh.Parts)
                {
                    for (var at = 0; at < part.BorderLines.Length; at += 2)
                    {
                        var (from, to) = (PointOf(mesh, part.BorderLines[at]), PointOf(mesh, part.BorderLines[at + 1]));
                        var aside = (to - from).Normalized().Orthogonal() * (widthM / 2);
                        AddVertex(from - aside, liftM);
                        AddVertex(to - aside, liftM);
                        AddVertex(to + aside, liftM);
                        AddVertex(from - aside, liftM);
                        AddVertex(to + aside, liftM);
                        AddVertex(from + aside, liftM);
                    }
                }
            }

            _mesh.SurfaceEnd();
        }

        // A line in the band, so that the border is seen from any distance.
        private void DrawLines(float liftM, StandardMaterial3D material)
        {
            if (!HasAny(part => part.BorderLines))
            {
                return;
            }

            _mesh.SurfaceBegin(Godot.Mesh.PrimitiveType.Lines, material);
            AddPoints(part => part.BorderLines, liftM);
            _mesh.SurfaceEnd();
        }

        private bool HasAny(Func<PlanMeshPart, ImmutableArray<int>> indicesOf) =>
            _pieces.Any(piece => piece.Mesh.Parts.Any(part => !indicesOf(part).IsEmpty));

        private void AddPoints(Func<PlanMeshPart, ImmutableArray<int>> indicesOf, float liftM)
        {
            foreach (var (mesh, surface) in _pieces)
            {
                _surface = surface;
                foreach (var part in mesh.Parts)
                {
                    foreach (var index in indicesOf(part))
                    {
                        AddVertex(PointOf(mesh, index), liftM);
                    }
                }
            }
        }

        private static Vector2 PointOf(PlanMesh mesh, int index) =>
            new(mesh.VerticesMm[index].X / MillimetresPerMetre, mesh.VerticesMm[index].Z / MillimetresPerMetre);

        // The stripes are laid in metres of the map, so neighbouring sections continue them without a seam.
        private void AddVertex(Vector2 metres, float liftM)
        {
            _mesh.SurfaceSetUV(metres / (float)_setup.Look.PatternTileM);
            _mesh.SurfaceAddVertex(Over(_surface!, metres, liftM));
        }

        // On the ground, or on the deck of a footbridge, which would hide what lies under it.
        private Vector3 Over(RoadShape shape, Vector2 metres, float liftM) =>
            new(metres.X, shape.HeightAt(new(metres.X, metres.Y), GroundHeightM) + liftM, metres.Y);

        private float GroundHeightM(System.Numerics.Vector2 metres) =>
            _setup.Ground.HeightAt(new WorldPoint(metres.X, metres.Y));

        // The labels are kept for the next list, which may be longer or shorter.
        private void PlaceTexts()
        {
            if (_text is not { } text)
            {
                return;
            }

            for (var index = 0; index < _drawn.Count; index++)
            {
                if (index == _labels.Count)
                {
                    _labels.Add(NewLabel(text));
                    AddChild(_labels[index]);
                }

                var middle = RoadShapePieces.MiddleOf(_drawn[index]);
                _labels[index].Position = Over(
                    _drawn[index], new Vector2(middle.X, middle.Y), (float)_setup.Look.LabelLiftM);
            }

            ShowTexts();
        }

        private void ShowTexts()
        {
            for (var index = 0; index < _labels.Count; index++)
            {
                _labels[index].Visible = TextVisible && index < _drawn.Count;
            }
        }

        // As the texts of the plan: it keeps its size on the screen.
        private Label3D NewLabel(TextKey text) => new()
        {
            Text = _setup.Catalogue.Text(text),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = !GroundHidesText,
            FixedSize = true,
            PixelSize = (float)_setup.Look.LabelPixelSizeRatio,
            FontSize = _setup.Look.LabelFontSizePx,
            OutlineSize = _setup.Look.LabelOutlinePx,
            // It stands on its point, so the ground does not hide half of it.
            VerticalAlignment = VerticalAlignment.Bottom,
        };
    }
}
