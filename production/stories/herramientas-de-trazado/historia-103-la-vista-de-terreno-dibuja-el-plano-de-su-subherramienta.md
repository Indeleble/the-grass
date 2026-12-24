# Historia 103: La vista de terreno dibuja el plano de la subherramienta que lo trazó (puerto para Muro y Rellenar)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista (tras 096, 098, 099, 100 y 100b; antes de 103b, 088d y 089b)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (r743: nace del hallazgo M7 de la previa r745 sobre la 088d y la 089b)

## Contexto
**Origen**: hallazgo M7 de `production/informes/revisiones/previa-r743-fichas-rejilla.md`. La 088d (Muro) y la 089b (Rellenar) contaban 5 archivos cada una y las dos necesitaban además `TrenchSight.cs`: lo que se dibuja no sale del plano del controlador, sino de un segundo plano que `TrenchSight` arma por su cuenta, siempre de zanja. Práctica 6 de épica («puerto primero»): se saca aquí lo común, con un doble de prueba, para que cada subherramienta nueva se añada en un solo sitio.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 6, 7 (el plano de la herramienta activa «se ve como plano»), 18 y 19; requisitos visuales, «lo dibujado es lo validado».
**Pruebas**: no hay CA propio en `pruebas.md`; los criterios son los de esta ficha (CA-H103-n).
**Requisitos**: TR-trazado-007 (dibujo del plano), TR-trazado-008 (lógica de presentación probada sin Godot), TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D2, D6 y D7.
**Ensamblados**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `9c472de5`)
- El plano se arma en dos sitios, los dos fijos a `Excavate`/`Line` con el ancho y la profundidad de `TrenchOptions`: `TerrainPlanController.Assemble` (`TerrainPlanController.cs:150-157`) y `TrenchSight.PlanOf` (`TrenchSight.cs:114-116`).
- Cuatro sitios miran si la subherramienta es Excavar: `TrenchSight.Excavates` (`TrenchSight.cs:65`, que decide `TakeDrawing` `:76-83` y `TakeGhost` `:95`), `TerrainPlanController.Excavates` (`TerrainPlanController.cs:77`, que decide `PlanStamp`, `HasEvaluatedPlan` y `Confirm` `:133`) y, en Game, `TerrainToolNode.Excavates` (`TerrainToolNode.cs:202`) y el `DrawingTarget` (`:114`); los dos de Game son de la 103b.
- `TrenchSight.SizeText` (`TrenchSight.cs:48-62`) y el alcance de `ChunksOf` (`TerrainPlanController.cs:218`) leen `tool.Trench` directamente.
- `TerrainTool(Plan, Trench, Options)` es un registro sin comportamiento, declarado en `TerrainPlanController.cs:30` (archivo de 424 líneas).
- La 096, la 098, la 099 y la 100b cambian estos mismos sitios (por eso van antes): la 096 hace que la zanja pendiente se vea con cualquier subherramienta de terreno, la 098 quita `shape`, y la 099 y la 100b llevan a `Assemble` y a `PlanOf` el valor de cada trazo. Ninguna añade archivos a la lista de abajo; al empezar se relee el código.

## Decisiones de esta ficha
- **Un plano, un dueño.** El `ToolPlan` de terreno es uno para todas las subherramientas y `TerraformingPlan.Action` es única: el plano pendiente es de la subherramienta con la que se puso su primer punto (su **dueña**), y lo sigue siendo mientras el plano tenga contenido o pasos que rehacer (`ToolPlan.HasContent`, `ToolPlan.CanRedo`). Vacío y sin nada que rehacer, la dueña es la subherramienta activa. `[PREGUNTA: aplicada la recomendada: es la regla que ya aplicaba la 089b («un plano es de una sola acción»), dicha una vez para las tres subherramientas]`
- **Un solo sitio arma el plano.** `TerrainTool` pasa a `src/Presentation/Tools/TerrainTool.cs` y tiene una tabla de subherramientas que dibujan (`ITerrainSubTool`, nombre orientativo): cada una da el `TerraformingPlan` de unos trazos y las cantidades de su etiqueta. En esta historia la tabla solo tiene Excavar, hecha sobre `TrenchOptions` sin tocar `TrenchOptions.cs`. La 088d y la 089b añaden la suya en `TerrainTool.cs` y no tocan `TerrainPlanController.cs` ni `TrenchSight.cs`.
- **La fuente de `Size` (historia 100) la pone `TerrainTool`**: da el valor vigente de la zanja solo cuando la dueña es Excavar; con otra dueña no da valor y el plano no corta. Sustituye a la que `TrenchOptions` registra en su constructor (la 100 la hace sustituible, CA-H100-12).

## Criterios de aceptación
- [ ] CA-H103-1 (el dibujo sigue a la dueña): con un doble de prueba registrado para Muro que da un plano `FreeWall`/`Line` de 1 m de ancho, y Muro activa, dos clics dan en `TrenchSight.TakeDrawing` una marca y piezas de ese plano (banda de 1 m, no del ancho de la zanja), y `TakeGhost` da el tramo hasta el cursor con ese ancho. Test antes que el cambio, en `TrenchSightTests` (firmas que compilen primero; aserción que falla: `Assert.NotEmpty(drawing.Pieces.Pieces)`, hoy vacío con otra subherramienta).
- [ ] CA-H103-2 (un solo plano): lo que `TerrainPlanController` consulta y confirma y lo que `TrenchSight` dibuja salen de la misma función de `TerrainTool`; `TrenchSight.PlanOf` desaparece. Con el doble de Muro, el plano que recibe el evaluador es igual (`Equals`) al que se dibuja; con Excavar, los tests de la 099 y la 100b siguen en verde sin tocar aserciones (el valor de cada trazo).
- [ ] CA-H103-3 (dueña): zanja de dos puntos sin confirmar y se pasa a Muro (con su doble): el plano sigue siendo de zanja, se ve como plano con su clase (096, CA-H096-2), `TerrainTool.CanDraw` es falso, no hay fantasma ni etiqueta del muro y no se consulta ni se confirma (como hoy fuera de Excavar). Deshacer hasta vaciar el plano no cambia la dueña mientras haya algo que rehacer; rehacer devuelve la zanja como zanja. Descartar el plano (o confirmarlo) y poner un punto con Muro activa: la dueña es Muro.
- [ ] CA-H103-4 (subherramienta sin plano): con Nivelar, Plano inclinado o Bancal activas (sin entrada en la tabla) y el plano vacío, no hay plano, dibujo, fantasma ni etiqueta, `CanDraw` es falso y `Confirm` no envía nada.
- [ ] CA-H103-5 (fuente de `Size`): con dueña Excavar, P1, P2 con 2 m, ensanchar y P3 corta como en CA-H100-1. Con dueña Muro (doble), P1, P2, un cambio de valor del doble (`ToolPlan.Adjust`) y P3 dan un solo trazo en curso (P1, P2, P3) y ningún trazo terminado. Test en `TerrainToolTests`.
- [ ] CA-H103-6 (etiqueta y alcance): `TrenchSight.SizeText` escribe las cantidades que da la dueña cuando `CanDraw` (con Excavar, «ancho · profundidad» como hoy; con el doble, su única cantidad), y se reescribe solo cuando cambian o cambia el idioma. `ChunksOf` calcula el alcance con el ancho de los trazos del plano armado, no con `tool.Trench` (un plano de ancho 0 no falla).
- [ ] CA-H103-7 (sin cambio para la zanja): el resto de `TrenchSightTests`, `TerrainPlanControllerTests` y `TrenchOptionsTests` sigue en verde sin tocar aserciones. `TerrainTool` conserva su constructor `(Plan, Trench, Options)` y `TrenchSight` el suyo, así que `src/Game` compila sin cambios (el montaje es de la 103b). Mover el registro a su archivo va en un commit `refactor(...)` aparte, antes.
- [ ] `TerrainToolValues` (nombre orientativo): un registro en `TerrainTool.cs` con los valores de `data/` que necesitarán Muro y Rellenar y que hoy no llegan a Presentation (`height_step_m`, `min_area_m2` y el índice de `default_wall_material`; la altura máxima del material no hace falta: la valida el dueño, `wall_too_high`), como propiedad opcional de `TerrainTool`. Aquí solo se declara; la 103b lo rellena. Sin valores por defecto de diseño en el código: sin él, una subherramienta que lo necesite no se registra.

## Archivos
Producción: 3 (≤ 5), contados contra `9c472de5`.
- src/Presentation/Tools/TerrainTool.cs (nuevo: recibe el registro `TerrainTool`; la tabla, la dueña, el plano de unos trazos, `CanDraw`, la etiqueta, la fuente de `Size` y `TerrainToolValues`)
- src/Presentation/Tools/TerrainPlanController.cs (pierde el registro; `Assemble`, `Excavates`, `PlanStamp`, `HasEvaluatedPlan`, `Confirm` y `ChunksOf` preguntan a `TerrainTool`)
- src/Presentation/Tools/TrenchSight.cs (`Excavates`, `TakeDrawing`, `TakeGhost`, `SizeText`; sin `PlanOf`)
No se tocan `TrenchOptions.cs`, `TrenchMarks.cs` (ya dibuja el plano que le den), `ToolPlan.cs`, `TerrainToolFeed.cs` (no nombra la subherramienta ni `Trench`) ni nada de `src/Game`. Si hiciera falta alguno: parar y consultar.
Tests: `tests/Presentation.Tests/Tools/TerrainToolTests.cs` (nuevo), `TrenchSightTests.cs`, `TerrainPlanControllerTests.cs` y `TerrainPlanControllerHarness.cs`.

## Fuera de alcance
- El nodo y el montaje (clic, fantasma y etiqueta con otra subherramienta; pasar `TerrainToolValues`): **103b**.
- El plano del muro y el del relleno, sus opciones y sus teclas: 088d y 089b.
- El mensaje del clic ignorado: 092.

## Dependencias
- Depende de: 096, 098, 099, 100 y 100b (mismos archivos; van antes). En serie con 088e y 092 (`TerrainPlanController.cs`).
- Desbloquea: 103b, 088d y 089b. Puede encadenarse con la 103b en la misma sesión («Cadenas de historias»).

## Deuda
Pasar `tools/comprobar-deuda.ps1 -Archivos src/Presentation/Tools/TerrainPlanController.cs,src/Presentation/Tools/TrenchSight.cs` al empezar.

## Qué cambia en el hash, la huella y el soak
Nada: solo presentación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: la zanja se ve igual; la captura es la de la 103b.)
- [ ] /revisar-codigo aprobado.
