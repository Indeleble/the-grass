// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-2 y SP-3 (bucle, coste por paso, almacenamiento de entidades) / Fecha: 2026-11-30
using Arch.Core;

namespace Base;

/// <summary>Option A: Arch 3.0.0. Stable game id in a component; Arch's own Entity ids are recycled.</summary>
public sealed class ArchWorld : WorldBase, IDisposable
{
    public override string Name => "A";
    private readonly World _w = World.Create();
    private Entity[] _colonos = new Entity[16];
    private int _nCol;
    private readonly Dictionary<long, Entity> _piles = new();
    private readonly QueryDescription _qCol = new QueryDescription().WithAll<CId, Pos, Move, Needs, Act>();
    private readonly QueryDescription _qColDaily = new QueryDescription().WithAll<CId, Attrs, Life>().WithNone<Ficha>();
    private readonly QueryDescription _qDead = new QueryDescription().WithAll<CId, Attrs, Life, Ficha>();
    private readonly QueryDescription _qPile = new QueryDescription().WithAll<PileId, PileCell, PileAmt>();
    private readonly QueryDescription _qPlant = new QueryDescription().WithAll<PlantId, PlantCell, PlantGrowth>();

    public override int ColonoCount => _nCol;
    public override int PlantCount => _w.CountEntities(in _qPlant);
    public override int PileCount => _piles.Count;

    public override void CreateColono(long id, Pos p, Move m, Needs n, Act a, Attrs at, Life l)
    {
        if (_nCol == _colonos.Length) Array.Resize(ref _colonos, _nCol * 2);
        _colonos[_nCol++] = _w.Create(new CId { V = id }, p, m, n, a, at, l);
    }

    public override void CreateDead(long id, Attrs at, Life l, Ficha f) => _w.Create(new CId { V = id }, at, l, f);
    public override void CreatePile(long id, int cell, long amount) => _piles[id] = _w.Create(new PileId { V = id }, new PileCell { V = cell }, new PileAmt { V = amount });
    public override void CreatePlant(long id, PlantCell pc, PlantGrowth g) => _w.Create(new PlantId { V = id }, pc, g);
    protected override ref long PileAmount(long id) => ref _w.Get<PileAmt>(_piles[id]).V;
    protected override void DestroyPile(long id) { _w.Destroy(_piles[id]); _piles.Remove(id); }

    public override void StepColonos(Ctx c) =>
        _w.Query(in _qCol, (ref CId id, ref Pos p, ref Move m, ref Needs n, ref Act a) => Logic.StepColono(id.V, ref p, ref m, ref n, ref a, c));

    public override void ApplyCommands(List<Cmd> cmds, Ctx c)
    {
        foreach (var cmd in cmds)
        {
            var e = _colonos[(int)cmd.Emitter - 1];
            Logic.ApplyCommand(cmd, ref _w.Get<Move>(e), ref _w.Get<Needs>(e), ref _w.Get<Act>(e), c, this);
        }
    }

    public override void Publish(long[] xs, long[] ys, byte[] kinds)
    {
        _w.Query(in _qCol, (ref CId id, ref Pos p, ref Act a) => { int i = (int)id.V - 1; xs[i] = p.X; ys[i] = p.Y; kinds[i] = a.Kind; });
    }

    public override void DailyPlants(Ctx c)
    {
        var claims = new List<Claim>();
        var deaths = new List<Entity>();
        var G = c.G;
        _w.Query(in _qPlant, (Entity e, ref PlantId id, ref PlantCell pc, ref PlantGrowth g) =>
        {
            if (Logic.PlantDaily(id.V, ref pc, ref g, c, claims, false)) { deaths.Add(e); G.PlantCount[pc.Cell]--; }
        });
        foreach (var e in deaths) _w.Destroy(e); // structural changes outside the query
        foreach (var b in Logic.ResolveBirths(claims, c))
            CreatePlant(NextPlantId++, new PlantCell { Cell = b.Cell, Species = b.Species }, new PlantGrowth());
    }

    public override void DailyPiles(Ctx c)
    {
        var dead = new List<(Entity e, long id, int cell)>();
        _w.Query(in _qPile, (Entity e, ref PileId id, ref PileCell cell, ref PileAmt amt) =>
        {
            if (DecayPile(ref amt.V, c)) dead.Add((e, id.V, cell.V));
        });
        foreach (var d in dead) { _w.Destroy(d.e); _piles.Remove(d.id); RemovePileFromIndex(d.cell); }
    }

    public override void DailyColonos(Ctx c) =>
        _w.Query(in _qColDaily, (ref CId id, ref Attrs at, ref Life l) => Logic.ColonoDaily(id.V, ref at, ref l, c));

    public override List<long> PlantIdsInIterationOrder() { var l = new List<long>(); _w.Query(in _qPlant, (ref PlantId id) => l.Add(id.V)); return l; }

    public override void ExportEntities(BinaryWriter w)
    {
        // Colonos: kept in id order by the _colonos array (never removed in the bench).
        w.Write(_nCol);
        for (int i = 0; i < _nCol; i++)
        {
            var e = _colonos[i];
            WriteColono(w, _w.Get<CId>(e).V, _w.Get<Pos>(e), _w.Get<Move>(e), _w.Get<Needs>(e), _w.Get<Act>(e), _w.Get<Attrs>(e), _w.Get<Life>(e));
        }
        // Dead, piles and plants: collect and sort by id (iteration order depends on the add/remove history).
        var dIds = new List<long>(); var dAt = new List<Attrs>(); var dL = new List<Life>(); var dF = new List<Ficha>();
        _w.Query(in _qDead, (ref CId id, ref Attrs at, ref Life l, ref Ficha f) => { dIds.Add(id.V); dAt.Add(at); dL.Add(l); dF.Add(f); });
        var dIdArr = dIds.ToArray(); var od = OrderById(dIdArr, dIdArr.Length);
        w.Write(od.Length);
        foreach (int i in od) WriteDead(w, dIdArr[i], dAt[i], dL[i], dF[i]);

        var pk = _piles.Keys.ToArray(); Array.Sort(pk);
        w.Write(pk.Length);
        foreach (long id in pk) { var e = _piles[id]; w.Write(id); w.Write(_w.Get<PileCell>(e).V); w.Write(_w.Get<PileAmt>(e).V); }

        int n = PlantCount;
        var ids = new long[n]; var cells = new PlantCell[n]; var gs = new PlantGrowth[n];
        int k = 0;
        _w.Query(in _qPlant, (ref PlantId id, ref PlantCell pc, ref PlantGrowth g) => { ids[k] = id.V; cells[k] = pc; gs[k] = g; k++; });
        var order = OrderById(ids, n);
        w.Write(n);
        foreach (int i in order) WritePlant(w, ids[i], cells[i], gs[i]);
    }

    public override void ImportEntities(BinaryReader r)
    {
        int nc = r.ReadInt32();
        for (int i = 0; i < nc; i++) { ReadColono(r, out var id, out var p, out var m, out var n, out var a, out var at, out var l); CreateColono(id, p, m, n, a, at, l); }
        int nd = r.ReadInt32();
        for (int i = 0; i < nd; i++) { ReadDead(r, out var id, out var at, out var l, out var f); CreateDead(id, at, l, f); }
        int np = r.ReadInt32();
        for (int i = 0; i < np; i++) { long id = r.ReadInt64(); int cell = r.ReadInt32(); long amt = r.ReadInt64(); CreatePile(id, cell, amt); PileByCell[cell] = id; }
        int npl = r.ReadInt32();
        for (int i = 0; i < npl; i++) { ReadPlant(r, out var id, out var pc, out var g); CreatePlant(id, pc, g); }
    }

    public void Dispose() => World.Destroy(_w);
}
