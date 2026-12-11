# Historia 010: Hash de la rejilla

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r2-rejilla
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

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
- [ ] GIVEN el mismo estado disperso alcanzado por caminos distintos WHEN se escribe THEN los bytes y el hash son iguales.
- [ ] GIVEN el contenido cargado con los sustratos en otro orden WHEN se escribe THEN los bytes y el hash son iguales.
- [ ] GIVEN un cambio de una sola celda, fila de pila, subida o canal WHEN se escribe THEN el hash cambia.
- [ ] Rendimiento: medir con 4 M de celdas y anotar la cifra frente a 10 ms.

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

## Dependencias
- Depende de: historias 004, 007 y 008
- Desbloquea: historia 011

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
