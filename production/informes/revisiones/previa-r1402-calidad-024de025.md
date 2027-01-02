# Revisión previa: r1402-calidad-024de025 (calidad-de-codigo 024d, 024e y 025, más TD-182)

> Revisión independiente de solo lectura, sesión `r1405-revision-024de025`, 2027-01-02. Diff `main...sesion/r1402-calidad-024de025` (8 commits). Segunda pasada: solo lo cambiado desde `71e2e1a4a`.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0
Commit revisado: 0004af22061571d698169dcccbb37560729ab558

El código se comporta igual que en `main` y no tiene defectos. m1 y m2 están cerrados. Queda m3, menor: un comentario en un archivo que toca la rama.

## Segunda pasada (`64271928e` y `9c04bb9c3`)
- **m1, cerrado**: la diagonal es `GridResolve.CellSizeMm * 1414 / 1000` = 2828, el mismo valor. No queda otra copia del lado en `src/Simulation/Geometry`. TD-142 cerrada y ficha 024 de `geometria-compartida` en `Implementada`, con evidencias.
- **m2, cerrado**: las dos frases de la ficha 025 ya nombran `Hashing`, por `StrokeState`.
- **TD-183**: pasa a la historia 030 de `geometria-compartida`; `main` ya la tiene en sus criterios (`3d90fac77`).
- **Cruce con `main`** (`577769767`, guardado 018, 020 y 021): se fusiona sin conflictos. Sobre la fusión, en un clon temporal: compila; rápidas de `Architecture`, `Geometry`, `Routing`, `Guardado`, `Session`, `HydraulicWorks` y `Preview`, 2790 pasan y 0 fallan; SimCli Release con río, 12:00 `535b9d6f9013378b` y 24:00 `4196cf8193ad2ac0`, los de referencia. Premisas, documentos y fichas, sin avisos. No he repetido las lentas ni el resto de las rápidas.

### m3 (menor, deuda solucionable): TD-141 se puede pagar ya
- **Dónde**: `src/Simulation/Geometry/StepGeometry.cs:18-20`, comentario de `IWallFaces`.
- **Qué pasa**: dice solo «Which faces carry a wall». ADR-0014 D2 corta también con pared de roca, y `Roads/IRouteSurface.cs:8-9` ya lo dice. En la primera pasada lo di por comportamiento de rutas; no lo es: lo que falta aquí es el contrato. Es EXACTA y de esfuerzo S.
- **Escenario**: quien implemente la interfaz leyendo `IWallFaces` deja fuera la roca y las rutas la atraviesan. La historia prevista, `montaje` 019c-1b, no menciona la roca, así que la deuda no tiene destino seguro.
- **Arreglo en la rama**: que el comentario diga que cuentan los muros terminados y las paredes de roca, y cerrar TD-141. Cabe en la vía corta.
- **Para la principal**: añadir la pared de roca a los criterios de `montaje` 019c-1b.

## Hallazgos de la primera pasada (cerrados)

### m1 (menor, deuda solucionable): TD-142 sigue abierta y es la misma que TD-182
- **Dónde**: `production/informes/deuda-tecnica.md:151` y `src/Simulation/Geometry/StepGeometry.cs:31-32`.
- **Qué pasa**: TD-142 (EXACTA, esfuerzo S) pide que el lado de la celda «y su diagonal» salgan de la rejilla. `c724ac118` arregla el lado, cierra solo TD-182 y deja `DiagonalLengthMm = 2828` escrito a mano. Las fichas no mencionan TD-142, aunque `comprobar-deuda.ps1` la lista.
- **Escenario**: la historia 024 de `geometria-compartida` nace de TD-142 y TD-182 y sigue `Lista`: se repartiría trabajo casi hecho. La 057 de `calidad-de-codigo` sigue bloqueada por ella. Si cambiara el lado, los pasos rectos lo seguirían y los diagonales no.
- **Arreglo en la rama**: derivar la diagonal de `GridResolve.CellSizeMm` con una constante entera que dé 2828 (por ejemplo `CellSizeMm * 1414 / 1000`), como pide CA-G024-1. `StepGeometryTests` y `StepCostTests` ya fijan el 2828. Después, cerrar TD-142.
- **Para la principal**: dar por cubierta la 024 de `geometria-compartida`, quitarla de lo que bloquea la 057 y cerrar la fila m1 de `hallazgos-abiertos.md:202`.

### m2 (menor, documento): `Geometry` sí usa otra carpeta
- **Dónde**: ficha 025, CA-H025-1 («`Geometry` no usa ninguna otra carpeta de `Simulation`») y su autorrevisión («`Geometry` no usa ninguna otra carpeta»).
- **Qué pasa**: `src/Simulation/Geometry/StrokeState.cs:2` usa `Simulation.Hashing`. Ya estaba en `main` y no forma círculo, así que el test no lo ve. El criterio, tal como está escrito, no se cumple.
- **Arreglo en la rama**: corregir las dos frases: `Geometry` no usa ninguna carpeta con la que forme círculo; queda `Hashing`, por `StrokeState`. No hace falta mover código.

## Comprobaciones
- **Refactor puro**: el cuerpo de `ResolveChannel` y sus auxiliares, comparado línea a línea con `main`, solo cambia en el prefijo `GridResolve.` y un salto de línea. `PolylineOf`, `ShareOfLength` y `DoubleArea` están movidos sin cambios. `StrokeBand` solo cambia `namespace`, `using`, las llamadas a `RingArea` y un salto de línea. No queda ninguna llamada a `GridResolve.ResolveChannel`.
- **TD-182**: 2000 por la misma constante pública, 2000. Sin cambio de valor.
- **Hash**: SimCli Release, `--seed 1 --days 1`, con río: 12:00 `535b9d6f9013378b` y 24:00 `4196cf8193ad2ac0`, los de referencia.
- **Tests**, pasados por mí en un clon temporal: rápidas en Debug de `Architecture`, `Geometry`, `HydraulicWorks`, `Preview`, `Roads`, `World` y `Session`, 5954 pasan y 1 omitida; lentas en Release de las mismas carpetas salvo `Session`, 322 pasan. No he repetido el resto de la batería rápida, incluida `Presentation.Tests`: la ficha 025 la anota en verde sobre `abafdba75`, antes del commit de TD-182.
- **Fuera de la solución**: `tests/WaterGpu.Harness` compila sin errores ni avisos.
- **Filtro sin modelo** (`comprobar-antes-de-revisar.ps1`): ningún `using` sin uso en archivos de la rama; premisas, fichas, orden, manifiesto, recorridos y documentos sin avisos. El único aviso son las líneas base, explicadas abajo.

## `ArchitectureTests`: no se afloja
Añade dos nombres, `World.Terrain.StrokeBand` y `World.Terrain.ChannelResolve`. La vista ya podía usar ese código por el permiso de todo `Geometry`. Los dos se usan (`DitchSight`, `RoadShapePieces`, `TrenchMarks`, `DugShape`, `DugTrialShapes`; y `PlanStroke.cs:175`). Son funciones puras, sin estado de trabajo. `ChannelResolve` pasa a `public` porque `Presentation` la llama; `StartCellOf` sigue `internal`.

## Líneas base
**`folder-cycles-baseline.txt` (-16 +0).** El test solo cuenta cruces entre carpetas del mismo círculo y exige la cifra exacta; pasa.
- `Geometry -> World/Terrain` desaparece: era la única salida de `Geometry` hacia el círculo.
- Sin ella `Geometry` sale del círculo, y con ella las 12 líneas `X -> Geometry` de `HydraulicWorks`, `MapGeneration`, `Preview`, `Publication`, `Roads`, `Session`, `Settlers/Needs`, `Vegetation`, `Water`, `World/Terraforming`, `World/Terrain` e `Indexing`.
- `Indexing` y `Routing` solo estaban en el círculo a través de `Geometry`: salen también `Routing -> Geometry`, `Roads -> Indexing` y `Roads -> Routing`.
- Esos usos siguen en el código, pero ya no cierran círculo. La guarda no se pierde: si `Geometry` volviera a usar una carpeta del círculo, reaparecerían todas y el test fallaría.

**`size-baseline.txt` (-1 +1).** `StrokeBand` cambia de nombre completo y baja de 329 a 327 líneas.

## Resto de la deuda EXACTA
- **TD-183**: historia 030 de `geometria-compartida`.
- **TD-418** (M): medir la generación del mapa y el coste por trazo. Va con la historia 022 de `generacion-del-mapa`. La rama corrige bien su ruta.
- **TD-141**: ver m3.

## Notas, sin acción en la rama
- `StrokeBandTests` y `ChannelFacesTests` siguen en `tests/Simulation.Tests/Geometry/`: el filtro `~World` no los incluye.
- Al integrar se actualizan las tablas de `production/epics/calidad-de-codigo.md:63-65` y `geometria-compartida.md:62`.

## Repaso corto de la principal (2027-01-02)
m3 corregido: solo el comentario de `IWallFaces` y el cierre de TD-141.
