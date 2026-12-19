# Historia 016: Confirmar un plano de caminos: revalidar y enviar la orden

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r286-herramientas-016
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Origen**: D114 (plano que confirmar y envío de órdenes).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 4 (confirmar, «3 problemas», siguiente problema, revalidación) y regla 8 (en cola, rechazada, plano que vuelve); estados Plano → Confirmando → Sin plano o Plano
**Requisitos**: TR-trazado-002, TR-trazado-004, TR-trazado-006
**ADR**: ADR-0016 (aprobado) D7 («Confirmar»: consulta sobre la publicación más reciente, comparar clase, códigos y coste con lo que el jugador veía; si coinciden, la orden sale por el buzón con la huella) y D2; ADR-0003 (aprobado) D7 (huella) y D8 (buzón).
**Versión del ADR**: ADR-0003 2026-11-30; ADR-0016 2026-12-02
**Ensamblado**: Presentation · **APIs de Godot**: Ninguna

**Comprobado en el código (main, 2026-12-14)**: `BuildRoads.CommandOf(...)` arma `BuildRoadCommand` (tramos y huella) desde un `RoadPlan`; ambos están en `TheGrass.Simulation.Roads`, que `Presentation` no puede nombrar hoy.

## Criterios de aceptación
- [x] CA-H016-1: el plano de la herramienta (011) se convierte en un `RoadPlan` de camino de tierra en «seguir el terreno», con sus puntos en milímetros tal como se colocaron (sin volver a redondear).
- [x] CA-H016-2: con alguna parte no construible, confirmar no envía nada, dice cuántos problemas hay y da la primera parte para llevar la vista allí («siguiente problema» recorre en el orden de la regla 4).
- [x] CA-H016-3: confirmar pasa a Confirmando y lanza una consulta (012) sobre la última publicación; si clase, códigos de motivo o coste necesario difieren de lo visto, o si la vista estaba «calculando» o con error, no envía y vuelve a Plano marcando la primera diferencia.
- [x] CA-H016-4: si coinciden, envía `roads.build` con la huella por el seguidor de órdenes (009): el plano queda Sin plano y la orden «en cola» con el plano guardado para que pueda volver.
- [x] CA-H016-5: una orden rechazada o retirada devuelve su plano a la herramienta (011, CA-H011-6) con el motivo del rechazo.
- [x] CA-H016-6: `Presentation` puede nombrar, uno a uno, `BuildRoadCommand`, `BuildRoadSection`, `BuildRoads`, `RoadPlan`, `RoadPlanSection`, `RoadPlanMode`, `RoadProfileMode` y `RoadPlanEvaluator` (ADR-0016 D7 y D8: la vista arma la orden, con sus tramos, su modo de planta y su modo de alzado, y evalúa con el evaluador del dueño); se añaden a lo permitido de `ArchitectureTests` con su porqué, y ningún otro tipo de `TheGrass.Simulation.Roads`.

## Archivos
- src/Presentation/Tools/RoadPlanAssembler.cs (nuevo)
- src/Presentation/Tools/PlanConfirmation.cs (nuevo)
- tests/Presentation.Tests/Tools/PlanConfirmationTests.cs (nuevo)
- tests/Simulation.Tests/ArchitectureTests.cs

## Fuera de alcance
Rasante fija, pasarelas, curvas y trazo libre; cancelar lo confirmado (regla 6, comando `roads.cancel` de caminos 010c); el diálogo de descartar.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanConfirmationTests"`: 20 tests de `PlanConfirmationTests` fallan, todos con `System.NotImplementedException : The method or operation is not implemented.` en las firmas vacías de `RoadPlanAssembler.Assemble`, `PlanConfirmation.Confirm`, `Poll`, `NextProblem`, `IsConfirming` y `Outcome` (los criterios aún sin código; p. ej. CA-H016-4 `WhenTheyCoincide_TheOrderIsSentWithTheFingerprint_AndThePlanLeavesTheTool` no llega a su `Assert.IsType<BuildRoadCommand>`). · **Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation.Tests 1656 pasan, Simulation.Tests 8582 pasan, 0 fallan; build sin warnings; `dotnet format --verify-no-changes` OK; `tools/comprobar-premisas.ps1` sin hallazgos. Los 20 tests de `PlanConfirmationTests` cubren CA-H016-1 a 5 (`TheStrokesBecomeADirtRoadSection…`, `ThePointsOfThePlan_Arrive…`, `WithPartsThatCannotBeBuilt…`, `TheNextProblem_GoesThrough…`, `AClassThatDiffers…`, `ADifferentCost…`, `AViewThatWasCalculating…`, `WhenTheyCoincide…`, `ARejectedOrder…`, `AWithdrawnOrder…`); CA-H016-6 lo cubre `ArchitectureTests.Presentation_ReadsNoWorkingStateOfTheSimulation` con la lista `ConfirmsARoadsPlan`. Hash de estado sin cambio (C# puro de Presentation): sin SimCli ni soak.

## Dependencias
- Depende de: 009 y 011 (hechas) y 015b-3.
- Deuda de la revisión de 012 con disparador aquí: al revalidar el mismo plano y versión con una captura nueva, `PreviewQuery.CanConfirm` conserva la respuesta anterior; confirmar no puede fiarse de ella (lo cubre el test de CA-H016-3).
- Desbloquea: 025.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado (APPROVED WITH SUGGESTIONS).

## Decisiones propias
- Anchura y tipo del camino de tierra entran como parámetros de `RoadPlanAssembler` (los lee la raíz de `data/`); la historia no dice de dónde salen.
- Un trazo de un solo punto no genera tramo (no es un camino); `SectionStarts` lleva el primer punto de cada tramo para llevar la vista.
- [PREGUNTA: aplicada la recomendada] Lo que el jugador «veía» es la vista del plano antes de terminar el trazo en curso; al terminarlo, la revalidación dice si importa.
- `ConfirmationPorts` agrupa la consulta de la vista, la consulta de revalidación (otra instancia de `PreviewQuery`, para no pisar la de la vista) y el origen de la captura más reciente; la raíz las monta.
- `PlanConfirmation.Poll()` se llama cada fotograma y también recoge las órdenes liquidadas del seguidor (`TakeSettled("roads")`); `Outcome` desaparece cuando el plano cambia.
- `ArchitectureTests`: lista cerrada `ConfirmsARoadsPlan` (8 tipos, con su porqué) y `IsNamedByName` extraído para no pasar la complejidad ciclomática 10.

## Revisión de código
Fecha: 2026-12-18 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `RoadPlanAssembler.cs`, `PlanConfirmation.cs`, `ArchitectureTests.cs`
1. `NextProblem` conserva su cursor al cambiar el plano o la vista — Consecuencia: tras editar, «siguiente problema» puede empezar por la mitad de la lista, no por la primera parte — Propuesta: deuda (disparador: historia de la interfaz de confirmar, 025, que lo conecta al botón; reiniciar el cursor con `plan.Version`)
2. La vista del plano que se evalúa no incluye el trazo en curso, y confirmar lo termina antes de revalidar — Consecuencia: con un trazo en curso la revalidación suele diferir de lo visto (parte nueva) y el jugador debe confirmar dos veces — Propuesta: deuda (disparador: 025/011, si el resumen del plano debe evaluar también el trazo en curso)

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria.md (commit c0f6c8e2), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2026-12-19, aprobado por el usuario: bateria completa PASS (22,9 min, 2026-12-19-bateria.md); 017a y 027b quedan Implementada (sin capturas / rueda no probada).
