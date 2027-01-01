using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using TheGrass.Presentation.Tools;
using Point = System.Numerics.Vector2;

namespace TheGrass.Game.Tools;

/// <summary>A run of wall as it is drawn: its points, its fill and, if any, the line around it.</summary>
public sealed record WallSheet(ImmutableArray<WallStation> Stations, Material Fill, Material? Border = null);

/// <summary>
/// The elevation of walls (story 088d3b1): an upright sheet from the foot to the crown of the stations of
/// <see cref="WallProfile"/>. It works out no geometry of the wall and chooses no material. Sheets with the same
/// materials share their surfaces, as a mesh holds only so many.
/// </summary>
public partial class WallRibbon : MeshInstance3D
{
    // Technical value: the line of the foot floats a little over the ground so it does not flicker against it.
    private const float FootLineLiftM = 0.08f;

    private readonly ImmediateMesh _mesh = new();
    // The vertices are relative to it and the node stands there, so float keeps its precision.
    private Point _originM;

    /// <summary>The side in metres of one repeat of a textured fill; of no matter to a plain one.</summary>
    public float PatternTileM { get; init; } = 1;

    public bool IsBlank => _mesh.GetSurfaceCount() == 0;

    public override void _Ready()
    {
        Mesh = _mesh;
        CastShadow = ShadowCastingSetting.Off;
    }

    /// <summary>Draws these sheets and no others.</summary>
    public void Draw(IReadOnlyList<WallSheet> sheets)
    {
        ArgumentNullException.ThrowIfNull(sheets);
        _mesh.ClearSurfaces();
        if (sheets.Count == 0)
        {
            return;
        }

        _originM = sheets[0].Stations[0].Metres;
        GlobalPosition = new Vector3(_originM.X, 0, _originM.Y);
        foreach (var alike in sheets.GroupBy(sheet => (sheet.Fill, sheet.Border)))
        {
            AddSurface(Mesh.PrimitiveType.Triangles, alike.Key.Fill, alike, AddPanels);
            if (alike.Key.Border is { } border)
            {
                AddSurface(Mesh.PrimitiveType.Lines, border, alike, AddOutline);
            }
        }
    }

    private void AddSurface(
        Mesh.PrimitiveType primitive, Material material, IEnumerable<WallSheet> sheets,
        Action<ImmutableArray<WallStation>> add)
    {
        _mesh.SurfaceBegin(primitive);
        foreach (var sheet in sheets)
        {
            add(sheet.Stations);
        }

        _mesh.SurfaceEnd();
        _mesh.SurfaceSetMaterial(_mesh.GetSurfaceCount() - 1, material);
    }

    // The pattern runs along the wall and up it, in metres.
    private void AddPanels(ImmutableArray<WallStation> stations)
    {
        var along = 0f;
        for (var index = 1; index < stations.Length; index++)
        {
            var (from, to) = (stations[index - 1], stations[index]);
            var next = along + Point.Distance(from.Metres, to.Metres);
            AddVertex(from, from.GroundM, along);
            AddVertex(from, from.CrownM, along);
            AddVertex(to, to.CrownM, next);
            AddVertex(from, from.GroundM, along);
            AddVertex(to, to.CrownM, next);
            AddVertex(to, to.GroundM, next);
            along = next;
        }
    }

    // The crown, the foot and the two ends.
    private void AddOutline(ImmutableArray<WallStation> stations)
    {
        for (var index = 1; index < stations.Length; index++)
        {
            var (from, to) = (stations[index - 1], stations[index]);
            AddVertex(from, from.CrownM, 0);
            AddVertex(to, to.CrownM, 0);
            AddVertex(from, FootLineOf(from), 0);
            AddVertex(to, FootLineOf(to), 0);
        }

        AddEnd(stations[0]);
        AddEnd(stations[^1]);
    }

    private void AddEnd(WallStation station)
    {
        AddVertex(station, FootLineOf(station), 0);
        AddVertex(station, station.CrownM, 0);
    }

    private static float FootLineOf(WallStation station) =>
        MathF.Min(station.GroundM + FootLineLiftM, station.CrownM);

    private void AddVertex(WallStation station, float heightM, float alongM)
    {
        _mesh.SurfaceSetUV(new Vector2(alongM, heightM) / PatternTileM);
        _mesh.SurfaceAddVertex(
            new Vector3(station.Metres.X - _originM.X, heightM, station.Metres.Y - _originM.Y));
    }
}
