// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿qué método de agua único cabe a todas las velocidades? / Fecha: 2026-11-27
namespace SpikeAgua;

/// <summary>
/// Compound cross-section of the valley, tabulated once from the generation profile (channel as exact geometry, floodplain
/// from the ground profile): top width, area and conveyance (divided-channel method, monotone) per depth above the channel bed.
/// The same table serves every section because the profile depends only on the distance to the centreline.
/// </summary>
public sealed class SectionTable
{
    public readonly float Dh;
    public readonly float[] H, Area, Width, Conv; // Conv = K = sum(A R^(2/3)) / n, so Q = K sqrt(S)
    public readonly float BankDepth;
    public readonly float ChannelWidth;
    private readonly int _n;

    public SectionTable(ValleParams v, AguaParams a, AcopladoParams c)
    {
        Dh = c.paso_tabla_m; _n = (int)(c.altura_max_tabla_m / Dh) + 1;
        H = new float[_n]; Area = new float[_n]; Width = new float[_n]; Conv = new float[_n];
        BankDepth = v.profundidad_cauce_m; ChannelWidth = v.ancho_cauce_m;
        int ns = (int)(c.alcance_perfil_m / c.paso_perfil_m);
        float ds = c.paso_perfil_m, wc2 = v.ancho_cauce_m * 0.5f;
        var g = new float[ns]; // ground above the channel bed, half valley
        for (int k = 0; k < ns; k++)
        {
            float s = (k + 0.5f) * ds;
            g[k] = s < wc2 ? 0f : Terrain.Profile(v, s) + v.profundidad_cauce_m;
        }
        for (int i = 0; i < _n; i++)
        {
            float h = i * Dh; H[i] = h;
            double area = 0, width = 0;
            for (int k = 0; k < ns; k++)
            {
                float d = h - g[k];
                if (d > 0) { area += 2.0 * d * ds; width += 2.0 * ds; }
            }
            Area[i] = (float)area; Width[i] = (float)width;
            float ach = v.ancho_cauce_m * h;
            float pch = v.ancho_cauce_m + 2f * MathF.Min(h, v.profundidad_cauce_m);
            float afp = MathF.Max(0f, Area[i] - ach);
            float pfp = MathF.Max(0f, Width[i] - v.ancho_cauce_m);
            double k1 = ach > 0 ? ach * Math.Pow(ach / pch, 2.0 / 3.0) : 0;
            double k2 = afp > 0 && pfp > 0 ? afp * Math.Pow(afp / pfp, 2.0 / 3.0) : 0;
            Conv[i] = (float)((k1 + k2) / a.manning_n);
        }
    }

    private int Idx(float h, out float f)
    {
        float t = h / Dh; int i = (int)t;
        if (i >= _n - 1) { f = 0; return _n - 1; }
        if (i < 0) { f = 0; return 0; }
        f = t - i; return i;
    }

    public float AreaOf(float h)
    {
        int i = Idx(h, out float f);
        if (i == _n - 1) return Area[i] + (h - H[i]) * Width[i];
        return Area[i] + f * (Area[i + 1] - Area[i]);
    }

    public float ConvOf(float h)
    {
        int i = Idx(h, out float f);
        if (i == _n - 1) return Conv[i] * MathF.Pow(h / H[i], 5f / 3f);
        return Conv[i] + f * (Conv[i + 1] - Conv[i]);
    }

    public float DepthOfArea(float area)
    {
        if (area <= 0) return 0;
        if (area >= Area[_n - 1]) return H[_n - 1] + (area - Area[_n - 1]) / Width[_n - 1];
        int lo = 0, hi = _n - 1;
        while (hi - lo > 1) { int mid = (lo + hi) / 2; if (Area[mid] <= area) lo = mid; else hi = mid; }
        float f = (area - Area[lo]) / MathF.Max(Area[lo + 1] - Area[lo], 1e-9f);
        return H[lo] + f * Dh;
    }

    public float Discharge(float area, float slope) { float h = DepthOfArea(area); return ConvOf(h) * MathF.Sqrt(slope); }
}

/// <summary>1D kinematic-wave river: implicit per section, downstream marching, exactly volume conservative (double ledger).</summary>
public sealed class River1D
{
    public readonly int N, Stride;
    public readonly float[] Ds, Slope, Area;
    public readonly SectionTable Tab;
    public double VolumeIn, VolumeOut;

    public River1D(Terrain t, SectionTable tab, int stride)
    {
        Tab = tab; Stride = stride; N = (t.Nx - 1) / stride;
        Ds = new float[N]; Slope = new float[N]; Area = new float[N];
        for (int i = 0; i < N; i++)
        {
            float s = t.CentreSlope[i * stride];
            float arc = t.Cell * stride * MathF.Sqrt(1f + s * s);
            Ds[i] = arc; Slope[i] = t.P.pendiente_cauce * t.Cell * stride / arc;
        }
    }

    public double TotalVolume() { double s = 0; for (int i = 0; i < N; i++) s += (double)Area[i] * Ds[i]; return s; }
    public float DepthAt(int i) => Tab.DepthOfArea(Area[i]);

    public void SeedSteady(float q)
    {
        for (int i = 0; i < N; i++)
        {
            float lo = 0, hi = 50;
            for (int k = 0; k < 60; k++) { float mid = 0.5f * (lo + hi); if (Tab.Discharge(Tab.AreaOf(mid), Slope[i]) < q) lo = mid; else hi = mid; }
            Area[i] = Tab.AreaOf(0.5f * (lo + hi));
        }
    }

    /// <summary>One implicit step of section i for dt seconds with upstream discharge qUp; returns the outflow of the section.</summary>
    public float StepSection(int i, float dt, float qUp)
    {
        float aOld = Area[i], aNew = aOld;
        for (int it = 0; it < 10; it++)
        {
            float f = (aNew - aOld) / dt + (Tab.Discharge(aNew, Slope[i]) - qUp) / Ds[i];
            float e = MathF.Max(aNew * 1e-3f, 1e-6f);
            float df = 1f / dt + (Tab.Discharge(aNew + e, Slope[i]) - Tab.Discharge(aNew, Slope[i])) / e / Ds[i];
            float step = f / df;
            aNew = MathF.Max(aNew - step, 0f);
            if (MathF.Abs(step) < 1e-7f * (aNew + 1e-3f)) break;
        }
        Area[i] = aNew;
        return Tab.Discharge(aNew, Slope[i]);
    }

    /// <summary>March the whole river one step. outQ[i] receives the discharge leaving each section. Returns the outflow of the last.</summary>
    public float Step(float dt, float qIn, float[]? outQ = null)
    {
        float qUp = qIn; VolumeIn += qIn * dt;
        for (int i = 0; i < N; i++) { qUp = StepSection(i, dt, qUp); if (outQ != null) outQ[i] = qUp; }
        VolumeOut += qUp * dt;
        return qUp;
    }
}
