using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Godot;
using TheGrass.Content;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Tools;

/// <summary>What a drawing of the plan needs.</summary>
/// <param name="Ground">The relief the plan rests on.</param>
/// <param name="StepM">The longest edge of a triangle, so the plan follows the slope.</param>
/// <param name="Catalogue">Gives the text of each key of a mark.</param>
/// <param name="Worker">Where the triangles are worked out: the one of the valley, which stops with the game.</param>
/// <param name="Look">How the plan looks, from data/.</param>
public sealed record PlanDrawingSetup(
    TerrainHeightSampler Ground, float StepM, ITextCatalogue Catalogue, IPreviewWorker Worker, PlanViewParameters Look)
{
    /// <summary>
    /// The pieces may overlap (those of the terrain, story 101), so where they do only one fill is seen. Those of a
    /// road never overlap.
    /// </summary>
    public bool FillsBlendOnce { get; init; }
}

/// <summary>
/// The plan of a road on the ground (stories 018a-1, 018a-2 and 040): the pieces the simulation partitions the plan
/// into, as triangles that do not overlap, so the transparency is constant (those of the terrain may overlap, and
/// their fills blend each pixel once, story 101), with one border per edge outside, resting
/// on the relief. Each piece has the pattern and the colour of the class of its part, and each part a text over it
/// with its class and its reasons, so validity is never only a colour; over an adjusted one, what the player drew
/// stays as a dashed line (story 041b). It is rebuilt only when the plan or what it shows changes, never every frame.
/// The triangles are worked out in the worker of the preview (story 062) and taken in the frame; while they come, the
/// last mesh stays drawn. From far away the patterns and the dashes widen (story 149b): the texture through the
/// materials, without cutting the mesh again.
/// </summary>
public partial class PlanDrawing : MeshInstance3D
{
    // Technical value: the plan floats a little over the ground so it does not flicker against it.
    private const float LiftOverGroundM = 0.08f;
    // Technical value: the silhouette floats over the plan, which it is drawn on.
    private const float SilhouetteLiftM = 0.12f;
    private const float MillimetresPerMetre = 1000f;

    private readonly ImmediateMesh _mesh = new();
    // Of its own: it follows the marks at once, while the mesh of the pieces comes from the worker. Top level, so
    // that moving this node to the origin of the pieces leaves it where it is.
    private readonly ImmediateMesh _silhouetteMesh = new();
    private MeshInstance3D _silhouette = null!;
    private PlanSilhouette _dashes = null!;
    private ViewScreenScale _screen = null!;
    private double _scale = 1;
    // Those of the last drawing, to dash them again when only the scale changes.
    private IReadOnlyList<PlanMark> _marks = [];
    private readonly List<string> _lines = [];
    private readonly List<Label3D> _labels = [];
    private PlanMaterials _materials = null!;
    private PlanViewParameters _view = null!;
    // Only the jobs of the lane use the cache, one after another.
    private readonly PlanMeshPairCache _pieceMeshes = new();
    private PreviewLane<DrawnMeshes>? _meshes;
    private PlanPieceSet? _drawnPieces;
    private long _meshAsked;
    private string? _reportedFailure;
    private ITextCatalogue _catalogue = null!;
    private TerrainHeightSampler _ground = null!;
    private int _maxEdgeMm;
    private int _labelsUsed;
    private Vector2 _originM;

    public override void _Ready()
    {
        Mesh = _mesh;
        CastShadow = ShadowCastingSetting.Off;
        _silhouette = new MeshInstance3D { Mesh = _silhouetteMesh, CastShadow = ShadowCastingSetting.Off, TopLevel = true };
        AddChild(_silhouette);
    }

    public override void _Process(double delta)
    {
        // Not attached yet: there is nothing drawn to take or to widen.
        if (_meshes is null)
        {
            return;
        }

        if (_meshes.TryCollect(out var mesh))
        {
            DrawMesh(mesh);
        }

        // With nothing drawn the ray of the scale is not cast.
        if (!IsBlank)
        {
            FollowScale();
        }
    }

    private bool IsBlank => _marks.Count == 0 && _mesh.GetSurfaceCount() == 0;

    // Closing the tool or the game: what is asked is dropped, what runs is cancelled between its pieces and its token
    // source let go (story 063); back in the tree, the pieces are asked for again.
    public override void _ExitTree()
    {
        _meshes?.Cancel();
        _drawnPieces = null;
    }

    public void Attach(PlanDrawingSetup setup)
    {
        var (ground, stepM, catalogue, worker, view) = setup;
        _view = view;
        _materials = new PlanMaterials(view, setup.FillsBlendOnce);
        _meshes = new PreviewLane<DrawnMeshes>(worker);
        _catalogue = catalogue;
        _ground = ground;
        _screen = new ViewScreenScale(ground, view);
        _maxEdgeMm = Math.Max(1, (int)Math.Round(stepM * MillimetresPerMetre));
        _dashes = new PlanSilhouette((float)view.DashLengthM, (float)view.DashGapM, _maxEdgeMm / MillimetresPerMetre);
    }

    /// <summary>
    /// Draws again the pieces of the model, each class with its pattern and colour and its one border, and the text
    /// of each mark. Those of a built road that changes, with no class yet, as "existing that changes".
    /// </summary>
    /// <param name="ghost">The pieces are those of the ghost (story 046b): what has no class yet has a fainter border.</param>
    /// <param name="pending">The plan is that of another tool than the open one: all but its texts is drawn faint.</param>
    public void Redraw(IReadOnlyList<PlanMark> marks, PlanPieceSet pieces, bool ghost, bool pending = false)
    {
        // On the materials, so the mesh already drawn fades without cutting it again.
        _materials.Fade(pending);

        // The model gives the same pieces while the plan and the answer do not change (a change of language): then
        // only the texts are drawn again, and the ground is not sampled again.
        if (!ReferenceEquals(pieces, _drawnPieces))
        {
            AskForTheMesh(pieces, ghost);
        }

        foreach (var label in _labels)
        {
            label.Visible = false;
        }

        _labelsUsed = 0;
        foreach (var mark in marks)
        {
            ShowLabel(mark);
        }

        var wasBlank = IsBlank;
        _marks = marks;
        // The scale was not followed while blank: it is taken before anything is drawn with an old one.
        if (wasBlank && !IsBlank)
        {
            FollowScale();
        }

        DrawSilhouette();
    }

    private void FollowScale()
    {
        var scale = _screen.Of(this, _scale);
        if (scale == _scale)
        {
            return;
        }

        _scale = scale;
        _materials.Widen(scale);
        DrawSilhouette();
    }

    // The stroke as the player drew it, dashed, over the adjusted pieces (story 041b). It is drawn again only when the
    // adjusted marks or the scale change, not each time the ghost moves.
    private void DrawSilhouette()
    {
        if (!_dashes.TryRenew(_marks, _scale, out var dashes))
        {
            return;
        }

        _silhouetteMesh.ClearSurfaces();
        if (dashes.Count == 0)
        {
            return;
        }

        var origin = dashes[0].From;
        _silhouette.GlobalPosition = new Vector3(origin.X, 0, origin.Y);
        _silhouetteMesh.SurfaceBegin(Mesh.PrimitiveType.Lines);
        foreach (var (from, to) in dashes)
        {
            AddSilhouetteVertex(from, origin);
            AddSilhouetteVertex(to, origin);
        }

        _silhouetteMesh.SurfaceEnd();
        _silhouetteMesh.SurfaceSetMaterial(0, _materials.Silhouette);
    }

    private void AddSilhouetteVertex(System.Numerics.Vector2 metres, System.Numerics.Vector2 origin)
    {
        var height = _ground.HeightAt(new WorldPoint(metres.X, metres.Y)) + SilhouetteLiftM;
        _silhouetteMesh.SurfaceAddVertex(new Vector3(metres.X - origin.X, height, metres.Y - origin.Y));
    }

    // The triangles of each piece come from the cache while its geometry does not change (story 059).
    private void AskForTheMesh(PlanPieceSet pieces, bool ghost)
    {
        _drawnPieces = pieces;
        var (cache, maxEdgeMm) = (_pieceMeshes, _maxEdgeMm);
        _meshes?.Request(++_meshAsked, cancel => new DrawnMeshes(cache.OfCancellable(pieces, maxEdgeMm, cancel), ghost));
    }

    private void DrawMesh(DrawnMeshes drawn)
    {
        var (others, changing) = (drawn.Meshes.Others, drawn.Meshes.Changing);
        ReportCutFailure(drawn.Meshes.Failure);

        // The metres of the mesh are relative to its origin, so the node stands there and float keeps its precision.
        // The origin is a point of the map, so it is the global position: the height and the pattern are read at
        // world points wherever the parents of the node stand (review m4); the parents are never turned. The pieces
        // that change a built road are a mesh of their own, with its own origin, drawn from the same one.
        var origin = others.VerticesMm.IsEmpty ? changing.Origin : others.Origin;
        _originM = new Vector2(origin.X / MillimetresPerMetre, origin.Z / MillimetresPerMetre);
        GlobalPosition = new Vector3(_originM.X, 0, _originM.Y);
        _mesh.ClearSurfaces();
        foreach (var part in others.Parts)
        {
            var faint = drawn.Ghost && part.Class == PlanMarkClass.Unknown;
            DrawSurface(others, part.Triangles, Mesh.PrimitiveType.Triangles, _materials.Fill(part.Class));
            DrawSurface(others, part.BorderLines, Mesh.PrimitiveType.Lines, _materials.Border(part.Class, faint));
        }

        foreach (var part in changing.Parts)
        {
            DrawSurface(changing, part.Triangles, Mesh.PrimitiveType.Triangles, _materials.Changing);
            DrawSurface(changing, part.BorderLines, Mesh.PrimitiveType.Lines, _materials.ChangingBorder(drawn.Ghost));
        }
    }

    // Story 065b: the triangles that were cut are still drawn, and the cut that stopped short is told once, with the
    // text of the cut into pieces (RoadToolNode), until a mesh comes whole again.
    private void ReportCutFailure(string? failure)
    {
        if (failure is not null && failure != _reportedFailure)
        {
            GD.PushWarning($"The plan could not be cut into pieces: {failure}");
        }

        _reportedFailure = failure;
    }

    private void DrawSurface(PlanMesh mesh, ImmutableArray<int> indices, Mesh.PrimitiveType primitive, Material material)
    {
        if (indices.IsEmpty)
        {
            return;
        }

        // From the origin of this mesh to that of the node, in metres.
        var shift = new System.Numerics.Vector2(
            (mesh.Origin.X / MillimetresPerMetre) - _originM.X, (mesh.Origin.Z / MillimetresPerMetre) - _originM.Y);
        _mesh.SurfaceBegin(primitive);
        foreach (var index in indices)
        {
            AddVertex(mesh.Metres[index] + shift);
        }

        _mesh.SurfaceEnd();
        _mesh.SurfaceSetMaterial(_mesh.GetSurfaceCount() - 1, material);
    }

    // The pattern is laid in metres of the map, so neighbouring pieces continue it without a seam.
    private void AddVertex(System.Numerics.Vector2 metres)
    {
        var (x, z) = (_originM.X + metres.X, _originM.Y + metres.Y);
        _mesh.SurfaceSetUV(new Vector2(x, z) / (float)_view.PatternTileM);
        _mesh.SurfaceAddVertex(new Vector3(metres.X, _ground.HeightAt(new WorldPoint(x, z)) + LiftOverGroundM, metres.Y));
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
        var middle = MiddleOf(mark.Metres);
        label.Text = TextOf(mark);
        label.Modulate = _materials.ColourOf(mark.Class);
        label.GlobalPosition = new Vector3(middle.X, _ground.HeightAt(new WorldPoint(middle.X, middle.Y)) + (float)_view.LabelLiftM, middle.Y);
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
        // It keeps its size on screen, as the warnings of the trench: a plan is looked at from high up (story 028c).
        var label = new Label3D
        {
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            FixedSize = true,
            PixelSize = (float)_view.LabelPixelSizeRatio,
            FontSize = _view.LabelFontSizePx,
            OutlineSize = _view.LabelOutlinePx,
            Visible = false,
            // Its place is a point of the map: it stays when the mesh arrives and moves this node to its origin.
            TopLevel = true,
        };
        AddChild(label);
        return label;
    }

    // The middle point of a stroke, or the middle of its middle line.
    private static Vector2 MiddleOf(IReadOnlyList<System.Numerics.Vector2> points)
    {
        var (before, after) = (ToGodot(points[(points.Count - 1) / 2]), ToGodot(points[points.Count / 2]));
        return before.Lerp(after, 0.5f);
    }

    private static Vector2 ToGodot(System.Numerics.Vector2 metres) => new(metres.X, metres.Y);

    // The meshes worked out in the worker, with whether they were the ghost's when asked.
    private sealed record DrawnMeshes(PlanMeshPair Meshes, bool Ghost);
}
