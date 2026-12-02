// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-9 ¿cuánto ocupa y tarda guardar una partida de 4 y 8 km y qué parte del terreno se guarda como diferencias? / Fecha: 2026-12-01
// Whole simulation state of the synthetic game, as flat columns (ADR-0006 tables, ADR-0008 dense grids, sparse tables by natural key).
namespace Base;

public sealed class Cabecera
{
    public string SemillaNormalizada = "valle-1";   // ADR-0009: normalized text of the seed
    public int VersionGenerador = 1;                  // ADR-0008 D10 / ADR-0009
    public ulong HashValle;                           // ADR-0009 (recommended): checked after regeneration
    public double TamanoMapaM = 4000;
    public int CaudeModo = 1;                         // generator parameter that changes the valley (would be in its version)
    public int DetMathVersion = 1, AzarVersion = 1;   // ADR-0004 D11, ADR-0005
    public byte[] HashDatos = new byte[32];           // ADR-0007: SHA-256 of the typed data model
    public string[] EsquemasId = ["agua", "colonos", "mundo/suelo", "partida/tiempo", "produccion/recursos"];
    public int[] EsquemasVersion = [3, 2, 1, 4, 2];
    public string[] Mods = ["ejemplo.mod-datos"];
    public string[] ModsVersion = ["1.2.0"];
    public long PasoMundoS = 60;                      // ADR-0002 P7
    public int SubpasosPorDiaNatural = 4;             // ADR-0013
    public int LadoTrozo = 16;                        // ADR-0008 D5
}

public sealed class Estado
{
    public const int Trozo = 16, R = 8; // ADR-0008 D5; ADR-0002 R summaries
    public Cabecera Cab = new();
    public int W, N, CW, NC;

    // ---- terrain (rejilla, ADR-0008) ----
    public int[] Altura = [];
    public byte[] Capa = [], Fondo = [];   // base of the column: immutable, regenerable (not hashed, not saved in T-B/T-C)
    public int[] TechoFondo = [];
    public int[] RefF3 = [];               // derived (generated surface)
    public bool[] Editado = [];            // per chunk; saved, not hashed (ADR-0008 D10)
    public string[] Sustratos = ["arcilla", "arena", "grava", "limo", "roca", "tierra-vegetal"]; // ordinal ID list (ADR-0006 P4)
    // sparse: pila de rellenos (cell, position) ordered
    public List<int> PilaCelda = new(); public List<byte> PilaPos = new(), PilaSust = new(), PilaSuelo = new(); public List<int> PilaEsp = new();
    public List<int> SubCelda = new(), SubValor = new();
    public List<int> CanCara = new(), CanAncho = new(), CanLecho = new();

    // ---- water (ADR-0001 D16, ADR-0002 D11) ----
    public int[] V = []; public float[] Qx = [], Qy = [];
    public int[] Resumen = [];             // R × NC × 2 (max V, active cells) ring
    public long LaminaPedidaPaso = -1;     // pending sheet request (ADR-0010 D10)
    public long[] EntradasAgua = new long[64];

    // ---- soil moisture and aquifer (ADR-0013) ----
    public uint[] Wf = []; public ushort[] RestoF = [];
    public long[] VTramo = new long[2000]; public ushort[] RestoTramo = new ushort[2000];

    // ---- soil, zones, occupation ----
    public ushort[] Mo = [], Ph = [], ZonaU = [], ZonaE = []; public byte[] Ocup = [];

    // ---- plants (ADR-0006, ~28 B per row) ----
    public long[] PlId = []; public int[] PlCelda = []; public ushort[] PlEsp = []; public int[] PlEdad = []; public long[] PlBio = []; public ushort[] PlFruta = [];
    public long PlSiguiente = 1;
    public string[] Especies = ["chopo", "nopal", "ribera", "xerofila"];

    // ---- colonists (alive) ----
    public const int NA = 10, NH = 20, NN = 4;
    public long[] CoId = []; public string[] CoNombre = []; public long[] CoX = [], CoY = [], CoTX = [], CoTY = [], CoCredito = [];
    public long[] CoNec = [], CoNecResto = [];  // NN per colonist
    public byte[] CoAct = []; public int[] CoObjetivo = [], CoSeq = []; public long[] CoCarga = [], CoTrabajado = [];
    public double[] CoAtr = []; public long[] CoHab = []; public int[] CoEdad = [];
    // dead (same id space)
    public long[] FaId = []; public string[] FaNombre = []; public double[] FaAtr = []; public long[] FaHab = []; public int[] FaEdad = [], FaMuerte = [];
    public long CoSiguiente = 1;

    // ---- piles, buildings, posts, batches ----
    public long[] MoId = []; public int[] MoCelda = []; public ushort[] MoRec = []; public long[] MoCant = [];
    public long[] EdId = []; public ushort[] EdTipo = []; public int[] EdCelda = []; public byte[] EdRot = [], EdEstado = []; public long[] EdProgreso = [];
    public long[] PuId = [], PuEdificio = [], PuColono = [], PuHoras = [];
    public long[] LoId = []; public ushort[] LoProceso = []; public long[] LoCant = [], LoResto = [], LoInicio = []; public Int128[] LoSumaQA = [];
    public long SigMonton = 1, SigEdificio = 1, SigPuesto = 1, SigLote = 1;
    public string[] Recursos = ["agua", "arcilla", "grava", "lenteja", "madera", "mijo", "nopal", "piedra"];

    // ---- commands (ADR-0003) ----
    public List<Cmd> Cola = new();         // pending, ordered by key
    public long[] SecEmisor = new long[16];
    public List<Orden> Registro = new();   // player order log

    // ---- time ----
    public long Paso; public long[] AcumResto = new long[16]; public long DiferidoPaso = -1;

    // ---- derived (rebuilt on load; not saved, not hashed) ----
    public int[] IdxPlantaTrozoInicio = [], IdxPlantaTrozoFilas = [];

    public void Dimensionar(double tamanoM)
    {
        Cab.TamanoMapaM = tamanoM;
        W = (int)Math.Round(tamanoM / 2.0); N = W * W; CW = W / Trozo; NC = CW * CW;
    }

    public int TrozoDe(int celda) => (celda / W / Trozo) * CW + (celda % W) / Trozo;
}

public struct Cmd { public ushort Tipo; public int Emisor; public long Seq; public int Celda; public long Valor; }
public struct Orden { public long Paso; public ushort Tipo; public int Celda; public int Celda2; public long Valor; }
