# Historia 009: Huellas de entidades e índice por trozo

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r2-rejilla
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: no tiene propia; `docs/40-decisiones/adr-0008-rejilla-del-terreno.md`, D6
**Pruebas**: criterios de validación de ADR-0008
**Requisitos**: TR-terra-002 (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-0008 — Rejilla del terreno (estado: aprobado); ADR-0006 (aprobado); ADR-0015 (aprobado)
**Resumen del ADR**: muros, acopios, edificios y obras son entidades con una huella de celdas o caras; la rejilla guarda por trozo la lista ordenada de las que lo tocan, como índice derivable.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: índices derivables con test «reconstruido = incremental».
- Prohibido: meter el índice en el hash o en el guardado.
- Límite: sin impacto.

## Criterios de aceptación
- [ ] GIVEN una huella que toca dos trozos WHEN se da de alta THEN la entidad aparece en las dos listas, en orden ascendente de id y sin repetir.
- [ ] GIVEN esa entidad dada de baja o movida WHEN se consulta THEN desaparece de los trozos que deja.
- [ ] «Reconstruido = incremental» tras altas y bajas en cualquier orden.
- [ ] Una huella vacía o fuera del mapa se rechaza con `ArgumentException` [PREGUNTA: aplicada la excepción del resto del código].
- [ ] Rendimiento: sin recorridos del mapa.

## Notas de implementación
- Reutilizar `Indexing.ChunkIndex<TId>` si sirve para huellas de varios trozos; si no, explicar por qué en el informe.
- El escalón vertical de tierra es una entidad de cara; la crea la terraformación.

## Fuera de alcance
- Tipos concretos de entidad y sus tablas.

## Archivos
- src/Simulation/World/Terrain/GridFootprint.cs
- src/Simulation/World/Terrain/FootprintIndex.cs
- src/Simulation/World/Terrain/TerrainGrid.cs
- src/Simulation/World/Terrain/ITerrainReader.cs
- tests/Simulation.Tests/World/Terrain/FootprintIndexTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/World/Terrain/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test TheGrass.sln --filter FullyQualifiedName~FootprintIndexTests`, solo con firmas:
```
Con error!  - Con error: 11, Superado: 0, Total: 11
System.NotImplementedException : The method or operation is not implemented.  (GridFootprint.OfCells/OfFaces, FootprintIndex.Remove)
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 003
- Desbloquea: edificios, acopios y obras hidráulicas

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
