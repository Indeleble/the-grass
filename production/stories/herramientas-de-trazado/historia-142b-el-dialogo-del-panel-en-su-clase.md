# Historia 142b: El diálogo del panel, en su propia clase

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Implementada (2026-12-27) · **Capa**: Presentación · **Tipo**: UI · **Estimación**: S
> **Origen**: autorrevisión de la 142 (en la misma rama): `ToolPanel.cs` llegó a 441 líneas
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 7 y 15 · **ADR**: ADR-0027 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Game · **Cambia la simulación**: no.

## Criterios de aceptación
- [x] CA-H142b-1: el diálogo (qué pregunta, sus textos y sus respuestas) vive en `ToolPanelDialog`; `ToolPanel` solo lo abre y reenvía sus respuestas.
- [x] CA-H142b-2: nada cambia para quien usa el panel: ni `ValleyView` ni `TerrainToolNode` se tocan, y el diálogo hace lo mismo que en la 142.

## Archivos (2)
`src/Game/Tools/ToolPanelDialog.cs` (nuevo), `src/Game/Tools/ToolPanel.cs`.

## Fuera de alcance
Que el diálogo de descartar se cierre en Terreno: historia 142c.

## Dependencias
142.

## Rendimiento
Sin impacto esperado: los nodos del diálogo se buscan una vez, no en cada redibujado.

## Evidencias
**Fallo inicial**: N/A, refactorización de presentación pura sin cambio de comportamiento.

**Verde final**: el de la 142, pasado sobre `eb39119fa`.

Jugado con el MCP de Godot tras la refactorización: descartar y conservar, Intro y cancelar, Intro dos veces y el camino desaparece.

## Revisión de código
Fecha: 2026-12-27 · Veredicto: APPROVED (autorrevisión; falta la independiente) · Commit: `eb39119fa`
- Solo mueve código, en un commit `refactor` aparte.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Las de la 142.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
