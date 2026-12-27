# Historia 088b: Controlador de la zanja: trazo, ancho y profundidad, vista previa y confirmar

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r683: zanja lineal; tras la previa r684: tope de profundidad y ancho a pasos de 2 m)

## Contexto
**Origen**: plan del MVP, H3, y decisión del usuario del 2026-12-23 (la zanja se traza como un camino). La parte sin Godot de la herramienta: los puntos del trazo, el ancho y la profundidad se convierten en un `TerraformingPlan(Excavate, Line, …)`, se evalúa en el hilo de la consulta y, al confirmar, se revalida y sale por el buzón como `terraforming.confirm`. La obra se aplica al paso siguiente (modo de validación, D129).
**Qué se reutiliza de caminos, tal cual**: `ToolPlan` (puntos, trazos, terminar, deshacer, rehacer, descartar, volver; el selector ya crea uno para el terreno, `ValleyView.cs:198`), el ajuste como paso (088b0), `PreviewQuery<TPlan>`, `ThreadPreviewExecutor`, `CaptureBuilder`, `OrderTracker`, `PlanSummary`, `ConfirmationOutcome` y `RoadRejectionTexts.StatusOf`. **Qué no**: `PlanConfirmation` y `RoadToolFeed` están atados a `RoadPlan` (`PlanConfirmation.cs:48-58`, `RoadToolFeed.cs:30`), así que la confirmación y el feed de terreno son clases propias con el mismo patrón.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 4 (confirmar y revalidar), 5 (resumen), 6 (deshacer), 8, 9 (opciones recordadas), 17, 18 (modo lineal) y 19 (profundidad relativa, fondo horizontal).
**Pruebas**: CA-58 (adaptado a la profundidad), CA-59b, CA-14 (un comando con el resultado literal, adaptado al terreno), CA-15, CA-15c, CA-17b, CA-19.
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D7 (consulta en un hilo de `Presentation` sobre una captura, revalidar al confirmar) y D9; ADR-0003 (aprobado), D5 y D7; ADR-0011 (aprobado), `Presentation` sin Godot; ADR-0027 (aprobado), textos.
**Resumen del ADR**: la vista previa corre en el hilo de trabajo de `Presentation` con el evaluador del dueño; confirmar relanza la consulta sobre la publicación más reciente y no envía si la clase, los códigos o el coste necesario cambian.
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-58 (profundidad): la profundidad arranca en `default_trench_depth_m` (1,00); 3 pulsaciones de bajar (RePág) dan 1,75 m y 3 de subir (AvPág) vuelven a 1,00 (`height_step_m` = 0,25); subir con 0,25 no la deja en 0 ni negativa, y bajar no pasa de `max_trench_depth_m` (088a; 5 m): desde 4,75 m, una bajada da 5,00 y la siguiente no cambia nada ni cuenta como `Adjust` (H6 de la previa r684). Cada cambio es un `ToolPlan.Adjust` (088b0). `[PREGUNTA: aplicada la recomendada: AvPág «sube» el fondo, es decir, menos hondo]`. Test antes que la implementación (aserción que falla: la profundidad tras 3 bajadas).
- [ ] CA-59b: el ancho avanza de 2 m en 2 m (`stroke_width_step_m`, múltiplo de la celda: lo elegido es lo que se cava, H1 de la previa r684): con ancho 6 m, reducirlo a pasos se detiene en 2,00 m; desde 18 m, aumentándolo, en 20,00 m. Cada cambio es un `Adjust`.
- [ ] Opciones recordadas (regla 9): tras confirmar o descartar, la zanja siguiente arranca con el último ancho y la última profundidad.
- [ ] Plano: con la subherramienta Excavar, cada trazo del `ToolPlan` (también el que está en curso) es una polilínea del plano evaluado `TerraformingPlan(Excavate, Line, trazos, ancho, profundidad)`; con otra subherramienta de terreno no hay plano en esta historia (Rellenar llega con la 089b y Muro con la 088d).
- [ ] CA-14 (terreno): un plano sin problemas confirmado envía exactamente un `ConfirmWorkOrderCommand`, el que da `TerraformingPlanEvaluator.CommandOf` sobre la captura revalidada, por `OrderTracker` con la herramienta `terrain`, y la herramienta queda sin plano. Confirmar con un trazo en curso lo termina primero (regla 4).
- [ ] CA-15 y CA-17b (revalidación, con `FakeTerraformingReader` de la 086): si entre la vista y la confirmación cambia la clase de la parte o su código, no se envía y el resultado lo dice; si solo cambia una nota o un número dentro de un motivo (p. ej. las celdas sin excavar), se envía.
- [ ] CA-15c: con la consulta «calculando» (ejecutor falso sin entregar), confirmar no envía; con una consulta que falla, no envía y el resumen dice «no se ha podido comprobar el plano».
- [ ] CA-19: 5 puntos, deshacer 2 y rehacer 1 dejan 4; un rechazo del dueño devuelve el plano a la herramienta (regla 8), como en caminos.
- [ ] Región: `TerrainToolFeed`, encadenado con `RoadToolFeed` sobre la misma `CaptureBuilder`, declara la región de la banda de la zanja (con sus taludes: la caja de los trazos ampliada con el alcance del talud y el margen de la región de los datos) con su herramienta abierta y la de caminos con la suya; con las dos cerradas, ninguna (test con los dos feeds encadenados y una vista falsa).
- [ ] Texto del resultado de una confirmación: el estado del panel de un plano de terreno devuelto o sin enviar usa `RoadRejectionTexts.StatusOf` (ya genérico sobre `ConfirmationOutcome`); los textos de cada motivo son de la 088b3.

## Archivos
Producción: 3 (≤ 5).
- src/Presentation/Tools/TerrainPlanController.cs (nuevo: plano, consulta, revalidación y envío)
- src/Presentation/Tools/TrenchOptions.cs (nuevo: ancho y profundidad, sus pasos y límites, como `Adjust` del plano; deja el controlador por debajo de unas 300 líneas)
- src/Presentation/Tools/TerrainToolFeed.cs (nuevo: como `RoadToolFeed`, sin aplicar la captura dos veces)
Tests: `tests/Presentation.Tests/Tools/TerrainPlanControllerTests.cs`, `TrenchOptionsTests.cs`, `TerrainToolFeedTests.cs` (nuevos).

### Tipos de `Simulation` que abre la vista (prueba de arquitectura)
La 087 ya añade a la lista de `tests/Simulation.Tests/Architecture/ArchitectureTests.cs` `TerraformingPlan`, `TerraformingAction`, `TerraformingForm`, `TerraformingPlanEvaluator`, `ConfirmWorkOrderCommand`, `ITerraformingReader` y `WorkOrderEvaluation`. Esta historia añade `TargetCell` y lo que lleve el comando que da `CommandOf` (`ConfirmWorkOrderCommand.Batch`, `WorkOrderPart`), en el mismo commit que el test que los nombra. `WallLine` la añade la 088d y `WorkOrderRejections` la 088b3.

## Fuera de alcance
- Pendiente de fondo y cota por vértice (después, decisión del usuario), escribir la profundidad (N), el cuentagotas (P), la cota absoluta y la diferencia mínima y máxima con el terreno (regla 19, tercer punto) `[PREGUNTA: aplicada la recomendada: junto al cursor se ven ancho y profundidad (088c); la cota absoluta, después]`, forma (O), borde (U), respetar caminos (Ctrl+R), acopios, Ctrl+clic sobre un encargo, «siguiente problema» en el terreno.
- La parte común con `PlanConfirmation` (revalidar y comparar): si al escribirla se ve duplicada, se saca a una clase compartida en un commit `refactor(...)` aparte, y en otra historia si pasa del presupuesto.

## Deuda
- `comprobar-deuda.ps1`: ninguna EXACTA de estos archivos ni CARPETA de `src/Presentation/Tools/`.

## Qué cambia en el hash, la huella y el soak
Nada en la simulación. Sin soak.

## Dependencias
- Depende de: 086, 087 (evaluador y `CommandOf`), 088a (pasos, límites y valores iniciales), 088b0 (`Adjust`).
- Desbloquea: 088b2, 088c, 089b, 088d.
- En paralelo con: 088b3.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: commit `03df413e` (firmas vacías), `tests/Presentation.Tests` filtro `Terrain|TrenchOptions`: 30 fallos y 127 superadas, por aserción; p. ej. CA-58 `Assert.Equal() Failure: Expected: 10000, Actual: 0` en la profundidad. Regresión de la revisión, commit `ffb58079`: `SwitchingToTheRoads_LeavesTheirRegionInTheSharedCapture` fallaba con `Assert.Contains() ... Not found: 15`.
**Fallo inicial de la previa r730**, commit `32aa839d`: `TheDeclaredRegion_HoldsTheLongestBatter` fallaba con `Assert.Contains() Failure: Item not found in collection … Not found: 7` y `ARejectedPlanComingBack_CalculatesUntilItsRegionArrives` con `Assert.True() Failure: Expected: True, Actual: False`. Arreglo en `b05ffe0c`.
**Verde final** (2026-12-23, tras `b05ffe0c`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2367 superadas; Simulation 9280 superadas, 1 omitida; 0 fallos. Lentas: `FullyQualifiedName~Tools` de Presentation, 4 superadas; `FullyQualifiedName~Architecture` de Simulation (con lentas), 494 superadas. `dotnet format --verify-no-changes` y `comprobar-premisas.ps1` sin hallazgos.

## Cómo se cablea (para la 088c)
- El feed de terreno va **debajo** del de caminos: `new RoadToolFeed(new TerrainToolFeed(vista, controlador), captura, caminos)`, con la misma `CaptureBuilder` y el mismo `OrderTracker` o uno propio. El de caminos aplica cada publicación; el de terreno no. Al revés, el de caminos cerrado vaciaría la región de la zanja.
- En cada frame: primero `Frame` de caminos y después el de terreno.
- `Game` construye `TerraformingPlanEvaluator` (catálogo de sustratos), `TrenchLimits` (de `DrawingToolParameters`), `TrenchOptions` y `TerrainToolWorld`, con `MaxBatterWidthM` de los datos de terraformación (`TerraformingParameters.MaxBatterWidthM`): la región declarada llega hasta el talud más largo. `Game` no puede nombrar `Simulation.World.Terraforming` (`Game_NamesNoWorkingStateOfTheSimulation`): la 088c necesita resolverlo.
- El panel lee `TerrainToolFeed.Status`, no `RoadRejectionTexts.StatusOf`.
- El controlador lee los **puntos** de cada trazo, no sus arcos (`PlanSpan`): si la 088c deja colocar arcos en el terreno, hay que muestrearlos.

## Decisiones aplicadas sin usuario
- `[PREGUNTA: aplicada la recomendada]` AvPág «sube» el fondo (menos hondo); la profundidad mínima es un paso (`height_step_m`).
- `[PREGUNTA: aplicada la recomendada]` Un trazo de un solo punto no se evalúa (el primer clic no enseña un plano que no cava).
- `[PREGUNTA: aplicada la recomendada]` Un encargo devuelto dice el motivo con `TerrainRejectionTexts` y no con `StatusOf`: los códigos de terraformación (1 a 10) chocan con los de caminos y `not_on_map` se leería «no se puede construir» del camino. Lo demás usa `StatusOf`, como pide el criterio.
- `[PREGUNTA: aplicada la recomendada]` El plano devuelto vuelve con el ancho y la profundidad actuales, no con los que se enviaron (los trazos no los guardan, como en caminos). **Sustituido por las historias 099 y 100b (2026-12-27): cada trazo guarda los suyos y vuelve con ellos.**
- `[PREGUNTA]` La regla 6 de la especificación dice que «una opción se aplica a lo que se dibuja desde ese momento», pero `TerraformingPlan` da un solo ancho y profundidad a todo el plano: cambiarlos afecta también a los trazos ya dibujados (y al plano devuelto). ¿Para todo el plano o solo para lo nuevo? Decisión del usuario. **Decidido (2026-12-24): solo para lo nuevo**, como dice la regla 6; falta historia. (Hecho en 099, 100 y 100b.)

## Revisión de código
Autorrevisión de la sesión (sin subagentes, por norma), tras el filtro sin modelo. Revisión independiente r730 (`previa-r720-terreno-088b.md`): CON DEFECTOS, dos hallazgos corregidos; pendiente el repaso del revisor.
- **Arreglado** (medio, r730): la región no contenía los taludes largos; la caja de cada trazo se amplía con medio ancho, `MaxBatterWidthM` y una celda.
- **Arreglado** (menor, r730): el plano rechazado se consultaba con la región vieja; `TerrainToolFeed.Frame` recoge la confirmación antes de calcular la región.
- **Arreglado** (serio en el cruce de herramientas): al pasar de terreno a caminos, `SetInterest` del feed de terreno escribía su región en la `CaptureBuilder` compartida justo antes de la consulta de caminos, que la daba por llegada. Ahora la región solo se calcula en `Frame`, con su test.
- **Menor, abierto**: `TerrainConfirmation` repite de `PlanConfirmation` la comparación de partes (`FirstDifference`, `CodesOf`) y la devolución de encargos. `PlanConfirmation.cs` no estaba reclamado; queda para un `refactor(...)` en otra historia, como prevé «Fuera de alcance».
- **Deuda**: `comprobar-deuda.ps1` avisa de TD-368 (EXACTA, `ArchitectureTests.cs`) y TD-479 (CARPETA). Ningún disparador se cumple: no hay `global using` en `Game` ni falso fallo, ni lector nuevo con `Span<T>`.
- **Sin más hallazgos**: sin estado de trabajo nuevo en `Presentation` (la prueba de arquitectura admite `TargetCell`, `WorkOrderPart`, `WorkOrderRejections`), sin valores de diseño en código, evaluador sin estado compartido entre los dos hilos.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es de la 088c)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
