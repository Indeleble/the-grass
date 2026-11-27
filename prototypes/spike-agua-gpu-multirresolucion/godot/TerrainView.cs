// SPIKE — NO PARA PRODUCCIÓN / Pieza de la base v1
using Godot;

namespace SpikeGodot;

/// <summary>
/// Heightfield mesh from a float[] (row-major, n x n, metres). Replace MakeHeights with the spike's own data
/// (e.g. Base.Valle.Terrain.Z). Pure CPU mesh, no collision: for large terrains or editing see the catalogue (Terrain3D).
/// </summary>
public partial class TerrainView : MeshInstance3D
{
    public static float[] MakeHeights(int n, float cell, int seed, float amp)
    {
        var noise = new FastNoiseLite { Seed = seed, Frequency = 0.01f / MathF.Max(cell, 0.001f) * 2f, FractalOctaves = 4 };
        var h = new float[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) h[y * n + x] = noise.GetNoise2D(x * cell, y * cell) * amp;
        return h;
    }

    public void Build(float[] h, int n, float cell)
    {
        var v = new Vector3[n * n]; var nor = new Vector3[n * n]; var col = new Color[n * n];
        float lo = h.Min(), hi = h.Max(), span = MathF.Max(hi - lo, 1e-3f);
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            int i = y * n + x;
            v[i] = new Vector3(x * cell, h[i], y * cell);
            float hl = h[y * n + Math.Max(0, x - 1)], hr = h[y * n + Math.Min(n - 1, x + 1)];
            float hu = h[Math.Max(0, y - 1) * n + x], hd = h[Math.Min(n - 1, y + 1) * n + x];
            nor[i] = new Vector3(hl - hr, 2f * cell, hu - hd).Normalized();
            float t = (h[i] - lo) / span;
            col[i] = new Color(0.25f + 0.5f * t, 0.45f + 0.3f * t, 0.2f + 0.4f * t);
        }
        var idx = new int[(n - 1) * (n - 1) * 6]; int k = 0;
        for (int y = 0; y < n - 1; y++) for (int x = 0; x < n - 1; x++)
        {
            int a = y * n + x, b = a + 1, c = a + n, d = c + 1;
            idx[k++] = a; idx[k++] = c; idx[k++] = b; idx[k++] = b; idx[k++] = c; idx[k++] = d;
        }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = nor; arr[(int)Mesh.ArrayType.Color] = col; arr[(int)Mesh.ArrayType.Index] = idx;
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        Mesh = m;
        MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
    }
}
