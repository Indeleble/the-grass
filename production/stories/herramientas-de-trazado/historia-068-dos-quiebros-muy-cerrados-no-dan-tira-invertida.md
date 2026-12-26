# Historia 068: Dos quiebros muy cerrados en un tramo corto no dan una tira invertida

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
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
Producción, 5 (el tope), todos en `src/Simulation/Roads/`:
- `RoadPlanPieces.cs`: las tiras de un camino se piden a `StripParts`.
- `StripParts.cs` (nuevo): las partes de una tira y sus quiebros.
- `StripRings.cs` (nuevo): el contorno de una parte y su comprobación.
- `AxisSelfOverlap.cs`: el vértice de corte no depende del sentido.
- `RoadPlanJunctions.cs`: solo un comentario.

`RoadPlanEvaluator.cs` no hace falta: el caso mínimo no es construible y no cambian los motivos.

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

**Arreglos de la previa r802**
- **Fallo inicial** (`RoadPlanPiecesTests`, 7 fallan y 57 pasan): encaje justo, `Assert.Equal() Failure: Expected: 2 Actual: 0` quiebros (ancho 4 m, lado 8 m; 1,5 m, 5,5 m); arco cerrado entre dos quiebros, igual; tres trazos que pasan junto a sí mismos y un anillo sin quiebros dan otro hash al revés.
- **Verde final:** `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2409, Simulation 9524 y 1 omitido; lentas de `Roads` 5. `dotnet format` limpio, premisas sin hallazgos.
- **Barrido temporal** (no se guarda): 6 818 trazos (rectas y arcos, abiertos y cerrados, anchos de 0,5 a 8 m), en los dos sentidos, contra `main` (`63ec7d7e`). Ningún dibujo simple en `main` deja de serlo ni pierde quiebros; los que cambian según el sentido pasan de 68 a 0; los no simples, de 1 460 a 290. Cambian de piezas, siempre simples, trazos que se pisan o se cierran: toman las que `main` daba en el otro sentido, salvo 7 dibujos con un corte nuevo.

**Arreglos de la 2.ª ronda de la previa r802**
- **Fallo inicial** (`RoadPlanPiecesTests`): tira de 1 mm entre dos cortes, `Assert.Equal() Failure: Expected: 3 Actual: 2` tiras (2 casos); tira pellizcada en un vértice, `Expected: 6 Actual: 5` vértices distintos (2 casos).
- **Verde final:** `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2409, Simulation 9528 y 1 omitido; lentas de `Roads` 8. `dotnet format` limpio, premisas sin hallazgos. SimCli no se repite: las piezas no entran en el estado ni en el hash.
- **Qué eran los dibujos no simples**: el barrido anterior no se guardó y su cuenta de 290 no se puede reconstruir. Uno nuevo (20 000 trazos, contorno a contorno) encuentra en la rama un solo caso, la tira que se toca en un vértice (51 contornos, p. ej. `(104000,108000) → (106003,107998)`, flecha 994, ancho 4 m): `IsPartition` la deja pasar. Arreglado; quedan **0** dibujos con contornos no simples (con `main`, 1 553).
- **Aparte, piezas que se pisan entre sí** (unos 1 030 planos construibles, también con `main`): no salen del contorno de las tiras sino de que un quiebro junto a un arco no se rechaza. Van a la [068c](historia-068c-un-quiebro-junto-a-un-arco-no-es-construible-sin-mas.md).

**Último arreglo** (`429f9671` test, `6b47a6f2` arreglo: solo parte la tira un contorno que vuelve sobre un vértice)
- **Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadPlanPiecesTests" -m:1`, repetido con el `StripRings.cs` de `429f9671`): 2 fallan y 68 pasan; `StripWithEdgePointsOnOneMillimetre_IsDrawnInOnePiece`, `Assert.Single() Failure: The collection contained 2 matching items` (dos tiras en vez de una).
- **Verde final:** `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` sobre `87dfbadc`: Presentation 2409, Simulation 9530 y 1 omitido.

**Coste** (p95, `RoadPlanPiecesCostTests`, misma máquina, con carga variable)

| Caso | `main` Release | Rama Release | `main` Debug | Rama Debug |
|---|---|---|---|---|
| Arco largo (semicírculo, r = 200 m) | 7,5 ms (12,8 en otra pasada) | 8,1 ms | 12,7 ms | 14,2 ms |
| Zigzag de 1 km | 1,2 ms | 1,0 ms | 2,3 ms | 1,5 ms |
| Calle con 18 cruces | 5,1 ms | 6,4 ms | 4,2 ms | 4,2 ms |

El arco largo pasa de los 2 ms del fantasma (p50 en Release: 4,8 ms en `main`, 4,6 en la rama): ya lo hacía `main` y la comprobación, hecha una vez por parte, no lo separa del ruido. Queda para la 056 (CA-H056-7).

## Cómo ha quedado
La tira se dibuja como antes y, si su contorno es simple y antihorario, no cambia nada. Si los dos cortes se juntan, no hay tira y los quiebros se quedan. Si no es simple: (1) sin los vértices pegados a un corte; (2) sin los quiebros de sus dos extremos, solo si la parte es simple a escuadra; (3) partida a escuadra por el vértice central, hasta una sola cuerda, que sale a escuadra ignorando el corte del cruce. La comprobación es `JunctionOverlap.IsPartition`, una vez por parte (se repite en las que pierden un quiebro). Las partes de una tira son `StripParts.cs`.

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada]` Si un extremo no cabe se quitan **los dos** quiebros de la parte, no uno: así no depende del sentido.
- `[PREGUNTA: aplicada la recomendada]` La misma regla vale para el corte de un cruce y para vértices a pocos milímetros de un corte (misma clase de defecto, fuera de la letra de la ficha).
- El trazo 149 de la 082 (excepción «de otra causa» en `PlanLoopsDrawnWholeTests`) ya se corta entero: la excepción se elimina.
- La geometría de las tiras pasa a `StripRings.cs` (refactor aparte).

## Revisión de código
Autorrevisión (commits `bd316d95..9b389b6a`), no sustituye a la independiente. Corregido: la partición central dependía del sentido del camino (`f043739f`); `PiecePartition` crecía por encima de 300 líneas (`19b0e3e6`). Los 6 hallazgos de `previa-r797-herramientas-068.md` corregidos (coste medido arriba; `PiecePartition` y `PartOf` dentro de los umbrales al pasar las partes a `StripParts`); falta el repaso del revisor. Las partes degeneradas pueden solaparse entre sí, como ya admite la 065.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
