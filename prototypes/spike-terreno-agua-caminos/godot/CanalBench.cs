// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿pueden terreno, agua y caminos funcionar juntos? / Fecha: 2026-11-27
using Godot;
using static SpikeGodot.Bench;

namespace SpikeGodot;

/// <summary>
/// B4: renders a meandering channel of width w three ways and saves one PNG per width.
/// Row 1: carved in a 1.5 m heightmap. Row 2: carved in a 1.0 m heightmap. Row 3: smooth 1.5 m heightmap with a hole and the channel as separate geometry.
/// </summary>
public static class CanalBench
{
    private const float Len = 120f, Wid = 40f, Depth = 0.5f, Amp = 6f, Wave = 60f;

    private static float Centre(float x) => Wid * 0.5f + Amp * MathF.Sin(x * 6.2831853f / Wave);

    private static float Carved(float x, float y, float w)
    {
        float s = MathF.Abs(y - Centre(x)) * MathF.Cos(MathF.Atan(Amp * 6.2831853f / Wave * MathF.Cos(x * 6.2831853f / Wave)));
        float half = w * 0.5f;
        if (s >= half) return 0f;
        float t = s / half; return -Depth * (1f - t * t);
    }

    public static async Task Run(Node3D host)
    {
        host.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-55, 20, 0), ShadowEnabled = false });
        var env = new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.8f, 0.85f, 0.9f), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Colors.White, AmbientLightEnergy = 0.4f } };
        host.AddChild(env);
        var cam = new Camera3D { Current = true, Fov = 30 }; host.AddChild(cam);
        string dir = Arg("dir", ProjectSettings.GlobalizePath("res://") + "../resultados");
        var mat = new StandardMaterial3D { VertexColorUseAsAlbedo = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        var water = new StandardMaterial3D { AlbedoColor = new Color(0.2f, 0.45f, 0.8f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        foreach (float w in new[] { 0.5f, 1f, 2f, 3f })
        {
            string ws = w.ToString(System.Globalization.CultureInfo.InvariantCulture);
            foreach (var (name, build) in new (string, Action<Node3D>)[] {
                ("carved-1.5m", r => AddPanel(r, 0f, GridMesh(1.5f, (x, y) => Carved(x, y, w), null), mat)),
                ("carved-1.0m", r => AddPanel(r, 0f, GridMesh(1.0f, (x, y) => Carved(x, y, w), null), mat)),
                // separate geometry: smooth terrain with the quads near the channel removed, and a trough mesh of exact width
                ("geometry-aparte-1.5m", r => { AddPanel(r, 0f, GridMesh(1.5f, (x, y) => 0f, (x, y) => MathF.Abs(y - Centre(x)) < w * 0.5f + 1.5f * 1.1f), mat); AddPanel(r, 0f, Trough(w), water); }) })
            {
                var root = new Node3D(); host.AddChild(root); build(root);
                cam.Position = new Vector3(Len * 0.25f, 40f, Wid * 0.5f + 28f); cam.LookAt(new Vector3(Len * 0.25f, 0f, Wid * 0.5f));
                for (int i = 0; i < 4; i++) await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
                var img = host.GetViewport().GetTexture().GetImage();
                string path = $"{dir}/B4-canal-w{ws}-{name}.png";
                img.SavePng(path); Log($"canal saved {path} size={img.GetWidth()}x{img.GetHeight()}");
                root.QueueFree();
                await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        }
    }

    private static void AddPanel(Node3D root, float zOff, ArrayMesh mesh, Material mat) =>
        root.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = mat, Position = new Vector3(0, 0, zOff) });

    private static ArrayMesh GridMesh(float cell, Func<float, float, float> h, Func<float, float, bool>? hole)
    {
        int nx = (int)(Len / cell), ny = (int)(Wid / cell);
        var v = new Vector3[(nx + 1) * (ny + 1)]; var n = new Vector3[v.Length];
        for (int j = 0; j <= ny; j++) for (int i = 0; i <= nx; i++) v[j * (nx + 1) + i] = new Vector3(i * cell, h(i * cell, j * cell), j * cell);
        for (int j = 0; j <= ny; j++) for (int i = 0; i <= nx; i++)
        {
            float hl = h(Math.Max(0, i - 1) * cell, j * cell), hr = h(Math.Min(nx, i + 1) * cell, j * cell), hu = h(i * cell, Math.Max(0, j - 1) * cell), hd = h(i * cell, Math.Min(ny, j + 1) * cell);
            n[j * (nx + 1) + i] = new Vector3(hl - hr, 2f * cell, hu - hd).Normalized();
        }
        var idx = new List<int>();
        for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++)
        {
            if (hole != null && hole((i + 0.5f) * cell, (j + 0.5f) * cell)) continue;
            int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1; idx.AddRange(new[] { a, c, b, b, c, d });
        }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = n; arr[(int)Mesh.ArrayType.Index] = idx.ToArray();
        // colour by depth so a carved channel is visible without relying on shading (dark = lower than the bank)
        arr[(int)Mesh.ArrayType.Color] = v.Select(p => new Color(0.75f + p.Y * 1.0f, 0.65f + p.Y * 0.9f, 0.45f + p.Y * 0.5f)).ToArray();
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return m;
    }

    // Channel as geometry: cross-section samples (bank-flare, bank, bed...) swept along the centreline every 0.5 m.
    private static ArrayMesh Trough(float w)
    {
        float half = w * 0.5f, flare = 1.5f * 1.1f;
        float[] off = { -(half + flare), -half, -half * 0.5f, 0f, half * 0.5f, half, half + flare };
        float[] hgt = { 0f, 0f, 0f, 0f, 0f, 0f, 0f };
        for (int k = 0; k < off.Length; k++) { float s = MathF.Abs(off[k]); hgt[k] = s >= half ? 0f : -Depth * (1f - (s / half) * (s / half)); }
        var v = new List<Vector3>(); var idx = new List<int>(); int stations = (int)(Len / 0.5f);
        for (int i = 0; i <= stations; i++)
        {
            float x = i * 0.5f; float dy = Amp * 6.2831853f / Wave * MathF.Cos(x * 6.2831853f / Wave);
            var tan = new Vector2(1, dy).Normalized(); var nor = new Vector2(-tan.Y, tan.X);
            for (int k = 0; k < off.Length; k++) v.Add(new Vector3(x + nor.X * off[k], hgt[k] + 0.001f, Centre(x) + nor.Y * off[k]));
        }
        int ks = off.Length;
        for (int i = 0; i < stations; i++) for (int k = 0; k < ks - 1; k++)
        { int a = i * ks + k, b = a + 1, c = a + ks, d = c + 1; idx.AddRange(new[] { a, b, c, b, d, c }); }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.Index] = idx.ToArray();
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return m;
    }
}
