# Historia 013: Robustez de las tablas

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/entidades-013-robustez-de-las-tablas
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/logistica/almacenamiento/especificacion.md` (estado: aprobado), existencias por edificio; criterios de ADR-0006
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20; criterios 1 y 6 de ADR-0006
**Requisitos**: TR-determinismo-005 (orden de colecciones)
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D2, D4
**Resumen del ADR**: tablas propias con columnas alineadas e ids crecientes.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: un alta que falla no deja la tabla a medias.
- Prohibido: repetir ids.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-E013-1 (TD-078): GIVEN una columna cuyo `AppendRow` falla WHEN se llama a `EntityTable.Add` THEN la tabla queda como estaba y la siguiente alta no repite id ni desalinea columnas.
- [ ] CA-E013-2 (TD-098): la atomicidad de `ChildTable.Insert` tiene test.
- [ ] CA-E013-3 (TD-100): `ColumnStorage.RemoveRange` rechaza argumentos no válidos, incluido `rowCount` negativo, sin cambiar `Count`.
- [ ] CA-E013-4 (TD-099): `InsertAt` y `RemoveRange` con ancho mayor que 1 tienen test.
- [ ] CA-E013-5 (TD-097): un test comprueba que `ChildTable.RemoveParent` deja de retener lo referenciado.

## Notas de implementación
- Origen: triaje de deuda del 2026-12-04.

## Fuera de alcance
- Vista de solo lectura de `ChildTable` (historia 014). Medición de rendimiento (TD-081, TD-101).

## Archivos
- src/Simulation/Entities/EntityTable.cs
- src/Simulation/Entities/ColumnStorage.cs
- src/Simulation/Entities/ChildTable.cs
- tests/Simulation.Tests/Entities/EntityTableTests.cs
- tests/Simulation.Tests/Entities/ChildTableTests.cs
- tests/Simulation.Tests/Entities/ColumnStorageTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Entities/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historias 003 y 004 de esta épica
- Desbloquea: historia 005 de esta épica (va antes, decisión del triaje del 2026-12-04)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
