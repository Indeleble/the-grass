# Historia 093b: La consulta de terreno calcula la huella y el comando la lleva

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista (tras 093)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r728: partida de la 093 tras la previa r729)

## Contexto
**Origen**: TD-462; segunda mitad de la 093.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 4.
**Requisitos**: TR-trazado-002, TR-trazado-010.
**ADR**: ADR-0003 (aprobado), D7; ADR-0016 (aprobado), D7, D8 y D9 (la evaluación, en el hilo de trabajo, nunca en el principal).
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `3a6dfe3d`)
- `TerraformingPlanEvaluator.Evaluate` ya llama a `world.Terraforming.Evaluate` en el hilo de la consulta (`TerraformingPlanEvaluator.cs:59`).
- `CommandOf` solo resuelve celdas (`:76-80`) y se llama al confirmar, en el hilo de la vista: **no debe evaluar**.
- `PreviewResult` entrega la `PlanEvaluation` entera: lo que la consulta deje en ella llega a la herramienta sin tocar `Presentation`.

## Reglas que fija esta historia
- `Evaluate` calcula `WorkOrderFingerprint.Of` con la evaluación que ya tiene y la deja en `PlanEvaluation.OrderFingerprint` (`default` si no hay celdas que cavar). No entra en `PlanEvaluation.Fingerprint()`.
- `CommandOf(plan, world, seen)` recibe esa huella y la pone en el comando sin volver a evaluar. El parámetro es obligatorio, para que ninguna herramienta lo olvide sin que el compilador avise.

## Criterios de aceptación
- [ ] Test antes que la implementación (aserción que falla: la huella de la evaluación es `default`): tras `Evaluate` sobre una captura, `OrderFingerprint` es igual a `WorkOrderFingerprint.Of` sobre el estado del que sale la captura (con los lectores de captura de `CaptureTerraformingReaderTests`).
- [ ] El comando de `CommandOf` con esa huella, aplicado sin cambios, se acepta; tras cambiar el terreno de la zanja, se rechaza con `ResultChanged`.
- [ ] `CommandOf` no llama a `world.Terraforming`: con lectores que lanzan al pedirlo, devuelve el comando con la huella recibida.
- [ ] Un plano que no cava nada (`Area` vacía) deja `OrderFingerprint` en `default` y lo sigue rechazando la forma del comando, sin excepción.
- [ ] `PlanEvaluation.Fingerprint()` da el mismo valor con y sin `OrderFingerprint`.

## Archivos
Producción: 2 (≤ 5).
- src/Simulation/Preview/PlanEvaluation.cs (`OrderFingerprint`)
- src/Simulation/World/Terraforming/TerraformingPlanEvaluator.cs

Tests: `tests/Simulation.Tests/World/Terraforming/TerraformingPlanEvaluatorTests.cs` y `TrenchFromTheRiverTests.cs` (su llamada a `CommandOf`, línea 155, gana el parámetro). La segunda es `Slow`: se pasan las lentas de `Terraforming`.

## Fuera de alcance
- El envío desde la herramienta (088b).

## Deuda
- Cierra **TD-462** con la 093. `comprobar-deuda.ps1` se pasa al empezar con estos 2 archivos.

## Qué cambia en el hash, la huella y el soak
Nada en el estado ni en el códec. Sin soak propio.

## Dependencias
- Depende de: 093.
- **En serie, antes de la 089a y la 088d**, que tocan `TerraformingPlanEvaluator.cs`: sus comandos llevan huella porque `Evaluate` la calcula para toda evaluación del encargo.
- **Antes de la 088b**, que tiene que pasar a `CommandOf` la `OrderFingerprint` de la evaluación revalidada.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
