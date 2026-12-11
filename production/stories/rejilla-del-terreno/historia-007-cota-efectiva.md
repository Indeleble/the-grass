# Historia 007: Subidas de cota y cota efectiva

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1-rejilla
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: no tiene propia; `docs/40-decisiones/adr-0008-rejilla-del-terreno.md`, D6 y D7
**Pruebas**: criterios de validación de ADR-0008
**Requisitos**: TR-terra-002, TR-terra-006 (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-0008 — Rejilla del terreno (estado: aprobado)
**Resumen del ADR**: la cota efectiva es la superficie más la subida del obstáculo, guardada en una tabla dispersa que solo escriben los manejadores a través de `ITerrainEditor`.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tablas de clave natural ordenadas; la rejilla cambia solo en la fase 1.
- Prohibido: obstáculos como muro infinito.
- Límite: sin impacto.

## Criterios de aceptación
- [ ] GIVEN una celda sin subida WHEN se lee `Effective` THEN es igual a `Surface`.
- [ ] GIVEN una subida de 30 000 u aplicada por el editor WHEN se lee THEN `Effective` es superficie + 30 000 u, la superficie no cambia y la celda entra en el conjunto de cambios.
- [ ] GIVEN esa subida quitada WHEN se lee THEN la celda vuelve a su cota y la fila desaparece.
- [ ] Rendimiento: sin impacto esperado — búsqueda binaria.

## Notas de implementación
- Los edificios y muros que piden las subidas son de sus épicas.
- La etapa de estos comandos es `General`, después de los de `Terrain`.

## Fuera de alcance
- Historia 008: canales y ocupación.

## Archivos
- src/Simulation/World/Terrain/ObstacleRiseRow.cs
- src/Simulation/World/Terrain/TerrainEdit.cs
- src/Simulation/World/Terrain/TerrainEditor.cs
- src/Simulation/World/Terrain/TerrainGrid.cs
- src/Simulation/World/Terrain/ITerrainReader.cs
- tests/Simulation.Tests/World/Terrain/ObstacleRiseTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/World/Terrain/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~ObstacleRiseTests`, con solo las firmas:
```
Con error! - Con error: 14, Superado: 0, Total: 14
System.NotImplementedException : at TerrainEdit.ObstacleRise(ReadOnlyMemory`1 cells)
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 006
- Desbloquea: historias 010 y 011; épica del agua

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
