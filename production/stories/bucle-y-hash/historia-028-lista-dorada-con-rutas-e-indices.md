# Historia 028: Lista dorada de procesos con rutas e índices

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/bucle-y-hash-028-lista-dorada-con-rutas-e-indices
> **Versión del manifiesto**: 2026-12-07
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), orden de los procesos
**Pruebas**: CA-B005-2 de la historia 005 (lista dorada), ampliado
**Requisitos**: TR-tiempo-013
**ADR**: ADR-0002 (estado: aprobado), D4 y nota del 2026-12-07; ADR-0014 (estado: aprobado), D3; ADR-0015 (estado: aprobado), D2
**Resumen del ADR**: cuatro procesos nuevos de la fase 2: `roads.route_grid`, `settler_transport.invalidate`, `storage.indexes` y `resources.indexes`, con sus aristas; los de índices no tienen arista entre sí y los ordena el desempate ordinal.
**Versión del ADR**: ADR-0002 2026-12-07 · ADR-0014 2026-12-07 · ADR-0015 2026-12-07
**Ensamblado**: Simulation (solo tests)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `settler_transport.invalidate` después de `roads.route_grid` y antes de quien lee campos; índices antes de sus consumidores.
- Prohibido: orden que dependa del registro.
- Límite: sin impacto.

## Criterios de aceptación
- [ ] CA-B028-1: GIVEN los descriptores de prueba con los cuatro procesos y sus aristas (ADR-0014 D3, ADR-0015 D2) WHEN se construye el orden en cualquier orden de registro THEN no hay ciclo y la fase 2 coincide con la lista dorada nueva (19 procesos).
- [ ] CA-B028-2: en esa lista, `roads.route_grid` va antes que `settler_transport.invalidate`, y los dos y los de índices antes que `work.assign` y `needs.step`; `roads.rescue` sigue el último.

## Notas de implementación
- Solo cambian los descriptores y la lista dorada de `ProcessScheduleTests`; no hay código de producción. Los procesos reales los registra cada dueño.
- El fallo inicial se obtiene cambiando primero la lista esperada.
- Las filas de `storage.indexes` y `resources.indexes` aún no tienen nota en ADR-0002 (la pide «Migración» de ADR-0015): la fuente es ADR-0015 D2.

## Fuera de alcance
- Implementar cualquiera de los cuatro procesos.

## Archivos
- tests/Simulation.Tests/Loop/ProcessScheduleTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en verde, con el fallo inicial de la lista nueva.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-005-orden-de-procesos.md (Hecha)
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
