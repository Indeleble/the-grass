# Historia 089b: Rellenar un área en el valle: el área por clics, la cota a pasos y confirmar

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista (tras 089a y 088c)
> **Capa**: Presentación
> **Tipo**: Lógica (con captura)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r683: sale de las antiguas 088b y 088c; va después de la zanja)

## Contexto
**Origen**: plan del MVP, H3, y decisión del usuario del 2026-12-23 (rellenar por área, después de la zanja). Usa todo lo de la zanja (controlador, feed, panel, textos, nodo y dibujo) y añade la forma de área y la cota absoluta.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 6, 17, 18 (modo área por polígono, «el área se cierra hasta el punto bajo el cursor») y 19 (cota única a pasos); casos límite (área menor que `area_min_m2`).
**Pruebas**: CA-58, CA-18 (resumen y botón con rellenar), CA-19 (con el área).
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D6 y D7; ADR-0011 (aprobado).
**Ensamblados**: Presentation, Game · **APIs de Godot**: las de la 088c

## Criterios de aceptación
- [ ] CA-58: la cota objetivo arranca en la del terreno bajo el primer vértice (la altura del punto que da `TerrainPicker` al colocarlo); 3 pulsaciones de AvPág desde 120,00 m dan 120,75 m (`height_step_m`) y 3 de RePág vuelven a 120,00; cada cambio es un `ToolPlan.Adjust` (088b0). Test antes que la implementación (aserción que falla: la cota tras 3 subidas).
- [ ] Plano: con la subherramienta Rellenar, cada trazo del `ToolPlan` es el polígono de un `TerraformingPlan(Fill, Area, polígonos, 0, cota)` `[PREGUNTA: aplicada la recomendada: como en la zanja, varios trazos son un solo encargo]`. Al terminar un área de menos de `min_area_m2`, el trazo se descarta sin preguntar (casos límite).
- [ ] CA-18 (rellenar): con el evaluador real sobre una captura de prueba, un relleno a la cota del llano dice «este plano no cambia nada», cuenta 1 problema y confirmar no envía; 0,01 m por encima se envía.
- [ ] Dibujo: `TrenchMarks` (088b3) da para un área su polígono como pieza, cerrado hasta el cursor mientras se dibuja (test en `Presentation.Tests`).
- [ ] Cableado y captura (la revisa el usuario): con Rellenar, el clic coloca vértices, AvPág y RePág mueven la cota y junto al cursor se ve la cota absoluta («120,75 m»); un relleno en la orilla, confirmado, sube el terreno en el paso siguiente. **Qué debe mirar el usuario**: el relleno sale con el primer sustrato del mapa (`SessionTerraforming.cs:174`, `[PREGUNTA]` ya aplicada en terraformación), así que su color puede no ser el del suelo de alrededor; no es un defecto de la herramienta.

## Archivos
Producción: 4 (≤ 5).
- src/Presentation/Tools/TerrainPlanController.cs (la subherramienta Rellenar da el plano de área)
- src/Presentation/Tools/FillOptions.cs (nuevo: la cota objetivo y sus pasos, como `TrenchOptions`)
- src/Presentation/Tools/TrenchMarks.cs (el contorno de un área; si el nombre ya no le va, se renombra a `TerrainMarks` en un commit `refactor(...)` aparte)
- src/Game/Tools/TerrainToolNode.cs (teclas y etiqueta de la cota con Rellenar; la cota inicial al primer clic)
Tests: `tests/Presentation.Tests/Tools/FillOptionsTests.cs` (nuevo), `TerrainPlanControllerTests.cs` y `TrenchMarksTests.cs` (casos nuevos).

## Fuera de alcance
- Escribir la cota (N), el cuentagotas (P), la diferencia mínima y máxima con el terreno, rectángulo, borde con muro, nivelar y excavar por área `[PREGUNTA: aplicada la recomendada: fuera de H3]`.

## Deuda
- `comprobar-deuda.ps1`: ninguna EXACTA; CARPETA TD-519 en `src/Game/Tools/` (no se cumple aquí).

## Qué cambia en el hash, la huella y el soak
Nada en la simulación. Sin soak.

## Dependencias
- Depende de: 089a (evaluador), 088c (la herramienta en el valle), 088a (`min_area_m2`, `height_step_m`).
- En serie con: 088d (los dos tocan `TerrainPlanController.cs` y `TerrainToolNode.cs`).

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
