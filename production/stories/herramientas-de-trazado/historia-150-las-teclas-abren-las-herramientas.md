# Historia 150: Las teclas C y T abren las herramientas

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Lista · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: informe r937-117 (2026-12-27): `tool_roads` (C) y `tool_terrain` (T) están en `data/game/controls/controls.jsonc` y ningún código las atiende
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada) · **Manifiesto de control**: 2026-12-12b

## Criterios de aceptación
- [ ] CA-H150-1: la tecla asignada a `tool_roads` abre Caminos y la de `tool_terrain` abre Terreno, igual que su botón; con la herramienta ya abierta, hace lo que diga la especificación (léela antes).
- [ ] CA-H150-2: la acción se resuelve por los datos de controles (se puede reasignar), no por la tecla en el código.
- [ ] CA-H150-3: no actúan con un diálogo abierto ni con un campo de texto con el teclado.
- [ ] CA-H150-4: comprobado jugando con el MCP, pulsando las dos teclas.

## Archivos (≤ 4)
Se cuentan al empezar: el que resuelve las acciones de teclado de las herramientas en `src/Game` y, si hay regla, `ToolSelector.cs` en `Presentation` con su test.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación (si hay lógica).
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
