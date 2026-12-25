# Historia 068: Dos quiebros muy cerrados en un tramo corto no dan una tira invertida

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Implementada (2026-12-25, sesión r797, rama `sesion/r797-herramientas-068`)
> **Capa**: Simulación (piezas del plano)
> **Tipo**: Lógica
> **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25 (r769: recontada contra `main` `f39cc591`: 1 archivo; `RoadPlanEvaluator.cs` sigue reclamado por `r691-079b`, que lo cambia sin integrar)

## Contexto
**Origen**: la sesión r505 (arreglo de la previa de 066/067), al exigir contornos simples en los generadores de la 038 y la 039, encontró un defecto **anterior a las historias 066 y 067**: dos quiebros muy cerrados en un tramo corto dan una tira invertida («Strip …904/1 is not anticlockwise») y quiebros solapados, también en trazos sin cruce propio: 14 de 277 y 7 de 279 trazos de los generadores. Caso mínimo (mm): `(100000,100000)→(120000,100000)→(106000,110000)→(126000,110000)`.
**Qué hace**: dos quiebros consecutivos muy cerrados en un tramo corto no producen una tira invertida ni quiebros que se pisan.
**Decisión del usuario (2026-12-24): «Curvas sin limite»** (`interfaz/herramientas-de-trazado`, regla 11): las dos curvas bajan del radio mínimo y el plano se puede construir. Eso lo hace la **068b**. Esta historia solo arregla las piezas, para que ningún quiebro cerrado dé una tira invertida, y va antes.
**Premisa a verificar (lección de la 060)**: antes de escribir nada, un test con el caso mínimo debe reproducir el fallo en `main`. Si ya no falla, la ficha se descarta con el motivo escrito.

## Criterios de aceptación
- [x] CA-H068-1: el caso mínimo da piezas con contorno simple y antihorario, nunca una tira invertida: si los cortes de los dos quiebros no caben en la tira, se corta a escuadra entre ellos, como hace `CutWhereItPassesBesideItself`; esta historia no cambia la clase ni los motivos del plano (test sin Godot sobre el trazo con los quiebros tal como se dibujan, sin pasar por el redondeo, para que siga valiendo tras la 068b; fallo inicial: «Strip … is not anticlockwise»).
- [x] CA-H068-2: los generadores de la 038 y la 039 exigen contornos simples a todos los trazos (se elimina la excepción que hoy los deja pasar) y pasan.
- [x] CA-H068-3: los planos construibles de los tests de 038/039/040/057/066/067 no cambian; hash del día 1 sin cambios (`85950f9b58720786` a las 12:00; la ficha citaba el anterior a la bajada de caudal).
## Archivos
Producción, contada contra `main` en `9b27c417`:
- `src/Simulation/Roads/RoadPlanPieces.cs`: `AddStrip` y `SplitsOf` toman los cortes de cada quiebro por separado, sin comprobar que quepan en la parte.
- `RoadPlanEvaluator.cs` **no hace falta** (r788, leído contra `af97825f`, sin ejecutar): `StraightStroke.DropOverlapping` (`StraightStroke.cs:202-212`) quita los dos arcos que se pisan y `RoadPlanLimits.KinkReasonsOf` (`RoadPlanLimits.cs:61-86`) rechaza esos quiebros (`min_radius`, o el ángulo de unión), así que el caso mínimo no es construible hoy y no hay que cambiar motivos. La historia no depende de `r691-079b`.
- Premisa leída, sin ejecutar: `SplitsOf` (`RoadPlanPieces.cs:276-292`) sigue sin comprobar que los cortes quepan, y el test sigue sin exigir contornos simples.

**Lo que falla hoy**: lo dice el propio test, `tests/Simulation.Tests/Roads/RoadPlanPiecesTests.cs:633-636`: a los generadores no se les exigen contornos simples porque dos quiebros cerrados en una línea corta ya se pisan.

## Fuera de alcance
El cruce de un trazo consigo mismo (066) y las piezas con anillo (067).

## Dependencias
- Depende de: 066 y 067 integradas (los generadores).

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadPlanPiecesTests|FullyQualifiedName~StraightStrokeTests" -m:1`): premisa reproducida, 5 fallan y 62 pasan.
- `TightBendsWhoseCutsDoNotFit_GiveSimpleAnticlockwiseContours` (caso mínimo): `Strip 4611686018427387904/1 is not anticlockwise`.
- `TightBendsWhoseCutsDoNotFit_AreCutSquareBetweenThem`: `Assert.DoesNotContain() Failure: Filter matched in collection` (se dibujan los dos quiebros).
- `StrokesWithNeighboursInLineOrTurningBack_NeverThrowAndBuildAsPlanned`: `Strip …/3 is not anticlockwise`.
- `GridStrokes_RoundWithoutThrowingWithinTheRadius_AndBuildAsPlanned`: `Pieces fail for …: edges … meet`.


**Verde final**
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Simulation 9512 pasan y 1 omitido (ya lo estaba); Presentation 2408 pasan y 1 fallo (el trazo 149, ya arreglado; ver abajo), después 2409 pasan.
- `dotnet test tests/Presentation.Tests --filter "Category=Slow"`: 13 pasan. Las de `Roads` y `Geometry`/`StraightStrokeTests`, incluidas en la pasada filtrada por carpeta: 979 pasan, 1 omitido.
- `RoadPlanPiecesTests` tras el último commit: 57 pasan. `dotnet format --verify-no-changes` limpio; `comprobar-premisas.ps1` sin hallazgos.
- `SimCli --seed 1 --days 1` (Release): 12:00 `85950f9b58720786`, 24:00 `6a4b46b6f363a794`.
- Barrido temporal (no se guarda): 25 semillas × 400 trazos, tal como se dibujan y redondeados, 0 de 20 000 contornos no simples (70 antes de la comprobación final).

## Cómo ha quedado
La tira se dibuja como antes y, si su contorno es simple y antihorario, no cambia nada. Si no: (1) sin los vértices pegados a un corte; (2) sin los quiebros de sus dos extremos; (3) partida a escuadra por el vértice central, hasta una sola cuerda, que sale a escuadra ignorando el corte del cruce. La comprobación es `JunctionOverlap.IsPartition`.

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada]` Si un extremo no cabe se quitan **los dos** quiebros de la parte, no uno: así no depende del sentido.
- `[PREGUNTA: aplicada la recomendada]` La misma regla vale para el corte de un cruce y para vértices a pocos milímetros de un corte (misma clase de defecto, fuera de la letra de la ficha).
- El trazo 149 de la 082 (excepción «de otra causa» en `PlanLoopsDrawnWholeTests`) ya se corta entero: la excepción se elimina.
- La geometría de las tiras pasa a `StripRings.cs` (refactor aparte).

## Revisión de código
Autorrevisión (commits `bd316d95..9b389b6a`), no sustituye a la independiente. Corregido: la partición central dependía del sentido del camino (`f043739f`); `PiecePartition` crecía por encima de 300 líneas (`19b0e3e6`). Sin medir: coste de la comprobación de contorno (O(n²) en los vértices de cada parte, dos veces por parte) en la vista previa de arcos largos; los tiempos de los tests no suben. Las partes degeneradas pueden solaparse entre sí, como ya admite la 065.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
