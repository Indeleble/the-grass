# Historia 088b: Controlador de la herramienta de terreno: área por clics, cota a pasos, vista previa y confirmar

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista (tras 086, 087 y 088a)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r680)

## Contexto
**Origen**: plan del MVP, H3. La parte sin Godot de la herramienta: lo que el jugador dibuja se convierte en un `TerraformingPlan`, se evalúa en el hilo de la consulta y, al confirmar, se revalida y sale por el buzón como `terraforming.confirm`. La obra se aplica al paso siguiente (modo de validación, D129).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 4 (confirmar y revalidar), 5 (resumen), 6 (deshacer), 8, 17, 18 (área por polígono) y 19 (cota única a pasos); casos límite (área menor que `area_min_m2`).
**Pruebas**: CA-58, CA-18 (resumen y botón), CA-14 (un comando con el resultado literal, adaptado al terreno), CA-15, CA-15c, CA-17b, CA-19.
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D7 (consulta en un hilo de `Presentation` sobre una captura, revalidar al confirmar) y D9; ADR-0003 (aprobado), D5 y D7; ADR-0011 (aprobado), `Presentation` sin Godot; ADR-0027 (aprobado), textos.
**Resumen del ADR**: la vista previa corre en el hilo de trabajo de `Presentation` con el evaluador del dueño; confirmar relanza la consulta sobre la publicación más reciente y no envía si la clase, los códigos o el coste necesario cambian.
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `bb8ae57a`)
- Patrón de caminos: `RoadPlanController` (`src/Presentation/Tools/RoadPlanController.cs:31-135`: consulta, revalidación, región declarada), `PlanConfirmation` (`PlanConfirmation.cs:52-170`, atada a `RoadPlan` y a su ensamblador) y `RoadToolFeed` (`RoadToolFeed.cs:14-182`, envuelve la `ISimulationView`, aplica la captura y declara la región).
- Genéricos que se reutilizan: `ToolPlan` (puntos, deshacer, rehacer, descartar; el selector ya crea uno para el terreno, `ValleyView.cs:195-198`), `PreviewQuery<TPlan>`, `ThreadPreviewExecutor`, `CaptureBuilder`, `OrderTracker`, `PlanSummary`, `ConfirmationOutcome`.
- `RoadRejectionTexts` (`RoadRejectionTexts.cs:8-45`) es el patrón de los textos de los motivos.

## Criterios de aceptación
- [ ] CA-58: la cota objetivo arranca en la del terreno de la réplica bajo el primer vértice; 3 pulsaciones de subir desde 120,00 m dan 120,75 m (`height_step_m` = 0,25 de la 088a) y 3 de bajar vuelven a 120,00; cada cambio de cota es un paso de deshacer (regla 6). Test antes que la implementación (aserción que falla: la cota tras 3 subidas).
- [ ] Plano: con la subherramienta Excavar o Rellenar, los puntos del `ToolPlan` son el polígono (cerrado hasta el cursor mientras se dibuja, regla 18) y el plano evaluado es `TerraformingPlan(Excavate|Fill, polígono, cota)`; con otra subherramienta de terreno no hay plano `[PREGUNTA: aplicada la recomendada: nivelar, plano inclinado y terraza quedan sin plano en H3]`. Al terminar un área de menos de `min_area_m2`, el trazo se descarta sin preguntar (casos límite).
- [ ] CA-18: con el evaluador real sobre una captura de prueba, el resumen dice «este plano no cambia nada», cuenta 1 problema y confirmar no envía nada; con 89,99 se envía.
- [ ] CA-14 (terreno): un plano sin problemas confirmado envía exactamente un `ConfirmWorkOrderCommand`, el que da `TerraformingPlanEvaluator.CommandOf` sobre la captura revalidada, por `OrderTracker` con la herramienta `terrain`, y la herramienta queda sin plano.
- [ ] CA-15 y CA-17b (revalidación, con `FakeTerraformingReader` de la 086): si entre la vista y la confirmación cambia la clase de la parte o su código, no se envía y el resultado lo dice; si solo cambia una nota o un número dentro de un motivo, se envía.
- [ ] CA-15c: con la consulta «calculando» (ejecutor falso sin entregar), confirmar no envía; con una consulta que falla, no envía y el resumen dice «no se ha podido comprobar el plano».
- [ ] CA-19: 5 puntos, deshacer 2 y rehacer 1 dejan 4; un rechazo del dueño devuelve el plano a la herramienta (regla 8), como en caminos.
- [ ] Región: `TerrainToolFeed`, encadenado con `RoadToolFeed` sobre la misma `CaptureBuilder`, declara la región del plano de terreno con su herramienta abierta y la de caminos con la suya; con las dos cerradas, ninguna (test con los dos feeds encadenados y una vista falsa).
- [ ] Texto del resultado de una confirmación: el estado del panel de un plano de terreno devuelto o sin enviar usa `RoadRejectionTexts.StatusOf` (ya genérico sobre `ConfirmationOutcome`); los textos de cada motivo de las partes son de la 088b3.

## Archivos
Producción: 3 (≤ 5). La cota va separada desde el principio para que el controlador no pase de unas 300 líneas.
- src/Presentation/Tools/TerrainPlanController.cs (nuevo: plano, consulta, revalidación y envío)
- src/Presentation/Tools/TerrainTarget.cs (nuevo: la cota objetivo a pasos y sus pasos de deshacer, CA-58)
- src/Presentation/Tools/TerrainToolFeed.cs (nuevo: como `RoadToolFeed`, sin aplicar la captura dos veces)
Tests: `tests/Presentation.Tests/Tools/TerrainPlanControllerTests.cs`, `tests/Presentation.Tests/Tools/TerrainToolFeedTests.cs` (nuevos).

### Tipos de `Simulation` que abre la vista (prueba de arquitectura)
La 087 ya añade a la lista de `tests/Simulation.Tests/Architecture/ArchitectureTests.cs` `TerraformingPlan`, `TerraformingAction`, `TerraformingPlanEvaluator`, `ConfirmWorkOrderCommand`, `ITerraformingReader` y `WorkOrderEvaluation`. Esta historia añade `TargetCell` y lo que lleve el comando que da `CommandOf` (`ConfirmWorkOrderCommand.Batch`), en el mismo commit que el test que los nombra; sin ello la prueba de arquitectura falla por una razón que no es la de la historia. `WallLine` la añade la 088d y `WorkOrderRejections` la 088b3.

## Fuera de alcance
- Escribir la cota (N), el cuentagotas (P), la cota como diferencia mínima y máxima con el terreno (regla 19, tercer punto), rectángulo, modo lineal, borde con muro, respetar caminos (Ctrl+R), acopios, Ctrl+clic sobre un encargo, «siguiente problema» en el terreno. `[PREGUNTA: aplicada la recomendada: fuera de H3]`
- La parte común con `PlanConfirmation` (revalidar y comparar): si al escribirla se ve duplicada, se saca a una clase compartida en un commit `refactor(...)` aparte y en otra historia si pasa del presupuesto.

## Deuda
- `comprobar-deuda.ps1`: ninguna EXACTA de estos archivos ni CARPETA de `src/Presentation/Tools/`.

## Qué cambia en el hash, la huella y el soak
Nada en la simulación. Sin soak.

## Dependencias
- Depende de: 086, 087 (evaluador y `CommandOf`), 088a (`height_step_m`, `min_area_m2`).
- Desbloquea: 088b2, 088b3, 088c.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es de la 088c)
- [ ] /revisar-codigo aprobado.
