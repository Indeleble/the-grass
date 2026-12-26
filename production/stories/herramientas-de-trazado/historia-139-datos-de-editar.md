# Historia 139: Los datos de Editar (radio de selección y la tecla Supr)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Lista · **Capa**: Contenido · **Tipo**: Datos · **Estimación**: S
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2 y 15; `interfaz/camara-y-controles` (aprobada), reglas 12, 15 y 19 · **ADR**: ADR-0027 (aprobado) no aplica: sin textos
> **Manifiesto de control**: 2026-12-12b · **Cambia la simulación**: no.

## Criterios de aceptación
- [ ] CA-H139-1: el radio de selección (`radio_seleccion_min_px` de cámara y controles: 8, de 4 a 20) se lee de `data/`, validado por su esquema.
- [ ] CA-H139-2: con el perfil `roads_edit`, Supr resuelve la acción de borrar; con otro perfil no.
- [ ] CA-H139-3: fuera de rango o sin la clave, la carga falla con su mensaje.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` El radio va en `data/game/tools/drawing.jsonc` (`min_selection_radius_px`) mientras no exista la selección general.

## Archivos (4)
`data/game/controls/controls.jsonc`, `data/game/tools/drawing.jsonc`, `data/game/tools/drawing.schema.json`, `src/Content/DrawingToolBinding.cs`. Recontar al empezar: si la conversión pide un quinto, cabe.
Tests: los de contenido de herramientas y controles.

## Dependencias
Ninguna.

## Evidencias
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
