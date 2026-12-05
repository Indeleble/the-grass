# Historia 008: Exportación canónica de las tablas al hash

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-entidades-008
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), mismo estado al cargar; criterios de ADR-0006
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20; criterio 3 de ADR-0006
**Requisitos**: TR-determinismo-005 (orden de colecciones)
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D8; ADR-0002 D11; ADR-0012 D1
**Resumen del ADR**: `siguiente_id`, número de filas y columnas en orden de id con campos fijos; contenido como ordinal sobre una lista de textos escrita delante; `double` validados; nada derivado.
**Versión del ADR**: ADR-0006 2026-12-01; ADR-0012 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: entidades en orden de id; escritor canónico; cada sistema exporta sus columnas; contenido como ordinal sobre una lista de IDs de texto; contador por tabla que se exporta; ids `long`; índices derivados fuera.
- Prohibido: guardar enteros de carga, filas o índices.
- Límite: sin presupuesto propio; MB/s anotados.

## Criterios de aceptación
- [x] CA-E008-1: una tabla con columnas de dos sistemas escribe contador, recuento, ids y columnas en orden fijo; dos historias distintas de altas y bajas con el mismo resultado dan los mismos bytes. — `TableExportTests.Export_TableWithColumnsOfTwoSystems_…`, `Export_TwoHistoriesWithTheSameResult_…`; además `Export_TablesThatDifferOnlyInTheCounter_…`, `WriteRows_KeyedTableInAnyArrivalOrder_…`, `WriteRows_ChildTable_…`
- [x] CA-E008-2: una columna de referencias a contenido escribe la lista de textos y ordinales; cargar el contenido en otro orden no cambia los bytes. — `ContentRefColumnTests` (5 tests)
- [x] CA-E008-3: la escritura en bloque de columnas de primitivos da los mismos bytes que campo a campo; un struct con relleno se rechaza (`InvalidOperationException`) y un NaN o infinito → `ArgumentException`. `[PREGUNTA: aplicada la recomendada: excepciones]` — `CanonicalBlockTests`
- [x] Exportar con filas marcadas sin compactar → `InvalidOperationException`; una tabla vacía exporta contador y recuento 0. — `TableExportTests.*WithMarkedRows_ThrowsAndWritesNothing`, `WriteOwnedRows_EmptyTable_…`, `WriteRows_EmptyTables_…`

## Notas de implementación
- La capacidad, las marcas y los índices no se exportan.

## Fuera de alcance
- Historia 009: importación.

## Archivos
- src/Simulation/Entities/TableExport.cs
- src/Simulation/Entities/ContentRefColumn.cs
- src/Simulation/Hashing/CanonicalBlock.cs
- tests/Simulation.Tests/Entities/TableExportTests.cs
- tests/Simulation.Tests/Entities/ContentRefColumnTests.cs
- tests/Simulation.Tests/Hashing/CanonicalBlockTests.cs

Seis de código y tests más esta historia (siete en total). El usuario permitió el 2026-12-05 pasar de 6 si hacía falta; el alcance no se amplía.

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Entities/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
```
dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TableExportTests|FullyQualifiedName~ContentRefColumnTests|FullyQualifiedName~CanonicalBlockTests"
System.NotImplementedException : The method or operation is not implemented.
  at TheGrass.Simulation.Entities.TableExport.WriteOwnedRows[TId](...)   (y WriteRows)
  at TheGrass.Simulation.Entities.ContentRefColumn.Write[TContent](...)
Assert.Throws() Failure: Exception type was not an exact match
Expected: typeof(System.InvalidOperationException) | typeof(System.ArgumentException)
Actual:   typeof(System.NotImplementedException)
  at TheGrass.Simulation.Hashing.CanonicalBlock.WriteBlock[T](...)
Con error: 33, Superado: 0, Omitido: 0, Total: 33
```
**Verde final** (lo rellena /dev-story):
```
dotnet build                       → 0 advertencias, 0 errores
dotnet format --verify-no-changes  → sin cambios
dotnet test tests/Simulation.Tests → Superado: 1680, Con error: 0, Total: 1680
```
La revisión añadió después del primer verde (1679) un test y una aserción del nombre de parámetro (fallo: `Expected: "values" Actual: "bytes"`, 3 casos).

**Desviaciones:**
- Soak aplazado hasta que exista SimCli (decisión del usuario); desviación aceptada. La exportación aún no la llama ningún sistema, así que ningún hash cambia.
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-04c; las reglas de entidades no cambian entre ambas.
- Implementada en la propia sesión, sin subagentes (instrucción de la sesión).

**Decisiones propias:**
- La lista de textos de una columna de contenido lleva solo los referenciados, una vez, en orden ordinal: contenido no usado no cambia los bytes (`ContentRefColumn.cs`). La columna no admite un valor «sin referencia».
- Un sistema con columnas en una tabla ajena escribe recuento e ids, sin contador (`TableExport.WriteRows`); tabla de clave natural: recuento y claves; tabla hija: recuento, padres y órdenes. Los datos de fila de la tabla hija los escribe su dueño.
- La escritura en bloque admite enteros, `bool`, `double`, enums y structs secuenciales formados por ellos sin relleno (`Int128` incluido); rechaza `float`, `char`, `nint` y disposición automática (`CanonicalBlock.cs`).
- En una máquina big-endian la escritura en bloque lanza `InvalidOperationException` (sin test).
- La escritura en bloque está en `Hashing/` como extensión de `ICanonicalWriter`, para que la usen también las rejillas.

## Dependencias
- Depende de: historias 003, 004 y 005 de esta épica (production/stories/entidades/); production/stories/bucle-y-hash/historia-001-escritor-canonico-y-hash.md; production/stories/registro-de-contenido/historia-001-registro-por-id.md
- Desbloquea: historia 009 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (aplazado, ver Desviaciones)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (no aplica)
- [x] /revisar-codigo aprobado. (2026-12-05, APPROVED WITH SUGGESTIONS)
