// PROTOTIPO — NO PARA PRODUCCIÓN
// Pregunta: ¿se puede seguir el día de un colono a 1x y que lo que hace cuente
// como los días de simulación que pasan (k = factor_calendario), sin que se vea raro?
// Fecha: 2026-11-30
using System;
using System.Collections.Generic;
using Godot;

public partial class Main : Node2D
{
    // --- Time (partida/tiempo, approved values) ---
    const double K = 1461.0 / 240.0;             // factor_calendario with 15 days/season
    const double PesoNoche = 0.06, PesoTrabajo = 0.6;
    const double SumaPonderada = 13.28;           // F1 example: 8*0.06 + 8*0.6 + 8*1
    static readonly double[] DuracionesDia = { 240, 600, 900 };
    static readonly int[] Velocidades = { 1, 2, 5 };

    // --- Colonist / work (spec figures) ---
    const double VelocidadAndar = 1.5;            // m/s (colonos/transporte F1)
    const double HorasTala = 1.0;                 // horas_retirar_planta
    const double MaderaPorArbol = 0.6;            // m3: 0.4 wood + 0.2 firewood, adult poplar (vegetacion F11)
    const double RacionKg = 0.5;                  // 1.5 kg/day in 3 meals (necesidades F6)

    const float PxPorM = 4f;
    enum Opcion { A, B, C }
    enum Fase { Dormir, Comer, Ocio, IrATalar, Talar, Acarrear, VolverACasa }

    class Arbol { public Vector2 Pos; public bool Talado; public double TaladoEn = -1; public bool EnLote; }

    Opcion _opcion = Opcion.C;
    int _iVel = 0, _iDia = 0;
    bool _pausa;

    // State
    double _tMundo;                                // world seconds since 00:00 of day 1
    const double Inicio = 6 * 3600;
    readonly List<Arbol> _arboles = new();
    Vector2 _casa = new(40, 112), _pila = new(70, 112);
    Vector2 _pos;
    Fase _fase;
    Arbol _objetivo;
    double _progresoTala;                          // hours of work done on current tree
    int _arbolesEnFardo;
    double _acumulador;                            // rational accumulator of k per act
    int _arbolesContados;                          // trees accounted by the accumulator
    int _taladosVisibles, _taladosEnLote;
    double _maderaEnPila, _comidaKg;
    int _ultimaComidaHora = -1;
    string _ultimoEvento = "";
    Label _hud;

    // Capture mode
    string _captura; int _framesCaptura;

    public override void _Ready()
    {
        _hud = new Label { Position = new Vector2(10, 8) };
        _hud.AddThemeFontSizeOverride("font_size", 18);
        _hud.AddThemeColorOverride("font_color", Colors.White);
        _hud.AddThemeColorOverride("font_outline_color", Colors.Black);
        _hud.AddThemeConstantOverride("outline_size", 6);
        var capa = new CanvasLayer(); capa.AddChild(_hud); AddChild(capa);

        double saltarHoras = 0;
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            var kv = arg.TrimStart('-').Split('=');
            if (kv.Length != 2) continue;
            switch (kv[0])
            {
                case "opcion": _opcion = Enum.Parse<Opcion>(kv[1].ToUpperInvariant()); break;
                case "vel": _iVel = Array.IndexOf(Velocidades, int.Parse(kv[1])); break;
                case "dia": _iDia = Array.IndexOf(DuracionesDia, double.Parse(kv[1])); break;
                case "horas": saltarHoras = double.Parse(kv[1], System.Globalization.CultureInfo.InvariantCulture); break;
                case "captura": _captura = kv[1]; break;
            }
        }
        if (_iVel < 0) _iVel = 0;
        if (_iDia < 0) _iDia = 0;
        Reiniciar();
        for (double h = 0; h < saltarHoras * 3600; h += 10) Avanzar(10);
    }

    void Reiniciar()
    {
        var rng = new RandomNumberGenerator { Seed = 42 };
        _arboles.Clear();
        for (int i = 0; i < 260; i++)
            _arboles.Add(new Arbol { Pos = new Vector2(rng.RandfRange(230, 390), rng.RandfRange(20, 205)) });
        _tMundo = Inicio; _pos = _casa; _fase = Fase.Comer; _objetivo = null;
        _progresoTala = 0; _arbolesEnFardo = 0; _acumulador = 0; _arbolesContados = 0;
        _taladosVisibles = 0; _taladosEnLote = 0; _maderaEnPila = 0; _comidaKg = 0;
        _ultimaComidaHora = -1; _ultimoEvento = "";
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k) return;
        switch (k.Keycode)
        {
            case Key.A: _opcion = Opcion.A; Reiniciar(); break;
            case Key.B: _opcion = Opcion.B; Reiniciar(); break;
            case Key.C: _opcion = Opcion.C; Reiniciar(); break;
            case Key.Key1: _iVel = 0; break;
            case Key.Key2: _iVel = 1; break;
            case Key.Key5: _iVel = 2; break;
            case Key.D: _iDia = (_iDia + 1) % DuracionesDia.Length; break;
            case Key.Space: _pausa = !_pausa; break;
            case Key.R: Reiniciar(); break;
        }
    }

    // F1 of partida/tiempo: real seconds per world hour.
    double SegRealesPorHora(double hora)
    {
        double dia = DuracionesDia[_iDia]; int v = Velocidades[_iVel];
        if (v != 1) return dia / (24.0 * v);
        double peso = (hora >= 22 || hora < 6) ? PesoNoche
            : ((hora >= 7.5 && hora < 12) || (hora >= 13.5 && hora < 17)) ? PesoTrabajo : 1.0;
        return dia * peso / SumaPonderada;
    }

    double Hora => (_tMundo % 86400) / 3600.0;
    double FactorActividad => _opcion == Opcion.A ? 1.0 : K;

    public override void _Process(double delta)
    {
        if (!_pausa)
        {
            double realRestante = delta;
            while (realRestante > 1e-9)
            {
                double mundoPorReal = 3600.0 / SegRealesPorHora(Hora);
                double dtMundo = Math.Min(10.0, realRestante * mundoPorReal);
                Avanzar(dtMundo);
                realRestante -= dtMundo / mundoPorReal;
            }
        }
        ActualizarHud();
        QueueRedraw();

        if (_captura != null && ++_framesCaptura == 5)
        {
            GetViewport().GetTexture().GetImage().SavePng(_captura);
            GetTree().Quit();
        }
    }

    bool EsHoraDeTrabajo(double h) => (h >= 7.5 && h < 12) || (h >= 13.5 && h < 17);

    void Avanzar(double dt)
    {
        _tMundo += dt;
        double h = Hora;
        int horaEntera = (int)h;

        // Meals at 6, 12 and 19: the ration taken from stock scales by the activity factor.
        if ((horaEntera == 6 || horaEntera == 12 || horaEntera == 19) && _ultimaComidaHora != horaEntera)
        {
            _ultimaComidaHora = horaEntera;
            _comidaKg += RacionKg * FactorActividad;
        }

        bool trabajo = EsHoraDeTrabajo(h) || (h >= 7 && h < 7.5) || (h >= 13 && h < 13.5);
        if (trabajo) PasoTrabajo(dt, EsHoraDeTrabajo(h));
        else PasoCasa(dt, h);
    }

    void PasoCasa(double dt, double h)
    {
        // Leaving work: deliver any bundle first, then go home.
        if (_arbolesEnFardo > 0) { Andar(_pila, dt, () => Descargar()); _fase = Fase.Acarrear; return; }
        if (_pos.DistanceTo(_casa) > 0.6f) { _fase = Fase.VolverACasa; Andar(_casa, dt, null); return; }
        _fase = (h >= 22 || h < 6) ? Fase.Dormir : (h < 7 || (h >= 12 && h < 13) || (h >= 19 && h < 20)) ? Fase.Comer : Fase.Ocio;
    }

    void PasoTrabajo(double dt, bool puedeTalar)
    {
        if (_arbolesEnFardo >= TamanoFardo()) { _fase = Fase.Acarrear; Andar(_pila, dt, () => Descargar()); return; }
        _objetivo ??= ArbolMasCercano(_pila);
        if (_objetivo == null) { _fase = Fase.Ocio; return; }
        if (_pos.DistanceTo(_objetivo.Pos) > 2.6f) { _fase = Fase.IrATalar; Andar(_objetivo.Pos, dt, null, 2.5f); return; }
        if (!puedeTalar) return;
        _fase = Fase.Talar;
        double horasPorArbol = _opcion == Opcion.C ? HorasTala / K : HorasTala;
        _progresoTala += dt / 3600.0;
        if (_progresoTala >= horasPorArbol) { _progresoTala = 0; Talar(_objetivo); _objetivo = null; }
    }

    // A: one tree per trip. B: one act carries k trees (batched). C: chop trees one by one until the bundle holds k.
    int TamanoFardo()
    {
        if (_opcion == Opcion.A) return 1;
        if (_opcion == Opcion.B) return 1; // the single act already loads k trees
        return Math.Max(1, (int)Math.Floor(_acumuladorFardoObjetivo) - _arbolesEntregadosC);
    }
    double _acumuladorFardoObjetivo = K; int _arbolesEntregadosC;

    void Talar(Arbol a)
    {
        a.Talado = true; a.TaladoEn = _tMundo; _taladosVisibles++;
        int arboles = 1;
        if (_opcion == Opcion.B)
        {
            _acumulador += K;
            int total = (int)Math.Floor(_acumulador);
            int extra = total - _arbolesContados - 1;
            for (int i = 0; i < extra; i++)
            {
                var vecino = ArbolMasCercano(a.Pos);
                if (vecino == null) break;
                vecino.Talado = true; vecino.EnLote = true; vecino.TaladoEn = _tMundo; _taladosEnLote++; arboles++;
            }
            _arbolesContados = total;
            _ultimoEvento = $"Tala vista: 1 árbol, caen {arboles} (lote)";
            _arbolesEnFardo = arboles;
            return;
        }
        _arbolesEnFardo += arboles;
        _ultimoEvento = _opcion == Opcion.C ? $"Tala: árbol {_arbolesEnFardo} de {TamanoFardoTotal()} del fardo" : "Tala: 1 árbol";
    }

    int TamanoFardoTotal() => _opcion == Opcion.C ? (int)Math.Floor(_acumuladorFardoObjetivo) - _arbolesEntregadosC : 1;

    void Descargar()
    {
        _maderaEnPila += _arbolesEnFardo * MaderaPorArbol;
        if (_opcion == Opcion.C)
        {
            // A partial bundle (end of shift) leaves the rest for the next one.
            _arbolesEntregadosC += _arbolesEnFardo;
            while (Math.Floor(_acumuladorFardoObjetivo) - _arbolesEntregadosC <= 0) _acumuladorFardoObjetivo += K;
        }
        _ultimoEvento = $"Descarga: {_arbolesEnFardo * MaderaPorArbol:0.00} m³ en la pila";
        _arbolesEnFardo = 0;
    }

    Arbol ArbolMasCercano(Vector2 desde)
    {
        Arbol mejor = null; float d = float.MaxValue;
        foreach (var a in _arboles)
            if (!a.Talado && a != _objetivo) { float dd = a.Pos.DistanceSquaredTo(desde); if (dd < d) { d = dd; mejor = a; } }
        return mejor;
    }

    void Andar(Vector2 destino, double dt, Action alLlegar, float margen = 0.5f)
    {
        float paso = (float)(VelocidadAndar * dt);
        float dist = _pos.DistanceTo(destino);
        if (dist - margen <= paso) { _pos = _pos + (destino - _pos).LimitLength(Math.Max(0, dist - margen)); alLlegar?.Invoke(); }
        else _pos += (destino - _pos).Normalized() * paso;
    }

    void ActualizarHud()
    {
        double diasJuego = (_tMundo - Inicio) / 86400.0;
        double diasNaturales = diasJuego * K;
        string nombre = _opcion switch
        {
            Opcion.A => "A · Día literal (actividad ×1, naturaleza ×k)",
            Opcion.B => "B · Día tipo: efectos en lote (×k)",
            _ => "C · Trabajo a ritmo k (cada árbol se ve)",
        };
        double h = Hora; int hh = (int)h; int mm = (int)((h - hh) * 60);
        double maderaPorDiaNatural = diasNaturales > 0 ? _maderaEnPila / diasNaturales : 0;
        _hud.Text =
            $"{nombre}\n" +
            $"Velocidad {Velocidades[_iVel]}x · día de {DuracionesDia[_iDia]:0} s reales{(_pausa ? " · PAUSA" : "")}\n" +
            $"Día de juego {(int)diasJuego + 1}, {hh:00}:{mm:00} · {TextoFase()}\n" +
            $"Días de simulación (naturales, k = {K:0.0000}): {diasNaturales:0.0}\n" +
            $"Madera real acumulada en la pila: {_maderaEnPila:0.00} m³  ({maderaPorDiaNatural:0.00} m³ por día natural)\n" +
            $"Árboles talados: {_taladosVisibles} vistos + {_taladosEnLote} en lote · fardo: {_arbolesEnFardo}\n" +
            $"Comida retirada: {_comidaKg:0.0} kg ({(diasNaturales > 0 ? _comidaKg / diasNaturales : 0):0.00} kg por día natural; real 1,5)\n" +
            $"{_ultimoEvento}\n" +
            "[A/B/C] opción  [1/2/5] velocidad  [D] duración del día  [Espacio] pausa  [R] reiniciar";
    }

    string TextoFase() => _fase switch
    {
        Fase.Dormir => "duerme", Fase.Comer => "come", Fase.Ocio => "tiempo libre",
        Fase.IrATalar => "va al árbol", Fase.Talar => "tala", Fase.Acarrear => "acarrea a la pila",
        _ => "vuelve a casa",
    };

    Vector2 P(Vector2 m) => m * PxPorM;

    public override void _Draw()
    {
        DrawRect(new Rect2(0, 0, 1600, 900), new Color(0.42f, 0.5f, 0.3f));
        DrawLine(P(_casa), P(new Vector2(230, 112)), new Color(0.55f, 0.45f, 0.3f), 10);
        double ahora = _tMundo;
        foreach (var a in _arboles)
        {
            if (!a.Talado) DrawCircle(P(a.Pos), 12, new Color(0.15f, 0.35f, 0.15f));
            else
            {
                // A freshly batched tree flashes red for 1 world hour so the batch is visible.
                bool reciente = a.EnLote && ahora - a.TaladoEn < 3600;
                DrawCircle(P(a.Pos), 5, reciente ? new Color(0.9f, 0.2f, 0.15f) : new Color(0.45f, 0.3f, 0.15f));
            }
        }
        if (_objetivo != null) DrawArc(P(_objetivo.Pos), 15, 0, Mathf.Tau, 24, Colors.Yellow, 2);
        DrawRect(new Rect2(P(_casa) - new Vector2(28, 28), new Vector2(56, 56)), new Color(0.6f, 0.35f, 0.25f));
        float lado = 10 + (float)Math.Sqrt(_maderaEnPila) * 12;
        DrawRect(new Rect2(P(_pila) - new Vector2(lado / 2, lado / 2), new Vector2(lado, lado)), new Color(0.7f, 0.55f, 0.3f));
        DrawCircle(P(_pos), 10, new Color(1f, 0.6f, 0.1f));
        if (_arbolesEnFardo > 0)
        {
            float f = 6 + _arbolesEnFardo * 3;
            DrawRect(new Rect2(P(_pos) + new Vector2(8, -f), new Vector2(f, f)), new Color(0.75f, 0.55f, 0.25f));
        }
        double h = Hora;
        float noche = (float)(h >= 21 || h < 6 ? 0.45 : h < 7 ? 0.45 * (7 - h) : h > 20 ? 0.45 * (h - 20) : 0);
        if (noche > 0) DrawRect(new Rect2(0, 0, 1600, 900), new Color(0.02f, 0.03f, 0.12f, noche));
    }
}
