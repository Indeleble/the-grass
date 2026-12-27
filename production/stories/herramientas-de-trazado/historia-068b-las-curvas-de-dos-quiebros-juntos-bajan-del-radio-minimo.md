# Historia 068b: Las curvas de dos quiebros muy juntos bajan del radio mínimo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso (2026-12-27, r974)
> **Rama**: sesion/r974-068b
> **Capa**: Simulación (redondeo y evaluador de caminos)
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27

## Contexto
**Decisión del usuario (2026-12-24): «Curvas sin limite»** (`interfaz/herramientas-de-trazado`, regla 11, «Dos quiebros muy juntos»; `logistica/caminos`, regla 2): si las curvas de radio mínimo de dos quiebros seguidos no caben en el tramo que comparten, las dos bajan del radio mínimo lo que haga falta, sin tope, y el plano se puede construir. Solo en ese caso.

**Cómo está hoy**: `StraightStroke.DropOverlapping` descarta las dos curvas que se pisan, `Fillet.Round` no da arco si no cabe en el lado, y `RoadPlanLimits.ReasonsOf` rechaza todo arco bajo el mínimo. La orden de construir solo lleva trazos (`BuildRoadSection`), y el evaluador los recibe partidos en un tramo por cada par de nodos (079): la excepción se **reconoce por la geometría de todo el plano** (dos curvas tangentes, seguidas o separadas por una recta, cuyas curvas de radio mínimo no cabrían), sin campo nuevo en la orden, para que un mod no pueda quitarse el radio mínimo. Un arco partido en dos mitades por un nodo cuenta como uno.

[PREGUNTA: aplicada la recomendada] (especificación, Preguntas abiertas, 22–25): mismo radio para las dos curvas; sin aviso nuevo; si no sale arco en milímetros, el quiebro queda como se dibujó y se acepta; solo modo recto, sin cambiar mover un nodo.

## Criterios de aceptación
Caso mínimo (mm): `(100000,100000)→(120000,100000)→(106000,110000)→(126000,110000)`, camino de tierra (radio mínimo 3 m).
- [ ] CA-H068b-1: `StraightStroke.Round` da dos arcos tangentes, en orden y sin pisarse, de radio menor que el mínimo e iguales entre sí (± 1 mm de flecha), que juntos usan el tramo compartido (test sin Godot; fallo inicial: no hay ningún arco).
- [ ] CA-H068b-2: ese plano, partido por `StrokeNodes` como lo manda la herramienta, sale Ajustada, sin `min_radius` ni motivo nuevo, y `roads.build` lo acepta (test sin Godot; fallo inicial: `min_radius`).
- [ ] CA-H068b-3: lo mismo con el plano recorrido al revés, con los dos quiebros en el mismo sentido y con tres quiebros seguidos.
- [ ] CA-H068b-4: sin tope: con el tramo compartido tan corto que no sale arco en milímetros, el quiebro queda como se dibujó y el plano se construye. Si el otro quiebro sí saca arco y llega a ese vértice sin tangencia, esa unión queda exenta del `min_radius` de la 084 (CA-H084-2 y 2b), dentro de un tramo o entre dos.
- [ ] CA-H068b-5: solo en ese caso: un quiebro solo con un lado corto, un quiebro que no cabe en un lado no compartido y un arco suelto bajo el mínimo escrito a mano en la orden siguen dando `min_radius`.
- [ ] CA-H068b-6: las piezas del caso mínimo y de radios menores que medio ancho tienen contorno simple y antihorario.
- [ ] CA-H068b-7: los planos construibles de los tests de 038/039/040/057/066/067 no cambian; hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00).

- [ ] CA-H068b-8 (previa de la 041, 2026-12-26): la etiqueta del plano del caso mínimo sale «Ajustada» **sin** `tools.reason.min_radius`, aunque sus arcos lleven `IsAdjusted` (CA-H068b-2 y `pruebas.md` CU-05): el texto «Limitada por el radio mínimo» (041c) sería falso, porque quedan por debajo y el mínimo no las limita. Una curva abierta al radio mínimo sigue diciéndolo (test en `tests/Presentation.Tests`).

**Antes de desarrollar, contar o partir** (práctica de épica 1): CA-H068b-8 toca al menos `src/Presentation/Tools/PlanMarkBuilder.cs`, que hoy solo sabe de cada tramo si se ajustó (`SectionSource.IsAdjusted`, `PlanGhost.cs`), no si bajó del mínimo. Con los 5 de abajo son 6 o 7: la principal decide si el criterio pasa a una parte de Presentación de esta historia.

## Archivos
Producción, contada contra `main` en `1827662c` (5, sin CA-H068b-8):
1. `src/Simulation/Geometry/StraightStroke.cs`: repartir el tramo en vez de `DropOverlapping`.
2. `src/Simulation/Geometry/Biarc.cs` (`Fillet`): arco con el alcance dado, sin radio mínimo.
3. `src/Simulation/Roads/TightKinks.cs` (nuevo): qué arcos del plano entran en la excepción.
4. `src/Simulation/Roads/RoadPlanLimits.cs`: `Clamped`, que ya recibe el plano entero, marca esos arcos (siempre recalculados) y `ReasonsOf` no los rechaza.
5. `src/Simulation/Roads/RoadPlan.cs`: la marca en `RoadPlanSection`.

Repaso r788 contra `af97825f` (leído, sin ejecutar): `DropOverlapping` sigue en `StraightStroke.cs:202-212` y los cinco archivos están libres.

**No toca** `RoadPlanEvaluator.cs` (reclamado por `r691-079b`) ni `RoadPlanJunctions.cs` / `RoadPlanTopology.cs` (`r778-caminos-074`, sin integrar): `RoadPlanTopology` ya llama a `Clamped`. Si para CA-H068b-2 o 6 hiciera falta alguno (por ejemplo, un motivo de solape del evaluador), la sesión para y avisa: no cabe en los 5.

## Fuera de alcance
Modos curva y libre (`StrokeFitting.cs`), mover un nodo en Editar y la esquina interior (pregunta 19).

## Dependencias
- Depende de: 068 (las piezas aguantan quiebros cerrados). Tras la 084 (mismos `StraightStroke.cs` y `RoadPlanLimits.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Evidencias
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TightKinksTests|FullyQualifiedName~TightStraight|FullyQualifiedName~StraightStrokeTests|FullyQualifiedName~RoadPlanLimitsTests" -m:1`: 30 fallan, 66 pasan.
```
TwoKinksWithoutRoom_ShareTheLegWithArcsOfOneRadius: Expected: [False, True, True, False], Actual: [False, False, False]
KinksWithoutRoomForTheirArcs_AreBuiltHoweverThePlanIsWritten(name: "smallest"): Assert.Empty() Failure: Collection: ["min_radius", "min_radius"]
TwoKinksCloserThanTheirCuts_AreBuilt(offsetMm: -10): Expected: Buildable, Actual: NotBuildable
```
