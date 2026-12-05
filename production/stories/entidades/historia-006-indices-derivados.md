# Historia 006: Índices derivados: id → fila y por dueño

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-entidades-006
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/construccion/edificios/especificacion.md` (estado: aprobado), puestos por edificio; criterios de ADR-0006
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20; criterio 6 de ADR-0006
**Requisitos**: TR-colonos-001
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D3
**Resumen del ADR**: las tablas frecuentes añaden un índice id → fila; todo índice es derivado, fuera del hash y del guardado, con test «reconstruido = incremental»; un `Dictionary` solo se consulta.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: índices siempre derivados con test «reconstruido = incremental».
- Prohibido: recorrer `Dictionary`/`HashSet` de entidades.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-E006-1: tras altas, bajas y compactaciones aleatorias, el índice id → fila incremental es igual al reconstruido y coincide con la búsqueda binaria. — `IdIndex_AfterRandomChanges_MatchesTheBinarySearchAndARebuiltOne`, `IdIndex_AfterACompaction_PointsToTheNewRows`, `IdIndex_AttachedToATableWithMarkedRows_IsBuiltFromThem`
- [x] CA-E006-2: un índice por dueño (id del padre → ids hijos) devuelve los ids en orden ascendente y reconstruido = incremental. — `OwnerIndex_AfterRandomChanges_MatchesTheColumnAndARebuiltOne`, `OwnedBy_AfterAssigningOutOfOrder_ReturnsAscendingIds`, `SetOwner_OnAnOwnedRow_MovesItToTheNewOwnerOnly`
- [x] CA-E006-3: consultar un id inexistente o `default` devuelve falso o una vista vacía, sin excepción. — `TryGetRow_OfADefaultRemovedOrUnknownId_ReturnsFalse`, `OwnedBy_ADefaultEmptiedOrUnknownOwner_IsEmpty`, `Queries_OnAnEmptyTable_FindNothing`
- [x] Rendimiento: el coste de consulta y de mantenimiento se anota. — ver Evidencias → Rendimiento

## Notas de implementación
- El índice se apunta a la tabla y recibe sus altas, bajas y compactaciones, como las columnas.
- Índices espaciales y de reservas: ADR-0015 (historia 011).

## Fuera de alcance
- Exportación (historia 008).

## Archivos
- src/Simulation/Entities/IdIndex.cs
- src/Simulation/Entities/OwnerIndex.cs
- src/Simulation/Entities/EntityTable.cs
- src/Simulation/Entities/RowTable.cs (`IsAttached`)
- tests/Simulation.Tests/Entities/DerivedIndexTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Entities/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter DerivedIndexTests --logger "console;verbosity=minimal"`, con solo las firmas.
```
IdIndex_AfterACompaction_PointsToTheNewRows(marked: [0]) [FAIL]
  System.NotImplementedException : The method or operation is not implemented.
  at TheGrass.Simulation.Entities.EntityTable`1.AddIdIndex(String ownerSystemId)
SetOwner_OnAnOwnedRow_MovesItToTheNewOwnerOnly(newOwner: 0, ...) [FAIL]
  System.NotImplementedException : The method or operation is not implemented.
  at TheGrass.Simulation.Entities.EntityTable`1.AddOwnerIndex[TOwnerId](Column`1 owners)
AddingAnIndex_AfterTheRegistryIsClosed_Throws [FAIL]
  Expected: typeof(System.InvalidOperationException)  Actual: typeof(System.NotImplementedException)
Con error: 33, Superado: 0, Total: 33
```
**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"` → 1679 pasan, 0 fallan (33 de `DerivedIndexTests`) · `dotnet build` sin warnings · `dotnet format --verify-no-changes` OK.

**Rendimiento** (Release, equipo de desarrollo con otras sesiones a la vez; medida con un test temporal no versionado, 3 pasadas; orientativo, con ruido):

| Medida | 1 000 filas, 100 dueños | 10 000 filas, 1 000 dueños |
|---|---|---|
| Consulta id → fila: índice / búsqueda binaria | 12–13 ns / 52–53 ns | 18–45 ns / 145–180 ns |
| Consulta por dueño (`OwnedBy`) | 5–8 ns | 7–40 ns |
| Alta + `SetOwner` con los dos índices / alta sin ellos | 0,8–0,9 µs / 0,3–0,6 µs | 0,4–1,7 µs / 0,25–0,6 µs |
| Compactar quitando el primer 1 %: con índices / sin ellos | 0,21–0,27 ms / 0,08–0,12 ms | 0,37–0,49 ms (9,3 ms la primera pasada) / 0,15–0,27 ms |
| Reconstruir id → fila / por dueño | 0,08–0,10 ms / 0,21–0,27 ms | 0,45–0,95 ms / 1,6–6,2 ms |

Mantenimiento: alta O(1) amortizado en id → fila; compactación O(filas); por dueño, O(hijos del dueño) por cambio o baja.

## Desviaciones
- `/soak-test` aplazado hasta que exista SimCli (decisión del usuario): desviación aceptada.
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-04c; las versiones intermedias no cambian reglas de entidades. La del ADR coincide.
- `RowTable.cs` se añade a los archivos de la historia (5 entre código y tests).

## Decisiones propias
[PREGUNTA: aplicada la recomendada en todas]
- `IdIndex` e `OwnerIndex` se crean con `EntityTable.AddIdIndex` / `AddOwnerIndex`, siguen a la tabla como columnas y no se pueden añadir con el registro cerrado.
- `EntityTable.TryGetRow` sigue siendo la búsqueda binaria; quien quiera el índice lo consulta a él.
- El índice por dueño se apoya en una columna de ids de dueño (el estado). `OwnerIndex.SetOwner` es la única escritura válida de esa columna; escribirla por `Column` no actualiza el índice.
- Una fila marcada sigue en `OwnedBy` hasta la compactación (como en las columnas crudas); `IdIndex.TryGetRow` ya la da por inexistente (como la búsqueda binaria).
- `default` como dueño significa «sin dueño» y no se indexa.
- `ReadOnlyView` en `OwnerIndex` para los sistemas que no son dueños (ADR-0006, D2).
- `AddOwnerIndex` rechaza con `ArgumentException` una columna de otra tabla.

## Dependencias
- Depende de: production/stories/entidades/historia-002-bajas-y-compactacion.md
- Desbloquea: historia 009 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
