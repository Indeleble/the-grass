# Historia 014: Lectura protegida de las tablas hijas

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-entidades-014
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/logistica/almacenamiento/especificacion.md` (estado: aprobado), existencias por edificio; criterios de ADR-0006
**Pruebas**: criterios de ADR-0006 D2
**Requisitos**: TR-determinismo-005 (orden de colecciones)
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D2, D4
**Resumen del ADR**: solo el dueño escribe una tabla; los demás la leen por una vista de solo lectura.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: otro sistema solo lee.
- Prohibido: exponer escritura, alta o baja a un lector.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-E014-1 (TD-096): una tabla hija ofrece una vista que lee filas, claves y filas de un padre sin permitir escribir, insertar ni quitar. — `ReadOnlyView_ReadsTheKeysAndRowsOfTheTable`, `ReadOnlyView_FollowsTheTableThroughInsertionsRemovalsAndWrites`, `ReadOnlyView_RowsOf_SpansTheRowsOfTheParentInOrder`, `ReadOnlyView_RowsOfAndOrdersOf_DefaultParent_Throw`, `ReadOnlyView_OffersNoWayToWriteInsertOrRemove`
- [x] CA-E014-2 (TD-104): la vista da también los órdenes de las filas de un padre. — `OrdersOf_Parent_SpansTheOrdersOfItsRows`, `OrdersOf_DefaultParent_Throws`, `OrdersOf_EmptyTable_IsEmpty`

## Notas de implementación
- Origen: triaje de deuda del 2026-12-04. Debe estar hecha antes de que otro sistema lea una tabla hija.

## Fuera de alcance
- Guarda contra un `Span` desfasado (TD-103).

## Archivos
- src/Simulation/Entities/ChildTable.cs
- src/Simulation/Entities/ReadOnlyChildTable.cs (nuevo)
- tests/Simulation.Tests/Entities/ChildTableTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Entities/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
```
dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ChildTableTests.ReadOnlyView|FullyQualifiedName~ChildTableTests.OrdersOf"

ReadOnlyView_ReadsTheKeysAndRowsOfTheTable, ReadOnlyView_FollowsTheTableThroughInsertionsRemovalsAndWrites,
ReadOnlyView_RowsOf_SpansTheRowsOfTheParentInOrder (5), ReadOnlyView_RowsOfAndOrdersOf_DefaultParent_Throw,
ReadOnlyView_OffersNoWayToWriteInsertOrRemove, OrdersOf_EmptyTable_IsEmpty:
   System.NotImplementedException ... at ChildTable`2.get_ReadOnlyView()
OrdersOf_Parent_SpansTheOrdersOfItsRows (5):
   System.NotImplementedException ... at ChildTable`2.OrdersOf(TParentId parent)
OrdersOf_DefaultParent_Throws:
   Expected: typeof(System.ArgumentOutOfRangeException)  Actual: typeof(System.NotImplementedException)

Con error: 16, Superado: 0, Total: 16
```
**Verde final** (lo rellena /dev-story):
```
dotnet build                      → 0 advertencias, 0 errores
dotnet format --verify-no-changes → sin cambios
dotnet test tests/Simulation.Tests → Superado: 1662, Con error: 0
```
**Commits**: test `3c46355` → feat `78b6f78`; sin refactor (no hizo falta).

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario): desviación aceptada.
- `/story-readiness` no consta ejecutado sobre esta historia.
- La rama es `sesion/dev-entidades-014` (sesión en paralelo).

## Decisiones propias
- La vista es `ChildTable.ReadOnlyView`, una sola instancia por tabla, de tipo `ReadOnlyChildTable`, como en las columnas.
- `OrdersOf(parent)` es público también en `ChildTable`, no solo en la vista (texto de TD-104).
- La tabla hija no lleva identificador de dueño: el dueño es quien guarda el objeto `ChildTable`; los criterios no lo piden.
- La implementación y la revisión las hizo la propia sesión, sin subagentes.
- `ColumnStorage.cs`, aunque reclamado, no hizo falta tocarlo.

## Dependencias
- Depende de: historia 004 de esta épica
- Desbloquea: la primera historia en la que otro sistema lea una tabla hija

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No ejecutado: no existe SimCli; desviación aceptada por el usuario.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia nada visible.)
- [x] /revisar-codigo aprobado (2026-12-05: APPROVED WITH SUGGESTIONS, sin cambios obligatorios).

## Notas de cierre
**Cerrada**: 2026-12-05 · **Veredicto**: COMPLETE WITH NOTES · **Criterios**: 2 de 2 (aplazados: ninguno) · **Desviaciones**: soak no ejecutado (no existe SimCli) y `/story-readiness` sin ejecutar, ambas aceptadas por el usuario · **Evidencias**: `tests/Simulation.Tests/Entities/ChildTableTests.cs`; build con 0 advertencias, `dotnet format --verify-no-changes` sin cambios y 1662 de 1662 tests en verde al cerrar; test `3c46355` antes que feat `78b6f78`; soak y capturas N/A.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios (ejecutada en la sesión de desarrollo); las tres sugerencias, descartadas por el usuario · **Captura revisada por**: N/A

## Decisiones fuera del diseño
Las de «Decisiones propias»; el usuario decidió el 2026-12-05 que se quedan:
- La vista es `ChildTable.ReadOnlyView`, una sola instancia por tabla, de tipo `ReadOnlyChildTable` (`src/Simulation/Entities/ReadOnlyChildTable.cs`) · se queda, 2026-12-05
- `OrdersOf(parent)` es público en `ChildTable` y en la vista (`src/Simulation/Entities/ChildTable.cs`) · se queda, 2026-12-05
- La tabla hija no lleva identificador de dueño: el dueño es quien guarda el objeto `ChildTable` (`src/Simulation/Entities/ChildTable.cs`) · se queda, 2026-12-05
