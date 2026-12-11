# Historia 010: Hash de la rejilla

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r2-rejilla
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: no tiene propia; `docs/40-decisiones/adr-0008-rejilla-del-terreno.md`, D3 y D11
**Pruebas**: criterios de validación de ADR-0008
**Requisitos**: TR-terra-010, TR-mapa-006 (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-0008 — Rejilla del terreno (estado: aprobado); ADR-0002 D11 (aprobado); ADR-0006 D8 (aprobado)
**Resumen del ADR**: se hashean la altura densa, la lista ordenada de IDs de sustrato y las filas dispersas en orden de clave; nunca el entero de carga ni lo derivable.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: rejillas por índice y tablas en orden de clave; escritor canónico.
- Prohibido: exportar o hashear el sustrato como entero de carga.
- Límite: hash de la rejilla, objetivo ≤ 10 ms a 4 km y ≤ 20 ms a 8 km.

## Criterios de aceptación
- [x] GIVEN el mismo estado disperso alcanzado por caminos distintos WHEN se escribe THEN los bytes y el hash son iguales.
- [x] GIVEN el contenido cargado con los sustratos en otro orden WHEN se escribe THEN los bytes y el hash son iguales.
- [x] GIVEN un cambio de una sola celda, fila de pila, subida o canal WHEN se escribe THEN el hash cambia.
- [x] Rendimiento: medir con 4 M de celdas y anotar la cifra frente a 10 ms.

## Notas de implementación
- Orden: altura (`int32` little-endian, orden canónico), lista de IDs de sustrato (comparación ordinal), pila, subidas y canales.
- No entran la base de la columna, la referencia de F3, el índice de entidades, el bloqueo ni la ocupación derivada.
- **TD-328** (de la historia 003): `TerrainGrid` valida la lista de IDs de sustrato pero no la conserva. Esta historia tiene que guardarla para escribir los IDs y no el entero de carga (ADR-0008 D3, D11); la exportación de la 011 la necesita igual (D10).

## Fuera de alcance
- Historia 011: exportar e importar.

## Archivos
- src/Simulation/World/Terrain/TerrainGridHashing.cs
- src/Simulation/World/Terrain/TerrainGrid.cs
- tests/Simulation.Tests/World/Terrain/TerrainHashTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/World/Terrain/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter FullyQualifiedName~TerrainHashTests`, solo con firmas:
```
Con error!  - Con error: 12, Superado: 0, Total: 12
System.NotImplementedException : The method or operation is not implemented.  (SubstrateIds, WriteState)
```
**Verde final** (lo rellena /dev-story):

Tests de `World.`, arquitectura, hash y guardado: 815 de 815. `dotnet format --verify-no-changes` sin cambios. La suite completa se repite al final de la sesión (ver historia 011).

**Rendimiento**: hash de 4 M de celdas (sin pila, subidas ni canales), Release, `DOTNET_TieredCompilation=0`: mediana 5,26 ms, mínimo 4,06, máximo 39,92 (con otras sesiones compilando en la máquina). Objetivo ≤ 10 ms: cumple en la mediana.

**Criterios**: caminos distintos → `Write_TheSamePile…`, `Write_RisesAndChannels…`, `Write_InitialStrata…`; sustratos en otro orden → `Write_SubstratesLoadedInAnotherOrder_…`; un solo cambio → `Hash_OneChange_Differs`; rendimiento → `Write_FourMillionCells` (explícito).

**Decisiones propias** [PREGUNTA: aplicada la recomendada]:
1. Id del sistema en el hash: `world.terrain`.
2. Formato: altura; lista de sustratos (`ContentIdList`: contador y IDs en orden ordinal); pila (contador; celda, ordinal en un byte, espesor, suelo); subidas (contador; celda, subida); canales (contador; cara, ancho, lecho, largo, apertura, conducto), con ancho, largo y apertura como `int`.
3. Entran todos los IDs de sustrato cargados, se usen o no: un mod que añade uno cambia el hash.
4. Los bits de ocupación no entran: hoy solo cambia el de acequia, que se deriva de los canales.

**Desviaciones**: soak aplazado (no existe SimCli). TD-328 resuelta (`TerrainGrid.SubstrateIds`) y TD-343 resuelta (`FillStrata.Push` une estratos iguales); por TD-343 se cambian los datos de un test de la historia 004 (`FillStrata_OfRowsGivenInAnyCellOrder_…`), que daba por hechas dos filas iguales contiguas.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: TerrainGridHashing.cs, TerrainGrid.cs, FillStrata.cs, ObstacleRiseRow.cs, FaceChannels.cs
1. Los bits de ocupación que no sean el de acequia (no sembrar, no edificar) no entran en el hash ni en el guardado; hoy solo los pone la generación — Consecuencia: si un comando llega a cambiarlos, una partida cargada los pierde sin que el hash lo note — Propuesta: deuda (disparador: primera historia que cambie un bit de ocupación que no se derive).

## Dependencias
- Depende de: historias 004, 007 y 008
- Desbloquea: historia 011

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 4 de 4 · **Desviaciones**: soak aplazado (no existe SimCli); `FaceChannels.cs`, `FillStrata.cs` y `ObstacleRiseRow.cs` fuera de la lista (5 archivos, dentro del límite) · **Evidencias**: `TerrainHashTests`, medida en Release (mediana 5,26 ms); test `0aaffc64` antes que feat `acac094d`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 2: 6096 de Simulation y 697 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó, APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-390; resueltas TD-328 y TD-343

## Decisiones fuera del diseño
- Las de «Decisiones propias», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
