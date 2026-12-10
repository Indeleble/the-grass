# Historia 001: Forma de la rejilla e índices

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/cadena-rejilla
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: no tiene propia; `docs/40-decisiones/adr-0008-rejilla-del-terreno.md`, D1, D2 y D5
**Pruebas**: criterios de validación de ADR-0008
**Requisitos**: TR-mapa-001, TR-terra-005 (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-0008 — Rejilla del terreno (estado: aprobado); ADR-0016 D2 (posiciones en milímetros enteros)
**Resumen del ADR**: celda cuadrada de 2 m, índice por filas como orden canónico, alturas `int32` en 0,1 mm y trozos comunes a todas las capas.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `TerrainGrid` es el único dueño; trozo común de 16 × 16.
- Prohibido: guardar una altura en `float` o `double`.
- Límite: sin impacto.

## Criterios de aceptación
- [x] GIVEN un mapa de 2000 × 2000 celdas y trozos de lado 16 WHEN se pide el índice de la celda (x, y) THEN es `y × ancho + x`, y las dos caras propias de la celda `i` son `2i` (este) y `2i + 1` (sur). — `CellIndex_IsRowMajor_BothWays`, `CellIndex_OnARectangle_UsesTheWidth`, `OwnFaces_OfACell_AreEastThenSouth`
- [x] GIVEN una posición en milímetros dentro del mapa WHEN se pide su celda THEN es la división entera entre `CellSizeMm` = 2000 en cada eje; (0, 0) y (1999, 1999) son la celda 0, (2000, 0) es la celda 1, y fuera del mapa es un error. — `CellOfAPosition_IsTheIntegerDivisionOfEachAxis`, `PositionOutsideTheMap_IsRefused`
- [x] GIVEN un lado de mapa que no es múltiplo del lado del trozo, o un tamaño no positivo, WHEN se crea la forma THEN se rechaza. — `SideThatIsNotAMultipleOfTheChunkSide_IsRefused`, `SizeThatIsNotPositive_IsRefused`
- [x] Tipo de valor: los índices fuera de rango lanzan `ArgumentOutOfRangeException` (Decidido (2026-12-10): la excepción que usa el resto del código); `default` de `CellIndex`, `FaceIndex` y `Elevation` es la celda 0, la cara este de la celda 0 y la cota 0. — `NegativeIndex_IsRefused`, `CellOutsideTheMap_IsRefused`, `IndexBeyondTheMap_IsRefused`, `Defaults_AreTheFirstCellItsEastFaceAndLevelZero`
- [x] Determinismo: sin coma flotante. — `TerrainModule_UsesNoFloatingPoint`
- [x] Rendimiento: sin impacto esperado — aritmética de índices. — revisión de código

## Notas de implementación
- El lado de la celda es una constante técnica en el código (`CellSizeMm = 2000`), con comentario que cite ADR-0001 D1.
- El lado del trozo entra por el constructor de la forma; lo carga la historia 002 desde `data/`.
- Ya existen `Geometry.GridCell(X, Z)` y `Indexing.ChunkIndex<TId>`: la forma convierte entre `GridCell` y `CellIndex`, y el índice de trozo de la rejilla no repite el nombre `ChunkIndex` (se propone `TerrainChunk`).
- Alturas: 1 unidad = 0,1 mm; 1 unidad en una celda = 400 cm³.

## Fuera de alcance
- Historia 002: parámetro del lado del trozo.
- Historia 003: capas.

## Archivos
- src/Simulation/World/Terrain/GridShape.cs
- src/Simulation/World/Terrain/CellIndex.cs
- src/Simulation/World/Terrain/FaceIndex.cs
- src/Simulation/World/Terrain/TerrainChunk.cs
- src/Simulation/World/Terrain/Elevation.cs
- tests/Simulation.Tests/World/Terrain/GridShapeTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/World/Terrain/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~World.Terrain.GridShapeTests"` con esqueletos (compila):

```
CellIndex_IsRowMajor_BothWays, ChunksAreNumberedByRows, CellOfAPosition_…, OwnFaces_…, Counts_FollowTheShape, Defaults_…:
  System.NotImplementedException : The method or operation is not implemented.
CellOutsideTheMap_IsRefused, PositionOutsideTheMap_IsRefused, IndexBeyondTheMap_IsRefused:
  Expected: ArgumentOutOfRangeException · Actual: NotImplementedException
SizeThatIsNotPositive_…, SideThatIsNotAMultiple…, MapWhoseFaces…, NegativeIndex_IsRefused:
  Assert.Throws() Failure: No exception was thrown
Con error: 40, Superado: 2, Total: 42
```
Superan desde el rojo `TerrainGrid_UsesNoFloatingPoint` (guardia) y `Elevation_CanBeBelowZero`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation.Tests 4743 y Presentation.Tests 605, 0 fallan (los de rendimiento, omitidos como siempre); `dotnet build` 0 avisos; `dotnet format --verify-no-changes` limpio. Commits: test `9622ffc8` → feat `726b93c6` → refactor `0f33b43f` (tras él, `GridShapeTests` 42 de 42).

**Desviaciones**:
- /soak-test aplazado: no existe SimCli.
- El índice de trozo se llama `TerrainChunk` (ADR-0008 propone `ChunkIndex`, que ya es `Indexing.ChunkIndex<TId>`).

**Decisiones propias** · Decidido (2026-12-10):
- `CellSizeMm` no se repite: se usa `GridResolve.CellSizeMm`, que ya lleva el comentario de ADR-0001 D1.
- Un lado que no es múltiplo del trozo lanza `ArgumentException`; un tamaño no positivo, `ArgumentOutOfRangeException`.
- Se rechaza el mapa cuyas caras no caben en un `int` (más de `int.MaxValue / 2` celdas).
- `CellIndex`, `FaceIndex` y `TerrainChunk` rechazan negativos al construirse; la cota máxima la comprueba `GridShape`.
- `GridShape` añade `CellCount`, `FaceCount`, `ChunksX`, `ChunksZ`, `ChunkCount` y `ChunkOf`.

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `World/Terrain/*.cs`, `GridShapeTests.cs` (autorrevisión en la misma sesión, sin subagentes)
1. El test guardia nombraba `TerrainGrid`, que aún no existe — Consecuencia: confunde al leer — Propuesta: arreglar ahora (hecho, `0f33b43f`)
2. `CellContaining` al este o al sur del mapa nombra el parámetro `cell` y no `position` en la excepción — Consecuencia: ninguna — Propuesta: descartar

## Dependencias
- Depende de: Ninguna
- Desbloquea: historias 002 y 003

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 6 de 6 · **Veredicto**: COMPLETE WITH NOTES · **Evidencias**: `dotnet test TheGrass.sln` 4792 (Simulation) + 605 (Presentation), 0 fallan; `dotnet build` 0 avisos; `dotnet format --verify-no-changes` limpio; test `9622ffc8` antes que feat `726b93c6`.
**Desviaciones** (aceptadas por el usuario, 2026-12-10):
- Sin `/revisar-codigo` independiente: solo la autorrevisión, sin contexto limpio (APPROVED WITH SUGGESTIONS).
- /soak-test aplazado: no existe SimCli.
- `TerrainChunk` en lugar de `ChunkIndex` (ADR-0008 lo daba como nombre propuesto).
- `/story-readiness` no se ejecutó.

**Revisión**: /revisar-codigo no ejecutada (autorrevisión) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Las de «Decisiones propias»; en particular, se reutiliza `GridResolve.CellSizeMm` · se quedan, decidido (2026-12-10)
