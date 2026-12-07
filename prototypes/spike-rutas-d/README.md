# SPIKE — NO PARA PRODUCCIÓN: ocio elegido cerca de donde está el colono (SP-6d)

Prototipo desechable de `docs/30-investigacion/spike-rutas-d.md`. Nunca entra en `src/`. C# puro (.NET 8), sin Godot ni NuGet. Base: el prototipo de SP-6c (`prototypes/spike-rutas-c/`, que viene de SP-6b; base v1.1, ver `BASE-VERSION.txt`), copiado **sin los campos de casa**.

## Reproducir
Con la máquina inactiva y desde el propio worktree:

```
powershell -NoProfile -File prototypes\spike-rutas-d\scripts\medir-rutas-d.ps1
```

- `-Parte barrido | turno | hilos | datos | escala` lanza solo una parte; sin `-Parte`, todas (≈ 40 min en el portátil i7-13700HX). `escala` elige el mejor par (R, N) leyendo los resultados de `barrido` (regla de la ficha).
- Compila en Release y lanza cada configuración en su propio proceso (día de calentamiento + 3 pasadas); cada resultado va a `resultados/<nombre>.txt`.
- **Es reanudable:** salta toda configuración que ya tenga su fichero. Para repetir una, borra su fichero.

Comando suelto: `dotnet prototypes\spike-rutas-d\sim\bin\Release\net8.0\Banco.dll rutasb-dia --hilos 4 --r leisure_pick=1,leisure_radius_m=200,leisure_candidates=4 --modo estimate --dilate 2 --set tec_cauce_modo=1 --out <fichero>` (`--pasadas`, `--sin-cambios`, `--hilos-campo` como en SP-6b).

Parámetros nuevos de `--r` (en `sim/rutas.params.json`): `leisure_pick` (1 `nearest`: los N puntos de paseo más cercanos por el índice por trozo; 0 `ring`: F3 con el ancla en la posición), `leisure_radius_m` (R), `leisure_candidates` (N), `leisure_rmin_m` (30), `leisure_bound_factor` (1,5: disco de la ruta acotada), `leisure_retries_max` (2), `leisure_legs_max` (4), `puesto_dispersion_m` (40), `colonos`, `shift_stagger_steps` y `leisure_stagger_steps` (15; 1 = sin desfase).

## Qué cambia respecto a SP-6c
- `sim/Router2.cs`: sin ranuras de campo de casa. Ocio dinámico (`LeisureStep`, `Choose`, `LeisureAnswer`): puntos de paseo por trozo de 32 m, elección `nearest` o `ring` con azar por clave, tramo a la cola como ruta acotada (`SearchBounded`: pasillo recortado al disco de 1,5·R y, si no, A* dentro del disco), rechazo con reintento y vuelta. Estado del ocio en `St` (hash y clon). Ventanas de frontera de R23. El pasillo ya no se calcula en la fase 1 (ADR-0014 D8 adoptado). Clave de caché con marca de ruta acotada.
- `sim/Colony.cs`: sin tramos de ocio pregenerados; posición de trabajo dispersa a ≤ 40 m de la puerta del puesto; posición de cada colono al empezar el ocio.
- `sim/Bench2.cs`: métricas de SP-6d (p99 normal con R23 y con la definición de SP-6c, elección, ventanas, búsquedas de ocio, rechazos); sin `rutasc-campos`.

## Simplificaciones (ver la ficha)
- Los colonos no andan: su posición es el destino de la última ruta entregada.
- F1/F2 del ocio (rasgos, novedad, concurrencia) no se modelan: sorteo uniforme entre los candidatos.
- Carga de ADR-0015/0028 sintética; crecida, barro y camino con guion fijo; el terreno no cambia de cota.
- Una sola máquina (portátil, referencia provisional R3), que no es el equipo de referencia de ADR-0002 P9.
