# Historia 002: Bajas marcadas y compactación en orden

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-entidades-002
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), bajas de colonos; criterios de ADR-0006
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20; criterios 1, 2 y 3 de ADR-0006
**Requisitos**: TR-determinismo-005 (orden de colecciones)
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D5, D6
**Resumen del ADR**: la baja marca la fila; el dueño compacta en orden antes de terminar el proceso; al final de cada paso no queda ninguna fila marcada; sin *swap-remove*.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: bajas marcadas y compactadas en orden; recorrido que salta las marcadas.
- Prohibido: *swap-remove*, huecos reutilizados, cambios estructurales durante un recorrido.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-E002-1: tras secuencias aleatorias (semilla fija) de altas y bajas, `Id` es estrictamente creciente, el recorrido coincide con la lista ordenada de vivos y ningún id se repite. — `CompactionTests.RandomAddsAndRemovals_KeepIdsAscendingAndMatchTheLiveList`
- [x] CA-E002-2: entre marca y compactación el recorrido salta las marcadas y `TryGetRow` no las encuentra; tras compactar no queda ninguna. — `MarkedRows_AreSkippedByTheTraversalAndNotFound`, `Compact_LeavesOnlyTheSurvivorsInOrderAndNoMarks`, `Add_AfterCompaction_AppendsALiveRowWithAFreshId`, `EnsureNoMarkedRows_BetweenMarkAndCompaction_Throws`
- [x] CA-E002-3: marcar dos veces la misma fila no cuenta dos bajas; compactar sin marcas no cambia nada; dar altas o compactar durante un recorrido protegido → `InvalidOperationException`. Decidido (2026-12-04): contador de cambios comprobado en las vistas — `MarkRemoved_SameRowTwice_CountsOneRemoval`, `Compact_WithoutMarks_ChangesNothing`, `Add_DuringATraversal_Throws`, `Compact_DuringATraversal_Throws`
- [x] Rendimiento: 0 asignaciones al compactar en régimen estable; coste anotado. — `Compact_InSteadyState_DoesNotAllocate`; coste en Evidencias

## Notas de implementación
- La invariante de frontera de paso se comprueba con un método que la historia 006 del bucle podrá llamar.

## Fuera de alcance
- Compactación por bloques en paralelo (historia 007).

## Archivos
- src/Simulation/Entities/EntityTable.cs
- src/Simulation/Entities/Column.cs
- src/Simulation/Entities/LiveRows.cs (nuevo)
- tests/Simulation.Tests/Entities/CompactionTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Entities/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test tests/Simulation.Tests --filter FullyQualifiedName~Entities.CompactionTests --logger "console;verbosity=minimal"` (solo firmas con `NotImplementedException`). Fallan los 30 casos de `CompactionTests`: 23 con la excepción directa y 7 con una aserción `Throws` que recibe `NotImplementedException`.

```
Compact_WithoutMarks_ChangesNothing(rows: 0) [FAIL]
   System.NotImplementedException : The method or operation is not implemented.
     at TheGrass.Simulation.Entities.EntityTable`1.Compact()
MarkRemoved_RowOutsideTheTable_Throws(row: 3) [FAIL]
   Expected: typeof(System.ArgumentOutOfRangeException)
   Actual:   typeof(System.NotImplementedException)
Con error! - Con error:    30, Superado:     0, Omitido:     0, Total:    30
```

**Verde final** (lo rellena /dev-story):

`dotnet build` sin warnings · `dotnet format --verify-no-changes` sin cambios · `dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"`: 1173 superados, 0 con error. Sin refactor aparte: no hizo falta.

**Coste de `Compact`** (2026-12-04, equipo de desarrollo, Release, `DOTNET_TieredCompilation=0`, columnas de ids y marcas, 10 % de bajas, media de 50 compactaciones; medida con un test desechable, no versionado):

| Filas | Por fila | Por compactación |
|---|---|---|
| 1.000 | 1,3 ns | 1,3 µs |
| 100.000 | 1,3 ns | 134 µs |
| 1.000.000 | 1,5 ns | 1,5 ms |

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario): desviación aceptada.
- Manifiesto actualizado de 2026-12-03c a 2026-12-04c; las reglas de entidades no cambian.
- Implementada por la propia sesión, sin subagente (`.claude/rules/sesiones.md`, «Sin subagentes por defecto»).
- `/story-readiness` no consta ejecutado.
- Una edición de `CompactionTests.cs` se hizo con un script de Python, contra `.claude/rules/shell.md`.

## Decisiones propias
- La protección es el contador de cambios que comprueba la vista `LiveRows`: la excepción salta en el siguiente avance del recorrido, no dentro de `Add` o `Compact`; si tras el cambio se sale con `break` o `return`, no salta (`LiveRows.cs`, TD-061).
- `Compact` invalida los recorridos abiertos aunque no haya marcas, para que el error no dependa de los datos (`EntityTable.cs`).
- Marcar durante un recorrido está permitido; las filas marcadas por delante se saltan (`LiveRows.cs`).
- `Count` e `Ids` incluyen las filas marcadas hasta compactar; el recorrido que las salta es `LiveRows` (`EntityTable.cs`).
- Nombres: `MarkRemoved`, `IsRemoved`, `MarkedCount`, `Compact`, `LiveRows`; el método de la frontera de paso para la historia 006 del bucle es `EnsureNoMarkedRows` (`EntityTable.cs`).
- La comprobación del recorrido está activa en todas las compilaciones, no solo en depuración (`LiveRows.cs`).

## Dependencias
- Depende de: production/stories/entidades/historia-001-tabla-e-identidad.md
- Desbloquea: historias 003, 005 y 007 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Desviaciones**: sin /soak-test (no existe SimCli; el usuario acepta cerrar sin él); una edición de `CompactionTests.cs` con un script de Python contra `shell.md`; `LiveRows.cs` no estaba en la lista de archivos de la historia (dentro del límite de 6; aceptado por el usuario) · **Evidencias**: tras `git merge main`, `dotnet build` con 0 advertencias, `dotnet test tests/Simulation.Tests` 1238 de 1238 y `dotnet format --verify-no-changes` sin cambios; `4280ac5` (test) antes que `0c4d08e` (feat); tests en `tests/Simulation.Tests/Entities/CompactionTests.cs`; sin soak ni capturas.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios (en la sesión de desarrollo) · **Captura revisada por**: N/A
**Deuda anotada**: TD-061 a TD-064. Las reglas de recorrido y de limpieza de columnas quedan en las notas de la historia 003.

## Decisiones fuera del diseño
Todas se quedan (decisión del usuario, 2026-12-04):
- Protección del recorrido por contador de cambios, con su límite: la excepción salta en el siguiente avance (`LiveRows.cs`).
- `Compact` invalida los recorridos abiertos aunque no haya marcas (`EntityTable.cs`).
- Marcar durante un recorrido está permitido; las filas marcadas por delante se saltan (`LiveRows.cs`).
- `Count` e `Ids` incluyen las filas marcadas hasta compactar; el recorrido que las salta es `LiveRows` (`EntityTable.cs`).
- Nombres que otras historias usan: `MarkRemoved`, `IsRemoved`, `MarkedCount`, `Compact`, `LiveRows` y `EnsureNoMarkedRows` (`EntityTable.cs`).
- La comprobación del recorrido está activa en todas las compilaciones (`LiveRows.cs`).
