# Historia 005: Tablas de clave natural

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-entidades-005
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/agricultura/cultivos/especificacion.md` (estado: aprobado), cultivo por celda; criterios de ADR-0006
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20; criterio 1 de ADR-0006
**Requisitos**: TR-determinismo-005 (orden de colecciones)
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D4, D5
**Resumen del ADR**: la clave es el índice de celda, no un id; filas en orden de clave; el alta inserta en su sitio.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: recorrido por clave ascendente.
- Prohibido: *swap-remove*; cambios estructurales durante un recorrido.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-E005-1: altas y bajas en orden aleatorio dejan las filas en orden de clave estricto.
- [ ] CA-E005-2: búsqueda por clave; la baja se marca y se compacta como en la tabla de ids.
- [ ] CA-E005-3 (tipo de valor): clave repetida → `InvalidOperationException`; clave negativa → `ArgumentOutOfRangeException`; la clave 0 es válida (no hay valor «ninguna»). `[PREGUNTA: aplicada la recomendada]`
- [ ] Rendimiento: alta lineal; coste anotado con 10.000 filas.

## Notas de implementación
- Comparte el mecanismo de columnas; no duplica la compactación.

## Fuera de alcance
- La tabla de cultivos (épica de cultivos, TR-cult-001).

## Archivos
- src/Simulation/Entities/KeyedTable.cs
- src/Simulation/Entities/Column.cs
- tests/Simulation.Tests/Entities/KeyedTableTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Entities/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~KeyedTableTests" --logger "console;verbosity=minimal"`, con solo las firmas de `KeyedTable` y de `IInsertableColumn`. Los 41 casos fallan por `NotImplementedException`:
```
KeyedTableTests.Insert_InAnyArrivalOrder_KeepsRowsInKeyOrderAndColumnsAligned(arrival: [8, 20, 0, 9, 3]) [FAIL]
KeyedTableTests.TryGetRow_EveryKey_ReturnsItsRow [FAIL]
KeyedTableTests.Insert_RepeatedKey_ThrowsAndChangesNothing(key: 8) [FAIL]
KeyedTableTests.Insert_NegativeKey_ThrowsAndChangesNothing(key: -1) [FAIL]
   System.NotImplementedException : The method or operation is not implemented.
Con error! - Con error:    41, Superado:     0, Omitido:     0, Total:    41
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/entidades/historia-002-bajas-y-compactacion.md
- Va antes: historia 013 de esta épica (robustez de las tablas, triaje 2026-12-04)
- Desbloquea: historia 008 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
