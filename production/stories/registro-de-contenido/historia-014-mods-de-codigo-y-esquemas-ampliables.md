# Historia 014: Mods de código y de recursos, y esquemas ampliables

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Bloqueada — ADR-0021 sin escribir
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/registro-de-contenido-014-mods-de-codigo-y-esquemas-ampliables
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), regla 17
**Pruebas**: se fijan cuando exista ADR-0021
**Requisitos**: TR-datos-006 (su parte de mods), TR-capas-004, TR-panel-003
**ADR**: ADR-0021 — Mods (no existe); ADR-0007 (estado: aprobado)
**Resumen del ADR**: ADR-0007 deja a ADR-0021 el orden de carga, la carpeta de mods, `anadir_a` y `quitar_de`, y lo que se expone en `ModApi`.
**Versión del ADR**: ADR-0007 2026-11-30; ADR-0021 sin versión
**Ensamblado**: Content y ModApi
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: en el MVP, registro con parches y la frontera, sin cargador.
- Prohibido: que un mod referencie `Simulation` o Godot; JsonSchema.Net en `ModApi`.
- Límite: 500 ms por mod (a confirmar).

## Criterios de aceptación
- [ ] Se redactan al aprobar ADR-0021: carpeta y orden de mods, `anadir_a` y `quitar_de`, esquemas ampliables por mods de capas y panel, cultivos y procesos añadidos por un mod de código.

## Notas de implementación
- Probablemente se divida al aprobar ADR-0021.

## Fuera de alcance
- Cargador de mods (fuera del MVP).

## Archivos
- Sin prever hasta ADR-0021.

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ADR-0021; production/stories/registro-de-contenido/historia-009-validacion-de-capas.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
