# SPIKE — NO PARA PRODUCCIÓN: rutas a escala, segunda iteración (SP-6b)

Prototipo desechable de `docs/30-investigacion/spike-rutas-b.md`. Nunca entra en `src/`. C# puro (.NET 8), sin Godot ni NuGet. Base: el prototipo de SP-6 (`prototypes/spike-rutas/`), copiado y ampliado.

## Reproducir
Con la máquina inactiva y desde el propio worktree:

```
powershell -NoProfile -File prototypes\spike-rutas-b\scripts\medir-rutas-b.ps1 -Parte micro
powershell -NoProfile -File prototypes\spike-rutas-b\scripts\medir-rutas-b.ps1 -Parte dia -Modo exact -Dilate 2
```

- El script compila en Release y lanza cada configuración en su propio proceso. Cada resultado se escribe en `resultados/<nombre>.txt`.
- **Es reanudable:** salta toda configuración que ya tenga su fichero. Para volver a medir, borra los ficheros que quieras repetir.
- La parte `dia` tarda varias horas (las configuraciones con `--ritmo 50` van al ritmo real de 50x). La de 8 km necesita unos 2,5 GB de memoria.

Comandos sueltos (`dotnet prototypes\spike-rutas-b\sim\bin\Release\net8.0\Banco.dll <comando> ... --set tec_cauce_modo=1 --out <fichero>`):

| Comando | Qué mide | Opciones |
|---|---|---|
| `rutasb-micro` | Comprobación 4: exceso del pasillo según el modelo de aristas (centroide, exacto, estimado), frente al A* de celdas | `--hilos`, `--dilate`, `--size`, `--solo-largas` |
| `rutasb-dia` | Jornada de 1.440 pasos: rutas, cola, campos, carga de ADR-0015/0028, frontera, hash | `--hilos`, `--hilos-campo`, `--ritmo <x>` (espera real de 1x/x por paso), `--pasadas`, `--modo exact\|estimate\|centroid`, `--dilate`, `--size`, `--sin-cambios`, `--r clave=valor,...` |
| `rutasb-guardar` | Guardar y cargar en 5 cortes; compara hash, rejilla y campos | las de `rutasb-dia` |

Parámetros de `--r` (los nombres de `ADR-0014` donde existen): `route_work_max_per_step`, `route_work_unit_lower_bound_ms`, `flow_field_delay_steps`, `validar_cache`, `control_vaciado_solo_transitabilidad`, entre otros. Sus valores por defecto están en la segunda línea de cada resultado (`rutas params:`).

## Estructura
- `sim/Sectors.cs`: sectores de 16×16, regiones con semilla canónica y aristas por sentido en tres modos.
- `sim/Search.cs`: A* de regiones y de celdas, pasillo canónico.
- `sim/Nav.cs`: rejilla de rutas (D3), barro, crecida, camino nuevo, listas de cambios.
- `sim/Flow.cs` y `sim/WindowCopy.cs`: campos de flujo construidos en segundo plano desde una copia de su ventana (D11).
- `sim/Router2.cs`: cola, lote en tres fases, caché, replanificación, peticiones de coste (ADR-0028), estado clonable para guardar y cargar.
- `sim/Assign15.cs`: carga sintética de ADR-0015 (anegados, índices, cobertura, recuento).
- `sim/Bench2.cs`: los tres comandos y el resumen (mediana [mín–máx] de las pasadas).
- `resultados/`: las medidas de la ficha.

## Simplificaciones (ver la ficha)
- Los colonos no andan: las rutas se piden y se guardan, pero nadie las recorre.
- La carga de ADR-0015/0028 es sintética: edificios, clases y demandas generados con semilla, sin economía real.
- La crecida, el barro y el camino nuevo siguen un guion fijo (ver «Modelo de la jornada» en la ficha). El terreno no cambia de cota.
- Una sola máquina, que no es el equipo de referencia.
