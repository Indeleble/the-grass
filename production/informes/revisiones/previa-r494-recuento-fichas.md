# Revisión previa: sesion/r494-recuento-fichas

> **Revisor**: r495-previa-docs (solo lectura, Opus) · **Fecha**: 2026-12-20
> **Diff**: `main...sesion/r494-recuento-fichas`: fichas 052 (partida), 052a y 052b (nuevas), 060 y 061 de `production/stories/herramientas-de-trazado/`

## Filtro sin modelo
- `tools/validar-docs.ps1` en el worktree de la rama: 1072 archivos, 0 errores, 0 avisos.
- `tools/comprobar-epicas.ps1 -Epica herramientas-de-trazado`: 2 desfases (052a y 052b no están en la tabla de la épica). Es lo esperado: la tabla la escribe la principal al integrar.

## Recuento comprobado contra `main` (Grep)
- `RoadNetwork` no tiene `IRoadRulesReader`: cierto. No aparece en `RoadNetwork.cs` ni en `RoadNetwork.Saving.cs`. `RoadPlanPieces.OfNetwork` lo pide (`RoadPlanPieces.cs:126-127`). El único llamador de producción de `RoadNetwork.Create` es `SessionRoads.cs:40`; la carga construye en `RoadNetwork.Saving.cs:33` y `RebuildDerived` está en `:75`. Sin llamadores ocultos: el recuento de 052a (4 archivos) se sostiene.
- `RoadNetwork.Split` (`RoadNetwork.cs:230-252`) copia `_replacements` (`:248`) pero no `_workOrders`, que `Insert` pone en `default` (`:343`). El guardado ya escribe la columna (`RoadNetwork.cs:291`, `RoadNetwork.Saving.cs:71`): cierto.
- `RoadFootprints.cs:56` lee la huella con `WorkOrderOf`: cierto.
- `PlanCrossings` existe en `RoadPlanTopology.cs:264` y se usa en `:141`: cierto.
- `NodeSpacing` está en `RoadPlanEvaluator.cs:291` y concatena `_newStops` en `:299`; `Over` usa `ClosestOn` en `RoadPlanRamps.cs:54-55`: cierto.
- 052a: 4 archivos y 052b: 3, ambas ≤ 5. 060: 1-2. 061: 4 (3 si `PlanCrossings` ya cumple). Los archivos existentes existen; los nuevos (`RoadNetworkPieces.cs`, `PublishedRoadPieces.cs`) no chocan con nada.
- Dependencias coherentes: 057 integrada → 060 → 052a → 052b. La 061 no comparte archivos con 060, 052a ni 052b.

## Hallazgos
| # | Gravedad | Archivo:línea | Hallazgo y escenario |
|---|---|---|---|
| M1 | medio | `historia-060-…md:17,24` | **`Split` tiene un segundo llamador que los criterios no cubren.** `SplitSectionHandler.Apply` (`EditRoadHandlers.cs:268`) parte tramos `Built` o `Cut` (`:246`). Si la 060 copia `_workOrders` dentro de `RoadNetwork.Split`, las partes de un tramo construido heredan su encargo terminado: cambia la columna guardada y hasheada de toda red editada, y `RoadFootprints.cs:56` les daría huella si `TryGetFootprint` aún la tiene. CA-H060-1 solo nombra `BuildRoadHandler.SplitRoads`, y CA-H060-4 solo la partida base. Arreglo: un criterio que diga qué pasa al partir por edición (copiar o no), con su test. |
| m1 | menor | `historia-060-…md:17-18` | «Las dos partes»: `SplitRoads` puede cortar un tramo en más de dos (`BuildRoadHandler.cs:152-164`, una parte por corte). El criterio debería decir «todas las partes» y probar al menos tres. |
| m2 | menor | `historia-052a-…md:4,37` | `Estado: Lista`, pero las dependencias dicen «antes de `Lista` definitiva: revisión de criterios de `qa-tester`» (regla 2 de «Revisión independiente y agentes especialistas», núcleo). Hay dos opciones: registrar esa revisión, o dejar la ficha en un estado que no permita repartirla antes. Viene ya de la 052 original, pero la partición la repite. |

**Aviso cruzado** (no es defecto de esta rama): la propuesta H-RED del triage r493 (`previa-r493-triage-deuda.md`, M1) también toca `RoadNetwork.cs` y TD-468. El orden 060 → 052a de esta rama tiene que prevalecer sobre H-RED.

## Veredicto (primera pasada)
El recuento es correcto en todas las afirmaciones comprobadas y la partición deja las dos fichas dentro del tope. Quedan un criterio sin cubrir en la 060 y dos precisiones de texto.

## Repaso de los arreglos (r496-repaso-docs, Opus, 2026-12-20)
Diff repasado: `17b2c82f` (fichas 060 y 052a). Filtro: `tools/validar-docs.ps1` 0 errores, 0 avisos (en el worktree del revisor, sobre `main`).

| # | Estado | Comprobación |
|---|---|---|
| M1 | **abierto (premisa falsa)** | CA-H060-5 dice que copiar el encargo en `Split` es inocuo al partir por edición «porque el encargo de un tramo construido o cortado es `default`». **No es cierto en el código**: `RoadNetwork.RememberWorkOrder` (`RoadNetwork.cs:114-118`) es la única escritura de `_workOrders` aparte de `Insert` (`:343`), nada la borra, y `RoadWorkProgress.Advance` (`RoadWorkProgress.cs:33-55`) pasa el tramo a `Built` sin tocarla. Un tramo construido por `BuildRoadHandler.cs:184` o `EditRoadHandlers.cs:210` sigue con su encargo `Finished`. Escenario: si la 060 copia `_workOrders` en `Split`, `SplitSectionCommand` sobre ese tramo deja las partes con `WorkOrderOf == <encargo terminado>`, no `default`. El test (a) falla, el (b) falla (cambia la columna guardada y hasheada, `RoadNetwork.cs:291`) y `RoadFootprints.cs:56` les da huella si `TryGetFootprint` aún la guarda para un encargo terminado. Además, el test (c) cita el mecanismo equivocado: un tramo con encargo vivo (`ConfirmedNotStarted`/`UnderConstruction`) lo rechaza el filtro de estado de `SplitSectionHandler.Validate` (`EditRoadHandlers.cs:246-249`, `NotEditable`), no `CanCutAt`/`NotBuildable`. `CanCutAt` (`:297-306`) solo mira la geometría (dentro del firme y separación de nodos). El rechazo es cierto, pero el test tiene que esperar `NotEditable`. Arreglo: decidir que la copia va solo en `BuildRoadHandler.SplitRoads` (o solo con el estado `ConfirmedNotStarted`/`UnderConstruction`), y no al partir por edición, que conserva hoy `default` en las partes. Así los tests (a) y (b) se sostienen. En (c), poner `EditRoadRejections.NotEditable`. |
| m1 | corregido | CA-H060-1 dice «todas las partes (pueden ser más de dos)» y cancela todas. Sería mejor que el test use un trazo con dos cortes (3 partes), pero el criterio ya lo cubre. |
| m2 | descartado con motivo | La 052a sigue `Lista`, pero el estado impone, como primer paso, la revisión de criterios de `qa-tester` antes del primer test. Se cumple el fin de la regla 2 (criterios revisados antes de implementar), y el formato «Lista (…)» ya se usa en otras fichas (065). Confirmación para la principal: la regla dice «antes de `Lista`»; si quiere la letra, la revisión se hace al repartir. |

Sin hallazgos nuevos.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
