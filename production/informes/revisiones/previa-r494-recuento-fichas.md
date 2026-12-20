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

## Último repaso (r497-repaso-docs2, Opus, 2026-12-20)
Diff repasado: `6bb66ebd` (ficha 060: CA-H060-5 y «Archivos»). Filtro: `tools/validar-docs.ps1` 1072 archivos, 0 errores, 0 avisos.

| # | Estado | Comprobación |
|---|---|---|
| M1 | corregido en el texto, pero ver S1 | Los hechos de CA-H060-5 son ciertos: `RoadNetwork.Split` (`RoadNetwork.cs:230-252`) copia solo `_replacements` (`:248`), `Insert` pone `_workOrders` a `default` (`:343`), `RememberWorkOrder` (`:114-118`) es la única escritura y `RoadWorkProgress.cs:33-55` pasa a `Built` sin borrarla. (c) es cierto: `EditRoadHandlers.cs:246-249` da `NotEditable` a todo lo que no es `Built`/`Cut`, y `CanCutAt` (`:297-306`) solo mira la geometría. (a) y (b) son ciertos hoy y siguen siéndolo si `RoadNetwork.Split` no cambia. Hoy `BuildRoadHandler.Split` (`BuildRoadHandler.cs:147-165`) **no** llama a `RememberWorkOrder`: solo `network.Split` (`:164`). |
| S1 | **serio, abierto (nuevo)** | **La ficha ya no describe un defecto alcanzable.** Ningún camino parte un tramo con encargo vivo. Por `BuildRoadHandler`: `RoadPlanEvaluator.CutsOfUnfinishedRoads` (`RoadPlanEvaluator.cs:226-238`, llamado en `:287`) marca `NotBuildable`/`UnfinishedRoad` toda T o X sobre un tramo `ConfirmedNotStarted`, `UnderConstruction` o `Blocked` (D78). `RoadPlanLimits.IsConfirmable` (`RoadPlanLimits.cs:27-32`) lo rechaza en `BuildRoadHandler.Validate` (`BuildRoadHandler.cs:41-43`), y lo prueba `BuildRoadTests.cs:136-160` (`Build_CuttingAnUnfinishedSection_IsNotBuildable`, hash sin cambios). Por edición: `EditRoadHandlers.cs:243-250` (mismo D78). Esa comprobación entró con 010b-3 (`2b8af84d`, 2026-12-14), después del origen de TD-496 (010b-2): el defecto de TD-496 (`deuda-tecnica.md:502`) quedó cerrado entonces sin que se anotara. Escenarios: (1) **CA-H060-1 no se puede probar**: el plan que corta un tramo en obra se rechaza y no llega a `Apply`, así que el test no puede fallar «por la aserción `WorkOrderOf(parte) == encargo`»; el único fallo posible es `NotBuildable`. (2) **El arreglo propuesto añade un defecto**: los únicos tramos que llegan a `BuildRoadHandler.Split` son `Built`/`Cut`, y con la regla de CA-H060-5 («si `WorkOrderOf(id)` no es `null`») copiaría su encargo **terminado** a las partes de toda T sobre un camino construido. Eso es justo lo que (a) y (b) quieren evitar en la edición: cambia la columna guardada y hasheada (`RoadNetwork.cs:291`) y `RoadFootprints.cs:56` les da huella si `TryGetFootprint` aún la guarda. Además, CA-H060-1 (solo en obra) y CA-H060-5 (con cualquier encargo no nulo) se contradicen. (3) CA-H060-2/3 parten de un estado que no existe. **Arreglo propuesto**: retirar la 060 (o dejarla en un único test de regresión de que partir un tramo en obra sigue rechazado por las dos vías, sin código de producción), y pasar TD-496 a «Cerrada: inalcanzable desde 010b-3 (D78, `RoadPlanEvaluator.cs:226-238`, `EditRoadHandlers.cs:243-250`)». Quitar la 060 del orden «060 → 052a». Si se quiere red de seguridad, se aserta en `RoadNetwork.Split` que el encargo del tramo es nulo o está terminado, en lugar de copiarlo. |
| Recuento | correcto en sí, sin objeto | Si la 060 siguiera, serían 1-2 archivos (`BuildRoadHandler.cs` y, si acaso, `RoadFootprints.cs`), y no tocaría `RoadNetwork.cs`. Por eso tampoco se sostiene «va antes que la 052a porque ambas tocan `RoadNetwork.cs`»: con la ficha nueva ya no lo comparten, aunque las dos tocan `BuildRoadHandler.cs` si la 052a lo toca. Se resuelve con S1. |

## Repaso final (r497-repaso-docs2, Opus, 2026-12-20)
Diff repasado: `90f3a8d6` (fichas 052, 052a y 060). Filtro: `tools/validar-docs.ps1` en el worktree de la rama: 1074 archivos, 0 errores, 0 avisos.

| # | Estado | Comprobación |
|---|---|---|
| S1 | corregido | La 060 pasa a `Estado: Descartada`, con `## Motivo` (TD-496 inalcanzable desde 010b-3/D78, con las citas `RoadPlanEvaluator.cs:226-238`, `BuildRoadHandler.cs:41-43`, `EditRoadHandlers.cs:243-250` y `BuildRoadTests.cs:136-160`). El resto de la ficha queda intacto: el diff solo cambia la cabecera y añade el motivo. Se quita el orden «060 → 052a» de la 052 (`:33`) y de la 052a (`:37`). Grep de «060» en 052, 052a, 052b, 061, 063, 065 y el triage: no queda ninguna dependencia. La única mención restante es la 061 `:34`, en «Fuera de alcance», y es correcta. |

Para la principal (fuera de la rama): pasar TD-496 a «Cerrada: inalcanzable desde 010b-3» en `deuda-tecnica.md` y marcar la 060 como descartada en la tabla de la épica.

Veredicto: APROBADA
Hallazgos abiertos: 0
