# Historia 008: Servicio de azar para mods en `ModApi`

> **Épica**: azar-determinista (`production/epics/azar-determinista.md`)
> **Estado**: Bloqueada — ADR-0021 sin escribir (superficie del servicio de azar y gancho de guardado)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/azar-determinista-008-azar-de-mods
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (órdenes y guardado)
**Pruebas**: se fijan cuando exista ADR-0021
**Requisitos**: TR-mods-006
**ADR**: ADR-0021 — Mods (no existe); ADR-0005 (estado: aprobado)
**Resumen del ADR**: ADR-0005 fija que el mod recibe un servicio equivalente a `KeyedRandom` con propósitos `mod:<id_del_mod>/<nombre>`, sin elegir el prefijo ni ver la semilla.
**Versión del ADR**: ADR-0005 2026-11-30; ADR-0021 sin versión
**Ensamblado**: ModApi
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: azar de mod solo por el servicio de la API, con el prefijo puesto por el juego.
- Prohibido: exponer la semilla en bruto; referenciar `Simulation` o Godot.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] Se redactan al aprobar ADR-0021. De ADR-0005 ya se sabe: un mod no puede pisar propósitos del juego ni de otro mod, y no accede a la semilla.

## Notas de implementación
- Pregunta 2 del manifiesto: `ModApi` no referencia `Simulation`.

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
- Depende de: ADR-0021; production/stories/azar-determinista/historia-005-registro-de-propositos.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
