// SPIKE — NO PARA PRODUCCIÓN
// Pregunta: SP-7b C1–C7: ¿el calendario A1 de ADR-0013 (subpasos de humedad repartidos en el día, dentro de la petición del agua)
// cabe a 50x en el RenderingDevice principal con el render y G? ¿Y A2 (bloque diario)? Fecha: 2026-12-01
// RenderBench + moisture (hum=off|a1|a2). The world steps are authorized by real time (pps steps per real second, at most T in
// flight per frame, ADR-0002 D8): what cannot be authorized is lost real time. Each frame records water steps of G (non-split)
// and the moisture work inside a water+moisture GPU budget (frame-ms, ADR-0001 D14), estimated from GPU timestamps.
//  a1: substep j of moisture day d at step d*1440 + off + floor(j*1440/N), off = 1439 - Rh - floor((N-1)*1440/N); the photo
//      of H (+ chunk sums) is requested with the last one (step p - Rh) and the close of day d (before step p + 1) waits for it.
//  a2: after step p (last of day d) the N substeps run as a block (in order, before step p + 1, split over frames by the budget);
//      the photo follows; the deferred readers (p + Rh) wait for it.
// The moisture has its own lamina (the SP-7 synthetic field), so its hash can be compared with the CPU twin (same calendar).
using System.Diagnostics;
using Base;
using Godot;

namespace SpikeGodot;

public partial class RenderBench
{
    private string? _hum; private HumedadGpu? _hg; private Globales _hgG = null!; private uint _hDtQ; private int _hN, _hRh, _hOff, _hT;
    private double _hPps, _owed; private long _dropped, _ownStalls, _humGateStalls, _humBlockFrames, _budgetBreaks;
    private int _blockLeft, _blockDay = -1, _blockJ; private double _estW = 1.0, _estS = 2.5;
    private readonly Dictionary<int, (long reqStep, long reqFrame, long arrStep, long arrFrame, double cbMs)> _photos = new();
    private readonly List<double> _humGpuMs = new(), _totGpuMs = new(), _humSubMs = new(); private double _humFrameSum; private int _humSubsFrame;
    private int _hSubsDone; private long _hDays; private string _twinHash = "";

    private void SetupHum(RenderingDevice rd)
    {
        _hum = _a.Str("hum", ""); if (_hum.Length == 0) return;
        int dias = _a.Int("dias-estacion", 15);
        var (kn, kd) = Experimentos.K(dias);
        _hN = (int)Math.Ceiling(_a.Int("n", 4) * (double)kn / kd - 1e-12); _hDtQ = (uint)Nucleo.DtQ(kn, kd, _hN);
        _hRh = _a.Int("rh", 20); _hOff = 1439 - _hRh - (_hN - 1) * 1440 / _hN; _hT = _a.Int("tope", 4); _hPps = _a.Dbl("pps", 120);
        _hgG = Sustratos.Globales(1); _hgG.Exp = true; _hgG.InfTasa = true;
        _hDays = _a.Int("dias-juego", 3);
        _steps = (int)(_hDays * 1440 - _warm);
        if (_hum != "off") _hg = new HumedadGpu(rd, Campo.Crear(_a.Int("hum-size", 2000), _a.Int("hum-size", 2000), 7, 0));
        _log($"# HUM calendar={_hum} N={_hN} per game day (n=4, {dias} days/season) dtQ={_hDtQ} Rh={_hRh} offset={_hOff} T={_hT} pps={_hPps} budget_ms={_frameBudgetMs} game_days={_hDays} total_steps={_hDays * 1440}");
    }

    private bool HumOn => _hum != null && _hum.Length > 0;

    private bool IsA1Step(long k, out int day, out int j)
    {
        day = -1; j = -1; long r = k - _hOff; if (r < 0) return false;
        day = (int)(r / 1440); long d = r % 1440;
        long jj = (d * _hN + 1439) / 1440;
        if (jj < _hN && jj * 1440 / _hN == d) { j = (int)jj; return true; }
        return false;
    }

    private void HumFrameClock(double realMs)
    {
        if (!HumOn) return;
        _owed += realMs / 1000.0 * _hPps;
        if (_owed > _hT) { if (Measuring) _dropped += (long)Math.Floor(_owed - _hT); _owed = _hT + (_owed - Math.Floor(_owed)); }
    }

    private void RecordSoil(int day, int j)
    {
        var rd = RenderingServer.GetRenderingDevice();
        if (j == 0) _hg!.ClearPday();
        rd.CaptureTimestamp("hum_ini");
        long cl = rd.ComputeListBegin();
        _hg!.Substep(cl, _hgG, _hDtQ, j == 0);
        if (j == _hN - 1) _hg.Photo(cl, _hgG);
        rd.ComputeListEnd();
        rd.CaptureTimestamp("hum_fin");
        _hSubsDone++;
        if (j == _hN - 1)
        {
            long reqStep = _w!.StepIndex, reqFrame = _frame; int d = day;
            _photos[d] = (reqStep, reqFrame, -1, -1, 0);
            _hg.RequestPhotoAsync((photo, sums) =>
            {
                // the close of the day on the main thread: H as ushort[] (the photo), F5 for 64 reaches from the chunk sums
                var t0 = Stopwatch.GetTimestamp();
                var h = new ushort[photo.Length / 2]; Buffer.BlockCopy(photo, 0, h, 0, photo.Length);
                var s = new uint[sums.Length / 4]; Buffer.BlockCopy(sums, 0, s, 0, sums.Length);
                long sumP = 0; foreach (var v in s) sumP += v;
                long vv = 75_000_000; for (int t = 0; t < 64; t++) Nucleo.AcuiferoExacto(ref vv, sumP / 64, 0.01, 6.0875);
                _photos[d] = (reqStep, reqFrame, _w!.StepIndex, _frame, Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
            });
        }
    }

    private bool PhotoArrived(int d) => _photos.TryGetValue(d, out var p) && p.arrFrame >= 0;

    /// <summary>Gate of the day close: may step k be recorded (does the simulation have what it needs)?</summary>
    private bool HumGate(long k)
    {
        if (_hum == "a1") return k % 1440 != 0 || k < 1440 || PhotoArrived((int)(k / 1440) - 1);
        if (_hum == "a2") return k % 1440 != _hRh + 1 || k < 1440 || PhotoArrived((int)(k / 1440) - 1);
        return true;
    }

    private void StepFrameHum(GpuWaterRender w)
    {
        double spent = 0; int steps = 0, soilThisFrame = 0; bool budgetBroke = false;
        while (true)
        {
            if (_blockLeft > 0)
            {
                while (_blockLeft > 0 && (spent + _estS <= _frameBudgetMs || soilThisFrame == 0))
                {
                    RecordSoil(_blockDay, _blockJ); _blockJ++; _blockLeft--; spent += _estS; soilThisFrame++;
                }
                if (_blockLeft > 0) { if (Measuring) _humBlockFrames++; break; }
            }
            if (w.StepIndex >= _warm + _steps) break;
            if (steps >= Math.Floor(_owed)) break;
            if (!HumGate(w.StepIndex)) { if (Measuring) _humGateStalls++; break; }
            if (!w.CanRecord) { _stalls++; if (Measuring) _stallsMeasure++; break; }
            if (steps > 0 && spent + _estW > _frameBudgetMs) { budgetBroke = true; break; }
            long k = w.StepIndex;
            w.RecordStep(_dt, _q, RainUnitsAt(k));
            spent += _estW; steps++; _owed -= 1;
            if (Measuring) { _recordMs.Add(w.LastRecordMs); _substeps.Add(w.LastN); }
            if (_hum == "a1" && IsA1Step(k, out int day, out int j)) { RecordSoil(day, j); spent += _estS; soilThisFrame++; }
            if (_hum == "a2" && k % 1440 == 1439) { _blockDay = (int)(k / 1440); _blockJ = 0; _blockLeft = _hN; }
        }
        if (budgetBroke && Measuring) _budgetBreaks++;
        var rd = RenderingServer.GetRenderingDevice();
        rd.CaptureTimestamp("pinta_ini"); w.Paint(); rd.CaptureTimestamp("pinta_fin");
    }

    // timestamps: called by ReadTimestamps for every entry, and once at the end of a frame's entries
    private ulong _hIni; private int _wStepsFrame; private double _wFrameMs;
    private void HumTs(string nm, ulong t, ulong waterNs)
    {
        if (nm == "hum_ini") _hIni = t;
        else if (nm == "hum_fin" && _hIni > 0) { double ms = (t - _hIni) / 1e6; _humFrameSum += ms; _humSubsFrame++; _hIni = 0; if (Measuring) _humSubMs.Add(ms); }
    }
    private void HumTsFrameEnd(double waterMs, int waterSteps)
    {
        if (!HumOn) return;
        if (waterSteps > 0) _estW = Math.Max(0.05, 0.8 * _estW + 0.2 * (waterMs / waterSteps));
        if (_humSubsFrame > 0) { double per = _humFrameSum / _humSubsFrame; _estS = per > _estS ? per : 0.8 * _estS + 0.2 * per; }
        if (Measuring) { _humGpuMs.Add(_humFrameSum); _totGpuMs.Add(_humFrameSum + waterMs); }
        _humFrameSum = 0; _humSubsFrame = 0;
    }

    private bool HumDrained()
    {
        if (!HumOn) return true;
        if (_blockLeft > 0) { RenderingServer.CallOnRenderThread(Callable.From(() => StepFrameHum(_w!))); return false; }
        return _photos.Values.All(p => p.arrFrame >= 0);
    }

    private void LogHum(double realS, long stepsMeasured)
    {
        if (!HumOn) return;
        double ideal = realS * _hPps;
        _log($"HUM SPEED steps={stepsMeasured} real_s={F(realS, "0.0")} steps_per_s={F(stepsMeasured / realS, "0.0")} -> {F(stepsMeasured / realS / _hPps * 50, "0.00")}x of 50x | lost_real_time={F(100 * (1 - stepsMeasured / ideal), "0.00")}% dropped_steps(T cap)={_dropped}");
        _log($"HUM STALLS water_summary={_stallsMeasure} hum_gate(photo not there at the close)={_humGateStalls} hum_block_frames(A2 block in the queue)={_humBlockFrames} budget_breaks={_budgetBreaks}");
        _log($"HUM GPU ms per frame: water+hum {Stat(_totGpuMs)} | hum {Stat(_humGpuMs)} | frames_over_budget(>{_frameBudgetMs} ms)={_totGpuMs.Count(v => v > _frameBudgetMs)}");
        _log($"HUM GPU ms per substep (main device, with render and G): {Stat(_humSubMs)} | substeps={_hSubsDone}");
        if (_photos.Count > 0)
        {
            var lat = _photos.OrderBy(p => p.Key).Select(p => p.Value).ToList();
            string margin(int d, (long reqStep, long reqFrame, long arrStep, long arrFrame, double cbMs) p) => _hum == "a1" ? $"{(d + 1) * 1440 - p.arrStep}" : $"{(d + 1) * 1440 + _hRh + 1 - p.arrStep}";
            _log($"HUM PHOTO {PhotoBytesMb()} MB + chunk sums, async: latency_steps={string.Join(',', lat.Select(p => p.arrStep - p.reqStep))} latency_frames={string.Join(',', lat.Select(p => p.arrFrame - p.reqFrame))} margin_steps_before_needed={string.Join(',', _photos.OrderBy(p => p.Key).Select(p => margin(p.Key, p.Value)))} close_cb_cpu_ms={string.Join(',', lat.Select(p => F(p.cbMs)))}");
        }
    }
    private string PhotoBytesMb() => _hg == null ? "0" : F(_hg.PhotoBytes / 1048576.0, "0.0");

    /// <summary>GPU hash of the moisture state and the CPU twin with the same calendar (days x N substeps; pday per day).</summary>
    private void HumHash()
    {
        if (_hg == null) return;
        var c = Campo.Crear(_hg.W, _hg.H, 7, 0); _hg.CopyTo(c);
        string hg = HumedadGpu.HashB(c);
        var t = Campo.Crear(_hg.W, _hg.H, 7, 0);
        var sw = Stopwatch.StartNew();
        for (int s = 0; s < _hSubsDone; s++) { if (s % _hN == 0) Array.Clear(t.Pday); Nucleo.Subpaso(t, _hgG, _hDtQ, s % _hN == 0, 16); }
        _twinHash = HumedadGpu.HashB(t);
        _log($"HUM HASH gpu={hg} twin={_twinHash} {(hg == _twinHash ? "IDENTICAL" : "DIFFERENT")} substeps={_hSubsDone} twin_s={F(sw.Elapsed.TotalSeconds, "0.0")}");
    }
}
