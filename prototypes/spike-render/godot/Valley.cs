// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿caben terreno, instancias y luz en la tabla D11 de ADR-0017? (SP-8) / Fecha: 2026-12-06
using System.Diagnostics;
using Godot;
using TokisanGames;

namespace SpikeGodot;

/// <summary>Synthetic "replica": heights in int32 tenths of mm per 2 m cell and a surface id per cell. Not a design value: a load for the render.</summary>
public sealed class Valley
{
    public const float Cell = 2f;
    public readonly int N; // cells per side
    public readonly int[] H; // 0.1 mm
    public readonly ushort[] Surface;
    public float SizeM => N * Cell;
    public static readonly Color[] Palette = { new(0.42f, 0.5f, 0.28f), new(0.55f, 0.48f, 0.33f), new(0.5f, 0.47f, 0.43f), new(0.62f, 0.58f, 0.46f) };

    public Valley(float sizeM, int seed)
    {
        N = (int)(sizeM / Cell); H = new int[N * N]; Surface = new ushort[N * N];
        Parallel.For(0, N, y =>
        {
            for (int x = 0; x < N; x++)
            {
                float wx = x * Cell, wz = y * Cell;
                float h = 60f + 35f * Fbm(wx / 900f, wz / 900f, seed, 4) + 5f * Fbm(wx / 70f, wz / 70f, seed + 7, 3);
                float centre = sizeM * 0.5f + 250f * Mathf.Sin(wx / 800f);
                float d = Mathf.Abs(wz - centre);
                h -= 25f * Mathf.Exp(-(d * d) / (220f * 220f));
                h += wx * -0.004f;
                H[y * N + x] = (int)(h * 10000f);
                float n = Fbm(wx / 40f, wz / 40f, seed + 3, 2);
                Surface[y * N + x] = (ushort)(d < 30 ? 2 : h > 75 ? 3 : n > 0.1f ? 1 : 0);
            }
        });
    }

    private static float Lattice(int x, int y, int s) => (U.Hash((ulong)(uint)x * 73856093UL ^ (ulong)(uint)y * 19349663UL ^ (ulong)(uint)s * 83492791UL) >> 40) / (float)(1 << 24) * 2f - 1f;
    private static float Value(float x, float y, int s)
    {
        int x0 = (int)Mathf.Floor(x), y0 = (int)Mathf.Floor(y); float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = Lattice(x0, y0, s), b = Lattice(x0 + 1, y0, s), c = Lattice(x0, y0 + 1, s), d = Lattice(x0 + 1, y0 + 1, s);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }
    public static float Fbm(float x, float y, int s, int oct) { float v = 0, a = 0.5f, f = 1; for (int i = 0; i < oct; i++) { v += a * Value(x * f, y * f, s + i); a *= 0.5f; f *= 2f; } return v; }

    public float At(int x, int y) => H[Math.Clamp(y, 0, N - 1) * N + Math.Clamp(x, 0, N - 1)] * 1e-4f;
    /// <summary>TerrainHeightSampler of ADR-0017 D2: bilinear between samples of the replica (here vertex = sample at x*2 m).</summary>
    public float Sample(float wx, float wz)
    {
        float gx = wx / Cell, gz = wz / Cell; int x0 = (int)Mathf.Floor(gx), z0 = (int)Mathf.Floor(gz); float fx = gx - x0, fz = gz - z0;
        return Mathf.Lerp(Mathf.Lerp(At(x0, z0), At(x0 + 1, z0), fx), Mathf.Lerp(At(x0, z0 + 1), At(x0 + 1, z0 + 1), fx), fz);
    }
    public Vector3 Centre => new(SizeM * 0.5f, Sample(SizeM * 0.5f, SizeM * 0.5f), SizeM * 0.5f);
}

/// <summary>Terrain3D 1.1.0 adapter (ITerrainView of ADR-0017 D2): build from the full snapshot, chunk uploads, road tiles.</summary>
public sealed class T3dTerrain
{
    public const int RegionSize = 1024;
    public readonly Terrain3D T;
    public readonly Valley V;
    private readonly Dictionary<Vector2I, (Terrain3DRegion r, Image h, Image c)> _regions = new();
    public double BuildMs, AddRegionsMs, ConvertMs;

    public T3dTerrain(Node parent, Valley v, Camera3D cam, bool customShader = true)
    {
        V = v;
        var sw = Stopwatch.StartNew();
        T = Terrain3D.Instantiate();
        if (customShader)
        {
            var mat = Terrain3DMaterial.Instantiate();
            mat.ShaderOverride = GD.Load<Shader>("res://shaders/terrain.gdshader");
            mat.ShaderOverrideEnabled = true;
            mat.ShowCheckered = false;
            T.Material = mat;
            // One plain texture asset: without any, Terrain3D 1.1.0 forces its checkered debug view over the override (finding of SP-8).
            var alb = Image.CreateEmpty(64, 64, false, Image.Format.Rgba8); alb.Fill(Colors.White); alb.GenerateMipmaps();
            var nrm = Image.CreateEmpty(64, 64, false, Image.Format.Rgba8); nrm.Fill(new Color(0.5f, 0.5f, 1f, 0.5f)); nrm.GenerateMipmaps();
            var ta = Terrain3DTextureAsset.Instantiate(); ta.Name = "plain"; ta.AlbedoTexture = ImageTexture.CreateFromImage(alb); ta.NormalTexture = ImageTexture.CreateFromImage(nrm);
            var assets = Terrain3DAssets.Instantiate(); assets.SetTextureAsset(0, ta); T.Assets = assets;
        }
        parent.AddChild(T);
        T.RegionSize = Terrain3D.RegionSizeEnum.Size1024; // after entering the tree (finding of the terrain spike)
        T.VertexSpacing = Valley.Cell;
        T.SetCamera(cam);
        T.CollisionMode = Terrain3DCollision.CollisionMode.Disabled; // ADR-0017 D4
        T.ShowCheckered = false; T.Material.ShowCheckered = false; // debug view on by default without texture assets: it hides the override
        if (customShader)
        {
            var sh = GD.Load<Shader>("res://shaders/terrain.gdshader");
            T.Material.ShaderOverride = sh; T.Material.ShaderOverrideEnabled = true; T.Material.ShowCheckered = false; T.Material.Update();
            string code = RenderingServer.ShaderGetCode(T.Material.GetShaderRid());
            U.Log($"t3d shader_rid={T.Material.GetShaderRid()} override_rid={sh.GetRid()} code_len={code.Length} has_road={code.Contains("road_enabled")} has_checker={code.Contains("__i.x * __i.y")}");
            File.WriteAllText(ProjectSettings.GlobalizePath("res://") + "../resultados/debug-shader-en-uso.txt", code);
        }
        U.Log($"t3d material override_enabled={T.Material.ShaderOverrideEnabled} override={(T.Material.ShaderOverride != null)} checkered={T.Material.ShowCheckered}");
        int regions = (v.N + RegionSize - 1) / RegionSize;
        var data = T.Data;
        double conv = 0, add = 0;
        for (int ry = 0; ry < regions; ry++) for (int rx = 0; rx < regions; rx++)
        {
            var cs = Stopwatch.StartNew();
            var hb = new byte[RegionSize * RegionSize * 4]; var cb = new byte[RegionSize * RegionSize * 4];
            Parallel.For(0, RegionSize, y =>
            {
                Span<float> row = stackalloc float[RegionSize];
                for (int x = 0; x < RegionSize; x++)
                {
                    int gx = Math.Min(rx * RegionSize + x, v.N - 1), gy = Math.Min(ry * RegionSize + y, v.N - 1);
                    int i = gy * v.N + gx; row[x] = v.H[i] * 1e-4f;
                    var c = Valley.Palette[v.Surface[i]]; int o = (y * RegionSize + x) * 4;
                    cb[o] = (byte)(c.R * 255); cb[o + 1] = (byte)(c.G * 255); cb[o + 2] = (byte)(c.B * 255); cb[o + 3] = 255;
                }
                System.Runtime.InteropServices.MemoryMarshal.AsBytes(row).CopyTo(hb.AsSpan(y * RegionSize * 4, RegionSize * 4));
            });
            var hImg = Image.CreateFromData(RegionSize, RegionSize, false, Image.Format.Rf, hb);
            var cImg = Image.CreateFromData(RegionSize, RegionSize, false, Image.Format.Rgba8, cb);
            conv += cs.Elapsed.TotalMilliseconds; cs.Restart();
            var region = Terrain3DRegion.Instantiate();
            region.Location = new Vector2I(rx, ry);
            region.SetMap(Terrain3DRegion.MapType.Height, hImg);
            region.SetMap(Terrain3DRegion.MapType.Color, cImg);
            var err = data.AddRegion(region, false);
            if (err != Error.Ok) U.Log($"t3d AddRegion error {err}");
            add += cs.Elapsed.TotalMilliseconds;
        }
        var us = Stopwatch.StartNew();
        data.UpdateMaps(Terrain3DRegion.MapType.Max, true, false);
        add += us.Elapsed.TotalMilliseconds;
        foreach (Terrain3DRegion r in data.GetRegionsActive().Select(o => Terrain3DRegion.Bind(o.AsGodotObject())))
            _regions[r.Location] = (r, r.GetMap(Terrain3DRegion.MapType.Height), r.GetMap(Terrain3DRegion.MapType.Color));
        ConvertMs = conv; AddRegionsMs = add; BuildMs = sw.Elapsed.TotalMilliseconds;
        U.Log($"t3d build size_m={v.SizeM} regions={regions * regions} region_size={T.RegionSize} spacing={T.VertexSpacing} mesh_lods={T.MeshLods} mesh_size={T.MeshSize} convert_ms={U.F(conv, "0")} add_regions_ms={U.F(add, "0")} build_ms={U.F(BuildMs, "0")} colour_compressed={T.Data.GetRegion(new Vector2I(0, 0)).IsColorCompressed()}");
    }

    public void Param(string name, Variant value) => T.Material.SetShaderParam(name, value);

    /// <summary>Route A: per-pixel API (SetHeight / SetColor).</summary>
    public void UploadChunkApi(int cx, int cy)
    {
        var data = T.Data;
        for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
        {
            int gx = cx * 16 + x, gy = cy * 16 + y; int i = gy * V.N + gx;
            var p = new Vector3(gx * Valley.Cell, 0, gy * Valley.Cell);
            data.SetHeight(p, V.H[i] * 1e-4f);
            data.SetColor(p, Valley.Palette[V.Surface[i]]);
        }
        if (MarkEditedAfterApi) { var loc = new Vector2I(cx * 16 / RegionSize, cy * 16 / RegionSize); _regions[loc].r.Edited = true; _touched.Add(loc); }
    }
    /// <summary>Without this, SetHeight + UpdateMaps(.., false) changes the data but not the screen (finding of T1).</summary>
    public bool MarkEditedAfterApi = true;

    private readonly byte[] _hb = new byte[16 * 16 * 4], _cb = new byte[16 * 16 * 4];
    private readonly HashSet<Vector2I> _touched = new();

    /// <summary>Route B: write the chunk into the region images with one blit per map, mark the region edited.</summary>
    public void UploadChunkBlit(int cx, int cy)
    {
        int gx0 = cx * 16, gy0 = cy * 16;
        var loc = new Vector2I(gx0 / RegionSize, gy0 / RegionSize);
        var (r, h, c) = _regions[loc];
        for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
        {
            int i = (gy0 + y) * V.N + gx0 + x; int o = (y * 16 + x) * 4;
            BitConverter.TryWriteBytes(_hb.AsSpan(o, 4), V.H[i] * 1e-4f);
            var col = Valley.Palette[V.Surface[i]];
            _cb[o] = (byte)(col.R * 255); _cb[o + 1] = (byte)(col.G * 255); _cb[o + 2] = (byte)(col.B * 255); _cb[o + 3] = 255;
        }
        var dst = new Vector2I(gx0 - loc.X * RegionSize, gy0 - loc.Y * RegionSize);
        h.BlitRect(Image.CreateFromData(16, 16, false, Image.Format.Rf, _hb), new Rect2I(0, 0, 16, 16), dst);
        c.BlitRect(Image.CreateFromData(16, 16, false, Image.Format.Rgba8, _cb), new Rect2I(0, 0, 16, 16), dst);
        r.Edited = true; _touched.Add(loc);
    }

    /// <summary>One update per map for the regions touched this frame (never all regions).</summary>
    public void Commit()
    {
        T.Data.UpdateMaps(Terrain3DRegion.MapType.Height, false, false);
        T.Data.UpdateMaps(Terrain3DRegion.MapType.Color, false, false);
        foreach (var l in _touched) _regions[l].r.Edited = false;
        _touched.Clear();
    }
    public IEnumerable<Terrain3DRegion> Regions => _regions.Values.Select(v => v.r);
}

/// <summary>Road network as polylines; signed-distance tiles of 128x128 (0.25 m/texel) per 32 m chunk in an atlas + an index texture (ADR-0017 D7).</summary>
public sealed class Roads
{
    public const int Tile = 128, TilesPerRow = 64; public const float ChunkM = 32f, HalfWidth = 2f, Margin = 4f;
    public readonly List<(Vector2 a, Vector2 b)> Segs = new();
    public readonly Dictionary<int, List<int>> ByChunk = new();
    public int ChunksPerSide; public int TileCount; public double MsPerTile; public long AtlasBytes, IndexBytes;
    public ImageTexture? Atlas, Index; public int AtlasRows;

    public Roads(float sizeM, double totalKm, int seed)
    {
        ChunksPerSide = (int)(sizeM / ChunkM);
        int roads = (int)Math.Ceiling(totalKm / 2.0); float segLen = 25f; int segsPerRoad = (int)(2000 / segLen);
        for (int r = 0; r < roads; r++)
        {
            var p = new Vector2(200 + U.Hf((ulong)r, 1) * (sizeM - 400), 200 + U.Hf((ulong)r, 2) * (sizeM - 400));
            float hd = U.Hf((ulong)r, 3) * Mathf.Tau;
            for (int s = 0; s < segsPerRoad; s++)
            {
                hd += (U.Hf((ulong)(r * 1000 + s), 4) - 0.5f) * 0.35f;
                var q = p + new Vector2(Mathf.Cos(hd), Mathf.Sin(hd)) * segLen;
                if (q.X < 50 || q.Y < 50 || q.X > sizeM - 50 || q.Y > sizeM - 50) { hd += Mathf.Pi * 0.5f; q = p + new Vector2(Mathf.Cos(hd), Mathf.Sin(hd)) * segLen; }
                Segs.Add((p, q)); p = q;
            }
        }
        for (int i = 0; i < Segs.Count; i++)
        {
            var (a, b) = Segs[i]; float m = HalfWidth + Margin;
            int x0 = (int)((Mathf.Min(a.X, b.X) - m) / ChunkM), x1 = (int)((Mathf.Max(a.X, b.X) + m) / ChunkM);
            int y0 = (int)((Mathf.Min(a.Y, b.Y) - m) / ChunkM), y1 = (int)((Mathf.Max(a.Y, b.Y) + m) / ChunkM);
            for (int y = Math.Max(0, y0); y <= Math.Min(ChunksPerSide - 1, y1); y++) for (int x = Math.Max(0, x0); x <= Math.Min(ChunksPerSide - 1, x1); x++)
            {
                if (SegRectDist(a, b, x * ChunkM, y * ChunkM) > m) continue;
                int k = y * ChunksPerSide + x; if (!ByChunk.TryGetValue(k, out var l)) ByChunk[k] = l = new(); l.Add(i);
            }
        }
        TileCount = ByChunk.Count;
    }

    private static float SegRectDist(Vector2 a, Vector2 b, float rx, float ry)
    {
        var c = new Vector2(rx + ChunkM / 2, ry + ChunkM / 2); // conservative: distance from segment to chunk centre minus half-diagonal
        return Mathf.Max(0, SegDist(c, a, b) - ChunkM * 0.7072f);
    }
    public static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a; float t = Mathf.Clamp((p - a).Dot(ab) / ab.LengthSquared(), 0, 1); return (p - (a + ab * t)).Length();
    }

    /// <summary>Generates one tile from the pieces that touch the chunk (stateless: equal to regenerating everything).
    /// Naive version: every texel against every segment of the chunk.</summary>
    public void FillTileNaive(int chunk, Span<byte> dst)
    {
        int cx = chunk % ChunksPerSide, cy = chunk / ChunksPerSide; var segs = ByChunk[chunk];
        for (int ty = 0; ty < Tile; ty++) for (int tx = 0; tx < Tile; tx++)
        {
            var p = new Vector2(cx * ChunkM + (tx + 0.5f) * ChunkM / Tile, cy * ChunkM + (ty + 0.5f) * ChunkM / Tile);
            float d = float.MaxValue; foreach (int s in segs) d = Mathf.Min(d, SegDist(p, Segs[s].a, Segs[s].b));
            dst[ty * Tile + tx] = (byte)Math.Clamp(128 + (d - HalfWidth) * 32f, 0, 255);
        }
    }

    /// <summary>Same result: each segment only visits the texels of its box + the encoded range (4 m), plain float maths.</summary>
    public void FillTile(int chunk, Span<byte> dst)
    {
        int cx = chunk % ChunksPerSide, cy = chunk / ChunksPerSide; var segs = ByChunk[chunk];
        dst.Fill(255);
        float ox = cx * ChunkM, oy = cy * ChunkM, tex = ChunkM / Tile, range = HalfWidth + 4f;
        foreach (int si in segs)
        {
            var (a, b) = Segs[si];
            float ax = a.X - ox, ay = a.Y - oy, bx = b.X - ox, by = b.Y - oy, abx = bx - ax, aby = by - ay, inv = 1f / (abx * abx + aby * aby);
            int x0 = Math.Max(0, (int)((Math.Min(ax, bx) - range) / tex)), x1 = Math.Min(Tile - 1, (int)((Math.Max(ax, bx) + range) / tex));
            int y0 = Math.Max(0, (int)((Math.Min(ay, by) - range) / tex)), y1 = Math.Min(Tile - 1, (int)((Math.Max(ay, by) + range) / tex));
            for (int ty = y0; ty <= y1; ty++)
            {
                float py = (ty + 0.5f) * tex; int row = ty * Tile;
                for (int tx = x0; tx <= x1; tx++)
                {
                    float px = (tx + 0.5f) * tex;
                    float t = ((px - ax) * abx + (py - ay) * aby) * inv; t = t < 0 ? 0 : t > 1 ? 1 : t;
                    float dx = px - ax - abx * t, dy = py - ay - aby * t;
                    float d = MathF.Sqrt(dx * dx + dy * dy) - HalfWidth;
                    int v = (int)(128 + d * 32f); v = v < 0 ? 0 : v > 255 ? 255 : v;
                    if (v < dst[row + tx]) dst[row + tx] = (byte)v;
                }
            }
        }
    }

    public (double naive, double fast, int mismatches) CompareTileGen(int count)
    {
        var keys = ByChunk.Keys.OrderBy(k => k).Take(count).ToArray();
        var a = new byte[Tile * Tile]; var b = new byte[Tile * Tile]; int mism = 0;
        var sw = Stopwatch.StartNew(); foreach (var k in keys) FillTileNaive(k, a); double naive = sw.Elapsed.TotalMilliseconds / keys.Length;
        sw.Restart(); foreach (var k in keys) FillTile(k, b); double fast = sw.Elapsed.TotalMilliseconds / keys.Length;
        foreach (var k in keys) { FillTileNaive(k, a); FillTile(k, b); for (int i = 0; i < a.Length; i++) if (Math.Abs(a[i] - b[i]) > 1) mism++; }
        return (naive, fast, mism);
    }

    public void Build()
    {
        AtlasRows = (TileCount + TilesPerRow - 1) / TilesPerRow;
        int w = TilesPerRow * Tile, h = AtlasRows * Tile;
        var atlas = new byte[w * h]; Array.Fill(atlas, (byte)255);
        var idx = new float[ChunksPerSide * ChunksPerSide];
        var keys = ByChunk.Keys.OrderBy(k => k).ToArray();
        var tile = new byte[Tile * Tile];
        var sw = Stopwatch.StartNew();
        for (int t = 0; t < keys.Length; t++)
        {
            FillTile(keys[t], tile);
            int ox = (t % TilesPerRow) * Tile, oy = (t / TilesPerRow) * Tile;
            for (int y = 0; y < Tile; y++) Buffer.BlockCopy(tile, y * Tile, atlas, (oy + y) * w + ox, Tile);
            idx[keys[t]] = t + 1;
        }
        MsPerTile = sw.Elapsed.TotalMilliseconds / Math.Max(1, keys.Length);
        var aImg = Image.CreateFromData(w, h, false, Image.Format.R8, atlas); aImg.GenerateMipmaps();
        Atlas = ImageTexture.CreateFromImage(aImg);
        var iBytes = new byte[idx.Length * 4]; Buffer.BlockCopy(idx, 0, iBytes, 0, iBytes.Length);
        Index = ImageTexture.CreateFromImage(Image.CreateFromData(ChunksPerSide, ChunksPerSide, false, Image.Format.Rf, iBytes));
        AtlasBytes = aImg.GetData().Length; IndexBytes = iBytes.Length;
        U.Log($"roads km={U.F(Segs.Count * 25 / 1000.0, "0.0")} segments={Segs.Count} tiles={TileCount} tile_bytes={Tile * Tile} tiles_mb={U.F(TileCount * Tile * Tile / 1048576.0, "0.0")} atlas={w}x{h} atlas_mb_with_mips={U.F(AtlasBytes / 1048576.0, "0.0")} index_kb={U.F(IndexBytes / 1024.0, "0")} ms_per_tile={U.F(MsPerTile, "0.000")}");
    }

    public void Bind(T3dTerrain t, bool on)
    {
        t.Param("road_atlas", Atlas!); t.Param("road_index", Index!);
        t.Param("road_index_size", new Vector2(ChunksPerSide, ChunksPerSide));
        t.Param("road_atlas_tiles", new Vector2(TilesPerRow, AtlasRows));
        t.Param("road_enabled", on);
    }

    public Vector2 SomePoint(int seg) { var (a, b) = Segs[seg]; return (a + b) * 0.5f; }
}
