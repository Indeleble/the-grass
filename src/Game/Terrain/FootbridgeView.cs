using System.Collections.Generic;
using System.Collections.Immutable;
using Godot;
using TheGrass.Presentation.View;

namespace TheGrass.Game.Terrain;

/// <summary>The built footbridges (roads 038): the meshes <see cref="FootbridgeSight"/> gives, in one solid of one
/// colour. It decides nothing.</summary>
public partial class FootbridgeView : Node3D
{
    private readonly MeshInstance3D _solid = new();
    private StandardMaterial3D _wood = null!;

    public override void _Ready() => AddChild(_solid);

    public void Attach(Color colour) => _wood = new StandardMaterial3D { AlbedoColor = colour };

    public void Show(ImmutableArray<FootbridgeSectionMesh> sections)
    {
        if (sections.IsEmpty)
        {
            _solid.Mesh = null;
            return;
        }

        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var triangles = new List<int>();
        foreach (var section in sections)
        {
            Append(section, vertices, normals, triangles);
        }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = normals.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = triangles.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, _wood);
        _solid.Mesh = mesh;
    }

    // Each face has vertices of its own, so the normal of its triangles is theirs: flat shading.
    private static void Append(
        FootbridgeSectionMesh section, List<Vector3> vertices, List<Vector3> normals, List<int> triangles)
    {
        var first = vertices.Count;
        foreach (var vertex in section.Vertices)
        {
            vertices.Add(new Vector3(vertex.X, vertex.Y, vertex.Z));
            normals.Add(Vector3.Up);
        }

        for (var i = 0; i < section.Triangles.Length; i += 3)
        {
            var (a, b, c) = (
                first + section.Triangles[i], first + section.Triangles[i + 1], first + section.Triangles[i + 2]);
            // Clockwise is the front, so the outward side is that of the second edge crossed with the first.
            var normal = (vertices[c] - vertices[a]).Cross(vertices[b] - vertices[a]).Normalized();
            (normals[a], normals[b], normals[c]) = (normal, normal, normal);
            triangles.AddRange([a, b, c]);
        }
    }
}
