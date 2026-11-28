// PROTOTIPO DESECHABLE — NO PARA PRODUCCIÓN
using Godot;

namespace SpikeGodot;

/// <summary>Ejecutor automático: inyecta ratón y teclado reales (Input.ParseInputEvent) con una imprecisión de ratón fija
/// y mide la precisión del resultado. auto=guias (guías activas) | auto=base (línea base sin guías). shots=carpeta guarda capturas.</summary>
public partial class Main
{
    Random rng = new(12345);
    string shotsDir = "";
    int checks, fails;

    Vector2 Aim(Vector2 w, float jitterScale = 1f) =>
        w * P.Ppm + new Vector2(rng.NextSingle() * 2 - 1, rng.NextSingle() * 2 - 1) * P.Jitter * jitterScale;

    async Task Fr(int n = 2) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }

    async Task Move(Vector2 px) { Input.ParseInputEvent(new InputEventMouseMotion { Position = px, GlobalPosition = px }); await Fr(); }
    async Task Mouse(bool pressed, Vector2 px) { Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = px, GlobalPosition = px }); await Fr(); }
    async Task Click(Vector2 px) { await Mouse(true, px); await Mouse(false, px); }
    async Task KeyEv(Godot.Key k, bool pressed) { Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = pressed }); await Fr(); }
    async Task Tap(Godot.Key k) { await KeyEv(k, true); await KeyEv(k, false); }
    async Task Shot(string name)
    {
        if (shotsDir.Length == 0) return;
        await Capture.SaveAfterFrames(this, Path.Combine(shotsDir, name + ".png"), 3);
    }

    void Check(string name, bool ok, string detail)
    {
        checks++; if (!ok) fails++;
        Log($"[{(ok ? "OK" : "FALLA")}] {name}: {detail}");
    }

    void SetReto(int n) { CancelStroke(); GS.Clear(); reto = n; gestos = 0; rechazos = 0; retoT0 = 0; resultado = ""; }

    async void RunAuto(string mode)
    {
        rng = new Random(int.Parse(Arg("seed", "12345")));
        shotsDir = Arg("shots", "");
        if (shotsDir.Length > 0) Directory.CreateDirectory(Path.GetFullPath(shotsDir));
        bool guias = mode == "guias";
        P.Guias = guias;
        Log($"# auto={mode} guias={guias} imprecision_raton_px={P.Jitter}");
        await Fr(5);
        var uA = (A1.b - A1.a).Normalized(); var nA = Resolver.Perp(uA);
        var hoverA = (A1.a + A1.b) * 0.5f;

        // ---- R1: paralelo a 6 m ----
        SetReto(1);
        await Tap(Godot.Key.R); reto = 1; gestos = 0; // el R del jugador pasa por el reto 1
        await Move(Aim(hoverA));
        if (guias) await Tap(Godot.Key.Z);
        var s1 = A1.a + uA * 6 + nA * P.DistReto; var e1 = A1.a + uA * 36 + nA * P.DistReto;
        await Move(Aim(s1));
        if (guias) await Shot("01-paralela");
        await Click(Aim(s1));
        await Move(Aim(e1));
        if (guias)
        {
            await KeyEv(Godot.Key.Shift, true); await Move(Aim(e1)); await Shot("02-prioridad-mayus-gana-a-paralela"); await KeyEv(Godot.Key.Shift, false);
            await Move(Aim(e1));
        }
        await Click(Aim(e1));
        await Tap(Godot.Key.Enter);
        Check("R1 paralelo a 6 m", LastEvalOk, LastEval);

        if (guias)
        {
            // ---- R1 bloqueo ----
            SetReto(1);
            await Move(Aim(hoverA)); await Tap(Godot.Key.Z);
            await Move(Aim(s1)); await Tap(Godot.Key.K);
            await Move(Aim(A1.a + uA * 6 + nA * 9)); await Shot("03-paralela-bloqueada");
            Check("R1 bloqueo de distancia", R.Guide == GuideKind.Parallel && R.Locked && Mathf.Abs(R.Value - 6) < 1e-4f, $"valor={R.Value:0.000} bloqueado={R.Locked}");
            await Tap(Godot.Key.Escape);

            // ---- R1 escrita con J ----
            SetReto(1);
            await Move(Aim(hoverA)); await Tap(Godot.Key.Z);
            await Move(Aim(A1.a + uA * 6 + nA * 3)); await Tap(Godot.Key.J); await Tap(Godot.Key.Key6); await Shot("04-valor-escrito"); await Tap(Godot.Key.Enter);
            await Move(Aim(s1)); await Click(Aim(s1)); await Move(Aim(e1)); await Click(Aim(e1)); await Tap(Godot.Key.Enter);
            Check("R1 distancia escrita (J 6 Intro)", LastEvalOk, LastEval);

            // ---- invalida: demasiado cerca del camino ----
            SetReto(1);
            await Move(Aim(hoverA)); await Tap(Godot.Key.Z); await Move(Aim(A1.a + uA * 10 + nA * 2)); await Shot("05-solape-invalido");
            Check("Paralela a 2 m es invalida (solape)", !R.Valid && R.Why == "solape", $"valida={R.Valid} motivo={R.Why}");
            await Tap(Godot.Key.Escape); await Tap(Godot.Key.Escape);
        }

        // ---- R2: perpendicular ----
        var uB = (B1.b - B1.a).Normalized(); var nB = Resolver.Perp(uB);
        var sB = (B1.a + B1.b) * 0.5f; var eB = sB + nB * 12;
        SetReto(2);
        await Move(Aim(sB)); await Click(Aim(sB)); await Move(Aim(eB));
        if (guias) await Shot("06-perpendicular-automatica");
        await Click(Aim(eB)); await Tap(Godot.Key.Enter);
        Check("R2 perpendicular (inicio por iman y perpendicular automatica)", LastEvalOk, LastEval);

        if (guias)
        {
            SetReto(2);
            await Move(Aim(sB)); await Tap(Godot.Key.Y); await Move(Aim(sB)); await Shot("07-perpendicular-Y-sin-punto");
            await Click(Aim(sB)); await Move(Aim(sB + nB * 14 + uB * 3, 2)); await Shot("08-perpendicular-Y-forzada");
            await Click(Aim(sB + nB * 14 + uB * 3, 2)); await Tap(Godot.Key.Enter);
            Check("R2 perpendicular con Y (cursor desviado 6 px y 3 m)", LastEvalOk, LastEval);

            // cruce con otro camino: la guia acaba exacta en el tramo
            SetReto(2);
            var segE = (new Vector2(150, 5), new Vector2(152, 85));
            await Move(Aim(sB)); await Tap(Godot.Key.Y); await Click(Aim(sB));
            await Move(Aim(sB + nB * 22)); await Shot("09-cruce-guia-con-tramo");
            await Click(Aim(sB + nB * 22)); await Tap(Godot.Key.Enter);
            var last = LastStroke[^1];
            float dE = Geo.Closest(segE.Item1, segE.Item2, last).DistanceTo(last);
            Check("Perpendicular que termina en otro camino cae en el cruce", dE < 1e-3f && LastEvalOk, $"distTramo={dE:0.0000}m {LastEval}");
        }

        // ---- R3: 45 grados desde un nodo ----
        SetReto(3);
        await Move(Aim(NodoN)); await Click(Aim(NodoN));
        var e3 = NodoN + Geo.Dir(P.AnguloReto) * 12;
        if (guias) await KeyEv(Godot.Key.Shift, true);
        await Move(Aim(e3));
        if (guias) await Shot("10-angulo-45");
        await Click(Aim(e3));
        if (guias) await KeyEv(Godot.Key.Shift, false);
        await Tap(Godot.Key.Enter);
        Check("R3 a 45 grados (Mayus)", LastEvalOk, LastEval);

        if (guias)
        {
            SetReto(0);
            var n2 =new Vector2(60, 15);
            W.AddRoad(new Vector2(58, 12), n2); // nodo libre mas
            await Move(Aim(n2)); await Click(Aim(n2));
            await KeyEv(Godot.Key.Shift, true); await Move(Aim(n2 + Geo.Dir(45) * 10)); await Tap(Godot.Key.K); await KeyEv(Godot.Key.Shift, false);
            await Move(Aim(n2 + Geo.Dir(10) * 14)); await Shot("11-angulo-bloqueado");
            Check("Angulo bloqueado con K sigue en 45 grados con el cursor en otra direccion", R.Guide == GuideKind.Angle && R.Locked && Mathf.Abs(R.Value - 45) < 1e-4f, $"valor={R.Value:0.00} bloqueado={R.Locked}");
            await Tap(Godot.Key.Escape); await Tap(Godot.Key.Escape);

            SetReto(0);
            var n3 =new Vector2(90, 15);
            W.AddRoad(new Vector2(88, 12), n3);
            await Move(Aim(n3)); await Click(Aim(n3));
            await Tap(Godot.Key.J); await Tap(Godot.Key.Key3); await Tap(Godot.Key.Key0); await Shot("12-angulo-escrito"); await Tap(Godot.Key.Enter);
            await Move(Aim(n3 + Geo.Dir(33) * 12)); await Click(Aim(n3 + Geo.Dir(33) * 12)); await Tap(Godot.Key.Enter);
            var v = LastStroke[1] - LastStroke[0];
            Check("Angulo escrito 30 grados", Mathf.Abs(Geo.Wrap180(Geo.AngleDeg(v) - 30)) <= P.TolGrados, $"errAng={Mathf.Abs(Geo.Wrap180(Geo.AngleDeg(v) - 30)):0.000}");
        }

        // ---- R4: trazo libre con paralela ----
        // El pulso tiembla 0,3 m a propósito, más la imprecisión del ratón: con el paso de 1 m sin bloquear, el pulso cruza el medio paso.
        async Task Libre(bool bloquear, string nombre, string shot)
        {
            ResetWorld(); SetReto(0);
            await Tap(Godot.Key.M);
            await Move(Aim(hoverA)); if (guias) await Tap(Godot.Key.Z);
            var s4 = A1.a + uA * 8 - nA * P.DistReto;
            await Move(Aim(s4)); if (guias && bloquear) await Tap(Godot.Key.K);
            await Mouse(true, Aim(s4));
            for (int i = 1; i <= 24; i++) await Move(Aim(s4 + uA * (i * 1.1f) + nA * (i % 3 - 1) * 0.3f));
            if (guias && shot.Length > 0) await Shot(shot);
            await Mouse(false, Aim(s4 + uA * 26));
            float maxDev = 0; foreach (var p in LastStroke) maxDev = Mathf.Max(maxDev, Mathf.Abs((p - A1.a).Dot(nA) + P.DistReto));
            Check(nombre, maxDev <= P.TolDist && LastStroke.Count > 5, $"puntos={LastStroke.Count} maxDesviacion={maxDev:0.000}m");
            await Tap(Godot.Key.M);
        }
        await Libre(false, "Trazo libre con paralela a 6 m, distancia sin bloquear (pulso con temblor)", "13-trazo-libre-con-paralela");
        await Libre(true, "Trazo libre con paralela a 6 m, distancia bloqueada con K", "13b-trazo-libre-paralela-bloqueada");
        ResetWorld();

        if (guias)
        {
            await Move(Aim(hoverA)); await Tap(Godot.Key.Z); await Move(Aim(s1)); await Tap(Godot.Key.C); await Shot("14-herramienta-cerrada");
            Check("Con la herramienta cerrada no hay guia", GS.Forced == GuideKind.None && !toolOpen, $"forzada={GS.Forced} abierta={toolOpen}");
            await Tap(Godot.Key.C);
        }

        Log($"# resumen: {checks - fails}/{checks} comprobaciones");
        _out?.Flush();
        GetTree().Quit(fails == 0 ? 0 : 1);
    }
}
