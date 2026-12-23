# Historia 087: Evaluador del plano de terreno: excavar, rellenar y nivelar un área

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista (tras 086)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r680)

## Contexto
**Origen**: plan del MVP, H3 («excavo una zanja desde el río y el agua entra»). Es el evaluador del dueño (terraformación) para el plano de área, sin terraza ni incremental: lo mínimo para que la herramienta enseñe y confirme una excavación o un relleno. `[PREGUNTA: aplicada la recomendada]` Se escribe aquí y no como terraformación 021 porque la 021 incluye la terraza (CA-64) y el cálculo incremental, que H3 no pide; la 021 se queda con esas dos cosas y pasa a depender de esta (propuesta en el informe r680).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 5, 17, 18 (solo modo área por polígono, borde con talud) y 19; `mundo/terraformacion` (aprobada), reglas 1, 8, 11 y 14.
**Pruebas**: `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md`: CA-57, CA-18 (parte del evaluador), CA-76, CA-77b, CA-71c.
**Requisitos**: TR-terra-011 (resto: el plano se calcula en la consulta), TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D5 (resolución a celdas), D8 (un evaluador por dueño) y D9 (plano de terraformación en la consulta); ADR-0003 (aprobado), D2 y D7.
**Resumen del ADR**: el evaluador es código de `Simulation`, sin estado, que solo lee interfaces; la vista y la revalidación lo llaman sobre una captura y el comando sale con el resultado literal.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `bb8ae57a`)
- `GridResolve.ShapeCells(polygon, cellsX, cellsZ)` (`src/Simulation/Geometry/GridResolve.cs:26`) resuelve un polígono a filas de celdas; es la resolución que usan los caminos.
- `ConfirmWorkOrderCommand(Area, Walls, Batch)` (`ConfirmWorkOrder.cs:12`) lleva celdas con su cota (`TargetCell`); `WorkOrderRejections` (`:118-139`) da los códigos 1-10 y el glosario (`glosario-de-identificadores.md`, tabla de motivos de terraformación) sus identificadores de texto (`not_on_map`, `overlaps_work_order`, `batter_does_not_land`, `slope_too_steep`…).
- `RoadPlanEvaluator` (`src/Simulation/Roads/RoadPlanEvaluator.cs:18-102`) es el patrón: `Evaluate` llena la `PlanEvaluation` y otro método público (`SurfacesOf`) da lo que arma el comando.

## Criterios de aceptación
- [ ] CA-57: un área con celdas a 99, 100 y 101 m y objetivo 100 m: con excavar cambia solo la de 101; con rellenar, solo la de 99; con nivelar, las dos; la de 100 nunca. Test antes que la implementación (aserción que falla: las celdas del comando armado no son las esperadas).
- [ ] CA-18 (parte del evaluador): un excavar de 10 × 10 m con objetivo 95,00 sobre llano a 90,00, y con objetivo 90,00, da una sola parte No construible con el motivo `plan_changes_nothing` `[PREGUNTA: aplicada la recomendada: código nuevo; el glosario no tiene fila para «este plano no cambia nada»]`; con 89,99, una parte Construible con coste.
- [ ] Mismos valores al confirmar (ADR-0016 D8): `CommandOf(plan, world)` da el `ConfirmWorkOrderCommand` con las celdas y cotas que se evaluaron; aplicado en una partida de prueba en modo validación, el encargo sale con la misma huella y el mismo trabajo que mostró `Evaluate` sobre la captura de esa partida.
- [ ] CA-76: un área que solapa otro encargo y otra bajo un edificio son No construibles con `overlaps_work_order` y `building_in_footprint` (un caso por test); cada código de `WorkOrderRejections` tiene su identificador del glosario: `WorkOrderRejections.IdOf(ReasonCode)` (nuevo, en `ConfirmWorkOrder.cs`; un código desconocido da `null`) con test parametrizado sobre los 10. La clave de texto de cada identificador es de la 088b3.
- [ ] CA-77b y CA-71c: un relleno que cruza una rambla seca y un nivelar cuyo talud llega a la orilla del río son Construibles, sin ningún motivo ni nota por el agua (terraformación, reglas 11 y 14: el evaluador no lee el agua).
- [ ] Coste en la `PlanEvaluation`: el trabajo del encargo (`Duration` de `WorkOrderEvaluation.Work`) como coste del trabajo y la tierra por sustrato que corta o necesita; dos evaluaciones del mismo plano dan la misma huella (`PlanEvaluation.Fingerprint`).
- [ ] Contorno degenerado (casos límite de herramientas): menos de 3 vértices o un área que no cubre ninguna celda da una parte No construible con `plan_changes_nothing`, nunca una excepción (invariante I1 de `pruebas.md`).
- [ ] Test de cruce (práctica 5 de épica; mide el riesgo (a) del plan): en una partida de prueba con río (la del valle de `SimCli`, semilla 1), una zanja de 2 m × 20 m con objetivo 0,5 m por debajo de la lámina del río, dibujada desde la orilla hasta fuera sin entrar en el cauce, confirmada con el comando de `CommandOf`, deja agua visible (`profundidad_visible_min_m`) en su celda más lejana antes de 1 día de juego `[PREGUNTA: aplicada la recomendada: 1 día; el test anota en su salida los pasos que tardó]`. `[Trait("Category", "Slow")]` si pasa de 10 s.

## Archivos
Producción: 3 (≤ 5).
- src/Simulation/World/Terraforming/TerraformingPlanEvaluator.cs (nuevo: `IPlanEvaluator<TerraformingPlan>`, `Evaluate` y `CommandOf`; resuelve el polígono con `GridResolve.ShapeCells`, filtra por acción y llama a `world.Terraforming`)
- src/Simulation/World/Terraforming/TerraformingPlan.cs (si hace falta algo del plano para resolverlo, p. ej. el polígono como `ReadOnlySpan<Mm2>`)
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs (`WorkOrderRejections.IdOf`: código → identificador del glosario)
Tests: `tests/Simulation.Tests/World/Terraforming/TerraformingPlanEvaluatorTests.cs` (nuevo), `tests/Simulation.Tests/World/Terraforming/DitchFromTheRiverTests.cs` (nuevo, el de cruce), y la lista de la prueba de arquitectura (`tests/Simulation.Tests/Architecture/ArchitectureTests.cs`) con los tipos que la vista podrá nombrar y que esta historia abre: `TerraformingPlan`, `TerraformingAction`, `TerraformingPlanEvaluator`, `ConfirmWorkOrderCommand`, `ITerraformingReader` y `WorkOrderEvaluation` (los usa la vista de la 088b). `TargetCell`, `WallLine` y `WorkOrderRejections` los añaden 088b, 088b3 y 088d con sus usos.

## Fuera de alcance
- Modo lineal (zanja con ancho, profundidad relativa y pendiente de fondo: CA-59 a CA-59d), rectángulo, borde con muro, plano inclinado, terraza, «respetar caminos» con franja excluida (CA-68 a CA-71b), acopios y su línea (CA-74, CA-75). `[PREGUNTA: aplicada la recomendada]` Un área que pisa un camino queda como la deje la validación de hoy; la franja excluida llega con otra historia.
- El cálculo incremental y su hash (terraformación 021).
- Muro libre: 088d.

## Deuda
- `comprobar-deuda.ps1`: CARPETA en `World/Terraforming/`: TD-459, TD-462, TD-483, TD-503-505, TD-508-512. **TD-462** (el comando de confirmar no lleva huella) tiene destino en la 021; con esta historia su disparador («con vista previa») se cumple: el informe de la sesión lo dice y la principal decide si pasa aquí (sería `ConfirmWorkOrder.cs` y su códec, dentro del presupuesto) `[PREGUNTA: aplicada la recomendada: queda en la 021; la revalidación de la herramienta, regla 4, cubre H3]`.

## Qué cambia en el hash, la huella y el soak
Nada en el estado: el evaluador es puro y el comando ya existe. Hash del día 1 12:00 sin cambio; sin soak. El test de cruce corre una partida en un test, no cambia `SimCli`.

## Dependencias
- Depende de: 086.
- Desbloquea: 088b, 088b3, 088d.
- En paralelo con: 088a.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: sin cambio de estado ni de hash)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
