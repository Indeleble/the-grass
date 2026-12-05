# Historia 013: Robustez de las tablas

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-entidades-013
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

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
- [x] CA-E013-1 (TD-078): GIVEN una columna cuyo `AppendRow` falla WHEN se llama a `EntityTable.Add` THEN la tabla queda como estaba y la siguiente alta no repite id ni desalinea columnas. — `Add_WhenAColumnFails_LeavesTheTableAsItWas`, `Add_AfterAFailedAdd_IssuesTheSameIdOnceAndKeepsColumnsAligned`, `Add_WhenAWideColumnCannotGrow_LeavesTheTableAsItWas`
- [x] CA-E013-2 (TD-098): la atomicidad de `ChildTable.Insert` tiene test. — `Insert_WhenTheRowDataCannotGrow_ChangesNothingAndCanBeRetried`, `Insert_WhenTheOrdersCannotGrow_ChangesNothingAndCanBeRetried`
- [x] CA-E013-3 (TD-100): `ColumnStorage.RemoveRange` rechaza argumentos no válidos, incluido `rowCount` negativo, sin cambiar `Count`. — `RemoveRange_InvalidArguments_ThrowAndChangeNothing`
- [x] CA-E013-4 (TD-099): `InsertAt` y `RemoveRange` con ancho mayor que 1 tienen test. — `InsertAt_WideRows_MovesWholeRowsAndFillsTheNewOne`, `RemoveRange_WideRows_DropsWholeRowsKeepingTheOrderOfTheRest`
- [x] CA-E013-5 (TD-097): un test comprueba que `ChildTable.RemoveParent` deja de retener lo referenciado. — `RemoveParent_StopsHoldingWhatItsRowsReferenced`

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
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Entities.ColumnStorageTests|FullyQualifiedName~Add_WhenA|FullyQualifiedName~Add_AfterAFailedAdd|FullyQualifiedName~Insert_WhenTheRowData|FullyQualifiedName~RemoveParent_StopsHolding"` → 21 fallan, 11 pasan, 32 en total.
- CA-E013-1, `Add_WhenAColumnFails_LeavesTheTableAsItWas` (3), `Add_AfterAFailedAdd_…` (3), `Add_WhenAWideColumnCannotGrow_…` (1): `Expected: 3 / Actual: 4`; `Expected: [1, 2, 3, 4, 5] / Actual: [···, 2, 3, 4, 4, 5]` (id repetido); `Expected: 0 / Actual: 1`.
- CA-E013-3, `ColumnStorageTests.RemoveRange_InvalidArguments_ThrowAndChangeNothing` (12): `Expected: "rowCount" / Actual: null`; `Expected: typeof(System.ArgumentOutOfRangeException) / Actual: typeof(System.ArgumentException) : Destination is too short`.
- CA-E013-2, `ChildTableTests.Insert_WhenTheRowDataCannotGrow_…` (2): `System.NotImplementedException` en el constructor con la costura de prueba, que solo es una firma.
- Sin fallo inicial (solo añaden test sobre código que ya funciona): CA-E013-4 (`InsertAt_WideRows_…`, `RemoveRange_WideRows_…`, 9) y CA-E013-5 (`RemoveParent_StopsHoldingWhatItsRowsReferenced`, 2). Se comprueban rompiendo el comportamiento (abajo).
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests` → 1417 pasan, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` sin cambios.
Comprobación de rotura (temporal, revertida): sin `_rows.ReserveRow()` en `ChildTable.Insert`, rellenando solo el primer valor en `InsertAt`, copiando sin multiplicar por el ancho y sin `ReleaseRowsFrom` en `RemoveRange` → 8 fallan, 17 pasan: `Insert_WhenTheRowData…` (2), `InsertAt_WideRows_…` (3), `RemoveRange_WideRows_…(1, 2)` (1) y `RemoveParent_StopsHolding…` (2).
**Tras la revisión** (2026-12-05): `Insert_WhenTheOrdersCannotGrow_…` cubre la reserva de los órdenes. El código ya funcionaba (sin fallo inicial natural); se comprueba quitando temporalmente `_orders.ReserveRow()` → 2 fallan (`Expected: 1 / Actual: 0`, `Expected: 5 / Actual: 4`), 2 pasan; revertido. Test y costura de prueba van en el mismo commit `test(…)`. Con `main` integrada: 1445 pasan, 0 fallan · build sin warnings · formato sin cambios.

## Desviaciones
- Soak aplazado hasta que exista SimCli: desviación aceptada por decisión del usuario.
- Sesión sin ventana y sin subagentes: la implementó la propia sesión.

## Decisiones
- El alta de `EntityTable` deshace las columnas ya ampliadas (en vez de reservar antes en todas): reservar exigía ampliar `IAttachedColumn` y llevaba la historia a 7 archivos. La máscara para deshacer se asigna solo cuando falla un alta.
- Costuras de prueba internas: `EntityTable.Attach` pasa a `internal`; `ChildTable` y `ColumnStorage` aceptan una acción opcional antes de crecer.
- `ColumnStorage.RemoveRange` lanza `ArgumentOutOfRangeException`; `rowCount` 0 sigue siendo válido, también con `firstRow == Count`.

## Dependencias
- Depende de: historias 003 y 004 de esta épica
- Desbloquea: historia 005 de esta épica (va antes, decisión del triaje del 2026-12-04)

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — No hecho: aún no existe SimCli (desviación aceptada).
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, no cambia lo visible.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 5 de 5 (aplazados: ninguno) · **Desviaciones**: soak no ejecutado (no existe SimCli), aceptada por el usuario · **Evidencias**: tests de `tests/Simulation.Tests/Entities/` (1445 pasan en total); soak y capturas N/A
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS en la sesión de desarrollo, sin cambios obligatorios. Se arregla la sugerencia del test de la reserva de los órdenes (diff nuevo repasado con los mismos criterios: sin hallazgos). Descartadas por el usuario: la costura `beforeGrowth` solo para tests; un test que recorre los dos anchos dentro en vez de por parámetro; deshacer un alta asigna memoria (solo importa sin memoria y si alguien captura el error y sigue usando la tabla), sin anotar como deuda · **Captura revisada por**: N/A
**Veredicto**: NOT ASSESSED (soak: sin SimCli no se puede comprobar; lo resuelve /soak-test cuando exista) · cerrada igualmente aceptando la desviación, decisión del usuario

## Decisiones fuera del diseño
- El alta de `EntityTable` que falla deshace las columnas ya ampliadas en vez de reservar antes en todas (`EntityTable.cs`) · se queda, 2026-12-05
- Costuras de prueba internas para hacer fallar el crecimiento (`EntityTable.cs`, `ChildTable.cs`, `ColumnStorage.cs`) · se queda, 2026-12-05
- `ColumnStorage.RemoveRange` lanza `ArgumentOutOfRangeException` y admite `rowCount` 0 (`ColumnStorage.cs`) · se queda, 2026-12-05
