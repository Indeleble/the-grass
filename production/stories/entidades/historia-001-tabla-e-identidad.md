# Historia 001: Tabla de entidades e identidad

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-entidades-001
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), identificadores de colono; transversal, los criterios salen de ADR-0006
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20 (mismo hash); criterios 1 y 2 de ADR-0006
**Requisitos**: TR-determinismo-005 (orden de colecciones), TR-colonos-001
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D1, D2, D3, D6
**Resumen del ADR**: tablas propias con columna `Id` en `long` estrictamente creciente y contador por tabla; el id no se reutiliza; la fila no es identidad.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `Id` estrictamente creciente; ids `long` (también en las interfaces), contador por tabla que se exporta; el id no se reutiliza; toda referencia guardada es el id; recorrido siempre por fila ascendente; reglas como funciones puras sobre `ref`/`in` de structs.
- Prohibido: ECS; reutilizar un id, derivarlo de la fila o guardar una fila entre pasos; *swap-remove* o huecos reutilizados; recorrer `Dictionary`/`HashSet` de entidades; azar, relojes y hash por proceso del sistema (A-0005 y nota de A-0004 del 2026-12-04); `float` y trascendentales del sistema.
- Límite: sin presupuesto propio.
- Actualizadas del manifiesto 2026-12-03c al 2026-12-04c (2026-12-04): ningún cambio afecta a los criterios ni al alcance.

## Criterios de aceptación
- [x] CA-E001-1: GIVEN una tabla nueva WHEN se dan tres altas THEN los ids son 1, 2, 3, `NextId` 4 y el recorrido va en ese orden. — `ThreeAdds_OnNewTable_IssueIdsOneTwoThreeInTraversalOrder`, `ManyAdds_PastAnyInitialCapacity_KeepIdsAscendingByRow`
- [x] CA-E001-2: `TryGetRow` encuentra cada id vivo por búsqueda binaria y devuelve falso para 0, un id no creado o negativo; una referencia a una tabla no sirve en otra (tipos de id distintos). — `TryGetRow_EveryLiveId_ReturnsItsRow`, `TryGetRow_IdThatIsNotInTheTable_ReturnsFalse`, `TryGetRow_OnEmptyTable_ReturnsFalse`, `TwoTables_WithDifferentIdTypes_OnlyAcceptTheirOwnIds`
- [x] CA-E001-3 (tipo de valor): `default` de cada struct de id es 0 = «ninguna»; construir uno negativo → `ArgumentOutOfRangeException`; leer una fila fuera de [0, `Count`) → `ArgumentOutOfRangeException`; alta con el contador en `long.MaxValue` → `OverflowException`. (confirmado por el usuario, 2026-12-05: excepciones) — `DefaultId_IsZeroMeaningNone`, `NewId_Negative_Throws`, `IdAt_RowOutsideTheTable_Throws`, `IdAt_RowZeroOnEmptyTable_Throws`, `Add_LastIdBeforeTheCounterLimit_IsIssued`, `Add_WithCounterAtLimit_ThrowsAndLeavesTheTableUnchanged`, `NewTable_WithCounterBelowOne_Throws`
- [x] Rendimiento: 0 asignaciones por búsqueda; el coste por alta y búsqueda se anota. — `TryGetRow_DoesNotAllocate`; tabla en Evidencias

## Notas de implementación
- Namespace `TheGrass.Simulation.Entities`; la tabla genérica sobre un id `unmanaged` con fábrica estática. Capacidad por duplicación, no es estado.

## Fuera de alcance
- 002: bajas. 003: columnas adjuntas. 006: índices. 008: exportación.

## Archivos
- src/Simulation/Entities/EntityTable.cs
- src/Simulation/Entities/IEntityId.cs
- src/Simulation/Entities/Column.cs
- tests/Simulation.Tests/Entities/EntityTableTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Entities/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TheGrass.Simulation.Tests.Entities" --logger "console;verbosity=minimal"` (solo firmas), 23 de 23 en rojo. Líneas del fallo:
```
ThreeAdds_OnNewTable_IssueIdsOneTwoThreeInTraversalOrder [FAIL]
  System.NotImplementedException : The method or operation is not implemented.
    at TheGrass.Simulation.Entities.EntityTable`1.Add()
TryGetRow_DoesNotAllocate [FAIL]
Add_WithCounterAtLimit_ThrowsAndLeavesTheTableUnchanged [FAIL]
NewTable_WithCounterBelowOne_Throws(nextId: 0) [FAIL]
Con error! - Con error: 23, Superado: 0, Omitido: 0, Total: 23
```
`NewTable_WithCounterBelowOne_Throws` falla por la aserción (el constructor vacío no lanza); el resto, por `NotImplementedException`.
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"`: 772 pasan, 0 fallan (23 de esta historia). `dotnet build` sin warnings; `dotnet format --verify-no-changes` OK.

**Coste** (medida puntual en Release, equipo de referencia, 1 hilo, 5.ª repetición; el código de medida no se conserva):

| Filas | Alta (amortizada, con copias por duplicación) | Búsqueda (id vivo, saltando por la tabla) |
|---|---|---|
| 1.000 | 11,5 ns | 45 ns |
| 100.000 | 5,0 ns | 128 ns |
| 1.000.000 | 7,5 ns | 189 ns |

0 asignaciones por búsqueda: `TryGetRow_DoesNotAllocate`.

**Desviaciones**
- /soak-test aplazado hasta que exista SimCli (decisión del usuario, 2026-12-04). No se ha anotado hash.
- Sin `/story-readiness` registrado; revisión del qa-tester de la épica NOT ASSESSED.
- Implementada en la propia sesión, sin subagente programador (`sesiones.md`, ahorro de tokens).
- Permiso del usuario (2026-12-04) para crear `src/Simulation/Entities/` y `tests/Simulation.Tests/Entities/`.

**Decisiones propias** (confirmado por el usuario, 2026-12-05)
- `new EntityTable<TId>(nextId)` público: tabla vacía con el contador avanzado (necesario para probar el límite; la importación de la 009 lo puede usar). `nextId` < 1 → `ArgumentOutOfRangeException` (`EntityTable.cs`).
- Con el contador en `long.MaxValue` el alta lanza sin cambiar la tabla; el último id emitido es `long.MaxValue − 1` (`EntityTable.Add`).
- Lectura de fila de la tabla: `IdAt(row)` (`EntityTable.cs`).
- `Column<T>` es `internal` y solo lectura más `Append`; la 003 la abre con sus vistas (`Column.cs`).
- Rango de los ids en un ayudante común `EntityIdValue.Checked`, que llama cada struct de id; las tablas concretas declaran sus structs (`IEntityId.cs`).
- Si `TryGetRow` devuelve falso, `row` es 0 (`EntityTable.TryGetRow`).
- CA1000 suprimido en la fábrica `static abstract` con su justificación (`IEntityId.cs`).
- Capacidad inicial 4, constante técnica comentada (`Column.cs`).

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-001-ratio-exacto.md
- Condición previa (cumplida: permiso del usuario concedido el 2026-12-04): crear las carpetas nuevas `src/Simulation/Entities/` y `tests/Simulation.Tests/Entities/`.
- Desbloquea: historias 002 a 008 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — NOT ASSESSED: aún no existe SimCli; cierre aceptado por el usuario.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A: no cambia nada visible.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Desviaciones**: sin /soak-test (no existe SimCli; el usuario acepta cerrar sin él, 2026-12-04) · **Evidencias**: tras `git merge main`, `dotnet build` con 0 advertencias, `dotnet test tests/Simulation.Tests` 949 de 949 y `dotnet format --verify-no-changes` sin cambios; `b120b65` (test) antes que `e5783e4` (feat); tests en `tests/Simulation.Tests/Entities/EntityTableTests.cs`; sin soak ni capturas.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios · **Captura revisada por**: N/A

**Sugerencias de la revisión** (anotadas, sin implementar y sin deuda técnica, por decisión del usuario):
1. `EntityTableTests.cs`, `TwoTables_WithDifferentIdTypes_OnlyAcceptTheirOwnIds`: `IsAssignableFrom` entre dos structs distintos siempre es falso y no detectaría una conversión implícita; la garantía real la da el compilador.
2. `IEntityId.cs`: nada obliga a un struct de id a llamar a `EntityIdValue.Checked`; cada sistema que declare el suyo debería probarlo.
3. `Column.cs`: al duplicar, la capacidad desborda al pasar de 2^30 filas, antes del límite de 2^31 del ADR.
4. `EntityTable.cs`: la constante `FirstId` se llama igual que el struct de prueba; `FirstIssuedValue` sería más claro.

## Decisiones fuera del diseño
Se quedan con la recomendada aplicada (usuario, 2026-12-04); se enseñarán juntas al cerrar la épica.
- Excepciones en los límites de CA-E001-3: id negativo o fila fuera de rango → `ArgumentOutOfRangeException`; contador agotado → `OverflowException` (`EntityIdValue.Checked`, `Column<T>`, `EntityTable.Add`).
- Las enumeradas en «Decisiones propias», en Evidencias.
