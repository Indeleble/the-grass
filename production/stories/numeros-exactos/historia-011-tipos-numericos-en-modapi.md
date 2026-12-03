# Historia 011: Tipos numéricos expuestos en `ModApi`

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Bloqueada — ADR-0021 sin escribir (qué tipos expone `ModApi`, que no puede referenciar `Simulation`)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/numeros-exactos-011-tipos-numericos-en-modapi
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), regla 17
**Pruebas**: se fijan cuando exista ADR-0021
**Requisitos**: TR-determinismo-003, TR-determinismo-004 (su parte para mods)
**ADR**: ADR-0021 — Mods (no existe); ADR-0004 (estado: aprobado)
**Resumen del ADR**: ADR-0004 prevé que los mods de código reciban cantidades, `Ratio`, acumulador, `DetMath` y distribuciones; la superficie es de ADR-0021.
**Versión del ADR**: ADR-0004 2026-11-30; ADR-0021 sin versión
**Ensamblado**: ModApi
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo BCL, contratos con versión; mismas prohibiciones numéricas que `Simulation`.
- Prohibido: referenciar Godot o `Simulation`; `float`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] Se redactan al aprobar ADR-0021 (hoy solo se sabe que un mod no puede usar `float` ni trascendentes de `System.Math`).

## Notas de implementación
- Pregunta 2 del manifiesto: los tipos tendrían que vivir en `ModApi` o ser interfaces suyas. Si ADR-0021 decide moverlos, afecta a las historias 001 a 009.

## Fuera de alcance
- El cargador de mods (fuera del MVP).

## Archivos
- Sin prever hasta ADR-0021.

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ADR-0021; production/stories/numeros-exactos/historia-009-distribuciones.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
