# Historia 135: Elegir en el panel entre seguir el terreno y rasante fija

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Bloqueada (134) · **Capa**: Presentación · **Tipo**: UI · **Estimación**: S
> **Origen**: r417 H4
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), reglas 9, 10 y 12 · **ADR**: ADR-0027 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Game
> **Cambia la simulación**: no. **Visible**: sí.

## Criterios de aceptación
- [ ] CA-H135-1: con Caminos en Trazar, el panel muestra las dos opciones y cuál está puesta; con otra herramienta o subherramienta, no.
- [ ] CA-H135-2: pulsar una cambia el modo de lo que se dibuje desde ese momento (134) y el coste y los motivos del panel se rehacen.
- [ ] CA-H135-3: los textos salen en inglés y en español y cambian al cambiar de idioma.
- [ ] CA-H135-4: captura en los dos idiomas y con un plano en rasante fija sobre una ladera, revisada por el usuario.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` Primero solo botones; las teclas llegan con las del límite de pendiente, con sus acciones en `data/game/controls/`.

## Archivos (5)
`src/Game/Tools/ToolPanel.cs`, `src/Game/Tools/ToolPanel.tscn`, `src/Game/Tools/RoadToolNode.cs`, `data/locale/en/tools.po`, `data/locale/es/tools.po`.

## Dependencias
134.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
