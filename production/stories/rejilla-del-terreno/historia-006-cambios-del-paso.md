# Historia 006: Cambios del paso y versiones por trozo

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r1-rejilla
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: no tiene propia; `docs/40-decisiones/adr-0008-rejilla-del-terreno.md`, D7
**Pruebas**: criterios de validación de ADR-0008
**Requisitos**: TR-terra-006 (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-0008 — Rejilla del terreno (estado: aprobado); ADR-0002 (aprobado)
**Resumen del ADR**: al cerrar la fase 1 se publica el `TerrainChangeSet` en orden canónico y cada trozo tocado toma como versión el número del paso, por grupo de capas.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: al cerrar la fase 1 se publica el `TerrainChangeSet`; la rejilla cambia solo en la fase 1.
- Prohibido: `Dictionary` o `GetHashCode` en caminos que afecten al resultado.
- Límite: publicar es lineal en lo cambiado; nada recorre el mapa.

## Criterios de aceptación
- [ ] GIVEN dos ediciones sobre las mismas celdas en un paso WHEN se cierra la fase 1 THEN cada celda cambiada aparece una vez, en orden canónico, con los trozos tocados.
- [ ] GIVEN los mismos comandos en otro orden de llegada dentro del paso WHEN se cierra la fase THEN el conjunto de cambios es igual.
- [ ] GIVEN un trozo editado en el paso N WHEN se lee `ChunkVersion` THEN el grupo de relieve y el de columna valen N y los demás no cambian; un paso sin ediciones publica un conjunto vacío.
- [ ] Rendimiento: sin recorridos del mapa.

## Notas de implementación
- Los tramos que devuelve el conjunto valen solo durante el paso que lo publica.
- Engancharse al final de la fase 1 del bucle ya existente (`src/Simulation/Loop`), sin cambiar el orden de las fases.
- `ElevationEdits` y `ChannelEdits` para el agua salen de este conjunto; construirlos es de la épica del agua.

## Fuera de alcance
- Publicación a la vista (ADR-0010) y consumidores. Quien publique los trozos del terreno usa `LayerId` y `AddChunk<T>` de `TheGrass.Simulation.Publication` (publicación 003), sin definir otro identificador de capa.

## Archivos
- src/Simulation/World/Terrain/TerrainChangeSet.cs
- src/Simulation/World/Terrain/TerrainChangeRecorder.cs
- src/Simulation/World/Terrain/TerrainLayerGroup.cs
- src/Simulation/World/Terrain/TerrainEditor.cs
- src/Simulation/World/Terrain/TerrainGrid.cs
- src/Simulation/World/Terrain/ITerrainReader.cs
- tests/Simulation.Tests/World/Terrain/TerrainChangeSetTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/World/Terrain/`, escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~TerrainChangeSetTests`, con solo las firmas:
```
Con error! - Con error: 8, Superado: 0, Total: 8
System.NotImplementedException : at TerrainGrid.get_ChangeRecorder()   (7 tests)
ChunkVersion_OfAChunkBeyondTheMap_Throws: Expected ArgumentOutOfRangeException, Actual NotImplementedException
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 005
- Desbloquea: historias 007 y 008; render del terreno

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
