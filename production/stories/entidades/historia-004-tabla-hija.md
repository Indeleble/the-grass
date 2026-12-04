# Historia 004: Tablas hijas para datos de longitud variable

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-entidades-004
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/logistica/almacenamiento/especificacion.md` (estado: aprobado), existencias por edificio; criterios de ADR-0006
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20; criterios 1 y 6 de ADR-0006
**Requisitos**: TR-determinismo-005 (orden de colecciones)
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D4
**Resumen del ADR**: los datos de longitud variable de una entidad van en una tabla hija ordenada por (id del padre, orden), nunca en una lista por fila.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: orden estable por (padre, orden).
- Prohibido: listas gestionadas por fila; recorrer `Dictionary`/`HashSet`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-E004-1: inserciones en cualquier orden de llegada dejan la tabla ordenada por (id del padre, orden). — `Insert_InAnyArrivalOrder_KeepsTheTableSortedByParentAndOrder`, `Insert_ThousandRowsShuffled_MatchesTheSortedReference`, `Insert_ExtremeKeys_AreAcceptedAndSorted`
- [x] CA-E004-2: se obtienen como `Span` las filas de un padre; quitar un padre quita las suyas y conserva el orden del resto. — `RowsOf_Parent_SpansItsRowsInOrder`, `RowsOf_WritingThroughTheSpan_ChangesOnlyThatRow`, `RemoveParent_DropsItsRowsAndKeepsTheOrderOfTheRest`, `RemoveParent_OnlyParent_LeavesTheTableEmptyAndReusable`
- [x] CA-E004-3 (tipo de valor): clave (padre, orden) repetida → `InvalidOperationException`; padre `default` (0) u orden negativo → `ArgumentOutOfRangeException`; pedir un padre sin filas da un span vacío. (Recomendada confirmada por el usuario, 2026-12-04.) — `Insert_RepeatedKey_ThrowsAndChangesNothing`, `Insert_DefaultParent_ThrowsAndChangesNothing`, `Insert_NegativeOrder_ThrowsAndChangesNothing`, `RowsOf_DefaultParent_Throws`, `RemoveParent_DefaultParent_ThrowsAndChangesNothing`, `RowsOf_ParentWithoutRows_IsEmpty`, `RowsOf_EmptyTable_IsEmpty`
- [x] Rendimiento: sin impacto esperado — miles de filas; inserción lineal aceptada. — sin medición, por el propio criterio

## Notas de implementación
- La baja del padre la pide el dueño de la tabla hija en el mismo proceso o por comando.

## Fuera de alcance
- Existencias reales (épica de recursos).

## Archivos
- src/Simulation/Entities/ChildTable.cs
- src/Simulation/Entities/ColumnStorage.cs (`ReserveRow`, `InsertAt`, `RemoveRange`)
- tests/Simulation.Tests/Entities/ChildTableTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Entities/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): con solo las firmas en `ChildTable.cs`,
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ChildTableTests" --logger "console;verbosity=minimal"`
falla en los tests nuevos de `ChildTableTests` (`Insert_*`, `RowsOf_*`, `RemoveParent_*`) por la razón esperada:
```
Con error ...ChildTableTests.RemoveParent_WithoutRows_ChangesNothing(parent: 100)
  System.NotImplementedException : The method or operation is not implemented.
     at TheGrass.Simulation.Entities.ChildTable`2.Insert(...) in src\Simulation\Entities\ChildTable.cs:line 18
Con error ...ChildTableTests.Insert_ExtremeKeys_AreAcceptedAndSorted
  System.NotImplementedException : The method or operation is not implemented.
Con error ...ChildTableTests.Insert_RepeatedKey_ThrowsAndChangesNothing(parent: 2, order: 3)
  System.NotImplementedException : The method or operation is not implemented.
```
**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"` — 1328 superados, 0 con error (tras el refactor). `dotnet build`: 0 advertencias. `dotnet format --verify-no-changes`: sin cambios.

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario): desviación aceptada.
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-04c; los cambios intermedios no tocan las reglas de entidades.
- Corregida la ruta de la especificación (`logistica/almacenamiento`, no `produccion/almacenamiento`).
- Sin subagentes (`.claude/rules/sesiones.md`): la sesión escribió los tests, la implementación y la revisión.
- Un archivo más que los listados al crear la historia: `ColumnStorage.cs`.

## Decisiones propias
- Nombres: `ChildTable<TParentId, TRow>` con `Insert(parent, order, row)`, `RowsOf`, `RemoveParent`, `Count`, `Parents`, `Orders` y `Rows`.
- El padre `default` se rechaza también en `RowsOf` y `RemoveParent`, no solo al insertar.
- `RemoveParent` de un padre sin filas no hace nada.
- El orden lo da quien inserta; admite huecos y no se renumera.
- Alta atómica: se reserva sitio en los tres almacenes antes de escribir en ninguno (no repite TD-078).
- Las claves son de solo lectura; los datos (`Rows`, `RowsOf`) los puede escribir quien tenga la tabla.
- Sin baja de una sola fila, vista de solo lectura ni guarda de recorrido: ningún criterio los pide.

## Revisión (2026-12-04)
`/revisar-codigo` en la propia sesión: **APPROVED WITH SUGGESTIONS**, sin cambios obligatorios.

## Dependencias
- Depende de: production/stories/entidades/historia-003-columnas-adjuntas.md
- Desbloquea: historia 008 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — no ejecutado: no existe SimCli; desviación aceptada.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, no cambia lo visible.
- [x] /revisar-codigo aprobado. — APPROVED WITH SUGGESTIONS.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Desviaciones**: sin soak (no existe SimCli, aceptada); `ColumnStorage.cs` no figuraba en «Archivos» al crear la historia y la ruta de la especificación se corrigió a `logistica/almacenamiento` (aceptado por el usuario); avisos anotados como deuda TD-096 a TD-104 (TD-096 prioritaria: resolver antes de que otro sistema lea una tabla hija) · **Evidencias**: tras `git merge main`, `dotnet build` sin advertencias, `dotnet test tests/Simulation.Tests` 1385 superados y 0 con error, `dotnet format --verify-no-changes` sin cambios; commit de test (3b46057) anterior al de implementación (c528760) y refactor aparte (8e8c50d); soak y capturas: no hay
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios (ejecutado en la sesión de desarrollo) · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES

## Decisiones fuera del diseño
- Claves inválidas: repetida → `InvalidOperationException`; padre `default` u orden negativo → `ArgumentOutOfRangeException`; padre sin filas → span vacío (`ChildTable.cs`) · se queda, 2026-12-04
- API `ChildTable<TParentId, TRow>` con `Insert`, `RowsOf`, `RemoveParent`, `Count`, `Parents`, `Orders` y `Rows` (`ChildTable.cs`) · se queda, 2026-12-04
- El padre `default` se rechaza también en `RowsOf` y `RemoveParent` (`ChildTable.cs`) · se queda, 2026-12-04
- `RemoveParent` de un padre sin filas no hace nada (`ChildTable.cs`) · se queda, 2026-12-04
- El orden lo da quien inserta; admite huecos y no se renumera (`ChildTable.cs`) · se queda, 2026-12-04
- Alta atómica: se reserva sitio en los tres almacenes antes de escribir (`ChildTable.Insert`) · se queda, 2026-12-04
- Claves de solo lectura; los datos (`Rows`, `RowsOf`) los puede escribir quien tenga la tabla (`ChildTable.cs`; ver TD-096) · se queda, 2026-12-04
- Sin baja de una sola fila, vista de solo lectura ni guarda de recorrido (`ChildTable.cs`) · se queda, 2026-12-04
