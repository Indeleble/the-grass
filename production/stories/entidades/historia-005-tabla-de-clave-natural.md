# Historia 005: Tablas de clave natural

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Hecha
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
- [x] CA-E005-1: altas y bajas en orden aleatorio dejan las filas en orden de clave estricto. — `RandomInsertsAndRemovals_KeepKeysStrictlyAscendingAndMatchTheReference`, `Insert_InAnyArrivalOrder_KeepsRowsInKeyOrderAndColumnsAligned`
- [x] CA-E005-2: búsqueda por clave; la baja se marca y se compacta como en la tabla de ids. — `TryGetRow_EveryKey_ReturnsItsRow`, `TryGetRow_KeyThatIsNotInTheTable_ReturnsFalse`, `MarkedRows_AreSkippedAndNotFoundUntilCompactionDropsThem`, `Insert_WithPendingMarks_KeepsEveryMarkOnItsRow`
- [x] CA-E005-3 (tipo de valor): clave repetida → `InvalidOperationException`; clave negativa → `ArgumentOutOfRangeException`; la clave 0 es válida (no hay valor «ninguna»). (decisión confirmada por el usuario, 2026-12-05) — `Insert_RepeatedKey_ThrowsAndChangesNothing`, `Insert_NegativeKey_ThrowsAndChangesNothing`, `Insert_ExtremeKey_IsValid`
- [x] Rendimiento: alta lineal; coste anotado con 10.000 filas. — tabla de coste en Evidencias

## Notas de implementación
- Comparte el mecanismo de columnas; no duplica la compactación.

## Fuera de alcance
- La tabla de cultivos (épica de cultivos, TR-cult-001).

## Archivos
- src/Simulation/Entities/KeyedTable.cs (nuevo)
- src/Simulation/Entities/RowTable.cs (nuevo: lo compartido por las dos tablas)
- src/Simulation/Entities/EntityTable.cs
- src/Simulation/Entities/Column.cs
- src/Simulation/Entities/LiveRows.cs
- tests/Simulation.Tests/Entities/KeyedTableTests.cs (nuevo)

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
`dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"`: 1486 pasan, 0 fallan (41 de esta historia). `dotnet build` sin warnings; `dotnet format --verify-no-changes` OK.

**Coste del alta con 10.000 filas** (2026-12-05, equipo de desarrollo, Release, `DOTNET_TieredCompilation=0`, columnas `long`, 5.ª repetición, media de 1.000 altas; medida con un test desechable, no versionado):

| Columnas | 10.000 altas en orden aleatorio desde vacía | Alta al principio | Alta en medio | Alta al final |
|---|---|---|---|---|
| 1 | 5,6 ms | 2,1 µs | 1,1 µs | 0,12 µs |
| 4 | 17,2 ms | 5,8 µs | 3,5 µs | 0,55 µs |

**Desviaciones**
- /soak-test aplazado hasta que exista SimCli (decisión del usuario): desviación aceptada. No se ha anotado hash.
- Sin `/story-readiness` registrado.
- Implementada en la propia sesión, sin subagente programador (`sesiones.md`, ahorro de tokens).
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-04c (los cambios intermedios no tocan las reglas de entidades) y ruta de la especificación corregida (`agricultura/`, no `ecologia/`).
- Seis archivos en lugar de los tres previstos: la compactación solo se comparte sacándola de `EntityTable` (commit de refactor, anterior al test).

**Decisiones propias**
- La clave es un `int` (índice de celda o de cara, ADR-0008), sin tipo genérico ni struct propio (`KeyedTable.cs`).
- `Insert` devuelve la fila, válida hasta el siguiente cambio estructural (`KeyedTable.cs`).
- Una clave marcada y sin compactar sigue ocupada: su alta lanza `InvalidOperationException`; tras compactar se puede dar otra vez, con los valores iniciales (`KeyedTable.cs`).
- Las tablas de clave natural no tienen columnas anchas: ningún criterio ni capa prevista las pide, y habrían sacado la historia de 6 archivos (`KeyedTable.cs`, `RowTable.cs`).
- `LiveRows` y `LiveRowEnumerator` dejan de ser genéricos y recorren cualquier `RowTable` (`LiveRows.cs`).

## Dependencias
- Depende de: production/stories/entidades/historia-002-bajas-y-compactacion.md
- Va antes: historia 013 de esta épica (robustez de las tablas, triaje 2026-12-04)
- Desbloquea: historia 008 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — no ejecutado (no existe SimCli): desviación aceptada
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A: no cambia lo visible
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Desviaciones**: soak no ejecutado (no existe SimCli); 6 archivos de código y tests en lugar de 3; ruta de la especificación corregida; sin `/story-readiness`; todas aceptadas por el usuario · **Evidencias**: `tests/Simulation.Tests/Entities/KeyedTableTests.cs` (1486 pasan en total); coste del alta anotado en Evidencias; soak y capturas N/A
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (en la sesión de desarrollo, sin cambios obligatorios; las sugerencias que quedaban se descartan y no van a deuda) · **Captura revisada por**: N/A
**Veredicto**: NOT ASSESSED (soak: sin SimCli no se puede comprobar; lo resuelve /soak-test cuando exista) · cerrada igualmente aceptando la desviación, decisión del usuario

## Decisiones fuera del diseño
- La clave es un `int`, sin tipo genérico ni struct propio (`KeyedTable.cs`) · se queda, 2026-12-05
- `Insert` devuelve la fila, válida hasta el siguiente cambio estructural (`KeyedTable.cs`) · se queda, 2026-12-05
- Una clave marcada y sin compactar sigue ocupada (`KeyedTable.cs`) · se queda, 2026-12-05
- Las tablas de clave natural no tienen columnas anchas (`KeyedTable.cs`, `RowTable.cs`) · se queda, 2026-12-05
- `LiveRows` y `LiveRowEnumerator` no son genéricos (`LiveRows.cs`) · se queda, 2026-12-05
