// SPIKE — NO PARA PRODUCCIÓN / SP-7b (2026-12-01) añade la humedad (RenderBenchHum.cs). Pregunta original: ¿cabe G (agua GPU fusionada, despacho directo) con el render del juego, con lectura asíncrona, a 10x? / Fecha: 2026-11-27
// Scene: the 4 km valley drawn with the base template (TerrainView, 1 vertex per 4 m) plus a water sheet whose vertex shader reads the
// texture painted by the water kernels (Texture2Drd, same main RenderingDevice). Each frame records `spf` world steps of G into the
// frame (1 step per frame at 60 fps = 10x) when the lagged summary is there, paints the texture, and measures: frame time, viewport GPU
// time, water and paint GPU time (RenderingDevice timestamps), stalls, the asynchronous full read-back of the sheet, hash and balance.
// rd=local runs the same steps on a local device with no render (isolated, for the determinism comparison) and quits.
using System.Diagnostics;
using Base;
using Base.Valle;
using Godot;

namespace SpikeGodot;

public partial class RenderBench : Node3D
{
    private Base.Args _a = null!; private Cfg _c = null!; private Action<string> _log = null!;
    private GpuWaterRender? _w; private Grid _g = null!;
    private float _q, _dt; private int _warm, _steps, _spf, _lamEvery; private bool _sim;
    private long _frame; private Stopwatch _clock = new(), _frameClock = new(); private long _measureStartStep = -1; private double _measureStartS;
    private readonly List<double> _frameMs = new(), _vpGpuMs = new(), _waterGpuMs = new(), _paintGpuMs = new(), _recordMs = new(), _substeps = new();
    private int _stalls, _stallsMeasure; private ulong _lastTsFrame;
    private readonly List<(long reqFrame, long doneFrame, double cbMs)> _lam = new(); private int _lamPending;
    private readonly HashSet<long> _lamFrames = new();
    private int _drainFrames; private bool _done;

    public static void Start(Node parent, Base.Args a, Cfg c, Action<string> log)
    {
        var b = new RenderBench { _a = a, _c = c, _log = log };
        parent.AddChild(b);
    }

    public override void _Ready()
    {
        uint seed = _a.UInt("seed", 42); _dt = _c.agua.paso_mundo_s; _q = _c.agua.Flow(_a.Str("flow", "pico"));
        _warm = _a.Int("warm", 240); _steps = _a.Int("steps", 600); _spf = _a.Int("spf", 1); _lamEvery = _a.Int("lamina-every", 300);
        _sim = _a.Str("sim", "on") == "on";
        int lag = _a.Int("lag", 3); GpuIntWater.GroupsFactor = _a.Dbl("groups-factor", 2);
        GpuWaterRender.Kernel = _a.Str("kernel", "fused"); // spike-agua-optimizacion-tormenta (P2)
        GpuWaterRender.CflFromSubsteps = _a.Int("cfl-from", 0); // spike-agua-cfl-local-acequias, option D
        // spike-agua-fotogramas-optimizacion: exact optimisations (opt=shm,pack,const) and one step over several frames
        // (split=on frame-ms=<water GPU ms per frame>)
        GpuWaterRender.Opts = _a.Str("opt", "");
        _split = _a.Str("split", "off") == "on"; _frameBudgetMs = _a.Dbl("frame-ms", 4);
        float side = (float)_a.Dbl("lado", _c.coste.lado_m), cell = (float)_a.Dbl("celda", _c.coste.celda_m);
        var sw = Stopwatch.StartNew();
        _g = Grid.From(new Terrain(side, cell, seed, _c.valle, 16));
        var twin = new IntWater("twin", _g, _c.agua, 16, Array.Empty<int>()); twin.InitChannel(_q);
        _log($"RENDER-BENCH map={side} m cell={cell} cells={(long)_g.Nx * _g.Ny:N0} flow={_a.Str("flow", "pico")} q={Registro.F(_q, "0.000")} lag={lag} warm={_warm} steps={_steps} spf={_spf} kernel={GpuWaterRender.Kernel} opt={(GpuWaterRender.Opts.Length > 0 ? GpuWaterRender.Opts : "-")} split={(_split ? "on" : "off")} frame_ms={Registro.F(_frameBudgetMs, "0.0")} alfa={Registro.F(_c.agua.alfa_cfl, "0.00")} fps_cap={_a.Int("fps", 60)} sim={_sim} rd={_a.Str("rd", "main")} terrain_gen_s={Registro.F(sw.Elapsed.TotalSeconds, "0.0")}");

        if (_a.Str("rd", "main") == "local") { RunLocal(twin.V, lag); return; }

        Engine.MaxFps = _a.Int("fps", 60);
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        int vf = _a.Int("view-f", 2);
        BuildScene(vf);
        if (_sim)
        {
            var rd = RenderingServer.GetRenderingDevice();
            _w = new GpuWaterRender(rd, _g, _c.agua, twin.V, lag);
            var tex = _w.CreatePaintTarget(vf);
            SetupStorm();
            SetupObstacles();
            SetupHum(rd); // SP-7b
            _waterMat!.SetShaderParameter("water_tex", new Texture2Drd { TextureRdRid = tex });
            _log($"# device='{_w.Device}' video_adapter='{RenderingServer.GetVideoAdapterName()}' tiles={_w.TilesX * _w.TilesY}");
        }
        _clock.Start();
    }

    private ShaderMaterial? _waterMat;

    private void BuildScene(int f)
    {
        int n = _g.Nx / f; float cell = _g.Cell * f;
        var h = new float[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) h[y * n + x] = _g.Z[(y * f) * _g.Nx + x * f];
        var terrain = new TerrainView(); AddChild(terrain); terrain.Build(h, n, cell);
        float side = n * cell;
        var sh = new Shader
        {
            Code = @"shader_type spatial;
render_mode cull_disabled;
uniform sampler2D water_tex : filter_nearest;
uniform vec2 map_size;
varying float depth;
void vertex() {
    vec3 w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    vec4 s = textureLod(water_tex, w.xz / map_size, 0.0);
    depth = s.g;
    VERTEX.y = depth > 0.01 ? s.r + 0.02 : s.b - 3.0;
}
void fragment() {
    if (depth < 0.05) discard;
    ALBEDO = mix(vec3(0.25, 0.5, 0.65), vec3(0.03, 0.12, 0.3), clamp(depth / 1.5, 0.0, 1.0));
    ROUGHNESS = 0.08; METALLIC = 0.0; ALPHA = 0.85;
}"
        };
        _waterMat = new ShaderMaterial { Shader = sh };
        _waterMat.SetShaderParameter("map_size", new Vector2(side, side));
        var plane = new PlaneMesh { Size = new Vector2(side, side), SubdivideWidth = n - 2, SubdivideDepth = n - 2 };
        var water = new MeshInstance3D { Mesh = plane, MaterialOverride = _waterMat, Position = new Vector3(side * 0.5f, 0, side * 0.5f), ExtraCullMargin = 500 };
        AddChild(water);
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-50, 30, 0), ShadowEnabled = true });
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.75f, 0.82f, 0.9f), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Colors.White, AmbientLightEnergy = 0.4f } });
        float zc = h[(n / 2) * n + n / 2];
        AddChild(new OrbitCamera { Target = new Vector3(side * (float)_a.Dbl("cam-x", 0.5), zc, side * (float)_a.Dbl("cam-y", 0.5)), Distance = (float)_a.Dbl("cam-d", side * 0.6), Yaw = (float)_a.Dbl("cam-yaw", 0.6), Pitch = (float)_a.Dbl("cam-pitch", 0.6) });
    }

    // spike-agua-optimizacion-tormenta (S9): storm of 20 mm spread over storm-h hours (block hyetogram; 0 = one step), on the runoff
    // patches of fraction `frac`, starting at step `warm` (the start of the measurement). The measured window is the rain + 1 h.
    private int _rainSteps, _rainTotal; private bool _storm;
    private void SetupStorm()
    {
        double h = _a.Dbl("storm-h", -1); if (h < 0 || _w == null) return;
        _storm = true; float frac = (float)_a.Dbl("frac", 1);
        _rainSteps = Water2.StormSteps(h, _dt); _rainTotal = (int)Math.Round(_c.agua.lamina_tormenta_mm * 1e-3 * _g.Cell * _g.Cell / _c.agua.UnitM3);
        if (!_a.Flag("steps")) _steps = _rainSteps + (int)(3600 / _dt);
        _w.SetRainMask(Water2.RunoffMask(_g.Cell, frac, _c.tormenta.escala_parche_m, _a.UInt("seed", 42)));
        _log($"# STORM {_c.agua.lamina_tormenta_mm} mm over {h} h = {_rainSteps} steps, {_rainTotal} units per cell, runoff={frac} cells={_w.RainCells:N0} measured_steps={_steps}");
    }
    private int RainUnitsAt(long step) => !_storm ? 0 : Water2.HyetoUnits(_rainTotal, _rainSteps, (int)(step - _warm));

    // spike-agua-optimizacion-tormenta (P3): obstacle block of `obst` cells (square) centred on the channel at mid map, raised to
    // max(footprint z) + obst-h (the wall height proposed in construccion/edificios, altura_muro_m = 2.5 m), placed at warm + obst-at and
    // removed at warm + obst-off (step indices, not frames: the same at any speed).
    private readonly Dictionary<long, double> _stepGpuMs = new();
    private int[] _obstCells = Array.Empty<int>(); private float[] _obstZ = Array.Empty<float>(), _obstZ0 = Array.Empty<float>();
    private int _obstAt, _obstOff; private readonly List<string> _obstLog = new();
    private void SetupObstacles()
    {
        int n = _a.Int("obst", 0); if (n <= 0 || _w == null) return;
        int side = (int)Math.Round(Math.Sqrt(n)); int x0 = _g.Nx / 2 - side / 2;
        var ys = Enumerable.Range(0, _g.Ny).Where(y => _g.IsChannel(_g.Nx / 2, y)).ToList(); int yc = ys[ys.Count / 2], y0 = yc - side / 2;
        var cells = new List<int>(); for (int y = y0; y < y0 + side; y++) for (int x = x0; x < x0 + side; x++) cells.Add(y * _g.Nx + x);
        _obstCells = cells.ToArray(); _obstZ0 = cells.Select(i => _g.Z[i]).ToArray();
        float top = _obstZ0.Max() + (float)_a.Dbl("obst-h", 2.5); _obstZ = cells.Select(_ => top).ToArray();
        _obstAt = _warm + _a.Int("obst-at", 300); _obstOff = _warm + _a.Int("obst-off", 400);
        _log($"# OBSTACLE {side}x{side} = {cells.Count} cells at ({x0},{y0}) on the channel (channel cells in column: {ys.Count}); top z={F(top)} (bed {F(_obstZ0.Min())}-{F(_obstZ0.Max())}); on at step {_obstAt}, off at {_obstOff}");
    }
    private void ApplyObstacles(GpuWaterRender w)
    {
        if (_obstCells.Length == 0) return;
        if (w.StepIndex != _obstAt && w.StepIndex != _obstOff) return;
        var t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        w.EditZ(_obstCells, w.StepIndex == _obstAt ? _obstZ : _obstZ0);
        _obstLog.Add($"step {w.StepIndex} {(w.StepIndex == _obstAt ? "ON" : "OFF")}: CPU order (list + upload) {F(System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds, "0.000")} ms");
    }
    private void LogObstacles()
    {
        if (_obstCells.Length == 0) return;
        foreach (var l in _obstLog) _log("OBSTACLE " + l);
        var all = _stepGpuMs.Where(kv => kv.Key >= _measureStartStep).Select(kv => kv.Value).ToList();
        string Around(long s) => string.Join(' ', Enumerable.Range(-2, 8).Select(d => s + d).Select(k => _stepGpuMs.TryGetValue(k, out var v) ? $"{k - s:+0;-0;0}:{F(v)}" : $"{k - s}:-"));
        double Med(long a, long b) => Banco.Mediana(_stepGpuMs.Where(kv => kv.Key >= a && kv.Key < b).Select(kv => kv.Value).ToList());
        _log($"OBSTACLE water GPU ms per step around ON (step offset:ms): {Around(_obstAt)}");
        _log($"OBSTACLE water GPU ms per step around OFF: {Around(_obstOff)}");
        _log($"OBSTACLE median GPU ms: before ON {F(Med(_measureStartStep, _obstAt))} | with obstacle {F(Med(_obstAt, _obstOff))} | after OFF {F(Med(_obstOff, long.MaxValue))} | all {F(Banco.Mediana(all))}");
    }

    private bool Measuring => _measureStartStep >= 0;

    public override void _Process(double delta)
    {
        if (_done) return;
        _frame++;
        ReadTimestamps();
        double sinceLast = _frameClock.Elapsed.TotalMilliseconds; // own clock: Godot smooths `delta`
        long stepNow = _w?.StepIndex ?? _frame * _spf;
        if (Measuring && _endFrame < 0)
        {
            _frameMs.Add(sinceLast);
            _vpGpuMs.Add(RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()));
        }
        _frameClock.Restart();
        HumFrameClock(sinceLast); // SP-7b
        if (!Measuring && stepNow >= _warm)
        {
            if (_a.Str("gc", "") == "low") { GC.Collect(); GC.WaitForPendingFinalizers(); System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency; }
            _gc0 = new[] { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };
            _measureStartStep = stepNow; _measureStartS = _clock.Elapsed.TotalSeconds; _measureStartFrame = _frame;
        }
        bool finished = stepNow >= _warm + _steps;
        if (!finished && _w != null) RenderingServer.CallOnRenderThread(Callable.From(StepFrame));
        if (finished)
        {
            if (_endFrame < 0)
            {
                _endFrame = _frame; _endS = _clock.Elapsed.TotalSeconds;
                string cap = _a.Str("capture", "");
                if (cap.Length > 0) { _capturing = true; _ = CaptureThen(cap); }
            }
            if (!_capturing) Finish();
        }
    }
    private int[] _gc0 = new int[3];
    private long _measureStartFrame, _endFrame = -1; private double _endS; private bool _capturing;
    private async Task CaptureThen(string path) { path = ProjectSettings.GlobalizePath(path); await Capture.SaveAfterFrames(this, path, 3); _log($"captured {path}"); _capturing = false; }

    // split: the frame records substeps up to the water budget (frame-ms / estimated ms per substep, from the GPU timestamps of the
    // previous frames). The clock only decides where a step is cut, never its result. At most spf steps are started per frame.
    // Cost model: ms per (substep × workgroup launched), so the jump when the rain launches every tile is foreseen from the CPU side.
    private bool _split; private double _frameBudgetMs, _msPerSub = 1e-5;
    private readonly List<double> _subPerFrame = new(); private long _rainAccum, _priorFrom = -1; private bool _priorDone;
    private void StepFrameSplit(GpuWaterRender w)
    {
        double left = _frameBudgetMs; int started = 0, recorded = 0;
        while (true)
        {
            if (!w.StepOpen)
            {
                if (w.StepIndex >= _warm + _steps || started >= _spf) break;
                if (!w.CanRecord) { _stalls++; if (Measuring) _stallsMeasure++; break; }
                ApplyObstacles(w);
                int ru = RainUnitsAt(w.StepIndex); _rainAccum += ru;
                int activeU = (int)Math.Ceiling(_c.agua.profundidad_activa_m * _g.Cell * _g.Cell / _c.agua.UnitM3);
                if (_priorFrom < 0 && ru > 0 && _rainAccum + ru > activeU) _priorFrom = w.StepIndex;
                w.BeginStep(_dt, _q, ru); started++;
            }
            double perSub = _msPerSub * w.OpenGroups;
            // Mass activation: the tiles under the rain become active in the step in which the rain fallen so far passes the active
            // depth (known on the CPU side). From that step until one of its frames has been timed, a prior (full-sub-ms, a
            // calibration value of the machine) is the floor; otherwise that frame is cut with the cost of the dry map.
            if (_priorFrom >= 0 && !_priorDone && w.StepIndex >= _priorFrom) perSub = Math.Max(perSub, _a.Dbl("full-sub-ms", 1.0));
            int budget = (int)(left / perSub);
            if (budget < 2 && recorded > 0) break; // a frame always records at least one pair of substeps
            int done = w.RecordChunk(budget); left -= done * perSub; recorded += done;
            if (!w.StepOpen && Measuring) _substeps.Add(w.LastN);
        }
        if (Measuring && recorded > 0) _subPerFrame.Add(recorded);
        if (Measuring && _splitDbg.Count < 12 && (recorded > 40 || _splitDbg.Count < 4)) _splitDbg.Add($"f{_frame} step={w.StepIndex} rec={recorded} groups={w.OpenGroups} rain={w.OpenRain} prior_from={_priorFrom} prior_done={_priorDone} est={F(_msPerSub * 1000, "0.0000")}");
    }
    private readonly List<string> _splitDbg = new();

    private void StepFrame()
    {
        var w = _w!; var rd = RenderingServer.GetRenderingDevice();
        if (HumOn) { StepFrameHum(w); return; } // SP-7b
        if (_split) StepFrameSplit(w);
        else
        for (int s = 0; s < _spf; s++)
        {
            if (w.StepIndex >= _warm + _steps) break; // spike-agua-optimizacion-tormenta: same step count at any steps per frame
            if (!w.CanRecord) { _stalls++; if (Measuring) _stallsMeasure++; break; }
            ApplyObstacles(w);
            w.RecordStep(_dt, _q, RainUnitsAt(w.StepIndex));
            if (Measuring) { _recordMs.Add(w.LastRecordMs); _substeps.Add(w.LastN); }
            if (Measuring && _lamEvery > 0 && (w.StepIndex - _measureStartStep) % _lamEvery == 0)
            {
                long req = _frame; _lamPending++; _lamFrames.Add(req);
                w.RequestFullAsync(d =>
                {
                    var t0 = Stopwatch.GetTimestamp();
                    var v = new int[d.Length / 4]; Buffer.BlockCopy(d, 0, v, 0, d.Length);
                    _lam.Add((req, _frame, Stopwatch.GetElapsedTime(t0).TotalMilliseconds)); _lamFrames.Add(_frame); _lamPending--;
                });
            }
        }
        rd.CaptureTimestamp("pinta_ini");
        w.Paint();
        rd.CaptureTimestamp("pinta_fin");
    }

    private void ReadTimestamps()
    {
        if (_w == null || (!Measuring && !_split && !HumOn)) return;
        var rd = RenderingServer.GetRenderingDevice();
        ulong fr = rd.GetCapturedTimestampsFrame(); if (fr == _lastTsFrame) return; _lastTsFrame = fr;
        uint cnt = rd.GetCapturedTimestampsCount();
        ulong a = 0, wsum = 0, p0 = 0; bool anyW = false; long aStep = -1; long aLen = 0, subs = 0; int wSteps = 0;
        for (uint i = 0; i < cnt; i++)
        {
            string nm = rd.GetCapturedTimestampName(i); ulong t = rd.GetCapturedTimestampGpuTime(i);
            HumTs(nm, t, 0); // SP-7b
            if (nm.StartsWith("agua_ini:")) { a = t; var parts = nm.Split(':'); aStep = long.Parse(parts[1]); aLen = parts.Length > 3 ? long.Parse(parts[2]) * long.Parse(parts[3]) : 0; if (_priorFrom >= 0 && aStep >= _priorFrom) _priorDone = true; }
            else if (nm == "agua_fin" && a > 0) { wsum += t - a; subs += aLen; anyW = true; wSteps++; _stepGpuMs[aStep] = (_stepGpuMs.TryGetValue(aStep, out var prev) && _split ? prev : 0) + (t - a) / 1e6; a = 0; }
            else if (nm == "pinta_ini") p0 = t; else if (nm == "pinta_fin" && p0 > 0) { if (Measuring) _paintGpuMs.Add((t - p0) / 1e6); p0 = 0; }
        }
        // split: budget controller (smoothed ms per substep of the frames already timed)
        // rises at once, falls slowly: a frame over the budget costs more than one under it
        if (_split && anyW && subs > 0) { double smp = wsum / 1e6 / subs; _msPerSub = Math.Max(1e-8, smp > _msPerSub ? smp : 0.8 * _msPerSub + 0.2 * smp); }
        if (anyW && Measuring) _waterGpuMs.Add(wsum / 1e6); // GPU timestamps come in ns (checked: µs would give 2 s per step)
        HumTsFrameEnd(wsum / 1e6, wSteps); // SP-7b
    }

    private static double Pct(List<double> v, double p) { if (v.Count == 0) return 0; var s = v.OrderBy(x => x).ToList(); return s[Math.Min(s.Count - 1, (int)Math.Ceiling(p * s.Count) - 1)]; }
    private static string F(double v, string f = "0.00") => Registro.F(v, f);
    private static string Stat(List<double> v) => $"median={F(Banco.Mediana(v))} p95={F(Pct(v, 0.95))} p99={F(Pct(v, 0.99))} max={F(v.Count == 0 ? 0 : v.Max())} n={v.Count}";

    private void Finish()
    {
        if (!HumDrained() && _drainFrames++ < 600) return; // SP-7b
        if (_w != null && (_w.Received < _w.StepIndex || _lamPending > 0) && _drainFrames++ < 120) return;
        _done = true;
        double realS = _endS - _measureStartS; long frames = _endFrame - _measureStartFrame;
        long stepsMeasured = (_w?.StepIndex ?? _frame * _spf) - _measureStartStep;
        double stepsPerS = stepsMeasured / realS, steps1x = _c.tiempo.PasosPorSegundo(_dt, 1);
        _log($"FRAME ms: {Stat(_frameMs)} -> fps median={F(1000 / Math.Max(1e-6, Banco.Mediana(_frameMs)), "0.0")} frames={frames} real_s={F(realS, "0.0")}");
        var longF = _frameMs.Select((ms, i) => (ms, i)).Where(f => f.ms > 20).ToList();
        _log($"GC during measure: gen0={GC.CollectionCount(0) - _gc0[0]} gen1={GC.CollectionCount(1) - _gc0[1]} gen2={GC.CollectionCount(2) - _gc0[2]} heap_mb={GC.GetTotalMemory(false) / 1048576} mode={System.Runtime.GCSettings.LatencyMode} server={System.Runtime.GCSettings.IsServerGC}");
        _log($"FRAME sum_ms={F(_frameMs.Sum(), "0")} frames_over_20ms={longF.Count} longest={string.Join(',', longF.OrderByDescending(f => f.ms).Take(8).Select(f => $"#{f.i}:{F(f.ms, "0")}"))}");
        _log($"VIEWPORT GPU ms (render of terrain + water sheet): {Stat(_vpGpuMs)}");
        if (_w == null) { _log("RESULT sim=off (render only)"); GetTree().Quit(); return; }
        _log($"WATER GPU ms per frame (timestamps, {_spf} step/frame, incl. summary copies + async request): {Stat(_waterGpuMs)}");
        _log($"PAINT GPU ms per frame: {Stat(_paintGpuMs)}");
        _log($"RECORD CPU ms per step: {Stat(_recordMs)} | substeps median={F(Banco.Mediana(_substeps), "0")} max={F(_substeps.Count == 0 ? 0 : _substeps.Max(), "0")}");
        _log($"STALLS (lagged summary not yet arrived; step not recorded this frame): measure={_stallsMeasure} total={_stalls} | overflows={_w.Overflows}");
        _log($"CFL-LOCAL kernel={GpuWaterRender.Kernel} tile={_c.agua.tamano_trozo} act_every={_c.agua.activacion_cada_subpasos} last_coarse={_w.LastCoarse} last_thr_units={_w.LastThrU} max_fine_list={_w.MaxFineSeen} fine_overflows={_w.FineOverflows}");
        double wm = Banco.Mediana(_waterGpuMs), wmax = _waterGpuMs.Count == 0 ? 0 : _waterGpuMs.Max();
        double budget = _c.presupuesto.GpuMsPorSegundo;
        _log($"SPEED achieved: steps/s={F(stepsPerS, "0.0")} -> {F(stepsPerS / steps1x, "0.00")}x | by GPU budget ({_c.presupuesto.gpu_ms_por_fotograma} ms/frame): median={F(budget / (wm / _spf * steps1x), "0.00")}x worst={F(budget / (wmax / _spf * steps1x), "0.00")}x");
        if (_split) _log($"SPLIT frame_ms_budget={F(_frameBudgetMs, "0.0")} frames_per_step={F(frames / (double)Math.Max(1, stepsMeasured))} substeps_per_frame: {Stat(_subPerFrame)} | water_gpu_ms_per_step={F(_waterGpuMs.Sum() / Math.Max(1, stepsMeasured))} water_gpu_ms_total={F(_waterGpuMs.Sum(), "0")} ms_per_substep_x_1000_groups_last={F(_msPerSub * 1000, "0.0000")}");
        foreach (var l in _splitDbg) _log("SPLIT-DBG " + l);
        if (!_split) _log($"SPLIT off | water_gpu_ms_per_step={F(_waterGpuMs.Sum() / Math.Max(1, stepsMeasured))} water_gpu_ms_total={F(_waterGpuMs.Sum(), "0")}");
        if (_lam.Count > 0)
        {
            var lamFrameMs = new List<double>();
            for (int i = 0; i < _frameMs.Count; i++) if (_lamFrames.Contains(_measureStartFrame + i + 1)) lamFrameMs.Add(_frameMs[i]);
            _log($"FULL SHEET async read ({(long)_g.Nx * _g.Ny * 4 / 1048576} MB) x{_lam.Count}: latency_frames={string.Join(',', _lam.Select(l => l.doneFrame - l.reqFrame))} callback_copy_ms={string.Join(',', _lam.Select(l => F(l.cbMs)))} | frame ms on request/arrival frames: {Stat(lamFrameMs)}");
        }
        LogObstacles();
        LogHum(realS, stepsMeasured); // SP-7b
        var w = _w;
        RenderingServer.CallOnRenderThread(Callable.From(() =>
        {
            HumHash(); // SP-7b
            _log($"RESULT steps={w.StepIndex} hash=0x{w.Hash():X16} imbalance_units={w.Imbalance()} received={w.Received}");
            GetTree().Quit(); // RIDs are left to the engine at exit (the material still samples the texture)
        }));
    }

    private void RunLocal(int[] v0, int lag)
    {
        using var w = new GpuWaterRender(null, _g, _c.agua, v0, lag);
        var ms = new List<double>(); var wait = new List<double>();
        for (int s = 0; s < _warm + _steps; s++)
        {
            var t0 = Stopwatch.GetTimestamp(); w.RecordStep(_dt, _q); double e = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
            if (s >= _warm) { ms.Add(e); wait.Add(w.LastGpuWaitMs); }
        }
        double steps1x = _c.tiempo.PasosPorSegundo(_dt, 1), budget = _c.presupuesto.GpuMsPorSegundo, med = Banco.Mediana(ms);
        _log($"LOCAL device='{w.Device}' ms_per_step {Stat(ms)} (submit+wait median={F(Banco.Mediana(wait))}) -> {F(budget / (med * steps1x))}x median, {F(budget / (ms.Max() * steps1x))}x worst | overflows={w.Overflows}");
        _log($"RESULT steps={w.StepIndex} hash=0x{w.Hash():X16} imbalance_units={w.Imbalance()} received={w.Received}");
        GetTree().Quit();
    }
}
