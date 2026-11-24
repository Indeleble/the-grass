// PROTOTIPO — NO PARA PRODUCCIÓN
// Pregunta: con trucos de tiempo (noche acelerada, trabajo acelerado, pocos días por estación,
//           edad desacoplada, velocidades altas), ¿se disfruta el día de un colono a 1x y
//           avanzan estaciones y generaciones a velocidad alta?
// Fecha: 2026-11-23
// Everything hand-written, no abstractions on purpose. Do not copy into src/.

using Godot;
using System;
using System.Collections.Generic;

public partial class Main : Node2D
{
    // ---------- time settings (live, from the UI) ----------
    double diaRealSeg = 240;      // real seconds a full day takes at 1x
    int diasPorEstacion = 7;
    bool nocheAcelerada = true;
    bool trabajoAcelerado = false;
    bool edadDesacoplada = false;
    int vidaPorAnio = 4;          // life-years per calendar year when decoupled
    readonly int[] velocidades = { 1, 3, 10, 25, 50 };
    int velocidad = 1;
    bool pausa = false;

    // ---------- clock ----------
    double hora = 5.75;
    int dia = 1;                  // 1..diasPorEstacion
    int estacion = 0;             // 0 primavera, 1 verano, 2 otoño, 3 invierno
    int anio = 1;
    double aniosVidaTotales = 0;
    double aniosCalendarioTotales = 0;
    double segundosJugados = 0;
    static readonly string[] Estaciones = { "Primavera", "Verano", "Otoño", "Invierno" };

    // ---------- world ----------
    static readonly Vector2[] Casas = { new(110, 140), new(110, 280), new(110, 420), new(110, 560) };
    static readonly Vector2 Comedor = new(300, 330);
    static readonly Rect2 Campo = new(470, 90, 330, 250);
    static readonly Vector2 Taller = new(930, 470);
    static readonly Vector2 Charca = new(680, 600);
    static readonly Vector2 Plaza = new(330, 600);
    static readonly Vector2 ArbolPos = new(960, 170);
    double edadArbol = 0;         // life-years since planted
    Vector2[] charcaPoly;
    const float VelocidadAndarPorHora = 1400f; // world px per game hour

    class Colono
    {
        public string Nombre;
        public int Casa;
        public Vector2 Pos;
        public Vector2 Hueco;
        public double Edad;
        public float Retraso;     // personal offset on wake/leisure times (hours)
        public int Ocio;          // 0 charca, 1 plaza, 2 sombra del árbol, 3 visita
        public int CasaVisita;
        public Color Color;
        public string Estado = "";
        public bool Visible = true;
        public bool Nino => Edad < 16;
        public List<string> Diario = new();
    }

    readonly List<Colono> colonos = new();
    int seleccionado = 0;
    readonly Random rng = new(18);

    // ---------- UI ----------
    Label lblReloj;
    Label lblCifras;
    Label lblDiario;
    HSlider sDia, sDias, sVida;
    Label lDia, lDias, lVida;
    readonly List<Button> botonesVel = new();
    Font fuente;

    public override void _Ready()
    {
        fuente = ThemeDB.FallbackFont;
        charcaPoly = new Vector2[32];
        for (int i = 0; i < 32; i++)
        {
            float a = i / 32f * Mathf.Tau;
            charcaPoly[i] = Charca + new Vector2(Mathf.Cos(a) * 110, Mathf.Sin(a) * 55);
        }

        string[] nombres = { "Aina", "Bruno", "Carmela", "Darío", "Elena", "Fermín", "Gala" };
        Color[] colores = { new(0.95f, 0.45f, 0.35f), new(0.35f, 0.6f, 0.95f), new(0.95f, 0.8f, 0.3f), new(0.55f, 0.85f, 0.45f), new(0.85f, 0.5f, 0.9f), new(0.4f, 0.85f, 0.85f), new(0.95f, 0.6f, 0.75f) };
        for (int i = 0; i < nombres.Length; i++)
        {
            colonos.Add(new Colono
            {
                Nombre = nombres[i],
                Casa = i % 4,
                Pos = Casas[i % 4],
                Hueco = new Vector2(rng.Next(-30, 31), rng.Next(-22, 23)),
                Edad = rng.Next(18, 46),
                Retraso = (float)(rng.NextDouble() - 0.5),
                Color = colores[i],
            });
        }
        colonos.Add(new Colono
        {
            Nombre = "Iris (niña)",
            Casa = 0,
            Pos = Casas[0],
            Hueco = new Vector2(10, 12),
            Edad = 4,
            Retraso = 0.3f,
            Color = new Color(1f, 1f, 1f),
        });
        foreach (var c in colonos) ElegirOcio(c);

        ConstruirUI();
        AplicarPreset(4, 7);
    }

    // =====================================================================
    // Time
    // =====================================================================

    // Relative weight of each half-hour of the day: how much real time it gets.
    double Peso(double h)
    {
        if (nocheAcelerada && (h >= 22 || h < 6)) return 0.06;
        if (trabajoAcelerado && ((h >= 7.5 && h < 12) || (h >= 13.5 && h < 17))) return 0.3;
        return 1;
    }

    double SumaPesos()
    {
        double w = 0;
        for (int i = 0; i < 48; i++) w += Peso(i * 0.5 + 0.25) * 0.5;
        return w;
    }

    double SegundosPorHora(double h) => diaRealSeg * Peso(h) / SumaPesos();

    double FactorVida => edadDesacoplada ? vidaPorAnio : 1;

    // Advances the clock by real seconds already multiplied by speed. Returns game hours advanced.
    double Avanzar(double segReales)
    {
        double horasTotales = 0;
        int guarda = 0;
        while (segReales > 1e-9 && guarda++ < 20000)
        {
            double finTramo = Math.Floor(hora * 2) / 2 + 0.5;
            double sph = SegundosPorHora(hora + 1e-6);
            double horasTramo = finTramo - hora;
            double segTramo = horasTramo * sph;
            double dh;
            if (segReales >= segTramo) { dh = horasTramo; segReales -= segTramo; }
            else { dh = segReales / sph; segReales = 0; }

            hora += dh;
            horasTotales += dh;
            double anios = dh / 24.0 / (4.0 * diasPorEstacion);
            aniosCalendarioTotales += anios;
            aniosVidaTotales += anios * FactorVida;
            edadArbol += anios * FactorVida;
            foreach (var c in colonos) c.Edad += anios * FactorVida;

            if (hora >= 24 - 1e-9) { hora = 0; NuevoDia(); }
        }
        return horasTotales;
    }

    void NuevoDia()
    {
        dia++;
        if (dia > diasPorEstacion)
        {
            dia = 1;
            estacion++;
            if (estacion > 3) { estacion = 0; anio++; }
        }
        foreach (var c in colonos) { ElegirOcio(c); c.Diario.Clear(); }
    }

    void ElegirOcio(Colono c)
    {
        c.Ocio = rng.Next(4);
        c.CasaVisita = (c.Casa + 1 + rng.Next(3)) % 4;
    }

    double ProgresoEstacion => (dia - 1 + hora / 24.0) / diasPorEstacion;

    // =====================================================================
    // Colonists' day
    // =====================================================================

    (string actividad, Vector2 destino, bool visible) Plan(Colono c)
    {
        double h = hora;
        double r = c.Retraso;
        Vector2 casa = Casas[c.Casa];

        if (h >= 22 || h < 6 + r) return ("Durmiendo", casa, false);
        if (h < 6.5 + r) return ("Sale de casa", casa + new Vector2(28, 0), true);
        if (h >= 12 && h < 13) return ("Comiendo", Comedor + c.Hueco, true);
        if (h >= 20 && h < 21) return ("Cenando", Comedor + c.Hueco, true);
        if (h >= 21) return ("En casa", casa + new Vector2(28, 0), true);

        if (h >= 17 + r * 0.5)
        {
            return c.Ocio switch
            {
                0 => ("Ocio: charca", Charca + new Vector2(c.Hueco.X * 3, -60 + c.Hueco.Y * 0.4f), true),
                1 => ("Ocio: plaza", Plaza + c.Hueco, true),
                2 => ("Ocio: sombra del árbol", ArbolPos + new Vector2(c.Hueco.X, 50 + c.Hueco.Y * 0.5f), true),
                _ => ($"Visita casa {c.CasaVisita + 1}", Casas[c.CasaVisita] + new Vector2(30, c.Hueco.Y * 0.5f), true),
            };
        }

        if (c.Nino)
        {
            if (h < 12) return ("Juega en la plaza", Plaza + c.Hueco, true);
            return ("Aprende junto a los mayores", LugarTrabajo(c).destino + new Vector2(-40, 30), true);
        }
        var t = LugarTrabajo(c);
        return (t.actividad, t.destino, true);
    }

    (string actividad, Vector2 destino) LugarTrabajo(Colono c)
    {
        Vector2 enCampo = Campo.GetCenter() + new Vector2(c.Hueco.X * 4, c.Hueco.Y * 4);
        Vector2 enTaller = Taller + c.Hueco;
        double p = ProgresoEstacion;
        return estacion switch
        {
            0 => ("Siembra y escarda", enCampo),
            1 => ("Riega el campo", enCampo),
            2 => p < 0.4 ? ("Cosecha", enCampo) : ("Leña en el taller", enTaller),
            _ => ("Repara en el taller", enTaller),
        };
    }

    void ActualizarColonos(double horas)
    {
        foreach (var c in colonos)
        {
            var (actividad, destino, visible) = Plan(c);
            Vector2 d = destino - c.Pos;
            float paso = (float)(horas * VelocidadAndarPorHora);
            string estado;
            if (d.Length() <= paso || d.Length() < 2f)
            {
                c.Pos = destino;
                estado = actividad;
                c.Visible = visible;
            }
            else
            {
                c.Pos += d.Normalized() * paso;
                estado = actividad == "Durmiendo" ? "Vuelve a casa" : "Camino: " + actividad.ToLower();
                c.Visible = true;
            }
            if (estado != c.Estado)
            {
                c.Estado = estado;
                c.Diario.Add($"{HoraTexto(hora)}  {estado}");
                if (c.Diario.Count > 16) c.Diario.RemoveAt(0);
            }
        }
    }

    // =====================================================================
    // Loop
    // =====================================================================

    public override void _Process(double delta)
    {
        if (!pausa)
        {
            segundosJugados += delta;
            double horas = Avanzar(delta * velocidad);
            ActualizarColonos(horas);
        }
        ActualizarTextos();
        QueueRedraw();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey k && k.Pressed && !k.Echo)
        {
            if (k.Keycode == Key.Space) pausa = !pausa;
            else if (k.Keycode == Key.Tab) seleccionado = (seleccionado + 1) % colonos.Count;
            else if (k.Keycode >= Key.Key1 && k.Keycode <= Key.Key5) PonerVelocidad(velocidades[k.Keycode - Key.Key1]);
        }
        if (e is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
        {
            for (int i = 0; i < colonos.Count; i++)
                if (colonos[i].Visible && colonos[i].Pos.DistanceTo(mb.Position) < 16) seleccionado = i;
        }
    }

    void PonerVelocidad(int v)
    {
        velocidad = v;
        pausa = false;
        for (int i = 0; i < botonesVel.Count; i++)
            botonesVel[i].Modulate = velocidades[i] == v ? new Color(1, 1, 0.4f) : Colors.White;
    }

    // =====================================================================
    // Drawing
    // =====================================================================

    Color ColorSuelo()
    {
        Color[] c = { new(0.62f, 0.6f, 0.38f), new(0.78f, 0.62f, 0.38f), new(0.66f, 0.48f, 0.3f), new(0.5f, 0.47f, 0.43f) };
        Color a = c[estacion], b = c[(estacion + 1) % 4];
        float t = (float)Math.Max(0, (ProgresoEstacion - 0.75) / 0.25);
        return a.Lerp(b, t);
    }

    Color ColorCampo()
    {
        double p = ProgresoEstacion;
        Color tierra = new(0.42f, 0.3f, 0.2f), verde = new(0.3f, 0.6f, 0.25f), oro = new(0.85f, 0.72f, 0.3f), rastrojo = new(0.6f, 0.5f, 0.32f);
        return estacion switch
        {
            0 => tierra.Lerp(verde, (float)p),
            1 => verde.Lerp(oro, (float)p),
            2 => p < 0.4 ? oro.Lerp(rastrojo, (float)(p / 0.4)) : rastrojo,
            _ => rastrojo.Lerp(tierra, (float)p),
        };
    }

    float Luz()
    {
        double h = hora;
        if (h >= 7 && h < 19) return 1f;
        if (h >= 5 && h < 7) return (float)Mathf.Lerp(0.25, 1.0, (h - 5) / 2);
        if (h >= 19 && h < 21) return (float)Mathf.Lerp(1.0, 0.25, (h - 19) / 2);
        return 0.25f;
    }

    public override void _Draw()
    {
        var mundo = new Rect2(0, 0, 1150, 900);
        DrawRect(mundo, ColorSuelo());

        // field
        DrawRect(Campo, ColorCampo());
        for (float y = Campo.Position.Y + 12; y < Campo.End.Y; y += 18)
            DrawLine(new Vector2(Campo.Position.X, y), new Vector2(Campo.End.X, y), new Color(0, 0, 0, 0.12f), 2);
        Texto(Campo.Position + new Vector2(4, -6), "Campo", 13, Colors.Black);

        // pond
        DrawColoredPolygon(charcaPoly, new Color(0.25f, 0.45f, 0.7f));
        Texto(Charca + new Vector2(-24, 6), "Charca", 13, Colors.White);

        // plaza, comedor, taller
        DrawCircle(Plaza, 55, new Color(0.75f, 0.7f, 0.6f));
        Texto(Plaza + new Vector2(-20, -60), "Plaza", 13, Colors.Black);
        DrawRect(new Rect2(Comedor - new Vector2(55, 40), new Vector2(110, 80)), new Color(0.55f, 0.35f, 0.25f));
        Texto(Comedor + new Vector2(-30, -46), "Comedor", 13, Colors.Black);
        DrawRect(new Rect2(Taller - new Vector2(50, 35), new Vector2(100, 70)), new Color(0.4f, 0.4f, 0.45f));
        Texto(Taller + new Vector2(-22, -42), "Taller", 13, Colors.Black);

        for (int i = 0; i < Casas.Length; i++)
        {
            DrawRect(new Rect2(Casas[i] - new Vector2(28, 24), new Vector2(56, 48)), new Color(0.7f, 0.5f, 0.35f));
            Texto(Casas[i] + new Vector2(-22, -30), $"Casa {i + 1}", 12, Colors.Black);
            int dormidos = 0;
            foreach (var c in colonos) if (!c.Visible && c.Casa == i) dormidos++;
            if (dormidos > 0) Texto(Casas[i] + new Vector2(-10, 6), new string('z', dormidos), 14, Colors.White);
        }

        // tree: grows over life-years, mature at 20
        float madurez = (float)Math.Min(1, edadArbol / 20.0);
        DrawRect(new Rect2(ArbolPos + new Vector2(-3, 0), new Vector2(6, 10 + 30 * madurez)), new Color(0.35f, 0.22f, 0.12f));
        DrawCircle(ArbolPos, 6 + 44 * madurez, new Color(0.2f, 0.45f, 0.2f, 0.9f));
        Texto(ArbolPos + new Vector2(-40, -60), $"Árbol {edadArbol:0.0} años", 12, Colors.Black);

        // night overlay
        DrawRect(mundo, new Color(0.02f, 0.03f, 0.12f, (1 - Luz()) * 0.75f));

        // colonists on top, readable at night
        for (int i = 0; i < colonos.Count; i++)
        {
            var c = colonos[i];
            if (!c.Visible) continue;
            float radio = c.Nino ? 5 + (float)(c.Edad / 16.0) * 4 : 9;
            float bob = c.Estado.StartsWith("Camino") || c.Estado.StartsWith("Vuelve") ? Mathf.Sin((float)(hora * 40 + i)) * 2 : 0;
            Vector2 p = c.Pos + new Vector2(0, bob);
            if (i == seleccionado) DrawArc(p, radio + 6, 0, Mathf.Tau, 24, Colors.Yellow, 2);
            DrawCircle(p, radio, c.Color);
            DrawArc(p, radio, 0, Mathf.Tau, 16, Colors.Black, 1);
            string nombre = c.Nino ? c.Nombre : c.Nombre;
            Texto(p + new Vector2(-30, -radio - 16), $"{nombre} ({(int)c.Edad})", 11, Colors.White);
            Texto(p + new Vector2(-30, -radio - 4), c.Estado, 10, new Color(1, 1, 0.75f));
        }

        // big clock
        DrawRect(new Rect2(0, 820, 1150, 80), new Color(0, 0, 0, 0.6f));
        Texto(new Vector2(16, 858), $"Año {anio} · {Estaciones[estacion]} · día {dia}/{diasPorEstacion} · {HoraTexto(hora)}", 26, Colors.White);
        Texto(new Vector2(16, 888), pausa ? "PAUSA" : $"Velocidad {velocidad}x", 18, pausa ? Colors.Orange : Colors.LightGreen);
        Texto(new Vector2(700, 888), "Espacio: pausa · 1-5: velocidad · Tab o clic: elegir colono", 13, Colors.LightGray);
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
        var filaVel = new HBoxContainer();
        vb.AddChild(filaVel);
        var bp = new Button { Text = "Pausa" };
        bp.Pressed += () => pausa = !pausa;
        filaVel.AddChild(bp);
        foreach (int v in velocidades)
        {
            var b = new Button { Text = $"{v}x" };
            int vv = v;
            b.Pressed += () => PonerVelocidad(vv);
            filaVel.AddChild(b);
            botonesVel.Add(b);
        }

        vb.AddChild(Titulo("Combinaciones (día a 1x × días por estación)"));
        var filaPre = new HBoxContainer();
        vb.AddChild(filaPre);
        foreach (var (m, d) in new[] { (2.0, 12), (4.0, 7), (6.0, 5), (8.0, 3) })
        {
            var b = new Button { Text = $"{m:0} min × {d} d" };
            b.Pressed += () => AplicarPreset(m, d);
            filaPre.AddChild(b);
        }

        (sDia, lDia) = Deslizador(vb, 1, 10, 0.5, 4, v => diaRealSeg = v * 60);
        (sDias, lDias) = Deslizador(vb, 2, 90, 1, 7, v => { diasPorEstacion = (int)v; if (dia > diasPorEstacion) dia = diasPorEstacion; });

        vb.AddChild(Titulo("Trucos"));
        vb.AddChild(Casilla("Noche acelerada (22–6 h pasa casi sin verse)", nocheAcelerada, on => nocheAcelerada = on));
        vb.AddChild(Casilla("Trabajo acelerado (tramos de trabajo más rápidos)", trabajoAcelerado, on => trabajoAcelerado = on));
        vb.AddChild(Casilla("Edad desacoplada del calendario", edadDesacoplada, on => edadDesacoplada = on));
        (sVida, lVida) = Deslizador(vb, 1, 12, 1, vidaPorAnio, v => vidaPorAnio = (int)v);

        lblCifras = new Label();
        lblCifras.AddThemeFontSizeOverride("font_size", 13);
        vb.AddChild(lblCifras);

        vb.AddChild(Titulo("Colono seleccionado: su día"));
        lblReloj = new Label();
        lblReloj.AddThemeFontSizeOverride("font_size", 13);
        vb.AddChild(lblReloj);
        lblDiario = new Label();
        lblDiario.AddThemeFontSizeOverride("font_size", 12);
        vb.AddChild(lblDiario);

        PonerVelocidad(1);
    }

    void AplicarPreset(double minutos, int dias)
    {
        sDia.Value = minutos;
        sDias.Value = dias;
        diaRealSeg = minutos * 60;
        diasPorEstacion = dias;
        if (dia > diasPorEstacion) dia = diasPorEstacion;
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
        lDia.Text = $"Duración del día a 1x: {diaRealSeg / 60:0.0} min";
        lDias.Text = $"Días por estación: {diasPorEstacion}   (año = {diasPorEstacion * 4} días)";
        lVida.Text = edadDesacoplada
            ? $"Años de vida por año de calendario: {vidaPorAnio}"
            : "Años de vida por año de calendario: 1 (activa la casilla para cambiarlo)";

        double W = SumaPesos();
        double despierto = 0, noche = 0, trabajo = 0;
        for (int i = 0; i < 48; i++)
        {
            double h = i * 0.5 + 0.25;
            double s = diaRealSeg * Peso(h) * 0.5 / W;
            if (h >= 22 || h < 6) noche += s;
            else despierto += s;
            if ((h >= 7.5 && h < 12) || (h >= 13.5 && h < 17)) trabajo += s;
        }
        double estacionSeg = diaRealSeg * diasPorEstacion;
        double anioSeg = estacionSeg * 4;
        double aniosCalAdulto = 16.0 / FactorVida;
        double aniosCalArbol = 20.0 / FactorVida;
        double aniosCalVida = 55.0 / FactorVida;

        string fila(string nombre, double seg1x) =>
            $"{nombre,-22} 1x {Fmt(seg1x),8} · 10x {Fmt(seg1x / 10),8} · 50x {Fmt(seg1x / 50),8}\n";

        lblCifras.Text =
            $"Día a 1x: despierto {Fmt(despierto)} (trabajo {Fmt(trabajo)}), noche {Fmt(noche)}\n" +
            $"Una hora de juego ahora dura {Fmt(SegundosPorHora(hora + 1e-6))} a 1x\n" +
            fila("Estación", estacionSeg) +
            fila("Año", anioSeg) +
            fila($"Niño→adulto ({aniosCalAdulto:0.#} años cal.)", aniosCalAdulto * anioSeg) +
            fila($"Árbol maduro ({aniosCalArbol:0.#} a. cal.)", aniosCalArbol * anioSeg) +
            fila($"Vida de 55 ({aniosCalVida:0.#} a. cal.)", aniosCalVida * anioSeg) +
            $"\nJugado: {Fmt(segundosJugados)} reales · {aniosCalendarioTotales:0.00} años de calendario · {aniosVidaTotales:0.00} años de vida";

        var c = colonos[seleccionado];
        lblReloj.Text = $"{c.Nombre}, {c.Edad:0.0} años{(c.Nino ? " (adulta a los 16)" : "")}\nAhora: {c.Estado}";
        lblDiario.Text = string.Join("\n", c.Diario);
    }

    static string Fmt(double s)
    {
        if (s < 60) return $"{s:0.0} s";
        if (s < 3600) return $"{(int)(s / 60)} min {(int)(s % 60):00} s";
        return $"{s / 3600:0.0} h";
    }
}
