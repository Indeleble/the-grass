# Historia 096: Con la herramienta de caminos, la zanja sin confirmar se ve tenue y «pendiente»

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (la 095 está en `main`; recontada contra `f39cc591` por r769: 3 archivos, las premisas siguen y `PlanDrawing.Redraw` ya admite `pending`). En serie tras la 105 y la 104 (`TerrainPlanController.cs`)
> **Capa**: Presentación
> **Tipo**: Lógica (con captura)
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (r741, de la previa r740)

## Contexto
**Origen**: previa r740 de la 088c (captura 4: la zanja se ve a plena intensidad desde Caminos). Parte 2 de 2; la 1 es la 095.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 7; requisitos visuales, «Plano sin confirmar».
**Pruebas**: CA-03e (la parte del terreno).
**Requisitos**: TR-trazado-007 (dibujo del plano), TR-trazado-008 (lógica de presentación probada sin Godot), TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D6; ADR-0017 (aprobado).
**Ensamblados**: Presentation y Game · **APIs de Godot**: las de la 095

### Qué hay hoy (leído en el código, `61e283c5`)
- `TrenchSight.Excavates` (`TrenchSight.cs:65`) es cierto con cualquier herramienta abierta si la última subherramienta de terreno es Excavar: desde Caminos la zanja se ve como activa; con otra subherramienta de terreno no se ve.
- `TerrainPlanController.View` (`TerrainPlanController.cs:85-86`, por `HasEvaluatedPlan`) da null si la subherramienta no es Excavar: la zanja saldría sin clase, también desde Caminos.
- `TakeDrawing` solo rehace el dibujo si cambian la versión o el resultado (`:76-77`): pasar de Caminos a Terreno no cambia ninguno de los dos.

## Criterios de aceptación
- [ ] CA-H096-1: con Caminos activa y una zanja sin confirmar, `TakeDrawing` da un dibujo marcado pendiente, con la única marca de texto `tools.mark.pending_plan`, sin avisos de «tramo sin excavar», y sin fantasma. Test antes que el cambio (firma que compile primero; aserción que falla: el dibujo no está marcado pendiente). `[PREGUNTA: aplicada la recomendada: los avisos del plano pendiente no se muestran hasta volver a su herramienta]`
- [ ] CA-H096-2: con la herramienta de terreno activa y cualquier subherramienta (Nivelar, Rellenar...) la zanja sin confirmar se ve como plano, no tenue (regla 7: el de la herramienta activa «se ve como plano»), con sus avisos y conservando su clase; el fantasma, solo con Excavar. Desde Caminos se ve pendiente y con su clase sea cual sea la última subherramienta elegida. `TerrainPlanController.View` da la respuesta de la versión actual del plano con cualquier subherramienta; no se consulta ni se confirma fuera de Excavar (si el plano cambia fuera de Excavar, por deshacer, queda sin clase hasta volver). Cambian dos tests que hoy fijan lo contrario: `WithAnotherSubTool_NothingIsDrawn` (`TrenchSightTests.cs`) y la aserción `Assert.Null(Controller.View)` de `WithAnotherSubTool_ThereIsNoPlan_AndConfirmSendsNothing` (`TerrainPlanControllerTests.cs`).
- [ ] CA-H096-3: cambiar de Terreno a Caminos y volver da un dibujo nuevo en cada cambio, aunque la versión del plano no cambie; sin cambios, `TakeDrawing` devuelve null.
- [ ] CA-H096-4: sin herramienta abierta no se dibuja nada (tests de la 088c en verde sin cambiarlos, salvo los dos de CA-H096-2); sin contenido no hay marca.
- [ ] Captura (la revisa el usuario): desde Caminos, la zanja pendiente tenue y con «pendiente»; junto con la de la 095, los dos sentidos de CA-03e.

## Archivos
Producción: 3 (≤ 5).
- src/Presentation/Tools/TrenchSight.cs
- src/Presentation/Tools/TerrainPlanController.cs (`View` con cualquier subherramienta)
- src/Game/Tools/TerrainToolNode.cs (pasa el estado al dibujo; si la 097 se integra antes y el dibujo pasa a `TrenchOverlay.cs`, es ese archivo)
Tests: `TrenchSightTests.cs` y `TerrainPlanControllerTests.cs` en `tests/Presentation.Tests/Tools/`.

## Dependencias
Depende de: 095 (parámetro de `PlanDrawing` y clave de texto). En serie con 097 y 088e2 (`TerrainToolNode.cs`), y con 098 y 100b (`TrenchSight.cs`).
Repaso r788 contra `af97825f` (leído, sin ejecutar): el defecto sigue (`TrenchSight.cs:65`, `TerrainPlanController.cs:82-86`); `TerrainPlanController.cs` lo reclama `r774-herramientas-105-104`, sin integrar: **no se puede lanzar hasta integrarla**.

## Deuda
Pasar `tools/comprobar-deuda.ps1` al empezar.

## Qué cambia en el hash, la huella y el soak
Nada: solo presentación.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests antes que el cambio y captura.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
