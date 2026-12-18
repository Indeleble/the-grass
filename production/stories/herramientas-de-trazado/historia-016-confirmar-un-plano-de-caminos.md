# Historia 016: Confirmar un plano de caminos: revalidar y enviar la orden

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso. (Antes: Lista, espera a 015b-3.) /story-readiness del 2026-12-18 contra `main` en 10f30d6c: criterios y enlaces en orden; 3 archivos de producción (`RoadPlanAssembler.cs`, `PlanConfirmation.cs`, `ArchitectureTests.cs`; el test de arquitectura no cuenta si se tiene por test) nuevos en `src/Presentation/Tools/`; hoy no existen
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
- [ ] CA-H016-1: el plano de la herramienta (011) se convierte en un `RoadPlan` de camino de tierra en «seguir el terreno», con sus puntos en milímetros tal como se colocaron (sin volver a redondear).
- [ ] CA-H016-2: con alguna parte no construible, confirmar no envía nada, dice cuántos problemas hay y da la primera parte para llevar la vista allí («siguiente problema» recorre en el orden de la regla 4).
- [ ] CA-H016-3: confirmar pasa a Confirmando y lanza una consulta (012) sobre la última publicación; si clase, códigos de motivo o coste necesario difieren de lo visto, o si la vista estaba «calculando» o con error, no envía y vuelve a Plano marcando la primera diferencia.
- [ ] CA-H016-4: si coinciden, envía `roads.build` con la huella por el seguidor de órdenes (009): el plano queda Sin plano y la orden «en cola» con el plano guardado para que pueda volver.
- [ ] CA-H016-5: una orden rechazada o retirada devuelve su plano a la herramienta (011, CA-H011-6) con el motivo del rechazo.
- [ ] CA-H016-6: `Presentation` puede nombrar, uno a uno, `BuildRoadCommand`, `BuildRoadSection`, `BuildRoads`, `RoadPlan`, `RoadPlanSection`, `RoadPlanMode`, `RoadProfileMode` y `RoadPlanEvaluator` (ADR-0016 D7 y D8: la vista arma la orden, con sus tramos, su modo de planta y su modo de alzado, y evalúa con el evaluador del dueño); se añaden a lo permitido de `ArchitectureTests` con su porqué, y ningún otro tipo de `TheGrass.Simulation.Roads`.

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
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanConfirmationTests"`: 20 tests de `PlanConfirmationTests` fallan, todos con `System.NotImplementedException : The method or operation is not implemented.` en las firmas vacías de `RoadPlanAssembler.Assemble`, `PlanConfirmation.Confirm`, `Poll`, `NextProblem`, `IsConfirming` y `Outcome` (los criterios aún sin código; p. ej. CA-H016-4 `WhenTheyCoincide_TheOrderIsSentWithTheFingerprint_AndThePlanLeavesTheTool` no llega a su `Assert.IsType<BuildRoadCommand>`). · **Verde final**: —

## Dependencias
- Depende de: 009 y 011 (hechas) y 015b-3.
- Deuda de la revisión de 012 con disparador aquí: al revalidar el mismo plano y versión con una captura nueva, `PreviewQuery.CanConfirm` conserva la respuesta anterior; confirmar no puede fiarse de ella (lo cubre el test de CA-H016-3).
- Desbloquea: 025.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
