# Historia 089b: Rellenar un área en el valle: el área por clics, la cota a pasos y confirmar

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Bloqueada (se rehacen cuando estén integradas la 098 y la 100b)
> **Capa**: Presentación
> **Tipo**: Lógica (con captura)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r723, previa r724: clic ignorado, teclas con zanja pendiente y TD-534)

## Contexto
**Origen**: plan del MVP, H3, y decisión del usuario del 2026-12-23 (rellenar por área, después de la zanja). Usa todo lo de la zanja (controlador, feed, panel, textos, nodo y dibujo) y añade la forma de área y la cota absoluta.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 6, 17, 18 (modo área por polígono, «el área se cierra hasta el punto bajo el cursor») y 19 (cota única a pasos); casos límite (área menor que `area_min_m2`).
**Pruebas**: CA-58, CA-18 (resumen y botón con rellenar), CA-19 (con el área).
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D6 y D7; ADR-0011 (aprobado).
**Ensamblados**: Presentation, Game · **APIs de Godot**: las de la 088c

## Criterios de aceptación
- [ ] CA-58: la cota objetivo arranca en la del terreno bajo el primer vértice (la altura del punto que da `TerrainPicker` al colocarlo); 3 pulsaciones de AvPág desde 120,00 m dan 120,75 m (`height_step_m`) y 3 de RePág vuelven a 120,00; cada cambio es un `ToolPlan.Adjust` (088b0). Test antes que la implementación (aserción que falla: la cota tras 3 subidas).
- [ ] Plano: con la subherramienta Rellenar, cada trazo del `ToolPlan` es un `TerraformingStroke(polígono, 0, cota)` de un `TerraformingPlan(Fill, Area, trazos, …)` (forma de la 099) `[PREGUNTA: aplicada la recomendada: como en la zanja, varios trazos son un solo encargo]`. Al terminar un área de menos de `min_area_m2`, el trazo se descarta sin preguntar (casos límite), termine como termine (doble clic, cambio de subherramienta o confirmar), y deshacer lo recupera como al de un solo punto (`PlanHistory.cs:39-58`). La regla solo vale para áreas: los trazos de zanja no cambian.
- [ ] Un plano es de una sola acción (`TerraformingPlan.Action` es única y el `ToolPlan` de terreno es uno para todas las subherramientas): con trazos de zanja pendientes, en Rellenar el clic no coloca vértices, y al revés; el plano pendiente sigue visible y se puede confirmar o descartar. En Rellenar con una zanja pendiente, AvPág y RePág no hacen nada: no cambian ninguna cota ni añaden un paso al historial de la zanja. Test antes que la implementación. `[PREGUNTA: aplicada la recomendada: no se mezclan excavar y rellenar en un mismo plano; en esta historia el clic ignorado no lleva mensaje. Se aparta de la especificación (casos límite: un clic rechazado muestra un mensaje breve que dice por qué); el mensaje no cabe en los 5 archivos y va en la [092](historia-092-mensaje-del-clic-ignorado-en-terreno.md)]`
- [ ] CA-18 (rellenar): con el evaluador real sobre una captura de prueba, un relleno a la cota del llano dice «este plano no cambia nada», cuenta 1 problema y confirmar no envía; 0,01 m por encima se envía.
- [ ] Dibujo: `TrenchMarks` (088b3) da para un área sus celdas (`GridResolve.ShapeCells`, no la banda de `TrenchMarks.cs:79-80`), cerrado hasta el cursor mientras se dibuja; con uno o dos vértices no falla (test en `Presentation.Tests`).
- [ ] Cableado y captura (la revisa el usuario): con Rellenar, el clic coloca vértices, AvPág y RePág mueven la cota y junto al cursor se ve la cota absoluta («120,75 m»); un relleno en la orilla, confirmado, sube el terreno en el paso siguiente. **Qué debe mirar el usuario**: el relleno sale con el primer sustrato del mapa (`SessionTerraforming.cs:174`, `[PREGUNTA]` ya aplicada en terraformación), así que su color puede no ser el del suelo de alrededor; no es un defecto de la herramienta.

- [ ] CA-H089b-100 (previa r922-100): los trazos del relleno no nacen con el ancho ni la profundidad de la zanja: el plano de terreno dice qué fuente de valor usa con cada subherramienta (`SizeStrokesWith`, historia 100).

## Pendientes al rehacer
- El área y el muro se dibujan sobre la forma trazada, nunca en celdas (D37).
- M4, cerrado: el corte es solo lineal; con Rellenar el área no se parte al cambiar la cota.
- M5, cerrado: un polígono que se cruza se admite y se dibuja lo mismo que se rellena.
- M6, cerrado: un área cruzada puede encerrar un hueco, que debe quedar sin dibujar.
- M8, abierto: un plano vacío con algo que rehacer no debe dejar muertas las demás subherramientas.
- M9, abierto: decidir si el plano pendiente se confirma desde otra subherramienta o solo desde la suya.
- M10, abierto: un plano rechazado que vuelve (regla 8) debe conservar la subherramienta con que se envió.

## Archivos
Producción: 5 (≤ 5).
- src/Presentation/Tools/TerrainPlanController.cs (la subherramienta Rellenar da el plano de área; la acción del plano)
- src/Presentation/Tools/ToolPlan.cs (no conservar al terminar un trazo que la herramienta rechaza; el paso nuevo se declara aquí, sin tocar `PlanHistory.cs`)
- src/Presentation/Tools/FillOptions.cs (nuevo: la cota objetivo y sus pasos, como `TrenchOptions`)
- src/Presentation/Tools/TrenchMarks.cs (el contorno de un área; si el nombre ya no le va, se renombra a `TerrainMarks` en un commit `refactor(...)` aparte)
- src/Game/Tools/TerrainToolNode.cs (teclas y etiqueta de la cota con Rellenar; la cota inicial al primer clic)
Tests: `tests/Presentation.Tests/Tools/FillOptionsTests.cs` (nuevo), `TerrainPlanControllerTests.cs`, `TrenchMarksTests.cs` y `ToolPlanTests.cs` (casos nuevos).

## Fuera de alcance
- Escribir la cota (N), el cuentagotas (P), la diferencia mínima y máxima con el terreno, rectángulo, borde con muro, nivelar y excavar por área `[PREGUNTA: aplicada la recomendada: fuera de H3]`.

## Deuda
- `comprobar-deuda.ps1`: ninguna EXACTA (TD-534, el faldón del mapa, **no la paga la 088c**: la paga [render 041](../render-del-terreno-y-camara/historia-041-el-faldon-sigue-al-terreno-del-borde.md), Lista tras la 088c; hasta que esté integrada, el faldón queda viejo al rellenar en el borde, así que en la captura no se rellena junto al borde); CARPETA TD-519 en `src/Game/Tools/` (no se cumple aquí).

## Qué cambia en el hash, la huella y el soak
Nada en la simulación. Sin soak.

## Dependencias
- Depende de: 089a (evaluador), 088c (la herramienta en el valle), 088a (`min_area_m2`, `height_step_m`); 097 (parte `TerrainToolNode.cs` y `ValleyView.cs`, va antes).
- En serie con: 088d (los dos tocan `TerrainPlanController.cs` y `TerrainToolNode.cs`) y 088e (`TerrainPlanController.cs`).

## Evidencias
**Tipo**: Lógica (con captura) · **Exigido**: test xUnit escrito antes que la implementación y en verde; captura revisada por el usuario.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):
**Capturas**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
