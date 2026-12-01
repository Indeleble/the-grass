// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-9 ¿cuánto ocupa y tarda guardar una partida de 4 y 8 km y qué parte del terreno se guarda como diferencias? / Fecha: 2026-12-01
// Canonical writer of ADR-0002 D11 (little-endian fixed width, counts in front, text as length + UTF-8) shared by the hash and the save.
using System.Runtime.InteropServices;
using System.Text;
using Gen;

namespace Base;

public sealed class CanonWriter
{
    public byte[] Buf; public int Len;
    public CanonWriter(int cap = 1 << 16) { if (!BitConverter.IsLittleEndian) throw new PlatformNotSupportedException(); Buf = new byte[cap]; }
    void Ensure(int n) { if (Len + n > Buf.Length) Array.Resize(ref Buf, Math.Max(Buf.Length * 2, Len + n)); }
    public void I32(int v) { Ensure(4); MemoryMarshal.Write(Buf.AsSpan(Len), in v); Len += 4; }
    public void I64(long v) { Ensure(8); MemoryMarshal.Write(Buf.AsSpan(Len), in v); Len += 8; }
    public void U16(ushort v) { Ensure(2); MemoryMarshal.Write(Buf.AsSpan(Len), in v); Len += 2; }
    public void U8(byte v) { Ensure(1); Buf[Len++] = v; }
    public void Txt(string s) { int n = Encoding.UTF8.GetByteCount(s); I32(n); Ensure(n); Encoding.UTF8.GetBytes(s, Buf.AsSpan(Len)); Len += n; }
    public void Txts(string[] a) { I32(a.Length); foreach (var s in a) Txt(s); }
    /// <summary>Count + raw little-endian elements. On x64 the memory image is the canonical form (double = its bits, Int128 = lo, hi).</summary>
    public void Arr<T>(ReadOnlySpan<T> a) where T : unmanaged { var b = MemoryMarshal.AsBytes(a); I32(a.Length); Ensure(b.Length); b.CopyTo(Buf.AsSpan(Len)); Len += b.Length; }
    public void Arr<T>(T[] a) where T : unmanaged => Arr((ReadOnlySpan<T>)a);
    public void Arr<T>(List<T> a) where T : unmanaged => Arr((ReadOnlySpan<T>)CollectionsMarshal.AsSpan(a));
    public ReadOnlySpan<byte> Span => Buf.AsSpan(0, Len);
}

public sealed class CanonReader
{
    readonly byte[] _b; int _p; readonly int _end;
    public CanonReader(byte[] b, int off = 0, int len = -1) { _b = b; _p = off; _end = len < 0 ? b.Length : off + len; }
    public int I32() { var v = MemoryMarshal.Read<int>(_b.AsSpan(_p)); _p += 4; return v; }
    public long I64() { var v = MemoryMarshal.Read<long>(_b.AsSpan(_p)); _p += 8; return v; }
    public ushort U16() { var v = MemoryMarshal.Read<ushort>(_b.AsSpan(_p)); _p += 2; return v; }
    public byte U8() => _b[_p++];
    public string Txt() { int n = I32(); var s = Encoding.UTF8.GetString(_b, _p, n); _p += n; return s; }
    public string[] Txts() { var a = new string[I32()]; for (int i = 0; i < a.Length; i++) a[i] = Txt(); return a; }
    public T[] Arr<T>() where T : unmanaged
    {
        int n = I32(); var a = new T[n]; var src = _b.AsSpan(_p, n * Marshal.SizeOf<T>());
        src.CopyTo(MemoryMarshal.AsBytes(a.AsSpan())); _p += src.Length; return a;
    }
    public List<T> Lst<T>() where T : unmanaged => new(Arr<T>());
    public bool Fin => _p == _end;
}

public enum ModoTerreno { Hash, A, B, C }

public sealed record Seccion(string Nombre, byte[] Datos, int Len);

/// <summary>One writer per system in ordinal order of its id (ADR-0002 D11). The save reuses it; only the grid differs by terrain mode.</summary>
public static class Canon
{
    public static readonly string[] Sistemas = ["agua", "colonos", "comandos", "edificios", "humedad", "lotes", "montones", "plantas", "puestos", "rejilla", "suelo", "tiempo", "zonas"];

    public static List<Seccion> Secciones(Estado e, ModoTerreno modo, int hilos)
    {
        var names = modo == ModoTerreno.Hash ? Sistemas : ["cabecera", .. Sistemas, "registro-ordenes"];
        var res = new Seccion[names.Length];
        Parallel.For(0, names.Length, new ParallelOptions { MaxDegreeOfParallelism = hilos }, i =>
        {
            var w = new CanonWriter(); Escribir(e, names[i], modo, w); res[i] = new Seccion(names[i], w.Buf, w.Len);
        });
        return res.ToList();
    }

    public static void Escribir(Estado e, string sis, ModoTerreno modo, CanonWriter w)
    {
        switch (sis)
        {
            case "cabecera":
                var c = e.Cab; w.Txt(c.SemillaNormalizada); w.I32(c.VersionGenerador); w.I64((long)c.HashValle); w.I64(BitConverter.DoubleToInt64Bits(c.TamanoMapaM)); w.I32(c.CaudeModo);
                w.I32(c.DetMathVersion); w.I32(c.AzarVersion); w.Arr(c.HashDatos); w.Txts(c.EsquemasId); w.Arr(c.EsquemasVersion); w.Txts(c.Mods); w.Txts(c.ModsVersion);
                w.I64(c.PasoMundoS); w.I32(c.SubpasosPorDiaNatural); w.I32(c.LadoTrozo); w.I32((int)modo);
                break;
            case "agua": w.Arr(e.V); w.Arr(e.Qx); w.Arr(e.Qy); w.Arr(e.Resumen); w.I64(e.LaminaPedidaPaso); w.Arr(e.EntradasAgua); break;
            case "colonos":
                w.I64(e.CoSiguiente);
                w.Arr(e.CoId); w.Txts(e.CoNombre); w.Arr(e.CoX); w.Arr(e.CoY); w.Arr(e.CoTX); w.Arr(e.CoTY); w.Arr(e.CoCredito); w.Arr(e.CoNec); w.Arr(e.CoNecResto);
                w.Arr(e.CoAct); w.Arr(e.CoObjetivo); w.Arr(e.CoSeq); w.Arr(e.CoCarga); w.Arr(e.CoTrabajado); w.Arr(e.CoAtr); w.Arr(e.CoHab); w.Arr(e.CoEdad);
                w.Arr(e.FaId); w.Txts(e.FaNombre); w.Arr(e.FaAtr); w.Arr(e.FaHab); w.Arr(e.FaEdad); w.Arr(e.FaMuerte);
                break;
            case "comandos":
                w.Arr(e.SecEmisor); w.I32(e.Cola.Count);
                foreach (var m in e.Cola) { w.U16(m.Tipo); w.I32(m.Emisor); w.I64(m.Seq); w.I32(m.Celda); w.I64(m.Valor); } // hand-written codec per type (ADR-0003 D11)
                break;
            case "registro-ordenes":
                w.I32(e.Registro.Count);
                foreach (var o in e.Registro) { w.I64(o.Paso); w.U16(o.Tipo); w.I32(o.Celda); w.I32(o.Celda2); w.I64(o.Valor); }
                break;
            case "edificios": w.I64(e.SigEdificio); w.Arr(e.EdId); w.Arr(e.EdTipo); w.Arr(e.EdCelda); w.Arr(e.EdRot); w.Arr(e.EdEstado); w.Arr(e.EdProgreso); break;
            case "humedad": w.Arr(e.Wf); w.Arr(e.RestoF); w.Arr(e.VTramo); w.Arr(e.RestoTramo); break;
            case "lotes": w.I64(e.SigLote); w.Arr(e.LoId); w.Arr(e.LoProceso); w.Arr(e.LoCant); w.Arr(e.LoResto); w.Arr(e.LoInicio); w.Arr(e.LoSumaQA); break;
            case "montones": w.I64(e.SigMonton); w.Txts(e.Recursos); w.Arr(e.MoId); w.Arr(e.MoCelda); w.Arr(e.MoRec); w.Arr(e.MoCant); break;
            case "plantas": w.I64(e.PlSiguiente); w.Txts(e.Especies); w.Arr(e.PlId); w.Arr(e.PlCelda); w.Arr(e.PlEsp); w.Arr(e.PlEdad); w.Arr(e.PlBio); w.Arr(e.PlFruta); break;
            case "puestos": w.I64(e.SigPuesto); w.Arr(e.PuId); w.Arr(e.PuEdificio); w.Arr(e.PuColono); w.Arr(e.PuHoras); break;
            case "rejilla": Rejilla(e, modo, w); break;
            case "suelo": w.Arr(e.Mo); w.Arr(e.Ph); break;
            case "tiempo": w.I64(e.Paso); w.Arr(e.AcumResto); w.I64(e.DiferidoPaso); break;
            case "zonas": w.Arr(e.ZonaU); w.Arr(e.ZonaE); break;
            default: throw new ArgumentException(sis);
        }
    }

    static void Rejilla(Estado e, ModoTerreno modo, CanonWriter w)
    {
        w.Txts(e.Sustratos);
        switch (modo)
        {
            case ModoTerreno.Hash: w.Arr(e.Altura); break;
            case ModoTerreno.A: w.Arr(e.Altura); w.Arr(e.Capa); w.Arr(e.Fondo); w.Arr(e.TechoFondo); w.Arr(e.RefF3); break;
            case ModoTerreno.B:
            case ModoTerreno.C:
                var list = new List<int>(); for (int c = 0; c < e.NC; c++) if (e.Editado[c]) list.Add(c);
                w.Arr(list);
                var vals = new int[list.Count * 256]; int o = 0;
                foreach (int c in list)
                {
                    int x0 = c % e.CW * 16, y0 = c / e.CW * 16;
                    for (int y = 0; y < 16; y++)
                    {
                        int k = (y0 + y) * e.W + x0;
                        if (modo == ModoTerreno.B) Array.Copy(e.Altura, k, vals, o, 16);
                        else for (int x = 0; x < 16; x++) vals[o + x] = e.Altura[k + x] - e.RefF3[k + x];
                        o += 16;
                    }
                }
                w.Arr(vals);
                break;
        }
        if (modo == ModoTerreno.A) { var list = new List<int>(); for (int c = 0; c < e.NC; c++) if (e.Editado[c]) list.Add(c); w.Arr(list); }
        w.Arr(e.Ocup);
        w.Arr(e.PilaCelda); w.Arr(e.PilaPos); w.Arr(e.PilaSust); w.Arr(e.PilaEsp); w.Arr(e.PilaSuelo);
        w.Arr(e.SubCelda); w.Arr(e.SubValor);
        w.Arr(e.CanCara); w.Arr(e.CanAncho); w.Arr(e.CanLecho);
    }

    // ---------------- hash ----------------
    public static (ulong total, Dictionary<string, ulong> parts) Hash(Estado e, int hilos)
    {
        var secs = Secciones(e, ModoTerreno.Hash, hilos);
        var parts = new Dictionary<string, ulong>(); var acc = new CanonWriter();
        var hs = new ulong[secs.Count];
        Parallel.For(0, secs.Count, new ParallelOptions { MaxDegreeOfParallelism = hilos }, i => hs[i] = XxHash64.Of(secs[i].Datos.AsSpan(0, secs[i].Len), 0));
        for (int i = 0; i < secs.Count; i++) { parts[secs[i].Nombre] = hs[i]; acc.Txt(secs[i].Nombre); acc.I64((long)hs[i]); }
        return (XxHash64.Of(acc.Span, 0), parts);
    }

    // ---------------- load ----------------
    /// <summary>Rebuilds the state from the save sections. T-B and T-C regenerate the valley (R1) and check its hash (ADR-0009).</summary>
    public static Estado Leer(Dictionary<string, (byte[] b, int len)> s, Dictionary<string, double> fases)
    {
        var e = new Estado(); var t = System.Diagnostics.Stopwatch.StartNew();
        var r = R(s, "cabecera"); var c = e.Cab;
        c.SemillaNormalizada = r.Txt(); c.VersionGenerador = r.I32(); c.HashValle = (ulong)r.I64(); c.TamanoMapaM = BitConverter.Int64BitsToDouble(r.I64()); c.CaudeModo = r.I32();
        c.DetMathVersion = r.I32(); c.AzarVersion = r.I32(); c.HashDatos = r.Arr<byte>(); c.EsquemasId = r.Txts(); c.EsquemasVersion = r.Arr<int>(); c.Mods = r.Txts(); c.ModsVersion = r.Txts();
        c.PasoMundoS = r.I64(); c.SubpasosPorDiaNatural = r.I32(); c.LadoTrozo = r.I32(); var modo = (ModoTerreno)r.I32();
        e.Dimensionar(c.TamanoMapaM);
        Task<Valle>? regen = modo == ModoTerreno.A ? null : Task.Run(() => Generador.Regenerar(c));   // regenerate while the other systems are parsed

        r = R(s, "agua"); e.V = r.Arr<int>(); e.Qx = r.Arr<float>(); e.Qy = r.Arr<float>(); e.Resumen = r.Arr<int>(); e.LaminaPedidaPaso = r.I64(); e.EntradasAgua = r.Arr<long>();
        r = R(s, "colonos"); e.CoSiguiente = r.I64();
        e.CoId = r.Arr<long>(); e.CoNombre = r.Txts(); e.CoX = r.Arr<long>(); e.CoY = r.Arr<long>(); e.CoTX = r.Arr<long>(); e.CoTY = r.Arr<long>(); e.CoCredito = r.Arr<long>(); e.CoNec = r.Arr<long>(); e.CoNecResto = r.Arr<long>();
        e.CoAct = r.Arr<byte>(); e.CoObjetivo = r.Arr<int>(); e.CoSeq = r.Arr<int>(); e.CoCarga = r.Arr<long>(); e.CoTrabajado = r.Arr<long>(); e.CoAtr = r.Arr<double>(); e.CoHab = r.Arr<long>(); e.CoEdad = r.Arr<int>();
        e.FaId = r.Arr<long>(); e.FaNombre = r.Txts(); e.FaAtr = r.Arr<double>(); e.FaHab = r.Arr<long>(); e.FaEdad = r.Arr<int>(); e.FaMuerte = r.Arr<int>();
        Ids(e.CoId, e.CoSiguiente); Ids(e.FaId, e.CoSiguiente);
        r = R(s, "comandos"); e.SecEmisor = r.Arr<long>(); int nc = r.I32();
        for (int i = 0; i < nc; i++) e.Cola.Add(new Cmd { Tipo = r.U16(), Emisor = r.I32(), Seq = r.I64(), Celda = r.I32(), Valor = r.I64() });
        r = R(s, "registro-ordenes"); int no = r.I32();
        for (int i = 0; i < no; i++) e.Registro.Add(new Orden { Paso = r.I64(), Tipo = r.U16(), Celda = r.I32(), Celda2 = r.I32(), Valor = r.I64() });
        r = R(s, "edificios"); e.SigEdificio = r.I64(); e.EdId = r.Arr<long>(); e.EdTipo = r.Arr<ushort>(); e.EdCelda = r.Arr<int>(); e.EdRot = r.Arr<byte>(); e.EdEstado = r.Arr<byte>(); e.EdProgreso = r.Arr<long>(); Ids(e.EdId, e.SigEdificio);
        r = R(s, "humedad"); e.Wf = r.Arr<uint>(); e.RestoF = r.Arr<ushort>(); e.VTramo = r.Arr<long>(); e.RestoTramo = r.Arr<ushort>();
        r = R(s, "lotes"); e.SigLote = r.I64(); e.LoId = r.Arr<long>(); e.LoProceso = r.Arr<ushort>(); e.LoCant = r.Arr<long>(); e.LoResto = r.Arr<long>(); e.LoInicio = r.Arr<long>(); e.LoSumaQA = r.Arr<Int128>(); Ids(e.LoId, e.SigLote);
        r = R(s, "montones"); e.SigMonton = r.I64(); e.Recursos = r.Txts(); e.MoId = r.Arr<long>(); e.MoCelda = r.Arr<int>(); e.MoRec = r.Arr<ushort>(); e.MoCant = r.Arr<long>(); Ids(e.MoId, e.SigMonton);
        r = R(s, "plantas"); e.PlSiguiente = r.I64(); e.Especies = r.Txts(); e.PlId = r.Arr<long>(); e.PlCelda = r.Arr<int>(); e.PlEsp = r.Arr<ushort>(); e.PlEdad = r.Arr<int>(); e.PlBio = r.Arr<long>(); e.PlFruta = r.Arr<ushort>(); Ids(e.PlId, e.PlSiguiente);
        r = R(s, "puestos"); e.SigPuesto = r.I64(); e.PuId = r.Arr<long>(); e.PuEdificio = r.Arr<long>(); e.PuColono = r.Arr<long>(); e.PuHoras = r.Arr<long>(); Ids(e.PuId, e.SigPuesto);
        r = R(s, "suelo"); e.Mo = r.Arr<ushort>(); e.Ph = r.Arr<ushort>();
        r = R(s, "tiempo"); e.Paso = r.I64(); e.AcumResto = r.Arr<long>(); e.DiferidoPaso = r.I64();
        r = R(s, "zonas"); e.ZonaU = r.Arr<ushort>(); e.ZonaE = r.Arr<ushort>();
        fases["parse_sistemas"] = t.Elapsed.TotalMilliseconds;

        r = R(s, "rejilla"); e.Sustratos = r.Txts(); e.Editado = new bool[e.NC];
        if (modo == ModoTerreno.A)
        {
            e.Altura = r.Arr<int>(); e.Capa = r.Arr<byte>(); e.Fondo = r.Arr<byte>(); e.TechoFondo = r.Arr<int>(); e.RefF3 = r.Arr<int>();
            foreach (int ch in r.Arr<int>()) e.Editado[ch] = true;
        }
        else
        {
            var list = r.Arr<int>(); var vals = r.Arr<int>();
            var tw = System.Diagnostics.Stopwatch.StartNew();
            var v = regen!.Result; fases["espera_regeneracion"] = tw.Elapsed.TotalMilliseconds; fases["regeneracion_valle"] = v.Ms;
            var th = System.Diagnostics.Stopwatch.StartNew();
            if (Generador.HashValle(v.H, v.Capa, v.Fondo, v.Techo) != c.HashValle) throw new InvalidDataException("valley hash differs: generator version or data changed (ADR-0009)");
            fases["hash_valle"] = th.Elapsed.TotalMilliseconds;
            var ta = System.Diagnostics.Stopwatch.StartNew();
            e.RefF3 = v.H; e.Altura = (int[])v.H.Clone(); e.Capa = v.Capa; e.Fondo = v.Fondo; e.TechoFondo = v.Techo;
            int o = 0;
            foreach (int ch in list)
            {
                e.Editado[ch] = true; int x0 = ch % e.CW * 16, y0 = ch / e.CW * 16;
                for (int y = 0; y < 16; y++)
                {
                    int k = (y0 + y) * e.W + x0;
                    if (modo == ModoTerreno.B) Array.Copy(vals, o, e.Altura, k, 16);
                    else for (int x = 0; x < 16; x++) e.Altura[k + x] = e.RefF3[k + x] + vals[o + x];
                    o += 16;
                }
            }
            fases["aplicar_trozos"] = ta.Elapsed.TotalMilliseconds;
        }
        e.Ocup = r.Arr<byte>();
        e.PilaCelda = r.Lst<int>(); e.PilaPos = r.Lst<byte>(); e.PilaSust = r.Lst<byte>(); e.PilaEsp = r.Lst<int>(); e.PilaSuelo = r.Lst<byte>();
        e.SubCelda = r.Lst<int>(); e.SubValor = r.Lst<int>(); e.CanCara = r.Lst<int>(); e.CanAncho = r.Lst<int>(); e.CanLecho = r.Lst<int>();
        if (!r.Fin) throw new InvalidDataException("rejilla: trailing bytes");
        var td = System.Diagnostics.Stopwatch.StartNew(); Derivados(e); fases["indices_derivados"] = td.Elapsed.TotalMilliseconds;
        return e;
    }

    static CanonReader R(Dictionary<string, (byte[] b, int len)> s, string n) { var (b, len) = s[n]; return new CanonReader(b, 0, len); }

    /// <summary>ADR-0006 D8: ids strictly increasing and below the next id, or the save is corrupt.</summary>
    static void Ids(long[] ids, long sig) { for (int i = 0; i < ids.Length; i++) if (ids[i] >= sig || (i > 0 && ids[i] <= ids[i - 1])) throw new InvalidDataException("ids out of order"); }

    /// <summary>Derived index rebuilt on load (not saved, not hashed): plants by chunk (counting sort).</summary>
    public static void Derivados(Estado e)
    {
        var start = new int[e.NC + 1];
        foreach (int c in e.PlCelda) start[e.TrozoDe(c) + 1]++;
        for (int i = 0; i < e.NC; i++) start[i + 1] += start[i];
        var fill = (int[])start.Clone(); var rows = new int[e.PlCelda.Length];
        for (int i = 0; i < e.PlCelda.Length; i++) rows[fill[e.TrozoDe(e.PlCelda[i])]++] = i;
        e.IdxPlantaTrozoInicio = start; e.IdxPlantaTrozoFilas = rows;
    }
}
