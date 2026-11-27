// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿qué método de agua único cabe a todas las velocidades? / Fecha: 2026-11-27
namespace SpikeAgua;

/// <summary>Common face of the three candidates and the reference, so one scenario runner measures all of them.</summary>
public interface IMethod
{
    string Name { get; }
    Terrain T { get; }
    void Init(float qBase);
    void Advance(float dt, float inflowM3s);
    double QAt(int k, double seconds);
    float DepthAt(int x, int y);
    double TotalVolume();
    ulong Hash();
    (double vin, double vout) Ledger();
    string Info();
}

public static class Helpers
{
    public static float NormalDepth(SectionTable tab, float slope, float q)
    {
        float lo = 0, hi = 50;
        for (int k = 0; k < 60; k++) { float mid = 0.5f * (lo + hi); if (tab.Discharge(tab.AreaOf(mid), slope) < q) lo = mid; else hi = mid; }
        return 0.5f * (lo + hi);
    }

    public static List<int> InletCells(Terrain t, int column)
    {
        var l = new List<int>();
        for (int y = 0; y < t.Ny; y++) if (t.IsChannel(column, y)) l.Add(y * t.Nx + column);
        return l;
    }

    public static int[] ControlColumns(Terrain t, float[] xs) => xs.Select(x => Math.Min(t.Nx - 2, (int)(x / t.Cell))).ToArray();
}

public sealed class ExplicitMethod : IMethod
{
    public string Name { get; }
    public Terrain T { get; }
    public readonly Water W;
    private readonly SectionTable _tab;
    private readonly int[] _ctl;

    public ExplicitMethod(string name, Terrain t, Params p, int threads, int[] ctlCols)
    {
        Name = name; T = t; _ctl = ctlCols;
        _tab = new SectionTable(p.valle, p.agua, p.acoplado);
        W = new Water(t.Nx, t.Ny, t.Cell, t.Z, p.agua, threads);
        W.SetInlet(Helpers.InletCells(t, 0));
        W.SetOutletColumn(t.Nx - 1);
        W.SetControlColumns(ctlCols);
    }

    public void Init(float qBase)
    {
        float h = Helpers.NormalDepth(_tab, T.P.pendiente_cauce, qBase);
        for (int y = 0; y < T.Ny; y++) for (int x = 0; x < T.Nx; x++) if (T.IsChannel(x, y)) W.SetDepth((long)y * T.Nx + x, h);
    }

    public void Advance(float dt, float q) { W.ResetControl(); W.Advance(dt, q); }
    public double QAt(int k, double seconds) => W.ControlQ(k, seconds);
    public float DepthAt(int x, int y) => W.D[(long)y * T.Nx + x];
    public double TotalVolume() => W.TotalVolume();
    public ulong Hash() => W.Hash();
    public (double vin, double vout) Ledger() => (W.VolumeIn, W.VolumeOut());
    public string Info() => $"cells_processed={W.CellsProcessedLastTick:N0} substeps_total={W.SubstepsTotal}";
}

public sealed class ImplicitMethod : IMethod
{
    public string Name { get; }
    public Terrain T { get; }
    public readonly ImplicitWater W;
    private readonly SectionTable _tab;

    public ImplicitMethod(string name, Terrain t, Params p, int threads, int[] ctlCols)
    {
        Name = name; T = t;
        _tab = new SectionTable(p.valle, p.agua, p.acoplado);
        W = new ImplicitWater(t.Nx, t.Ny, t.Cell, t.Z, p.agua, p.implicito, threads);
        W.SetInlet(Helpers.InletCells(t, 0));
        W.SetOutletColumn(t.Nx - 1);
        W.SetControlColumns(ctlCols);
    }

    public void Init(float qBase)
    {
        float h = Helpers.NormalDepth(_tab, T.P.pendiente_cauce, qBase);
        for (int y = 0; y < T.Ny; y++) for (int x = 0; x < T.Nx; x++) if (T.IsChannel(x, y)) W.SetDepth((long)y * T.Nx + x, h);
    }

    public void Advance(float dt, float q) { W.ResetControl(); W.Advance(dt, q); }
    public double QAt(int k, double seconds) => W.ControlQ(k, seconds);
    public float DepthAt(int x, int y) => W.D[(long)y * T.Nx + x];
    public double TotalVolume() => W.TotalVolume();
    public ulong Hash() => W.Hash();
    public (double vin, double vout) Ledger() => (W.VolumeIn, W.VolumeOut());
    public string Info() => $"cells_processed={W.CellsProcessedLastTick:N0} cg_per_step={(W.MacroSteps > 0 ? (double)W.CgIterationsTotal / W.MacroSteps : 0):0.0}";
}
