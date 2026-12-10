# Historia 003: Capas densas iniciales y lectura por trozo

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: En curso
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
- [ ] GIVEN un terreno inicial entregado como arreglos por filas (superficie, referencia de F3, dos sustratos, techo del fondo, ocupación) WHEN se crea la rejilla THEN `Surface` devuelve el valor de cada celda y cambiar después los arreglos de origen no cambia la rejilla.
- [ ] GIVEN arreglos de tamaños que no cuadran con la forma, o un índice de sustrato fuera de la lista de IDs, WHEN se crea THEN se rechaza.
- [ ] GIVEN un trozo y una capa densa WHEN se llama a `CopyChunk` THEN el destino recibe 16 tramos de 16 valores, fila a fila, y con un destino menor se lanza una excepción.
- [ ] Rendimiento: bytes densos por celda ≤ 15 en las capas de esta historia, que son ≤ 60 MB a 4 km y ≤ 240 MB a 8 km, comprobado con un test sobre los tamaños de elemento.
- [ ] Determinismo: sin coma flotante.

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

## Dependencias
- Depende de: historias 001 y 002
- Desbloquea: historias 004 a 009; generación del mapa

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
