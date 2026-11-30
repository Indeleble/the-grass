// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-2 y SP-3 (bucle, coste por paso, almacenamiento de entidades) / Fecha: 2026-11-30
namespace Base;

/// <summary>Growable column (struct array). Rows are only appended; removal is a tombstone plus an in-order compaction.</summary>
public sealed class Col<T>
{
    public T[] A = new T[16];
    public void Ensure(int n) { if (n > A.Length) Array.Resize(ref A, Math.Max(n, A.Length * 2)); }
}

/// <summary>Option S: own tables. Iteration order is always id order (appends with increasing id, in-order compaction).</summary>
public sealed class SoaWorld : WorldBase
{
    public override string Name => "S";
    // Colonos: never removed here; row = id - 1.
    private readonly Col<long> _cId = new(); private readonly Col<Pos> _cPos = new(); private readonly Col<Move> _cMove = new();
    private readonly Col<Needs> _cNeeds = new(); private readonly Col<Act> _cAct = new(); private readonly Col<Attrs> _cAttrs = new(); private readonly Col<Life> _cLife = new();
    private int _nCol;
    // Dead (separate table, outside the living queries).
    private readonly Col<long> _dId = new(); private readonly Col<Attrs> _dAttrs = new(); private readonly Col<Life> _dLife = new(); private readonly Col<Ficha> _dFicha = new();
    private int _nDead;
    // Piles.
    private readonly Col<long> _pId = new(); private readonly Col<int> _pCell = new(); private readonly Col<long> _pAmt = new();
    private readonly Dictionary<long, int> _pRow = new();
    private int _nPileRows, _nPileAlive;
    // Plants (id 0 = tombstone).
    private readonly Col<long> _plId = new(); private readonly Col<PlantCell> _plCell = new(); private readonly Col<PlantGrowth> _plGrowth = new();
    private int _nPlants;

    public override int ColonoCount => _nCol;
    public override int PlantCount => _nPlants;
    public override int PileCount => _nPileAlive;

    public override void CreateColono(long id, Pos p, Move m, Needs n, Act a, Attrs at, Life l)
    {
        int i = _nCol++;
        _cId.Ensure(_nCol); _cPos.Ensure(_nCol); _cMove.Ensure(_nCol); _cNeeds.Ensure(_nCol); _cAct.Ensure(_nCol); _cAttrs.Ensure(_nCol); _cLife.Ensure(_nCol);
        _cId.A[i] = id; _cPos.A[i] = p; _cMove.A[i] = m; _cNeeds.A[i] = n; _cAct.A[i] = a; _cAttrs.A[i] = at; _cLife.A[i] = l;
    }

    public override void CreateDead(long id, Attrs at, Life l, Ficha f)
    {
        int i = _nDead++;
        _dId.Ensure(_nDead); _dAttrs.Ensure(_nDead); _dLife.Ensure(_nDead); _dFicha.Ensure(_nDead);
        _dId.A[i] = id; _dAttrs.A[i] = at; _dLife.A[i] = l; _dFicha.A[i] = f;
    }

    public override void CreatePile(long id, int cell, long amount)
    {
        int i = _nPileRows++;
        _pId.Ensure(_nPileRows); _pCell.Ensure(_nPileRows); _pAmt.Ensure(_nPileRows);
        _pId.A[i] = id; _pCell.A[i] = cell; _pAmt.A[i] = amount; _pRow[id] = i; _nPileAlive++;
    }

    public override void CreatePlant(long id, PlantCell pc, PlantGrowth g)
    {
        int i = _nPlants++;
        _plId.Ensure(_nPlants); _plCell.Ensure(_nPlants); _plGrowth.Ensure(_nPlants);
        _plId.A[i] = id; _plCell.A[i] = pc; _plGrowth.A[i] = g;
    }

    protected override ref long PileAmount(long id) => ref _pAmt.A[_pRow[id]];

    protected override void DestroyPile(long id)
    {
        int row = _pRow[id];
        _pId.A[row] = 0; _pRow.Remove(id); _nPileAlive--;
    }

    public override void StepColonos(Ctx c)
    {
        var ids = _cId.A; var ps = _cPos.A; var ms = _cMove.A; var ns = _cNeeds.A; var acts = _cAct.A;
        for (int i = 0; i < _nCol; i++) Logic.StepColono(ids[i], ref ps[i], ref ms[i], ref ns[i], ref acts[i], c);
    }

    public override void ApplyCommands(List<Cmd> cmds, Ctx c)
    {
        foreach (var cmd in cmds)
        {
            int i = (int)cmd.Emitter - 1;
            Logic.ApplyCommand(cmd, ref _cMove.A[i], ref _cNeeds.A[i], ref _cAct.A[i], c, this);
        }
    }

    public override void Publish(long[] xs, long[] ys, byte[] kinds)
    {
        var ps = _cPos.A; var acts = _cAct.A;
        for (int i = 0; i < _nCol; i++) { xs[i] = ps[i].X; ys[i] = ps[i].Y; kinds[i] = acts[i].Kind; }
    }

    public override void DailyPlants(Ctx c)
    {
        const int Parts = 64; // fixed partitions: same result with 1 and N threads
        int n = _nPlants, per = (n + Parts - 1) / Parts;
        var claimsBy = new List<Claim>[Parts]; var deathsBy = new List<int>[Parts];
        var ids = _plId.A; var cells = _plCell.A; var gs = _plGrowth.A;
        bool atomic = c.Threads > 1;
        void Part(int p)
        {
            var cl = claimsBy[p] = new List<Claim>(); var de = deathsBy[p] = new List<int>();
            for (int i = p * per, e = Math.Min(n, (p + 1) * per); i < e; i++)
                if (Logic.PlantDaily(ids[i], ref cells[i], ref gs[i], c, cl, atomic)) de.Add(i);
        }
        if (c.Threads <= 1) for (int p = 0; p < Parts; p++) Part(p);
        else Parallel.For(0, Parts, new ParallelOptions { MaxDegreeOfParallelism = c.Threads }, Part);

        var claims = new List<Claim>();
        for (int p = 0; p < Parts; p++)
        {
            claims.AddRange(claimsBy[p]);
            foreach (int i in deathsBy[p]) { c.G.PlantCount[cells[i].Cell]--; ids[i] = 0; }
        }
        // In-order compaction keeps the table sorted by id.
        int w = 0;
        for (int i = 0; i < n; i++)
            if (ids[i] != 0) { if (w != i) { ids[w] = ids[i]; cells[w] = cells[i]; gs[w] = gs[i]; } w++; }
        _nPlants = w;
        foreach (var b in Logic.ResolveBirths(claims, c))
            CreatePlant(NextPlantId++, new PlantCell { Cell = b.Cell, Species = b.Species }, new PlantGrowth());
    }

    public override void DailyPiles(Ctx c)
    {
        var amts = _pAmt.A; var pids = _pId.A; var pcs = _pCell.A;
        for (int i = 0; i < _nPileRows; i++)
            if (pids[i] != 0 && DecayPile(ref amts[i], c)) { RemovePileFromIndex(pcs[i]); _pRow.Remove(pids[i]); pids[i] = 0; _nPileAlive--; }
        int w = 0;
        for (int i = 0; i < _nPileRows; i++)
            if (pids[i] != 0) { if (w != i) { pids[w] = pids[i]; pcs[w] = pcs[i]; amts[w] = amts[i]; _pRow[pids[w]] = w; } w++; }
        _nPileRows = w;
    }

    public override void DailyColonos(Ctx c)
    {
        var ids = _cId.A; var ats = _cAttrs.A; var ls = _cLife.A;
        for (int i = 0; i < _nCol; i++) Logic.ColonoDaily(ids[i], ref ats[i], ref ls[i], c);
    }

    public override List<long> PlantIdsInIterationOrder() => _plId.A.Take(_nPlants).ToList();

    public override void ExportEntities(BinaryWriter w)
    {
        w.Write(_nCol);
        for (int i = 0; i < _nCol; i++) WriteColono(w, _cId.A[i], _cPos.A[i], _cMove.A[i], _cNeeds.A[i], _cAct.A[i], _cAttrs.A[i], _cLife.A[i]);
        w.Write(_nDead);
        for (int i = 0; i < _nDead; i++) WriteDead(w, _dId.A[i], _dAttrs.A[i], _dLife.A[i], _dFicha.A[i]);
        w.Write(_nPileAlive);
        for (int i = 0; i < _nPileRows; i++) if (_pId.A[i] != 0) { w.Write(_pId.A[i]); w.Write(_pCell.A[i]); w.Write(_pAmt.A[i]); }
        w.Write(_nPlants);
        for (int i = 0; i < _nPlants; i++) WritePlant(w, _plId.A[i], _plCell.A[i], _plGrowth.A[i]);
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
        _plId.Ensure(npl); _plCell.Ensure(npl); _plGrowth.Ensure(npl);
        for (int i = 0; i < npl; i++) { ReadPlant(r, out var id, out var pc, out var g); CreatePlant(id, pc, g); }
    }
}
