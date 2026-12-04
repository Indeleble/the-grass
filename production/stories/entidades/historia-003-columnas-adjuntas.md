# Historia 003: Columnas adjuntas con un dueño cada una

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-entidades-003
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md` (estado: aprobado), atributos por colono; criterios de ADR-0006
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23e2 (cada proceso escribe lo suyo); criterio 7 de ADR-0006
**Requisitos**: TR-colonos-001
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D2, D4
**Resumen del ADR**: la tabla tiene un dueño de la identidad; otros sistemas tienen columnas adjuntas alineadas fila a fila, cada una con un único escritor; el valor inicial lo pone el dueño de la columna.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: reglas como funciones puras sobre `ref`/`in` de structs; el proceso es el adaptador; columnas de plantas y montones solo `unmanaged`.
- Prohibido: escribir columnas de otro sistema; altas, bajas o compactación durante un recorrido; guardar una fila entre pasos.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-E003-1: tras altas, bajas y compactación aleatorias, todas las columnas tienen la longitud de la tabla y cada fila sigue con su id. (`RandomAddsRemovalsAndCompactions_KeepEveryColumnAlignedWithTheIds`)
- [x] CA-E003-2: una columna adjunta se declara con su sistema dueño y valor inicial; las filas nuevas y las ya existentes lo reciben; los demás obtienen solo la vista de lectura. (`AddColumn_OnATableWithRows_GivesTheInitialValueToOldAndNewRows`, `NewRow_AfterCompaction_GetsTheInitialValueNotALeftover`, `Columns_OfDifferentOwners_AreIndependent`, `ReadOnlyView_FollowsTheColumnThroughStructuralChanges`, `ReadOnlyViews_OfferNoWayToWrite`)
- [x] CA-E003-3: columna ancha de `filas × ancho` con ancho fijado al crearla (atributos × categorías), alineada igual; ancho ≤ 0 → `ArgumentOutOfRangeException`. (`WideColumn_HasRowsTimesWidthValuesWithTheInitialOne`, `WideColumn_CompactionMovesWholeRows_AndTheViewSeesThem`, `AddWideColumn_WidthNotPositive_Throws`)
- [x] Tipo de valor: sistema dueño vacío → `ArgumentException`; añadir columnas con el registro de la tabla cerrado → `InvalidOperationException`; sin valor inicial, la fila nueva recibe `default`. `[decisión del usuario, 2026-12-04: confirmada la recomendada]` (`AddingAColumn_WithoutAnOwnerSystem_Throws`, `AddingAColumn_AfterTheRegistryIsClosed_Throws`, `ColumnsWithoutAnInitialValue_GiveNewRowsTheDefault`)

## Notas de implementación
- Los mods no adjuntan columnas: su estado es privado (ADR-0021 D7; historia 012).
- Esta historia fija la regla de recorrido de las columnas (de la revisión de la 002, TD-062): los `Span<T>` de 0 a `Count` incluyen las filas marcadas y no están protegidos, así que o se recorre con `LiveRows`, o se consulta `IsRemoved` mientras haya marcas pendientes.
- Si las columnas admiten structs con referencias, `Column.RemoveRows` tiene que limpiar la cola que queda libre al compactar, que hoy conserva valores antiguos (TD-063).

## Fuera de alcance
- Tablas hijas (historia 004).

## Archivos
- src/Simulation/Entities/EntityTable.cs
- src/Simulation/Entities/Column.cs
- src/Simulation/Entities/WideColumn.cs
- src/Simulation/Entities/ColumnStorage.cs
- tests/Simulation.Tests/Entities/AttachedColumnTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Entities/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~AttachedColumnTests" --logger "console;verbosity=minimal"` con las firmas sin comportamiento:
```
Con error AttachedColumnTests.AddColumn_OnATableWithRows_GivesTheInitialValueToOldAndNewRows
   System.NotImplementedException : The method or operation is not implemented.
     at TheGrass.Simulation.Entities.EntityTable`1.AddColumn[T](String ownerSystemId, T initialValue)
Con error AttachedColumnTests.AddWideColumn_WidthNotPositive_Throws(width: 0)
   Expected: typeof(System.ArgumentOutOfRangeException)
   Actual:   typeof(System.NotImplementedException)
Con error! - Con error: 24, Superado: 2, Omitido: 0, Total: 26
```
Los 2 que pasan en rojo son `ReadOnlyViews_OfferNoWayToWrite` (dos tipos): comprueban la superficie pública de las vistas, que ya fijan las firmas; guardan contra que se les añada escritura.
**Verde final** (lo rellena /dev-story):
`dotnet build`: 0 advertencias, 0 errores · `dotnet test tests/Simulation.Tests`: 1264 de 1264 · `dotnet format --verify-no-changes`: sin cambios · `1757a2c` (test) antes que `3f2828b` (feat) · sin refactor aparte.

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario): desviación aceptada.
- Manifiesto actualizado de 2026-12-03c a 2026-12-04c (opción a); en las reglas de la historia solo se añaden dos prohibiciones que ya estaban en el manifiesto.
- Implementada por la propia sesión, sin subagente (`.claude/rules/sesiones.md`, «Sin subagentes por defecto»).
- `/story-readiness` no consta ejecutado.
- Quinto archivo, `ColumnStorage.cs`, no previsto en la lista (dentro del límite de 6 y de las rutas reclamadas).

## Decisiones propias
- La propiedad de escritura es el propio objeto: `AddColumn`/`AddWideColumn` devuelven la columna escribible y el dueño entrega a los demás `ReadOnlyView`; la tabla no tiene búsqueda de columnas por nombre ni por dueño (`EntityTable.cs`).
- Las vistas de lectura son clases selladas aparte, no una interfaz, para que no se puedan convertir a la columna escribible (`Column.cs`, `WideColumn.cs`).
- El registro se cierra solo con `CloseColumnRegistry` (idempotente); un alta no lo cierra, así que se pueden adjuntar columnas a tablas con filas (`EntityTable.cs`).
- Dueño nulo o en blanco se rechaza; no se valida el formato `<sistema>.<proceso>` ni se limita a una columna por dueño (`EntityTable.cs`).
- Al adjuntar, el valor inicial lo reciben también las filas marcadas sin compactar (`EntityTable.cs`).
- Columna ancha: un único valor inicial para todas las posiciones; `Count` son filas, `Values` los `Count × Width` valores y `RowAt` una fila (`WideColumn.cs`).
- Regla de recorrido (TD-062): los `Span` de 0 a `Count` incluyen las filas marcadas y no están protegidos; se recorre con `LiveRows` o se consulta `IsRemoved`; un `Span` o `ref` vale hasta el siguiente alta o compactación. Fijada en el comentario de `Column<T>` y en `ColumnSpans_HoldMarkedRowsUntilCompaction_AndLiveRowsSkipsThem`.
- Al compactar solo se limpia la cola si el tipo contiene referencias (TD-063) (`ColumnStorage.cs`).
- Ids y marcas usan `ColumnStorage` directamente, sin dueño; el coste de `Compact` medido en la 002 no se ha vuelto a medir (`EntityTable.cs`).

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Desviaciones**: soak no ejecutado porque aún no existe SimCli (aceptada por el usuario); `ColumnStorage.cs` fuera de «Archivos», dentro del límite de 6 (aceptada); `/story-readiness` no consta · **Evidencias**: `tests/Simulation.Tests/Entities/AttachedColumnTests.cs`; tras `git merge main`, build 0 advertencias, 1299 de 1299 tests y `dotnet format --verify-no-changes` sin cambios; `1757a2c` (test) antes que `3f2828b` (feat); refactor aparte `b94c01c`, posterior al «Verde final»
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios (sesión de desarrollo) · **Captura revisada por**: N/A
**Sugerencias de la revisión**: la 2 (`WideColumn.Rows` confunde) resuelta en `b94c01c` (renombrado a `Values`), no va a deuda; las 1, 3, 4, 5 y 6 anotadas como TD-078 a TD-082. TD-062 y TD-063 cerradas.

## Decisiones fuera del diseño
- Todas las de «Decisiones propias» y el comportamiento del tipo de valor del cuarto criterio · se quedan, 2026-12-04 (decisión del usuario: la recomendada)

## Dependencias
- Depende de: production/stories/entidades/historia-002-bajas-y-compactacion.md
- Desbloquea: historias 004 y 008 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
