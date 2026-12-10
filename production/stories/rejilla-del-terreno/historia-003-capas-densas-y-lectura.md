# Historia 003: Capas densas iniciales y lectura por trozo

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-rejilla
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: no tiene propia; `docs/40-decisiones/adr-0008-rejilla-del-terreno.md`, D2, D3, D8, D9 e Interfaces
**Pruebas**: criterios de validación de ADR-0008
**Requisitos**: TR-mapa-001, TR-mapa-011, TR-terra-005 (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-0008 — Rejilla del terreno (estado: aprobado)
**Resumen del ADR**: `TerrainGrid` es el único dueño de las capas; se leen por `ITerrainReader`; la base de la columna es inmutable y va en tres arreglos paralelos.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `TerrainGrid` es el único dueño; se lee por `ITerrainReader`.
- Prohibido: exponer los arreglos con escritura; modificar la base de la columna; guardar una altura en `float`.
- Límite: memoria densa de la rejilla en CPU ≤ 128 MB a 4 km y ≤ 512 MB a 8 km.

## Criterios de aceptación
- [x] GIVEN un terreno inicial entregado como arreglos por filas (superficie, referencia de F3, dos sustratos, techo del fondo, ocupación) WHEN se crea la rejilla THEN `Surface` devuelve el valor de cada celda y cambiar después los arreglos de origen no cambia la rejilla. — `Surface_OfACell_IsTheGivenValue`, `ChangingTheSourceArrays_DoesNotChangeTheGrid`
- [x] GIVEN arreglos de tamaños que no cuadran con la forma, o un índice de sustrato fuera de la lista de IDs, WHEN se crea THEN se rechaza. — `ArrayThatDoesNotFitTheShape_IsRefused`, `SubstrateBeyondTheListOfIds_IsRefused`
- [x] GIVEN un trozo y una capa densa WHEN se llama a `CopyChunk` THEN el destino recibe 16 tramos de 16 valores, fila a fila, y con un destino menor se lanza una excepción. — `CopyChunk_GivesSixteenRunsOfSixteenValues_RowByRow`, `CopyChunk_ReadsEveryDenseLayer`, `CopyChunk_IntoASmallerDestination_IsRefused`
- [x] Rendimiento: bytes densos por celda ≤ 15 en las capas de esta historia, que son ≤ 60 MB a 4 km y ≤ 240 MB a 8 km, comprobado con un test sobre los tamaños de elemento. — `DenseLayers_TakeFifteenBytesPerCell`
- [x] Determinismo: sin coma flotante. — `GridShapeTests.TerrainModule_UsesNoFloatingPoint` (cubre todo el módulo)

## Notas de implementación
- La base de la columna va en tres arreglos paralelos por filas, nunca en un struct con relleno.
- Los sustratos se reciben como lista de IDs de texto (como mucho 256) y arreglos `byte` que apuntan a ella. El catálogo de sustratos es de la épica de generación del mapa.
- La referencia de F3 es derivada de la generación: se recibe, no se guarda.
- Las capas de otros sistemas (suelo, zonas, copas) no se crean aquí.

## Fuera de alcance
- Historia 004: pila de rellenos y vista de la columna.
- Historia 006: subidas de cota y cota efectiva.

## Archivos
- src/Simulation/World/Terrain/TerrainGrid.cs
- src/Simulation/World/Terrain/ITerrainReader.cs
- src/Simulation/World/Terrain/DenseLayer.cs
- src/Simulation/World/Terrain/TerrainLayers.cs
- src/Simulation/World/Terrain/InitialTerrain.cs
- src/Simulation/World/Terrain/CellOccupancy.cs
- tests/Simulation.Tests/World/Terrain/TerrainGridLayersTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/World/Terrain/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~TerrainGridLayersTests"` con solo firmas (`TerrainGrid` lanza `NotImplementedException`): 35 fallan de 35. 34 por la excepción del constructor y 1 por la aserción de memoria:
```
TerrainGridLayersTests.Surface_OfACell_IsTheGivenValue(cell: 0)
  System.NotImplementedException : The method or operation is not implemented.
     at TheGrass.Simulation.World.Terrain.TerrainGrid..ctor(InitialTerrain terrain)
TerrainGridLayersTests.DenseLayers_TakeFifteenBytesPerCell
  Assert.Equal() Failure: Values differ
  Expected: 15
  Actual:   0
Con error!  - Con error: 35, Superado: 0, Omitido: 0, Total: 35
```
**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln`: 4792 (Simulation) + 605 (Presentation) pasan, 0 fallan. `dotnet build --no-incremental` sin avisos; `dotnet format --verify-no-changes` limpio.

## Decisiones propias
- Decidido (2026-12-10): `InitialTerrain` es un `record` con la forma, la lista de IDs y los seis arreglos como `ReadOnlyMemory`; la referencia de F3 se llama `ReferenceSurface`.
- Decidido (2026-12-10): la lista de IDs de sustrato se rechaza también si tiene más de 256, un ID en blanco o repetido.
- Decidido (2026-12-10): bits de `CellOccupancy`: `NoSowing` = 1, `NoBuilding` = 2, `ChannelCell` = 4; los bits desconocidos no se rechazan.
- Decidido (2026-12-10): `CopyChunk` admite un destino mayor (escribe solo sus primeras 256 posiciones); con uno menor o con `default(DenseLayer<T>)` lanza `ArgumentException`; con un trozo fuera del mapa, `ArgumentOutOfRangeException`.
- `ITerrainReader` tiene solo `Shape`, `Surface`, `Occupancy` y `CopyChunk`; el resto de las interfaces de ADR-0008 llega con sus historias. El trozo es `TerrainChunk` (historia 001).

## Desviaciones
- /soak-test aplazado: no existe SimCli.
- /story-readiness no se ejecutó antes de implementar.

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS · Autorrevisión en la sesión que implementó, sin subagentes ni contexto limpio.
Archivos: `TerrainGrid.cs`, `ITerrainReader.cs`, `InitialTerrain.cs`, `DenseLayer.cs`, `TerrainLayers.cs`, `CellOccupancy.cs`, `TerrainGridLayersTests.cs`. ADR-0008 D2, D3, D8 y D9 y manifiesto 2026-12-08b: cumple. TDD: test antes que implementación. Sin cambios obligatorios.
1. La rejilla no conserva la lista de IDs de sustrato (solo valida con ella), y el hash y la exportación la necesitan (D3, D10, D11) — Consecuencia: la historia del hash o de la pila tiene que guardarla — Propuesta: deuda (disparador: primera historia que use los IDs).
2. `Surface` y `Occupancy` con una celda fuera del mapa lanzan `IndexOutOfRangeException`, y `GridShape` lanza `ArgumentOutOfRangeException` — Consecuencia: ninguna — Propuesta: descartar.

## Dependencias
- Depende de: historias 001 y 002
- Desbloquea: historias 004 a 009; generación del mapa

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 5 de 5 · **Veredicto**: COMPLETE WITH NOTES · **Evidencias**: `dotnet test TheGrass.sln` 4792 (Simulation) + 605 (Presentation), 0 fallan; `dotnet build` 0 avisos; `dotnet format --verify-no-changes` limpio; test `e01c07b3` antes que feat `fc721277`.
**Desviaciones** (aceptadas por el usuario, 2026-12-10):
- Sin `/revisar-codigo` independiente: solo la autorrevisión, sin contexto limpio (APPROVED WITH SUGGESTIONS).
- /soak-test aplazado: no existe SimCli.
- `/story-readiness` no se ejecutó.

**Deuda**: TD-328 (la rejilla no conserva la lista de IDs de sustrato; disparador, historia 010).
**Revisión**: /revisar-codigo no ejecutada (autorrevisión) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Las de «Decisiones propias» · se quedan, decidido (2026-12-10)
