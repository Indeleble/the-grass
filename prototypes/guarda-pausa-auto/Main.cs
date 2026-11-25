// PROTOTIPO — NO PARA PRODUCCIÓN
// Pregunta: ¿la guarda de 500 ms y el enfriamiento de 2 días de la pausa automática evitan que el
//           jugador reanude a ciegas y que un aviso que oscila pause en bucle, a 1x y a 50x?
// Fecha: 2026-11-25
// Everything hand-written, no abstractions on purpose. Do not copy into src/.

using Godot;
using System;
using System.Collections.Generic;

public partial class Main : Node2D
{
    // ---------- knobs under test (live, from the UI) ----------
    double guardaMs = 500;            // guarda_reanudar_tras_pausa_auto_ms
    double enfriamientoDias = 2;      // enfriamiento_pausa_auto_dias
    double periodoAvisoHoras = 6;     // how often the simulated warning flips (no hysteresis)
    bool oscilar = true;

    // ---------- fixed for the test ----------
    const double DiaRealSeg = 240;    // 4 min real per game day at 1x, as in duracion-del-dia
    const double PasoMaxHoras = 0.05; // sub-step, so 50x never skips a flip between frames
    readonly int[] velocidades = { 1, 10, 50 };

    // ---------- state ----------
    bool pausa;
    bool pausaAutomatica;
    int velocidad = 1;
    double horasTotales;              // game hours since start
    double proximoCambioAvisoH;
    bool aviso;
    double? ultimaPausaAutoDias;      // game days of the last automatic pause
    double tiempoReal;                // real seconds, keeps running while paused
    double guardaHastaReal;           // real second when the guard ends
    int pausasAuto, avisosSinPausa, pulsacionesIgnoradas;
    readonly List<string> registro = new();

    // ---------- UI ----------
    Label lblEstado, lblContadores, lblRegistro, lGuarda, lEnfr, lPeriodo;
    Button btnAviso;
    readonly List<Button> botonesVel = new();
    Font fuente;

    double DiasTotales => horasTotales / 24.0;
    int DiaActual => (int)Math.Floor(horasTotales / 24.0) + 1;
    double HoraDelDia => horasTotales % 24.0;
    bool GuardaActiva => pausa && pausaAutomatica && tiempoReal < guardaHastaReal;

    public override void _Ready()
    {
        fuente = ThemeDB.FallbackFont;
        proximoCambioAvisoH = periodoAvisoHoras;
        ConstruirUI();
        PonerVelocidad(0);
    }

    // =====================================================================
    // Time and the warning
    // =====================================================================

    public override void _Process(double delta)
    {
        tiempoReal += delta;
        if (!pausa) AvanzarTiempo(delta * velocidad);
        ActualizarTextos();
        QueueRedraw();
    }

    void AvanzarTiempo(double segundosReales)
    {
        double horasPendientes = segundosReales * 24.0 / DiaRealSeg;
        while (horasPendientes > 1e-9 && !pausa)
        {
            double paso = Math.Min(PasoMaxHoras, horasPendientes);
            horasPendientes -= paso;
            horasTotales += paso;
            ComprobarAvisoOscilante();
        }
    }

    void ComprobarAvisoOscilante()
    {
        if (!oscilar || horasTotales < proximoCambioAvisoH) return;
        proximoCambioAvisoH = horasTotales + periodoAvisoHoras;
        PonerAviso(!aviso);
    }

    void PonerAviso(bool activo)
    {
        if (activo == aviso) return;
        aviso = activo;
        if (activo) AvisoAparece();
        else Registrar("el aviso desaparece");
    }

    // Rule 9 of tiempo: only a warning that appears again can pause, and only after the cooldown.
    void AvisoAparece()
    {
        if (pausa)
        {
            Registrar("aviso aparece con el juego ya pausado: sin efecto");
            return;
        }
        if (EnfriamientoActivo())
        {
            avisosSinPausa++;
            Registrar("aviso reaparece dentro del enfriamiento: NO pausa");
            return;
        }
        ultimaPausaAutoDias = DiasTotales;
        pausa = true;
        pausaAutomatica = true;
        guardaHastaReal = tiempoReal + guardaMs / 1000.0;
        pausasAuto++;
        Registrar("PAUSA AUTOMÁTICA: aviso crítico");
    }

    bool EnfriamientoActivo() =>
        ultimaPausaAutoDias.HasValue && DiasTotales - ultimaPausaAutoDias.Value < enfriamientoDias;

    // =====================================================================
    // Player input
    // =====================================================================

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is not InputEventKey k || !k.Pressed || k.Echo) return;
        if (k.Keycode == Key.Space) AlternarPausa();
        else if (k.Keycode == Key.Key1) IntentarVelocidad(0);
        else if (k.Keycode == Key.Key2) IntentarVelocidad(1);
        else if (k.Keycode == Key.Key3) IntentarVelocidad(2);
    }

    // The guard blocks keys that resume, not the pause itself (regla 9, caso 20).
    void AlternarPausa()
    {
        if (GuardaActiva) { Ignorar("Espacio"); return; }
        if (pausa) Reanudar();
        else PausarManual();
    }

    void IntentarVelocidad(int indice)
    {
        if (GuardaActiva) { Ignorar($"Tecla {indice + 1}"); return; }
        PonerVelocidad(indice);
    }

    void Ignorar(string tecla)
    {
        pulsacionesIgnoradas++;
        Registrar($"{tecla} ignorado: la guarda sigue activa");
    }

    void Reanudar()
    {
        pausa = false;
        pausaAutomatica = false;
        Registrar("reanuda");
    }

    void PausarManual()
    {
        pausa = true;
        pausaAutomatica = false;
        Registrar("pausa manual");
    }

    void PonerVelocidad(int indice)
    {
        velocidad = velocidades[indice];
        if (pausa) Reanudar();
        for (int i = 0; i < botonesVel.Count; i++)
            botonesVel[i].Modulate = i == indice ? new Color(1, 1, 0.4f) : Colors.White;
    }

    void Registrar(string texto)
    {
        registro.Insert(0, $"D{DiaActual} {HoraTexto(HoraDelDia)}  {texto}");
        if (registro.Count > 14) registro.RemoveAt(registro.Count - 1);
    }

    // =====================================================================
    // Drawing
    // =====================================================================

    public override void _Draw()
    {
        DrawRect(new Rect2(0, 0, 1150, 900), new Color(0.12f, 0.14f, 0.12f));

        Color colorAviso = aviso ? new Color(0.8f, 0.15f, 0.12f) : new Color(0.2f, 0.45f, 0.25f);
        DrawRect(new Rect2(60, 80, 1030, 120), colorAviso);
        Texto(new Vector2(80, 150), aviso ? "AVISO CRÍTICO: comida baja" : "Sin aviso", 34, Colors.White);

        Texto(new Vector2(80, 280), $"Día {DiaActual} · {HoraTexto(HoraDelDia)}", 48, Colors.White);
        string estado = pausa ? (pausaAutomatica ? "PAUSA AUTOMÁTICA" : "PAUSA") : $"Velocidad {velocidad}x";
        Texto(new Vector2(80, 340), estado, 30, pausa ? Colors.Orange : Colors.LightGreen);

        double restanteMs = GuardaActiva ? (guardaHastaReal - tiempoReal) * 1000 : 0;
        double fraccion = guardaMs > 0 ? Math.Clamp(restanteMs / guardaMs, 0, 1) : 0;
        DrawRect(new Rect2(80, 400, 800, 24), new Color(0, 0, 0, 0.5f));
        DrawRect(new Rect2(80, 400, (float)(800 * fraccion), 24), Colors.Yellow);
        Texto(new Vector2(80, 450), GuardaActiva ? $"Guarda: {restanteMs:0} ms" : "Guarda libre", 18, Colors.LightGray);

        Texto(new Vector2(80, 880), "Espacio: pausa/reanudar · 1, 2, 3: velocidad (1x, 10x, 50x) · el ratón no pasa por la guarda", 16, Colors.LightGray);
    }

    void Texto(Vector2 pos, string s, int tam, Color col) =>
        DrawString(fuente, pos, s, HorizontalAlignment.Left, -1, tam, col);

    static string HoraTexto(double h)
    {
        int hh = (int)h;
        int mm = (int)((h - hh) * 60);
        return $"{hh:00}:{mm:00}";
    }

    // =====================================================================
    // UI
    // =====================================================================

    void ConstruirUI()
    {
        var capa = new CanvasLayer();
        AddChild(capa);
        var panel = new PanelContainer { Position = new Vector2(1160, 6), CustomMinimumSize = new Vector2(434, 888) };
        capa.AddChild(panel);
        var vb = new VBoxContainer();
        panel.AddChild(vb);

        vb.AddChild(Titulo("Velocidad"));
        var fila = new HBoxContainer();
        vb.AddChild(fila);
        var bp = new Button { Text = "Pausa" };
        bp.Pressed += () => { if (pausa) Reanudar(); else PausarManual(); };
        fila.AddChild(bp);
        for (int i = 0; i < velocidades.Length; i++)
        {
            int indice = i;
            var b = new Button { Text = $"{velocidades[i]}x" };
            b.Pressed += () => PonerVelocidad(indice);
            fila.AddChild(b);
            botonesVel.Add(b);
        }

        vb.AddChild(Titulo("Aviso crítico"));
        btnAviso = new Button();
        btnAviso.Pressed += () => PonerAviso(!aviso);
        vb.AddChild(btnAviso);
        vb.AddChild(Casilla("Oscilar el aviso cada N horas (sin histéresis)", oscilar, on => oscilar = on));
        (_, lPeriodo) = Deslizador(vb, 1, 24, 1, periodoAvisoHoras, v => periodoAvisoHoras = v);

        vb.AddChild(Titulo("Pausa automática"));
        (_, lGuarda) = Deslizador(vb, 0, 2000, 50, guardaMs, v => guardaMs = v);
        (_, lEnfr) = Deslizador(vb, 0, 15, 1, enfriamientoDias, v => enfriamientoDias = v);

        vb.AddChild(Titulo("Contadores"));
        lblEstado = Etiqueta(15);
        vb.AddChild(lblEstado);
        lblContadores = Etiqueta(13);
        vb.AddChild(lblContadores);

        vb.AddChild(Titulo("Registro (lo más reciente, arriba)"));
        lblRegistro = Etiqueta(12);
        vb.AddChild(lblRegistro);
    }

    static Label Etiqueta(int tamano)
    {
        var l = new Label();
        l.AddThemeFontSizeOverride("font_size", tamano);
        return l;
    }

    static Label Titulo(string s)
    {
        var l = new Label { Text = s };
        l.AddThemeFontSizeOverride("font_size", 15);
        l.Modulate = new Color(1, 0.85f, 0.5f);
        return l;
    }

    static CheckBox Casilla(string s, bool valor, Action<bool> alCambiar)
    {
        var c = new CheckBox { Text = s, ButtonPressed = valor };
        c.Toggled += on => alCambiar(on);
        return c;
    }

    static (HSlider, Label) Deslizador(VBoxContainer vb, double min, double max, double paso, double valor, Action<double> alCambiar)
    {
        var l = new Label();
        l.AddThemeFontSizeOverride("font_size", 13);
        var s = new HSlider { MinValue = min, MaxValue = max, Step = paso, Value = valor, CustomMinimumSize = new Vector2(400, 18) };
        s.ValueChanged += v => alCambiar(v);
        vb.AddChild(l);
        vb.AddChild(s);
        return (s, l);
    }

    void ActualizarTextos()
    {
        lGuarda.Text = $"Guarda tras pausa automática: {guardaMs:0} ms";
        lEnfr.Text = $"Enfriamiento: {enfriamientoDias:0} días de juego (= {enfriamientoDias * DiaRealSeg / 60:0.0} min a 1x)";
        lPeriodo.Text = $"El aviso cambia cada {periodoAvisoHoras:0} h de juego";
        btnAviso.Text = aviso ? "Quitar aviso" : "Poner aviso";
        lblEstado.Text = pausa ? (pausaAutomatica ? "Pausa automática" : "Pausa manual") : $"Velocidad {velocidad}x";
        lblContadores.Text =
            $"Pausas automáticas: {pausasAuto} · Avisos sin pausa: {avisosSinPausa} · Teclas ignoradas por la guarda: {pulsacionesIgnoradas}";
        lblRegistro.Text = string.Join("\n", registro);
    }
}
