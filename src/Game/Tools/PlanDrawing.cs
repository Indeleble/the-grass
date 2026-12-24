using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Godot;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Tools;

/// <summary>
/// The plan of a road on the ground (stories 018a-1, 018a-2 and 040): the pieces the simulation partitions the plan
/// into, as triangles that do not overlap, so the transparency is constant, with one border per edge outside, resting
/// on the relief. Each piece has the pattern and the colour of the class of its part, and each part a text over it
/// with its class and its reasons, so validity is never only a colour. It is rebuilt only when the plan or what it
/// shows changes, never every frame. The triangles are worked out in the worker of the preview (story 062) and taken
/// in the frame; while they come, the last mesh stays drawn.
/// </summary>
public partial class PlanDrawing : MeshInstance3D
{
    // Technical values of the greybox: the plan floats a little over the ground so it does not flicker against it,
    // it is a flat colour with no light, and its pattern repeats every PatternTileM metres.
    private const float LiftOverGroundM = 0.08f;
    private const float PatternTileM = 1f;
    private const int PatternSizePx = 8;
    private const int PatternLinePx = 2;
    private const int PatternBlockPx = 4;
    private const float PatternShade = 0.55f;
    private const float BorderShade = 0.45f;

    // The border of the ghost, fainter than that of what is placed (rule 11, story 046b): its alpha.
    // [PREGUNTA: aplicada la recomendada — a value of the greybox next to the others of the drawing of the plan,
    // none of which is in data/ yet; they move together when the drawing reads the presentation data (ADR-0017 D9).]
    private const float GhostBorderAlpha = 0.35f;

    // What is left of every alpha while the plan is pending (rule 7, story 095): faint, its patterns still to be told.
    // [PREGUNTA: aplicada la recomendada — a value of the greybox, as GhostBorderAlpha.]
    private const float PendingAlphaFactor = 0.45f;
    private const float LabelLiftM = 3f;
    private const float LabelPixelSizeM = 0.02f;
    private const int LabelFontSizePx = 48;
    private const int LabelOutlinePx = 12;
    private const float MillimetresPerMetre = 1000f;

    // The colours differ in hue and in lightness, and each class has its own pattern as well (rule 3 of the tools):
    // dots for unknown, plain for buildable, stripes for adjusted and crossed diagonals for not buildable.
    private static readonly Color UnknownColour = new(0.8f, 0.8f, 0.8f, 0.85f);
    private static readonly Color BuildableColour = new(0.35f, 0.65f, 0.95f, 0.85f);
    private static readonly Color AdjustedColour = new(0.98f, 0.75f, 0.2f, 0.85f);
    private static readonly Color NotBuildableColour = new(0.9f, 0.25f, 0.3f, 0.85f);

    // "Existing that changes" (ADR-0017 D9): a built road the plan splits or joins, with wide vertical stripes.
    private static readonly Color ChangingColour = new(0.7f, 0.45f, 0.95f, 0.85f);

    private readonly ImmediateMesh _mesh = new();
    private readonly List<string> _lines = [];
    private readonly List<Label3D> _labels = [];
    private readonly StandardMaterial3D[] _materials = new StandardMaterial3D[4];
    private readonly StandardMaterial3D[] _borders = new StandardMaterial3D[4];
    private readonly StandardMaterial3D[] _ghostBorders = new StandardMaterial3D[4];
    private StandardMaterial3D _changing = null!;
    private StandardMaterial3D _changingBorder = null!;
    private StandardMaterial3D _changingGhostBorder = null!;
    // Every material of the plan with its alpha while it is not pending.
    private (StandardMaterial3D Material, float Alpha)[] _opacities = [];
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
        _materials[0] = MaterialOf(UnknownColour, PatternOf((x, y) => x % PatternBlockPx < PatternLinePx && y % PatternBlockPx < PatternLinePx));
        _materials[1] = MaterialOf(BuildableColour, null);
        _materials[2] = MaterialOf(AdjustedColour, PatternOf((_, y) => y % PatternBlockPx < PatternLinePx));
        _materials[3] = MaterialOf(
            NotBuildableColour,
            PatternOf((x, y) => (x + y) % PatternSizePx < PatternLinePx || (x - y + PatternSizePx) % PatternSizePx < PatternLinePx));
        for (var index = 0; index < _borders.Length; index++)
        {
            _borders[index] = MaterialOf(BorderOf(ColourOf((PlanMarkClass)index)), null);
            _ghostBorders[index] = MaterialOf(GhostBorderOf(ColourOf((PlanMarkClass)index)), null);
        }

        _changing = MaterialOf(ChangingColour, PatternOf((x, _) => x % PatternSizePx < PatternBlockPx));
        _changingBorder = MaterialOf(BorderOf(ChangingColour), null);
        _changingGhostBorder = MaterialOf(GhostBorderOf(ChangingColour), null);
        StandardMaterial3D[] all =
            [.. _materials, .. _borders, .. _ghostBorders, _changing, _changingBorder, _changingGhostBorder];
        _opacities = Array.ConvertAll(all, material => (material, material.AlbedoColor.A));
        CastShadow = ShadowCastingSetting.Off;
    }

    public override void _Process(double delta)
    {
        if (_meshes is not null && _meshes.TryCollect(out var mesh))
        {
            DrawMesh(mesh);
        }
    }

    // Closing the tool or the game: what is asked is dropped, what runs is cancelled between its pieces and its token
    // source let go (story 063); back in the tree, the pieces are asked for again.
    public override void _ExitTree()
    {
        _meshes?.Cancel();
        _drawnPieces = null;
    }

    /// <param name="ground">The relief the plan rests on.</param>
    /// <param name="stepM">The longest edge of a triangle, so the plan follows the slope.</param>
    /// <param name="catalogue">Gives the text of each key of a mark.</param>
    /// <param name="worker">Where the triangles are worked out: the one of the valley, which stops with the game.</param>
    public void Attach(TerrainHeightSampler ground, float stepM, ITextCatalogue catalogue, IPreviewWorker worker)
    {
        _meshes = new PreviewLane<DrawnMeshes>(worker);
        _catalogue = catalogue;
        _ground = ground;
        _maxEdgeMm = Math.Max(1, (int)Math.Round(stepM * MillimetresPerMetre));
    }

    /// <summary>
    /// Draws again the pieces of the model, each class with its pattern and colour and its one border, and the text
    /// of each mark. Those of a built road that changes, with no class yet, as "existing that changes".
    /// </summary>
    /// <param name="ghost">The pieces are those of the ghost (story 046b): what has no class yet has a fainter border.</param>
    /// <param name="pending">The plan is that of another tool than the open one: it is all drawn faint.</param>
    public void Redraw(IReadOnlyList<PlanMark> marks, PlanPieceSet pieces, bool ghost, bool pending = false)
    {
        // On the materials, so the mesh already drawn fades without cutting it again.
        Fade(pending ? PendingAlphaFactor : 1f);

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
    }

    private void Fade(float factor)
    {
        foreach (var (material, alpha) in _opacities)
        {
            material.AlbedoColor = material.AlbedoColor with { A = alpha * factor };
        }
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
            var index = MaterialIndexOf(part.Class);
            DrawSurface(others, part.Triangles, Mesh.PrimitiveType.Triangles, _materials[index]);
            DrawSurface(others, part.BorderLines, Mesh.PrimitiveType.Lines, faint ? _ghostBorders[index] : _borders[index]);
        }

        foreach (var part in changing.Parts)
        {
            DrawSurface(changing, part.Triangles, Mesh.PrimitiveType.Triangles, _changing);
            DrawSurface(changing, part.BorderLines, Mesh.PrimitiveType.Lines, drawn.Ghost ? _changingGhostBorder : _changingBorder);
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
        _mesh.SurfaceSetUV(new Vector2(x / PatternTileM, z / PatternTileM));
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
        label.Modulate = ColourOf(mark.Class);
        label.GlobalPosition = new Vector3(middle.X, _ground.HeightAt(new WorldPoint(middle.X, middle.Y)) + LabelLiftM, middle.Y);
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

    // The middle point of a stroke, or the middle of its middle line.
    private static Vector2 MiddleOf(IReadOnlyList<System.Numerics.Vector2> points)
    {
        var (before, after) = (ToGodot(points[(points.Count - 1) / 2]), ToGodot(points[points.Count / 2]));
        return before.Lerp(after, 0.5f);
    }

    private static int MaterialIndexOf(PlanMarkClass markClass) => (int)markClass;

    private static Color ColourOf(PlanMarkClass markClass) => markClass switch
    {
        PlanMarkClass.Buildable => BuildableColour,
        PlanMarkClass.Adjusted => AdjustedColour,
        PlanMarkClass.NotBuildable => NotBuildableColour,
        _ => UnknownColour,
    };

    private static Color BorderOf(Color colour) =>
        new(colour.R * BorderShade, colour.G * BorderShade, colour.B * BorderShade);

    private static Color GhostBorderOf(Color colour) => BorderOf(colour) with { A = GhostBorderAlpha };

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

    // The meshes worked out in the worker, with whether they were the ghost's when asked.
    private sealed record DrawnMeshes(PlanMeshPair Meshes, bool Ghost);
}
