// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-2 y SP-3 (bucle, coste por paso, almacenamiento de entidades) / Fecha: 2026-11-30
using Friflo.Engine.ECS;

namespace Base;

/// <summary>Option F: Friflo.Engine.ECS 3.6.0. Stable game id in a component (same as A); queries iterate chunks.</summary>
public sealed class FrifloWorld : WorldBase
{
    public override string Name => "F";
    private readonly EntityStore _s = new();
    private Entity[] _colonos = new Entity[16];
    private int _nCol;
    private readonly Dictionary<long, Entity> _piles = new();
    private readonly ArchetypeQuery<CId, Pos, Move, Needs, Act> _qCol;
    private readonly ArchetypeQuery<CId, Pos, Act> _qPub;
    private readonly ArchetypeQuery<CId, Attrs, Life> _qColDaily;
    private readonly ArchetypeQuery<CId, Attrs, Life, Ficha> _qDead;
    private readonly ArchetypeQuery<PileId, PileCell, PileAmt> _qPile;
    private readonly ArchetypeQuery<PlantId, PlantCell, PlantGrowth> _qPlant;

    public FrifloWorld()
    {
        _qCol = _s.Query<CId, Pos, Move, Needs, Act>();
        _qPub = _s.Query<CId, Pos, Act>();
        _qColDaily = _s.Query<CId, Attrs, Life>().WithoutAnyComponents(ComponentTypes.Get<Ficha>());
        _qDead = _s.Query<CId, Attrs, Life, Ficha>();
        _qPile = _s.Query<PileId, PileCell, PileAmt>();
        _qPlant = _s.Query<PlantId, PlantCell, PlantGrowth>();
    }

    public override int ColonoCount => _nCol;
    public override int PlantCount => _qPlant.Count;
    public override int PileCount => _piles.Count;

    public override void CreateColono(long id, Pos p, Move m, Needs n, Act a, Attrs at, Life l)
    {
        if (_nCol == _colonos.Length) Array.Resize(ref _colonos, _nCol * 2);
        _colonos[_nCol++] = _s.CreateEntity(new CId { V = id }, p, m, n, a, at, l);
    }

    public override void CreateDead(long id, Attrs at, Life l, Ficha f) => _s.CreateEntity(new CId { V = id }, at, l, f);
    public override void CreatePile(long id, int cell, long amount) => _piles[id] = _s.CreateEntity(new PileId { V = id }, new PileCell { V = cell }, new PileAmt { V = amount });
    public override void CreatePlant(long id, PlantCell pc, PlantGrowth g) => _s.CreateEntity(new PlantId { V = id }, pc, g);
    protected override ref long PileAmount(long id) => ref _piles[id].GetComponent<PileAmt>().V;
    protected override void DestroyPile(long id) { _piles[id].DeleteEntity(); _piles.Remove(id); }

    public override void StepColonos(Ctx c)
    {
        foreach (var (ids, ps, ms, ns, acts, _) in _qCol.Chunks)
        {
            var idS = ids.Span; var pS = ps.Span; var mS = ms.Span; var nS = ns.Span; var aS = acts.Span;
            for (int i = 0; i < idS.Length; i++) Logic.StepColono(idS[i].V, ref pS[i], ref mS[i], ref nS[i], ref aS[i], c);
        }
    }

    public override void ApplyCommands(List<Cmd> cmds, Ctx c)
    {
        foreach (var cmd in cmds)
        {
            var e = _colonos[(int)cmd.Emitter - 1];
            Logic.ApplyCommand(cmd, ref e.GetComponent<Move>(), ref e.GetComponent<Needs>(), ref e.GetComponent<Act>(), c, this);
        }
    }

    public override void Publish(long[] xs, long[] ys, byte[] kinds)
    {
        foreach (var (ids, ps, acts, _) in _qPub.Chunks)
        {
            var idS = ids.Span; var pS = ps.Span; var aS = acts.Span;
            for (int i = 0; i < pS.Length; i++) { int k = (int)idS[i].V - 1; xs[k] = pS[i].X; ys[k] = pS[i].Y; kinds[k] = aS[i].Kind; }
        }
    }

    public override void DailyPlants(Ctx c)
    {
        var claims = new List<Claim>();
        var deaths = new List<Entity>();
        var G = c.G;
        foreach (var (ids, pcs, gs, ents) in _qPlant.Chunks)
        {
            var idS = ids.Span; var pS = pcs.Span; var gS = gs.Span;
            for (int i = 0; i < idS.Length; i++)
                if (Logic.PlantDaily(idS[i].V, ref pS[i], ref gS[i], c, claims, false)) { deaths.Add(ents.EntityAt(i)); G.PlantCount[pS[i].Cell]--; }
        }
        foreach (var e in deaths) e.DeleteEntity(); // structural changes outside the query
        foreach (var b in Logic.ResolveBirths(claims, c))
            CreatePlant(NextPlantId++, new PlantCell { Cell = b.Cell, Species = b.Species }, new PlantGrowth());
    }

    public override void DailyPiles(Ctx c)
    {
        var dead = new List<(Entity e, long id, int cell)>();
        foreach (var (ids, cells, amts, ents) in _qPile.Chunks)
        {
            var idS = ids.Span; var cS = cells.Span; var aS = amts.Span;
            for (int i = 0; i < idS.Length; i++)
                if (DecayPile(ref aS[i].V, c)) dead.Add((ents.EntityAt(i), idS[i].V, cS[i].V));
        }
        foreach (var d in dead) { d.e.DeleteEntity(); _piles.Remove(d.id); RemovePileFromIndex(d.cell); }
    }

    public override void DailyColonos(Ctx c)
    {
        foreach (var (ids, ats, ls, _) in _qColDaily.Chunks)
        {
            var idS = ids.Span; var aS = ats.Span; var lS = ls.Span;
            for (int i = 0; i < idS.Length; i++) Logic.ColonoDaily(idS[i].V, ref aS[i], ref lS[i], c);
        }
    }

    public override List<long> PlantIdsInIterationOrder() { var l = new List<long>(); foreach (var (ids, _, _, _) in _qPlant.Chunks) foreach (var id in ids.Span) l.Add(id.V); return l; }

    public override void ExportEntities(BinaryWriter w)
    {
        w.Write(_nCol);
        for (int i = 0; i < _nCol; i++)
        {
            var e = _colonos[i];
            WriteColono(w, e.GetComponent<CId>().V, e.GetComponent<Pos>(), e.GetComponent<Move>(), e.GetComponent<Needs>(), e.GetComponent<Act>(), e.GetComponent<Attrs>(), e.GetComponent<Life>());
        }
        var dIds = new List<long>(); var dAt = new List<Attrs>(); var dL = new List<Life>(); var dF = new List<Ficha>();
        foreach (var (ids, ats, ls, fs, _) in _qDead.Chunks)
            for (int i = 0; i < ids.Length; i++) { dIds.Add(ids[i].V); dAt.Add(ats[i]); dL.Add(ls[i]); dF.Add(fs[i]); }
        var dIdArr = dIds.ToArray(); var od = OrderById(dIdArr, dIdArr.Length);
        w.Write(od.Length);
        foreach (int i in od) WriteDead(w, dIdArr[i], dAt[i], dL[i], dF[i]);

        var pk = _piles.Keys.ToArray(); Array.Sort(pk);
        w.Write(pk.Length);
        foreach (long id in pk) { var e = _piles[id]; w.Write(id); w.Write(e.GetComponent<PileCell>().V); w.Write(e.GetComponent<PileAmt>().V); }

        int n = PlantCount;
        var plIds = new long[n]; var cellsA = new PlantCell[n]; var gsA = new PlantGrowth[n];
        int k = 0;
        foreach (var (ids, pcs, gs, _) in _qPlant.Chunks)
        {
            var idS = ids.Span; var pS = pcs.Span; var gS = gs.Span;
            for (int i = 0; i < idS.Length; i++, k++) { plIds[k] = idS[i].V; cellsA[k] = pS[i]; gsA[k] = gS[i]; }
        }
        var order = OrderById(plIds, n);
        w.Write(n);
        foreach (int i in order) WritePlant(w, plIds[i], cellsA[i], gsA[i]);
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
}
