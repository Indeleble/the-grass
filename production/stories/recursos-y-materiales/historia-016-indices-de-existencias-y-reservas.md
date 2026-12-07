# Historia 016: Índices de existencias libres y de reservas (`resources.indexes`)

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Bloqueada — recursos 007 y 008 y entidades 011 no están hechas
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/recursos-y-materiales-016-indices-de-existencias-y-reservas
> **Versión del manifiesto**: 2026-12-07
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), reglas 8 y 14, F3
**Pruebas**: criterios de validación 1 y 6 de ADR-0015
**Requisitos**: TR-nec-003 (solo el índice de existencias libres), TR-proc-006 (consulta de reservas)
**ADR**: ADR-0015 (estado: aprobado), D2 y D3; ADR-0003 (estado: aprobado), D6
**Resumen del ADR**: recursos mantiene por evento las existencias libres por recurso y las reservas por objetivo y por titular; como lo leen otros sistemas, las refresca en su proceso `resources.indexes` de la fase 2, antes de sus consumidores.
**Versión del ADR**: ADR-0015 2026-12-07 · ADR-0003 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: índices derivados con «reconstruido = incremental»; refresco en el punto declarado y solo cuando algo cambia.
- Prohibido: recorrer todos los sitios para responder una consulta con índice.
- Límite: un paso sin cambios no recalcula nada; 0 bytes gestionados en régimen estable.

## Criterios de aceptación
- [ ] CA-REC016-1: GIVEN comandos aleatorios (semilla fija) de entradas, salidas, reservas, cancelaciones y traslados WHEN se refresca THEN los sitios con existencias libres de cada recurso, en orden (recurso, id de sitio), son los construidos desde cero.
- [ ] CA-REC016-2: las reservas por objetivo y por titular coinciden con las construidas desde cero.
- [ ] CA-REC016-3: el proceso se declara con id `resources.indexes` en la fase 2, después de `water.publish` y `buildings.publish` y antes de `logistics.posts`, `worksites.posts`, `work.assign`, `needs.step` y `logistics.trips`; sin marcas no recalcula ninguna entrada.
- [ ] CA-REC016-4: los índices no cambian el hash; tras exportar e importar se reconstruyen iguales.

## Notas de implementación
- El dueño marca en los manejadores de la fase 1; no recalcula en ese momento.
- `[PREGUNTA: aplicada la recomendada: la reserva de existencias sigue en las estructuras de la historia 008; no se migra a la tabla genérica de entidades 017]`

## Fuera de alcance
- Índice de huecos (`storage.indexes`, épica de almacenamiento); elegir la fuente de una necesidad (ADR-0028).

## Archivos
- src/Simulation/Resources/ResourceIndexes.cs
- src/Simulation/Resources/ResourceState.cs
- tests/Simulation.Tests/Recursos/ResourceIndexesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test`.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-007-existencias-f3.md; production/stories/recursos-y-materiales/historia-008-reservas.md; production/stories/entidades/historia-011-indices-espaciales-y-reservas.md
- Desbloquea: necesidades y logística (épicas sin crear)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
