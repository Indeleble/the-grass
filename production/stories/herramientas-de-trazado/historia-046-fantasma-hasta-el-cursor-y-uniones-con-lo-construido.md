# Historia 046: El camino fantasma hasta el cursor, con sus uniones con lo construido

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso (partida: esta ficha es la 046a; la 046b, en «Partición»)
> **Rama**: sesion/r583-046
> **Capa**: Presentación
> **Tipo**: UI (lógica en Presentation con test; dibujo con captura)
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md`: el usuario pide que la vista previa muestre la unión que se construirá. Con la 040 se dibujan las piezas de lo ya clicado sin la red construida (lector vacío); falta el tramo desde el último nodo hasta el punto resuelto y las uniones con los caminos del mundo, que la simulación ya admite (caminos 004 y 005, Hechas; evaluador de cruces, T y uniones compuestas).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 «Camino fantasma» («desde el último nodo hasta el punto resuelto se ve el camino que crearía el clic: su forma ya suavizada y ajustada, su ancho, … su unión con lo que tenga el imán, lo que cambia en el camino existente … La geometría … se actualiza en cada fotograma y es exactamente la del clic»); «Uniones especiales» (cada cruce con varios caminos crea una unión); Requisitos visuales «Camino fantasma» («mismo dibujo que el plano, mismos polígonos, con el borde animado o más tenue») y «Uniones, cruces e intersecciones» («la vista previa muestra cómo quedará cada unión, incluido lo que cambia del camino existente … La unión de la vista previa es la misma que se construye»).
**ADR**: ADR-0016 (aprobado) D6 (fantasma síncrono en el fotograma, incremental: por fotograma solo se rehacen el tramo fantasma y las uniones que toca; ≤ 2 ms p95 en el plano de CA-83; lee la red publicada cerca del cursor); ADR-0017 (aprobado) D9 (≤ 1 ms de CPU por fotograma para la malla; clase «existente que cambia»).
**Ensamblado**: Presentation y Game · **APIs de Godot**: las de la 040

## Criterios de aceptación
- [ ] CA-H046-1: mientras hay un trazo en curso, `PlanMarkModel` añade una parte fantasma desde el último punto hasta el punto resuelto (con su ancla de la 043) y calcula las piezas de la 038 con el lector de la red publicada (el de la captura, 015a, sobre la última `PublishedRoadNetwork`), no con uno vacío. Test antes que la implementación.
- [ ] CA-H046-2: un trazo del plano que cruza un camino construido muestra la plataforma X y las tiras del camino partido como «existente que cambia»; uno que acaba en un tramo construido, la plataforma de 3 ramas (CU-01, CU-02). Lo dibujado es lo que la consulta evalúa (mismas piezas por construcción: misma función, ADR-0016 D8).
- [ ] CA-H046-3: incremental: si el punto resuelto no cambia, no se recalcula; si cambia, solo se rehacen el tramo fantasma y las uniones que toca (test con un contador de piezas reconstruidas).
- [ ] CA-H046-4: coste medido en el plano de CA-83 (1 km, 40 nodos) con el cursor en movimiento: geometría ≤ 2 ms p95 y malla ≤ 1 ms por fotograma; se anotan los números. Si se pasan, se anota y se abre historia; no se baja el límite.
- [ ] CA-H046-5: la parte fantasma se dibuja con el mismo material de su clase y un borde más tenue, y su clase es «calculando» hasta que llegue la consulta (regla 11: sin motivos pegados a la geometría nueva).
- [ ] CA-H046-6 (captura, la revisa el usuario): con un camino construido (muestra de render 023c o partida real), el cursor cruzándolo, acabando en él y pasando cerca de un nodo; semilla anotada.
- [ ] CA-H046-7 (previa r570-044, P3): el anuncio (`JoinSite`) en una T o en un punto del propio plano lee la rama sobre el trazo ajustado que usa el fantasma (el de `RoadPlanAssembler`, con `AxisBranch.StopsOf`), y también la rama nueva con la primitiva real hasta el cursor. Test: un plano con un quiebro redondeado (R mínimo) y una rama a ±0,5° de `union_angulo_min_grados`, medida desde la recta junto a la curva; el anuncio coincide con `CheckAngles` del evaluador por los dos lados.

**Qué debe mirar el usuario en la captura**: que antes del clic se ve la unión que se hará (la plaza redondeada en el cruce y en la T), que el camino existente se ve partido donde se unirá, que el tramo fantasma se distingue de lo ya puesto y que al hacer clic la forma no salta.

## Archivos
Producción: 4, recontados contra `a79dbf7d`.
- src/Presentation/Tools/PlanMarkModel.cs (parte fantasma y lector de la red)
- src/Presentation/Tools/PlanPieceMesh.cs (de la 040: rehacer solo lo que cambia)
- src/Game/Tools/PlanDrawing.cs (borde tenue del fantasma; clase «existente que cambia»)
- src/Game/Tools/RoadToolNode.cs (entrega el punto resuelto por fotograma al modelo)

`[PREGUNTA: aplicada la recomendada: la red publicada llega a RoadToolNode por la 045 (ValleyView), así que aquí no se toca ValleyView; si la 045 no la pasa, se recuenta]`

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

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
