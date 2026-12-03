# Historia 015: Superficie de comandos en `ModApi`, límites y reintentos

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Bloqueada — ADR-0021 sin aprobar: `/architecture-decision aprobar ADR-0021`
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/comandos-015-comandos-en-modapi
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), regla 21 y «Pendiente de arquitectura»
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23e
**Requisitos**: TR-mods-002, TR-mods-005
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (sin aprobar); ADR-0003 — Comandos (estado: aprobado), D10
**Resumen del ADR**: pendiente de ADR-0021 (qué comandos se exponen, forma pública, tipos propios de mods, límites y reintentos).
**Versión del ADR**: ADR-0003 2026-11-30; ADR-0021 pendiente
**Ensamblado**: ModApi, Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: un mod envía comandos, no escribe estado; `ModApi` no referencia `Simulation`.
- Prohibido: exponer manejadores o interfaces de escritura.
- Límite: los de ADR-0021.

## Criterios de aceptación
*Provisionales; se fijan al aprobar ADR-0021.*
- [ ] CA-C015-1: GIVEN un mod WHEN envía un comando expuesto por `ModApi` THEN entra en la cola con origen mod y se aplica en el paso siguiente.
- [ ] CA-C015-2: GIVEN un mod que falla o excede su límite THEN se descartan sus comandos pendientes y se sigue la política de reintento del ADR.

## Notas de implementación
- La retención por llamada ya está en la historia 011.

## Fuera de alcance
- Carga de ensamblados (épica de mods).

## Archivos
- Se fijan al aprobar ADR-0021.

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde, más /soak-test.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ADR-0021; production/stories/comandos/historia-011-retencion-por-llamada-de-mod.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
