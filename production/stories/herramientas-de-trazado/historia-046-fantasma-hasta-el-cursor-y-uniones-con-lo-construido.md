# Historia 046: El camino fantasma hasta el cursor, con sus uniones con lo construido

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Rama**: sesion/r583-046
> **Capa**: Presentación
> **Tipo**: UI (lógica en Presentation con test; dibujo con captura)
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md`: el usuario pide que la vista previa muestre la unión que se construirá. Con la 040 se dibujan las piezas de lo ya clicado sin la red construida (lector vacío); falta el tramo desde el último nodo hasta el punto resuelto y las uniones con los caminos del mundo, que la simulación ya admite (caminos 004 y 005, Hechas; evaluador de cruces, T y uniones compuestas).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 «Camino fantasma» («desde el último nodo hasta el punto resuelto se ve el camino que crearía el clic: su forma ya suavizada y ajustada, su ancho, … su unión con lo que tenga el imán, lo que cambia en el camino existente … La geometría … se actualiza en cada fotograma y es exactamente la del clic»); «Uniones especiales» (cada cruce con varios caminos crea una unión); Requisitos visuales «Camino fantasma» («mismo dibujo que el plano, mismos polígonos, con el borde animado o más tenue») y «Uniones, cruces e intersecciones» («la vista previa muestra cómo quedará cada unión, incluido lo que cambia del camino existente … La unión de la vista previa es la misma que se construye»).
**ADR**: ADR-0016 (aprobado) D6 (fantasma síncrono en el fotograma, incremental: por fotograma solo se rehacen el tramo fantasma y las uniones que toca; ≤ 2 ms p95 en el plano de CA-83; lee la red publicada cerca del cursor); ADR-0017 (aprobado) D9 (≤ 1 ms de CPU por fotograma para la malla; clase «existente que cambia»).
**Ensamblado**: Presentation y Game · **APIs de Godot**: las de la 040

## Partición (recuento del 2026-12-21 contra `main` `fa19e08a`)
La ficha decía 4 archivos de producción; recontados salen **7**: los 4 de la lista, `RoadMagnetCursor.cs` (hoy solo guarda la marca, que es nula cuando el imán no engancha, y el fantasma necesita el punto resuelto siempre), `MagnetAnnouncement.cs` (CA-H046-7) y un constructor de `CaptureRoadReader` sobre una `PublishedRoadNetwork` (el actual pide una `WorldCapture` entera). Como pasa de 5, se parte:
- **046a (esta ficha, implementada): lógica del fantasma en Presentation.** CA-H046-1, CA-H046-2 (lógica), CA-H046-3 (primera mitad), CA-H046-4 (geometría y malla en CPU, medidas) y CA-H046-5 (lógica). Archivos: `PlanMarkModel.cs`, `PlanGhost.cs` (nuevo), `PlanPieceMesh.cs`, `CaptureRoadReader.cs` (4).
- **046b (propuesta, `Lista` cuando la principal la escriba): el fantasma en el valle.** Depende de la 046a integrada.
  - CA-H046b-1: `RoadMagnetCursor` da en cada fotograma el punto resuelto (con su ancla) aunque el imán no enganche, y `RoadToolNode` llama a `PlanMarkModel.Follow(resuelto, red)` antes de leer el modelo; con el cursor quieto no se reserva memoria (test en Presentation del cursor; el nodo, con captura). Fuera de `Roads`/`Draw` (la única subherramienta en que el clic coloca, `RoadToolInput`) se llama `Follow(null, red)`, para que no haya fantasma de un clic que no pone camino (regla 11); con su test en Presentation (previa r584, m4).
  - CA-H046b-2 (= CA-H046-5, dibujo): `PlanDrawing` dibuja `Ghost.Pieces` en lugar de `Pieces` mientras hay fantasma, con el material de su clase y un borde más tenue; las piezas con `ChangesExisting` con la clase «existente que cambia» (ADR-0017 D9) y su propio patrón; `GhostFailure` se avisa una vez.
  - CA-H046b-3 (= CA-H046-4, malla): la malla del fantasma se mide en el valle (≤ 1 ms por fotograma, ADR-0017 D9); se anotan los números.
  - CA-H046b-4 (= CA-H046-6): la captura que revisa el usuario.
  - CA-H046b-5 (= CA-H046-7): el anuncio lee la rama sobre el trazo ajustado del fantasma (`RoadPlanAssembler`, `AxisBranch.StopsOf`) y la rama nueva con la primitiva real hasta el cursor; test con el quiebro redondeado y la rama a ±0,5° de `union_angulo_min_grados`, que coincide con `CheckAngles` por los dos lados.
  - Archivos (4): `src/Presentation/Tools/RoadMagnetCursor.cs`, `src/Presentation/Tools/MagnetAnnouncement.cs`, `src/Game/Tools/RoadToolNode.cs`, `src/Game/Tools/PlanDrawing.cs` (+ `PlanMarkClass.cs` si «existente que cambia» va como clase: entonces 5).
- **Historia de coste (propuesta): el fantasma dentro de los 2 ms.** Ver CA-H046-4 abajo. La 056 (incremental por trazo) no basta sola: en el plano de CA-83 todo el trazo es un único tramo redondeado (1 pieza de 380 vértices). Hace falta que el fantasma rehaga solo el último lado del trazo en curso, lo que pide los nodos de curva del 2026-12-21 (ADR-0016, nota D3: un nodo al empezar y al acabar cada curva generada, que parte el trazo en tramos) más la 056. Malla: recortar en orejas solo la pieza que cambia ya lo hace la caché de la 059; el coste es la propia tira larga.

## Criterios de aceptación (046a)
- [x] CA-H046-1: mientras hay un trazo en curso, `PlanMarkModel` añade una parte fantasma desde el último punto hasta el punto resuelto (con su ancla de la 043) y calcula las piezas de la 038 con el lector de la red publicada (`CaptureRoadReader` sobre la última `PublishedRoadNetwork`), no con uno vacío; también el corte del plano colocado. — `TheGhost_GoesFromTheLastPointToTheResolvedPoint`, `TheGhostPieces_AreThoseOfThePlanWithTheClick_OverTheBuiltNetwork`, `ThePiecesOfThePlacedPlan_ReadTheBuiltNetwork`.
- [x] CA-H046-2 (lógica): un trazo que cruza un camino construido da la plataforma X y las tiras del camino partido con `ChangesExisting`; uno que acaba en un tramo construido, la plataforma de 3 ramas (CU-01, CU-02). Mismas piezas que la función sobre la red del estado (ADR-0016 D8). — `CrossingABuiltSection_…`, `EndingOnABuiltSection_…`, `TheGhostPieces_AreThoseOfThePlanWithTheClick_…`. El dibujo, en la 046b.
- [~] CA-H046-3: si el punto resuelto, la red y el plano no cambian, no se recalcula (contador `GhostCuts`) — `TheSameResolvedPoint_IsNotCutAgain`, `AnotherPoint_AnotherNetworkOrAnotherPlan_IsCutAgain`. **Pendiente:** «solo se rehacen el tramo fantasma y las uniones que toca»: se corta el plano entero con el clic (decisión abajo); va a la historia de coste.
- [~] CA-H046-4: medido en Debug y en Release (números en Evidencias); **se pasa de los dos límites también en Release** (geometría p95 4,1-4,2 ms frente a 2 ms; malla en CPU p95 2,8-2,9 ms frente a 1 ms). Anotado y propuesta la historia de coste; no se baja el límite. La malla subida a Godot falta: es de la 046b.
- [x] CA-H046-5 (lógica): la parte fantasma es «calculando» (`tools.status.calculating`, sin motivos) y sus piezas, y las uniones que toca, quedan sin clase aunque haya respuesta; lo que el clic no cambia guarda la suya. — `TheGhost_IsCalculating_AndWhatItDoesNotChangeKeepsItsClass`. El material y el borde tenue, en la 046b.
- [ ] CA-H046-6 → 046b (captura).
- [ ] CA-H046-7 → 046b.
- [x] Sin fantasma donde el clic no pone camino (sin trazo en curso, sin punto, «acércate para unir», a menos de la separación mínima) — `WhereTheClickPlacesNoRoad_ThereIsNoGhost`.

**Qué debe mirar el usuario en la captura (046b)**: que antes del clic se ve la unión que se hará (la plaza redondeada en el cruce y en la T), que el camino existente se ve partido donde se unirá, que el tramo fantasma se distingue de lo ya puesto y que al hacer clic la forma no salta.

## Archivos
Producción (046a): 4.
- src/Presentation/Tools/PlanMarkModel.cs (`Follow`, `Ghost`, `GhostCuts`, `GhostFailure`; el corte del plano colocado lee la red publicada; sus tipos de corte pasan a `PlanGhost.cs`, 376 → 323 líneas)
- src/Presentation/Tools/PlanGhost.cs (nuevo: `PlanGhost`, `PlanGhostCutter`, `GhostCut`, `PlanCut`, `NoRoadsAround`)
- src/Presentation/Tools/PlanPieceMesh.cs (`PlanPiece.ChangesExisting`)
- src/Simulation/Preview/CaptureRoadReader.cs (constructor sobre una `PublishedRoadNetwork`)

Tests: tests/Presentation.Tests/Tools/PlanGhostTests.cs (nuevo).

`[PREGUNTA: aplicada la recomendada: la red publicada llega a RoadToolNode por la 045 (ValleyView), así que aquí no se toca ValleyView; si la 045 no la pasa, se recuenta]` — confirmado: `RoadMagnetSetup.Network` ya la da; la 046b la pasa a `Follow`.

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada]` El fantasma corta **el plano entero con el clic** (mismos trazos que dejaría el clic, mismo ensamblador, misma función, misma red), no una ventana con el tramo fantasma: una ventana cortada aparte deja una costura en el quiebro anterior (que el clic redondea) y duplica las uniones que comparte con el plano. Es «lo dibujado es lo del clic» por construcción, a costa del presupuesto (CA-H046-4). Dónde: `PlanGhost.cs`, `PlanGhostCutter`.
- `[PREGUNTA: aplicada la recomendada]` Se corta en `Follow` (síncrono, en el fotograma, ADR-0016 D6), solo cuando cambian la versión del plano, el punto resuelto (con su ancla) o la red por referencia; si no, cero trabajo y cero reservas.
- `[PREGUNTA: aplicada la recomendada]` «Lo que el clic no cambia» = los primeros tramos del plano ensamblado con y sin el clic que son iguales (trazo, ancho, tipo, modo); el resto, y toda unión que los toque, sin clase («calculando»). El ensamblado sin clic se guarda por versión. Dónde: `PlanGhostCutter.SectionsKept`.
- `[PREGUNTA: aplicada la recomendada]` La separación mínima del fantasma es `IRoadRulesReader.MinNodeSpacingMm`, la misma con que `ValleyView` crea el plano de la herramienta (`ToolPlan`), para no tocar `ToolPlan` (sería un 5.º archivo).
- `[PREGUNTA: aplicada la recomendada]` «Existente que cambia» va como marca `ChangesExisting` en `PlanPiece`, no como un valor nuevo de `PlanMarkClass`: un valor nuevo rompería hoy el índice de materiales de `PlanDrawing` (4 clases) antes de la 046b.
- `[PREGUNTA: aplicada la recomendada]` Un fallo del corte del fantasma es un estado (`GhostFailure`, sin fantasma), nunca una excepción en el fotograma, como el del corte del plano.
- El tramo fantasma es siempre recto (primitiva 0): el arco del fantasma es la 048.

## Dependencias
- Depende de: 038, 040, 043 y 045. Si la 018b-1b ya está integrada, se usa su captura en lugar de leer la publicación directamente.
- Desbloquea: 048 (el fantasma del arco en el valle).

## Evidencias
**Fallo inicial** (firmas sin comportamiento: `Follow` no hace nada, `Ghost` nulo, `GhostCuts` 0):
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanGhostTests" -m:1`
```
Con error TheGhost_GoesFromTheLastPointToTheResolvedPoint — Assert.Equal() Failure: Collections differ; Expected [<20. 30>, <40. 30>]; Actual null
Con error TheGhostPieces_AreThoseOfThePlanWithTheClick_OverTheBuiltNetwork — Assert.NotNull() Failure: Value is null
Con error EndingOnABuiltSection_ShowsTheTJunction_AndTheSplitRoadAsChanged — Assert.IsType() Failure: Value is null
Con error CrossingABuiltSection_ShowsTheCrossing_AndTheSplitRoadAsChanged — Assert.IsType() Failure: Value is null
Con error ThePiecesOfThePlacedPlan_ReadTheBuiltNetwork — Assert.Contains() Failure: Filter not matched in collection
Con error TheSameResolvedPoint_IsNotCutAgain — Assert.NotNull() Failure: Value is null
Con error AnotherPoint_AnotherNetworkOrAnotherPlan_IsCutAgain — Assert.Equal() Failure: Expected 2, Actual 0
Con error TheGhost_IsCalculating_AndWhatItDoesNotChangeKeepsItsClass — Assert.IsType() Failure: Value is null
Con error TheGhostOfThePlanOfCA83_IsMeasured — Assert.IsType() Failure: Value is null
Con error: 9, Superado: 1 (WhereTheClickPlacesNoRoad_ThereIsNoGhost: guarda, pasa con el esbozo nulo)
```

**Verde final** (tras `9ff4e253` y `ac94fea4`):
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanGhostTests|FullyQualifiedName~PlanMarkModel|FullyQualifiedName~PlanPieceMesh" -m:1`: 80 superadas, 0 con error.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2196/2196; Simulation 9014/9015: falló `SourceSelectionTests.Claim_FiveHundredSettlers_AsksCostsOnlyWhileChoosingAndThenDoesNotAllocate` (colonos, cuenta reservas; no tocado) y **pasa sola** (29/29 de su clase): intermitente, aviso a la principal.
- Lentas de lo tocado: `tests/Presentation.Tests --filter "Category=Slow&FullyQualifiedName~Tools"` 4/4; `Preview` de Simulation no tiene lentas.
- `dotnet build src/Game/TheGrass.Game.csproj`: 0 advertencias, 0 errores. `dotnet format --verify-no-changes` sobre lo tocado: limpio. `tools/comprobar-premisas.ps1`: sin hallazgos.
- SimCli Release `--seed 1 --days 1`: día 1 12:00 `b8dd4e089ab7259d` (sin cambios; nada montado en la raíz).
- Tras los arreglos de la previa (2026-12-22, `c7b2a292`): `PlanGhostTests` 11/11 en Debug y en Release; `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Simulation 9015/9015; Presentation 2196/2197: falló `StepClockTests.Frame_RunningClock_AllocatesNothingOverSixHundredFrames(stepsPerFrame: 5)` (8024 bytes; reloj, no tocado) y **pasa sola** (13/13 de su clase): intermitente, aviso a la principal. SimCli Release: día 1 12:00 `b8dd4e089ab7259d`.

**CA-H046-4, medida** (`TheGhostOfThePlanOfCA83_IsMeasured`, semilla 42, 200 movimientos tras 5 de calentamiento; trazo en curso = zigzag de la 038, 39 puntos de 25,6 m a ±10°, cursor a ±3 m del 40.º; sin red; máquina sin otra sesión compilando; dos ejecuciones por configuración). Debug: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TheGhostOfThePlanOfCA83_IsMeasured" -m:1` (2026-12-21); Release: lo mismo con `-c Release` (2026-12-22, previa r584, M1):
| Medida | Debug p50 | Debug p95 | Release p50 | Release p95 | Límite |
|---|---|---|---|---|---|
| Geometría (`Follow` + `Ghost`: ensamblado + piezas + clases) | 5,1-7,3 ms | 6,1-8,3 ms | 3,2-3,3 ms | 4,1-4,2 ms | 2 ms (ADR-0016 D6) |
| de ella, ensamblado (`RoadPlanAssembler`) | 0,7 ms | 1,5 ms | 0,5-0,7 ms | 1,4 ms | — |
| Malla en CPU (`PlanMeshCache.Of`, lado 2 m) | 2,0-2,8 ms | 2,7-3,7 ms | 2,2 ms | 2,8-2,9 ms | 1 ms (ADR-0017 D9) |
El fantasma es 1 pieza de 380 vértices: los quiebros se redondean dentro de un único tramo, así que cada movimiento rehace la tira entera. **Se pasa de los dos límites también en Release** (geometría ×2, malla ×2,8): **la historia de coste sigue haciendo falta** (Partición); no se baja el límite. La 046b no se cablea en el valle sin ella o sin que el usuario acepte el exceso.

**Sin reservas con el cursor quieto** (previa r584, m3): `TheSameResolvedPoint_AllocatesNothing` (`GC.GetAllocatedBytesForCurrentThread` igual tras `Follow` + `Ghost` + `Pieces` repetidos) pasa a la primera en Debug y en Release: la afirmación de la revisión era cierta y no hubo que arreglar nada; queda como guarda de regresión. La subida de la malla a Godot no se mide aquí (046b).

## Revisión de código
Autorrevisión de la sesión (2026-12-21), tras el filtro sin modelo (`comprobar-premisas.ps1` sin hallazgos y batería rápida); falta la revisión independiente previa a integrar.
- Arquitectura: sin Godot en Presentation; el fantasma usa la función de la simulación (`RoadPlanPieces.Of`) y el lector de `Simulation.Preview`, sin reglas propias (ADR-0016 D8). El trabajador lee la `PublishedRoadNetwork`, que es inmutable.
- Fotograma: `Follow` con las mismas entradas compara una estructura y vuelve sin reservar memoria; solo reserva cuando cambia el punto, la red o el plano (lo que reserva la propia función de las piezas).
- Datos: sin números de diseño nuevos; las constantes son de unidades (mm por m).
- Menores aceptados: (m1) `PlanGhost.cs` guarda también `PlanCut` y `NoRoadsAround`, salidos de `PlanMarkModel`; (m2) `PlanMarkModel` queda en 323 líneas, algo sobre las 300 orientativas (antes 376); (m3) el coste de CA-H046-4, que va a su historia.
- Sugerencias pendientes: ninguna más.

Revisión independiente previa (r584, `previa-r583-046.md`, CON DEFECTOS, 3 abiertos) y arreglos en la rama (2026-12-22):
- M1: medida repetida en Release (Evidencias); sigue por encima de los dos límites, la historia de coste se mantiene.
- m2: descartado por el revisor (separarlo exige rebase).
- m3: test `TheSameResolvedPoint_AllocatesNothing`; verde sin cambios de código.
- m4: añadido a CA-H046b-1 (`Follow(null, red)` fuera de `Roads`/`Draw`, con test en la 046b).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
