# Historia 011: El ratón y Enter de las herramientas, en un solo sitio

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H1)
> **Estado**: Bloqueada (162 y 162-2 de herramientas)
> **Capa**: Presentación
> **Tipo**: UI (refactor)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `DitchToolNode` y `TerrainToolNode` comparten 74 de 123 líneas: `_UnhandledInput` (`:171` y `:176`), `GroundUnder` (`:261` y `:299`) y el seguimiento del puntero son iguales. `RoadToolNode` repite lo mismo.
**Qué hace**: `PlanToolInput`, en Game, traduce clic, Enter y puntero, y los tres nodos lo usan por composición.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0011 (aprobado) · **Ensamblado**: Game · **APIs de Godot**: `InputEventMouseButton`, `InputEventKey`, `Viewport.SetInputAsHandled`

## Criterios de aceptación
- [ ] CA-H011-1: ninguno de los tres nodos tiene código propio para clic, Enter, `GroundUnder` ni «puntero fuera»: llaman a `PlanToolInput`.
- [ ] CA-H011-2: `PlanToolInput` solo traduce; lo que decida algo (si un clic cuenta, si hay diálogo abierto) sigue en Presentation (medida 5).
- [ ] CA-H011-3: sin cambio de comportamiento: `Presentation.Tests` en verde sin tocar ningún test.
- [ ] CA-H011-4: comprobado en el juego con el MCP, en las tres herramientas: clic, doble clic, Enter, Enter con el diálogo abierto, cursor sobre el panel y cursor fuera de la ventana. La ficha anota cada caso.

## Archivos
Contados sobre el código (2027-01-01), 4 de producción:
- src/Game/Tools/PlanToolInput.cs (nuevo)
- src/Game/Tools/DitchToolNode.cs
- src/Game/Tools/TerrainToolNode.cs
- src/Game/Tools/RoadToolNode.cs

## Fuera de alcance
Quién escribe el panel (012); el imán de caminos.

## Dependencias
Depende de: 162 y 162-2 de herramientas, que tocan los tres nodos. La 160 (imán de los muros) y acequias 040 también: se hace antes o después de ellas, nunca a la vez. Recomendado: antes de la 160, para que el imán entre en el código ya común.

## Evidencias
**Exigido**: los tests existentes en verde y la prueba en el juego.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia; CA-H011-4.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
