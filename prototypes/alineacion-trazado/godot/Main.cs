// PROTOTIPO DESECHABLE — NO PARA PRODUCCIÓN
using System.Globalization;
using Godot;

namespace SpikeGodot;

/// <summary>Vista cenital 2D (8 px/m) para probar guías de alineación del trazado. Argumentos tras "--": auto=guias|libre out=ruta shots=carpeta.</summary>
public partial class Main : Node2D
{
    static readonly Dictionary<string, string> Args = new();
    public static string Arg(string k, string d) => Args.TryGetValue(k, out var v) ? v : d;
    static StreamWriter? _out;
    public static void Log(string s) { GD.Print(s); _out?.WriteLine(s); _out?.Flush(); }

    Params P = new();
    readonly World W = new();
    readonly GuideState GS = new();
    readonly List<Vector2> stroke = new();
    readonly List<(SnapKind, int)> strokeSnaps = new();
    bool startValid; Vector2 startA, startB;
    bool toolOpen = true, libre, dragging, magnetOn = true, shift, alt, ctrl;
    Vector2 cursorPx = new(640, 360);
    Resolved R;
    bool typing; string typed = "";
    GuideKind typeKind;
    int reto, gestos, rechazos; ulong retoT0; string resultado = ""; double retoSegundos;
    string flash = ""; ulong flashT;

    // Geometría de los retos (m)
    static readonly (Vector2 a, Vector2 b) A1 = (new(15, 55), new(60, 48));
    static readonly (Vector2 a, Vector2 b) B1 = (new(125, 10), new(130, 40));
    static readonly Vector2 NodoN = new(20, 15);
    static readonly string[] RetoNombre = { "", "R1  paralelo a 6 m", "R2  perpendicular a un tramo", "R3  a 45 grados desde un nodo" };

    public override void _Ready()
    {
        foreach (var a in OS.GetCmdlineUserArgs()) { int i = a.IndexOf('='); if (i > 0) Args[a[..i]] = a[(i + 1)..]; }
        string outPath = Arg("out", "");
        if (outPath.Length > 0) { Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!); _out = new StreamWriter(outPath, false); }
        P = Params.Load(ProjectSettings.GlobalizePath("res://alineacion.params.json"));
        BuildWorld();
        Refresh();
        string auto = Arg("auto", "");
        if (auto.Length > 0) RunAuto(auto);
    }

    void ResetWorld() { W.Nodes.Clear(); W.Segs.Clear(); BuildWorld(); }

    void BuildWorld()
    {
        W.AddRoad(new Vector2(15, 55), new Vector2(60, 48), new Vector2(105, 55));
        W.AddRoad(new Vector2(125, 10), new Vector2(130, 40), new Vector2(135, 80));
        W.AddRoad(new Vector2(8, 10), NodoN);
        W.AddRoad(new Vector2(150, 5), new Vector2(152, 85));
    }

    // ---------- entrada ----------
    Input2 Inp()
    {
        var inp = new Input2
        {
            Cursor = cursorPx / P.Ppm, MagnetOn = magnetOn, SuspendMagnet = alt, Shift = shift,
            StartRefValid = startValid, StartRefA = startA, StartRefB = startB
        };
        if (stroke.Count > 0) { inp.HasP0 = true; inp.P0 = stroke[^1]; }
        if (stroke.Count > 1) { inp.HasPrev = true; inp.PrevP = stroke[^2]; }
        return inp;
    }

    void Refresh()
    {
        R = Resolver.Resolve(P, W, GS, Inp());
        if (libre && !R.Valid && R.Why == "radio_minimo_curva") R.Valid = true; // el libre se suaviza antes (spec, regla 11)
    }

    public override void _Process(double delta) { Refresh(); QueueRedraw(); }

    static bool Is(InputEventKey k, Key key) => k.Keycode == key || k.PhysicalKeycode == key;

    public override void _Input(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseMotion mm:
                cursorPx = mm.Position; Refresh();
                if (dragging && libre && toolOpen) AddLibrePoint();
                break;
            case InputEventMouseButton mb:
                cursorPx = mb.Position; Refresh();
                if (mb.ButtonIndex == MouseButton.Left && toolOpen)
                {
                    if (mb.Pressed) { Gesto(); if (libre) { dragging = true; PlacePoint(); } else PlacePoint(); }
                    else if (dragging) { dragging = false; Finish(); }
                }
                else if (mb.ButtonIndex == MouseButton.Right && mb.Pressed) Volver();
                break;
            case InputEventKey k:
                OnKey(k);
                break;
        }
    }

    void Gesto() { if (reto > 0) { if (retoT0 == 0) retoT0 = Time.GetTicksMsec(); gestos++; } }

    void OnKey(InputEventKey k)
    {
        if (Is(k, Key.Shift)) { shift = k.Pressed; if (k.Pressed) Gesto(); Refresh(); return; }
        if (Is(k, Key.Alt)) { alt = k.Pressed; Refresh(); return; }
        if (Is(k, Key.Ctrl)) { ctrl = k.Pressed; return; }
        if (!k.Pressed || k.Echo) return;
        if (typing) { TypingKey(k); return; }
        Gesto();
        if (Is(k, Key.Escape)) Volver();
        else if (Is(k, Key.C)) { toolOpen = !toolOpen; if (!toolOpen) { CancelStroke(); GS.Clear(); } }
        else if (!toolOpen) return;
        else if (Is(k, Key.Z) && ctrl) { if (stroke.Count > 0) { stroke.RemoveAt(stroke.Count - 1); strokeSnaps.RemoveAt(strokeSnaps.Count - 1); if (stroke.Count == 0) startValid = false; } }
        else if (Is(k, Key.Z)) ToggleRef(GuideKind.Parallel);
        else if (Is(k, Key.Y)) ToggleRef(GuideKind.Perp);
        else if (Is(k, Key.K)) ToggleLock();
        else if (Is(k, Key.J)) StartTyping();
        else if (Is(k, Key.I)) magnetOn = !magnetOn;
        else if (Is(k, Key.M)) libre = !libre;
        else if (Is(k, Key.F8)) P.Guias = !P.Guias;
        else if (Is(k, Key.F9)) P.AutoPerp = !P.AutoPerp;
        else if (Is(k, Key.R) && !ctrl) NextReto();
        else if (Is(k, Key.Enter) || Is(k, Key.KpEnter)) Finish();
        Refresh();
    }

    void ToggleRef(GuideKind kind)
    {
        if (GS.Forced == kind) { GS.Clear(); return; }
        int s = W.NearestSeg(cursorPx / P.Ppm, P.SelTramoPx / P.Ppm, out _);
        if (s >= 0) { var (a, b) = W.Seg(s); GS.Clear(); GS.Forced = kind; GS.HasRef = true; GS.RefA = a; GS.RefB = b; }
        else if (kind == GuideKind.Perp && startValid) { GS.Clear(); GS.Forced = kind; GS.HasRef = true; GS.RefA = startA; GS.RefB = startB; }
        else Flash("sin tramo bajo el cursor");
    }

    void ToggleLock()
    {
        if (GS.Locked.HasValue) { GS.Locked = null; return; }
        if (R.Guide == GuideKind.None) { Flash("sin guia que bloquear"); return; }
        if (R.Guide == GuideKind.Perp) { Flash("la perpendicular ya es fija"); return; }
        if (R.Guide == GuideKind.Parallel) GS.Side = SideOf();
        GS.Forced = R.Guide; GS.Locked = R.Value;
    }

    int SideOf() { var n = Resolver.Perp((GS.RefB - GS.RefA).Normalized()); return (R.GuideO - GS.RefA).Dot(n) >= 0 ? 1 : -1; }

    void StartTyping()
    {
        var kind = R.Guide != GuideKind.None ? R.Guide : (stroke.Count > 0 ? GuideKind.Angle : GuideKind.None);
        if (kind == GuideKind.None || kind == GuideKind.Perp) { Flash("sin guia con valor"); return; }
        typing = true; typed = ""; typeKind = kind;
    }

    void TypingKey(InputEventKey k)
    {
        if (Is(k, Key.Escape)) { typing = false; return; }
        if (Is(k, Key.Enter) || Is(k, Key.KpEnter))
        {
            typing = false;
            if (float.TryParse(typed, NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
            {
                if (typeKind == GuideKind.Parallel) { GS.Side = R.Guide == GuideKind.Parallel ? SideOf() : 1; GS.Forced = typeKind; GS.Locked = Mathf.Max(v, P.SepMin); }
                else { GS.Forced = typeKind; GS.Locked = v; }
            }
            Refresh(); return;
        }
        if (Is(k, Key.Backspace) && typed.Length > 0) { typed = typed[..^1]; return; }
        for (int d = 0; d <= 9; d++) if (Is(k, Key.Key0 + d) || Is(k, Key.Kp0 + d)) { typed += d.ToString(); return; }
        if (Is(k, Key.Period) || Is(k, Key.KpPeriod)) typed += ".";
        else if (Is(k, Key.Minus) || Is(k, Key.KpSubtract)) { if (typed.Length == 0) typed = "-"; }
    }

    void Volver()
    {
        if (typing) { typing = false; return; }
        if (GS.Forced != GuideKind.None || GS.Locked.HasValue) { GS.Clear(); return; }
        CancelStroke();
    }

    void CancelStroke() { stroke.Clear(); strokeSnaps.Clear(); startValid = false; dragging = false; }

    void Flash(string s) { flash = s; flashT = Time.GetTicksMsec(); }

    // ---------- trazo ----------
    void PlacePoint()
    {
        Refresh();
        if (!R.Valid) { rechazos++; Flash("no se coloca: " + R.Why); return; }
        if (stroke.Count == 0)
        {
            if (R.Snap is SnapKind.Segment or SnapKind.GuideCross && R.SegIdx >= 0) { var (a, b) = W.Seg(R.SegIdx); startValid = true; startA = a; startB = b; }
            else if (R.Guide == GuideKind.Perp && R.HasRef) { startValid = true; startA = R.RefA; startB = R.RefB; }
        }
        stroke.Add(R.Point); strokeSnaps.Add((R.Snap, R.Snap == SnapKind.Node ? R.NodeIdx : R.SegIdx));
        if (R.Guide == GuideKind.Perp && stroke.Count == 1) { GS.Forced = GuideKind.Perp; GS.HasRef = true; GS.RefA = R.RefA; GS.RefB = R.RefB; }
    }

    void AddLibrePoint()
    {
        if (stroke.Count == 0) return;
        Refresh();
        if (Arg("debug", "") == "1") Log($"libre n={stroke.Count} p={R.Point} last={stroke[^1]} d={R.Point.DistanceTo(stroke[^1]):0.00} valid={R.Valid} why={R.Why} snap={R.Snap}");
        if (R.Point.DistanceTo(stroke[^1]) < P.MuestraLibre || !R.Valid) return;
        stroke.Add(R.Point); strokeSnaps.Add((R.Snap, R.Snap == SnapKind.Node ? R.NodeIdx : R.SegIdx));
    }

    void Finish()
    {
        if (stroke.Count >= 2)
        {
            if (reto > 0) resultado = Eval(stroke);
            LastStroke = new List<Vector2>(stroke);
            W.Commit(stroke, strokeSnaps);
        }
        else if (stroke.Count == 1) Flash("trazo de un punto descartado");
        CancelStroke(); GS.Clear();
    }

    public List<Vector2> LastStroke = new();

    void NextReto()
    {
        reto = reto % 3 + 1; gestos = 0; rechazos = 0; retoT0 = 0; resultado = ""; retoSegundos = 0;
        CancelStroke(); GS.Clear();
    }

    string Eval(List<Vector2> pts)
    {
        var a = pts[0]; var b = pts[1]; var v = b - a; float len = v.Length();
        retoSegundos = retoT0 == 0 ? 0 : (Time.GetTicksMsec() - retoT0) / 1000.0;
        string res; bool ok;
        switch (reto)
        {
            case 1:
            {
                var u = (A1.b - A1.a).Normalized(); var n = Resolver.Perp(u);
                float ang = Geo.LineAngleDiff(v, u);
                float dErr = Mathf.Max(Mathf.Abs((a - A1.a).Dot(n) - P.DistReto), Mathf.Abs((b - A1.a).Dot(n) - P.DistReto));
                ok = ang <= P.TolGrados && dErr <= P.TolDist && len >= P.LongMinReto;
                res = $"R1 {(ok ? "OK" : "FALLA")} errDist={dErr:0.000}m errAng={ang:0.00}deg len={len:0.0}m";
                break;
            }
            case 2:
            {
                var u = (B1.b - B1.a).Normalized();
                float ang = Mathf.Abs(Geo.LineAngleDiff(v, u) - 90);
                float dIni = Geo.Closest(B1.a, B1.b, a).DistanceTo(a);
                ok = ang <= P.TolGrados && dIni <= P.TolDist && len >= P.LongMinReto;
                res = $"R2 {(ok ? "OK" : "FALLA")} errIni={dIni:0.000}m errAng={ang:0.00}deg len={len:0.0}m";
                break;
            }
            default:
            {
                float ang = Mathf.Abs(Geo.Wrap180(Geo.AngleDeg(v) - P.AnguloReto));
                float dIni = a.DistanceTo(NodoN);
                ok = ang <= P.TolGrados && dIni <= P.TolDist && len >= P.LongMinReto;
                res = $"R3 {(ok ? "OK" : "FALLA")} errIni={dIni:0.000}m errAng={ang:0.00}deg len={len:0.0}m";
                break;
            }
        }
        res += $" gestos={gestos} rechazos={rechazos} t={retoSegundos:0.0}s";
        Log(res); LastEvalOk = ok; LastEval = res;
        return res;
    }

    public bool LastEvalOk; public string LastEval = "";

    // ---------- dibujo ----------
    static readonly Color CPar = new(0.2f, 0.85f, 1f), CPerp = new(1f, 0.3f, 0.9f), CAng = new(1f, 0.75f, 0.2f);
    Vector2 S(Vector2 w) => w * P.Ppm;
    Color GuideColor(GuideKind k) => k == GuideKind.Parallel ? CPar : k == GuideKind.Perp ? CPerp : CAng;

    public override void _Draw()
    {
        var font = ThemeDB.FallbackFont;
        DrawRect(new Rect2(0, 0, 1280, 720), new Color(0.16f, 0.19f, 0.16f));
        for (int x = 0; x <= 160; x += 10) DrawLine(S(new(x, 0)), S(new(x, 90)), new Color(1, 1, 1, 0.05f));
        for (int y = 0; y <= 90; y += 10) DrawLine(S(new(0, y)), S(new(160, y)), new Color(1, 1, 1, 0.05f));
        DrawLine(new Vector2(20, 700), new Vector2(20 + 10 * P.Ppm, 700), Colors.White, 2);
        DrawString(font, new Vector2(20, 692), "10 m", HorizontalAlignment.Left, -1, 12, Colors.White);

        for (int i = 0; i < W.Segs.Count; i++) { var (a, b) = W.Seg(i); DrawLine(S(a), S(b), new Color(0.5f, 0.5f, 0.5f), P.Ancho * P.Ppm); }
        foreach (var n in W.Nodes) DrawCircle(S(n), 4, new Color(0.25f, 0.25f, 0.25f));

        string hud = toolOpen ? "" : "herramienta cerrada  (C)";
        if (toolOpen) DrawTool(font);
        else DrawString(font, new Vector2(20, 40), hud, HorizontalAlignment.Left, -1, 14, Colors.White);

        // HUD
        string modo = $"{(libre ? "libre" : "recto")}   iman {(magnetOn ? (alt ? "suspendido" : "si") : "no")}   guias {(P.Guias ? "si" : "NO")}   auto-perp {(P.AutoPerp ? "si" : "no")}";
        DrawString(font, new Vector2(20, 20), modo, HorizontalAlignment.Left, -1, 12, new Color(1, 1, 1, 0.8f));
        if (reto > 0)
        {
            double t = retoT0 == 0 ? 0 : (Time.GetTicksMsec() - retoT0) / 1000.0;
            DrawString(font, new Vector2(20, 706 + 0), "", HorizontalAlignment.Left);
            DrawString(font, new Vector2(300, 700), $"{RetoNombre[reto]}   t={(stroke.Count == 0 && resultado.Length > 0 ? retoSegundos : t):0.0}s  gestos={gestos}  rechazos={rechazos}", HorizontalAlignment.Left, -1, 14, Colors.White);
            if (resultado.Length > 0) DrawString(font, new Vector2(300, 716), resultado, HorizontalAlignment.Left, -1, 12, LastEvalOk ? Colors.LightGreen : Colors.Salmon);
        }
        else DrawString(font, new Vector2(300, 700), "R: siguiente reto", HorizontalAlignment.Left, -1, 12, new Color(1, 1, 1, 0.6f));
        if (flash.Length > 0 && Time.GetTicksMsec() - flashT < 1800) DrawString(font, S(R.Point) + new Vector2(14, 28), flash, HorizontalAlignment.Left, -1, 12, Colors.Yellow);
    }

    void DrawTool(Font font)
    {
        // trazo en curso y fantasma
        for (int i = 1; i < stroke.Count; i++) DrawLine(S(stroke[i - 1]), S(stroke[i]), new Color(1, 1, 1, 0.55f), P.Ancho * P.Ppm);
        foreach (var p in stroke) DrawCircle(S(p), 4, Colors.White);
        if (stroke.Count > 0)
            DrawLine(S(stroke[^1]), S(R.Point), R.Valid ? new Color(0.5f, 1f, 0.5f, 0.45f) : new Color(1f, 0.3f, 0.3f, 0.45f), P.Ancho * P.Ppm);

        // referencia y guía
        if (R.Guide != GuideKind.None)
        {
            var c = GuideColor(R.Guide);
            if (R.HasRef) DrawLine(S(R.RefA), S(R.RefB), new Color(c, 0.28f), P.Ancho * P.Ppm + 8);
            Pattern(R.Guide, S(R.GuideO - R.GuideD * 400), S(R.GuideO + R.GuideD * 400), c, R.Locked);
            if (R.Guide == GuideKind.Parallel)
            {
                var foot = R.RefA + (R.RefB - R.RefA).Normalized() * (R.Point - R.RefA).Dot((R.RefB - R.RefA).Normalized());
                DrawLine(S(foot), S(R.Point), c, 2); DrawCircle(S(foot), 3, c);
            }
        }
        else if (R.Suppressed != GuideKind.None && GS.HasRef) DrawLine(S(GS.RefA), S(GS.RefB), new Color(GuideColor(R.Suppressed), 0.12f), P.Ancho * P.Ppm + 8);

        // marca del imán
        var sp = S(R.Point);
        if (!R.Valid) { DrawLine(sp + new Vector2(-7, -7), sp + new Vector2(7, 7), Colors.Red, 3); DrawLine(sp + new Vector2(-7, 7), sp + new Vector2(7, -7), Colors.Red, 3); DrawString(font, sp + new Vector2(14, 4), R.Why, HorizontalAlignment.Left, -1, 12, Colors.Salmon); }
        else if (R.Snap == SnapKind.Node) DrawArc(sp, 9, 0, Mathf.Tau, 24, Colors.White, 2);
        else if (R.Snap == SnapKind.Segment) DrawPolyline(new[] { sp + new Vector2(0, -8), sp + new Vector2(8, 0), sp + new Vector2(0, 8), sp + new Vector2(-8, 0), sp + new Vector2(0, -8) }, Colors.White, 2);
        else if (R.Snap == SnapKind.GuideCross) { var gc = GuideColor(R.Guide); DrawLine(sp + new Vector2(-7, -7), sp + new Vector2(7, 7), gc, 3); DrawLine(sp + new Vector2(-7, 7), sp + new Vector2(7, -7), gc, 3); }
        else DrawCircle(sp, 3, new Color(1, 1, 1, 0.8f));

        // icono de la guía junto al punto
        if (R.Guide != GuideKind.None) DrawIcon(font, sp + new Vector2(22, -30), R);
        if (typing) DrawString(font, sp + new Vector2(22, 36), $"J: {typed}_", HorizontalAlignment.Left, -1, 14, Colors.White);
    }

    void Pattern(GuideKind k, Vector2 a, Vector2 b, Color c, bool locked)
    {
        if (locked) { DrawLine(a, b, c, 3); return; }
        float[] pat = k == GuideKind.Parallel ? new[] { 14f, 7f } : k == GuideKind.Perp ? new[] { 2f, 7f } : new[] { 10f, 4f, 2f, 4f };
        var dir = (b - a).Normalized(); float len = a.DistanceTo(b); float pos = 0; int i = 0;
        // recorta a la pantalla para no dibujar miles de rayas
        var ra = a; var rb = b;
        float lo = 0, hi = len;
        for (float t = 0; t <= len; t += 10) { var p = a + dir * t; if (p.X >= -20 && p.X <= 1300 && p.Y >= -20 && p.Y <= 740) { lo = Mathf.Max(0, t - 10); break; } }
        for (float t = len; t >= 0; t -= 10) { var p = a + dir * t; if (p.X >= -20 && p.X <= 1300 && p.Y >= -20 && p.Y <= 740) { hi = Mathf.Min(len, t + 10); break; } }
        pos = lo;
        while (pos < hi)
        {
            float seg = pat[i % pat.Length]; bool draw = i % 2 == 0;
            if (draw) DrawLine(ra + dir * pos, ra + dir * Mathf.Min(pos + seg, hi), c, 2);
            pos += seg; i++;
        }
        _ = rb;
    }

    void DrawIcon(Font font, Vector2 o, Resolved r)
    {
        var c = GuideColor(r.Guide);
        DrawCircle(o, 17, new Color(0, 0, 0, 0.65f)); DrawArc(o, 17, 0, Mathf.Tau, 28, c, 2);
        switch (r.Guide)
        {
            case GuideKind.Parallel:
                DrawLine(o + new Vector2(-8, 7), o + new Vector2(0, -8), c, 3); DrawLine(o + new Vector2(0, 7), o + new Vector2(8, -8), c, 3);
                DrawString(font, o + new Vector2(-14, 32), $"{r.Value:0.0} m", HorizontalAlignment.Left, -1, 13, c); break;
            case GuideKind.Perp:
                DrawLine(o + new Vector2(0, -9), o + new Vector2(0, 8), c, 3); DrawLine(o + new Vector2(-9, 8), o + new Vector2(9, 8), c, 3);
                DrawPolyline(new[] { o + new Vector2(0, 2), o + new Vector2(5, 2), o + new Vector2(5, 8) }, c, 2); break;
            case GuideKind.Angle:
            {
                DrawLine(o + new Vector2(-9, 8), o + new Vector2(9, 8), c, 2);
                float a = Mathf.DegToRad(Mathf.Clamp(Mathf.Abs(r.Value), 8, 180));
                DrawLine(o + new Vector2(-9, 8), o + new Vector2(-9, 8) + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * 18, c, 3);
                DrawArc(o + new Vector2(-9, 8), 8, -a, 0, 12, c, 2);
                DrawString(font, o + new Vector2(-14, 32), $"{r.Value:0}°", HorizontalAlignment.Left, -1, 13, c); break;
            }
        }
        if (r.Locked)
        {
            var l = o + new Vector2(26, 0);
            DrawRect(new Rect2(l + new Vector2(-6, -2), new Vector2(12, 9)), c);
            DrawArc(l + new Vector2(0, -2), 4.5f, Mathf.Pi, Mathf.Tau, 8, c, 2);
        }
    }
}
